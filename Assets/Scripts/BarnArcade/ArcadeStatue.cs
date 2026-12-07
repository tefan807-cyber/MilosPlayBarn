using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    [RequireComponent(typeof(NavMeshAgent))]
    internal sealed class ArcadeStatue : MonoBehaviour
    {
        internal const float GuardMemory = 30f;
        internal const float SearchSeconds = 10f;
        private const float InspectRange = 5.0f;
        private readonly HashSet<HideSpot> checkedHides = new HashSet<HideSpot>();
        private NavMeshPath path;
        private ArcadeAnnex annex;
        private Building world;
        private NoiseSystem noise;
        private NavMeshAgent agent;
        private ArcadeStatueModel model;
        private Vector3[] patrol;
        private Vector3 heardAt;
        private Vector3 guard;
        private Vector3 lastGuardChoice;
        private float nextThink;
        private float searchUntil;
        private float memoryUntil;
        private float stride;
        private float inspectUntil;
        private float inspectStarted;
        private float nextSwitch;
        private float switchingUntil;
        private int waypoint;
        private int sweep;
        private bool atPanel;
        private bool searching;
        private bool hasGuard;
        private HideSpot inspection;
        private float enteredAt = -1;
        private bool panelIntroDone;

        internal ArcadeStatueKind Kind { get; private set; }
        internal MascotVoice Voice { get; private set; }
        internal Vector3 Destination => agent.destination;
        internal bool Guarding => hasGuard && !searching;
        internal bool Searching => searching;

        internal static ArcadeStatue Place(Building world, ArcadeAnnex annex, ArcadeStatueKind kind, params Vector3[] stops)
        {
            for (int i = 0; i < stops.Length; i++)
            {
                Vector3 position = annex.Point(stops[i]);
                if (!NavMesh.SamplePosition(position, out NavMeshHit surface, 2, NavMesh.AllAreas))
                    throw new System.InvalidOperationException($"No walkable {kind} route near {position}.");
                stops[i] = surface.position;
            }
            Transform root = BarnArt.Node(kind.ToString(), world.Root, stops[0]);
            root.gameObject.layer = BarnLayers.Mascot;
            var actor = root.gameObject.AddComponent<ArcadeStatue>();
            actor.Install(world, annex, kind, stops);
            return actor;
        }

        private void Install(Building building, ArcadeAnnex arcade, ArcadeStatueKind kind, Vector3[] stops)
        {
            world = building;
            annex = arcade;
            Kind = kind;
            patrol = stops;
            path = new NavMeshPath();
            agent = GetComponent<NavMeshAgent>();
            agent.radius = 0.39f;
            agent.height = 1.93f;
            agent.angularSpeed = 140;
            agent.speed = 1.16f;
            agent.stoppingDistance = 0.30f;
            agent.autoRepath = true;
            agent.updateRotation = false;
            agent.avoidancePriority = 67 + (int)kind;
            model = new ArcadeStatueModel(world.Art, transform, kind);
            Voice = BarnArt.Node("Statue speaker", model.Face, Vector3.zero).gameObject.AddComponent<MascotVoice>();
            Voice.Install(world.Game, kind == ArcadeStatueKind.Claw ? Mascot.Barnaby : Mascot.Hollow);
            noise = world.Game.Noise;
            noise.Heard += Hear;
        }

        private void OnDisable()
        {
            if (noise != null)
                noise.Heard -= Hear;
        }

        private void Update()
        {
            if (!world.Game.IsPlaying || !annex.Open || !agent.isOnNavMesh)
                return;
            float now = Time.time;
            FirstPerson player = world.Game.Player;
            if (enteredAt < 0 && annex.Contains(player.transform.position))
                enteredAt = now;
            if (Kind == ArcadeStatueKind.Claw)
                agent.isStopped = !world.Game.TestMode && (enteredAt < 0 || WatchedBy(player));
            if (now >= nextThink)
            {
                nextThink = now + 0.16f;
                Think(now, player);
            }
            if (!world.Game.IsPlaying)
                return;
            Vector3 heading = inspection != null && inspectStarted > 0
                ? inspection.SearchPoint - transform.position : agent.desiredVelocity;
            heading.y = 0;
            if (!agent.isStopped && heading.sqrMagnitude > 0.024f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 150f * Time.deltaTime);
            float speed = agent.velocity.magnitude;
            float reach = now < switchingUntil ? Mathf.Sin((switchingUntil - now) * Mathf.PI / 0.65f) : 0;
            model.Animate(speed, Time.deltaTime, searching && speed < 0.3f ? Mathf.Sin(now * 2.4f) * 26f : 0, reach);
            stride += speed * Time.deltaTime;
            if (stride >= 0.66f)
            {
                stride -= 0.66f;
                string clip = Kind == ArcadeStatueKind.Claw ? BarnCues.ClawStep : BarnCues.SwitchStep;
                Voice.Cue(clip, 0.57f, Random.Range(0.94f, 1.06f), isFootstep: true);
            }
        }

        private void Think(float now, FirstPerson player)
        {
            foreach (BarnArcadeDoor door in world.SlideDoors)
                door.AllowMascotThrough(transform.position, WingDoor.DefaultBarSeconds);

            if (Kind == ArcadeStatueKind.Switch && !panelIntroDone)
            {
                // Start where the watchman can see the route, then head to the actual panel.
                bool stillAtEntrance = (transform.position - patrol[0]).sqrMagnitude < 2f && !atPanel;
                if (stillAtEntrance && (enteredAt < 0 || now < enteredAt + 0.65f))
                    return;
                panelIntroDone = true;
                if (stillAtEntrance)
                {
                    ContinuePatrol();
                    return;
                }
            }

            if (world.Game.TestMode)
            {
                if (Arrived())
                    ContinuePatrol();
                return;
            }
            if (inspection != null)
            {
                Inspect(now, player);
                return;
            }
            bool close = !player.IsHidden && (transform.position - player.transform.position).sqrMagnitude < 0.93f * 0.93f;
            if (close && MascotBrain.Clear(model.Face.position, player.Eyes))
            {
                world.Game.Caught(this);
                return;
            }
            if (Kind == ArcadeStatueKind.Claw && Sees(player))
            {
                TrackSight(now, player);
                return;
            }
            bool arrived = Arrived();
            if (atPanel)
            {
                if (arrived)
                {
                    if ((transform.position - annex.PowerPanel).sqrMagnitude <= 2.5f * 2.5f)
                    {
                        annex.FlipPower();
                        switchingUntil = now + 0.65f;
                    }
                    atPanel = false;
                    nextSwitch = now + 2.7f;
                    searchUntil = now + SearchSeconds;
                    arrived = !Navigate(heardAt, 1.3f);
                }
                else
                    return;
            }
            if (now < searchUntil)
            {
                if (!searching && Kind == ArcadeStatueKind.Claw)
                {
                    searching = true;
                    sweep = 0;
                    if (Navigate(heardAt, 1.34f))
                        return;
                }
                searching = true;
                if (arrived && !FindHiding(now))
                {
                    float angle = sweep++ * 2.4f;
                    float radius = 1.6f + (sweep % 3) * 0.85f;
                    Navigate(heardAt + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius, 1.26f);
                }
                return;
            }
            if (searching)
            {
                searching = false;
                checkedHides.Clear();
                if (hasGuard && now < memoryUntil)
                {
                    Navigate(guard, 1.58f);
                    return;
                }
                arrived = true;
            }
            if (hasGuard && now < memoryUntil)
                return;
            hasGuard = false;
            if (arrived && !FindHiding(now))
                ContinuePatrol();
        }

        private void ContinuePatrol()
        {
            waypoint = (waypoint + 1) % patrol.Length;
            if (waypoint == 0)
                checkedHides.Clear();
            Navigate(patrol[waypoint], 1.16f);
        }

        internal void CancelPlayerTracking()
        {
            hasGuard = false;
            searching = false;
            atPanel = false;
            inspection = null;
            inspectStarted = 0;
            searchUntil = 0;
            memoryUntil = 0;
            Voice.Silence();
            if (agent.isOnNavMesh)
                Navigate(patrol[waypoint], 1.16f);
        }

        private void Hear(NoiseEvent sound)
        {
            if (!world.Game.IsPlaying || world.Game.TestMode || !annex.Open || !annex.Contains(sound.Position) || !agent.isOnNavMesh)
                return;
            Vector3 ear = model.Face.position;
            if (!NoiseSystem.IsAudible(sound, ear, 24, 1.2f, MascotBrain.Clear(ear, sound.Position) ? 1 : 0.52f))
                return;

            if (Kind == ArcadeStatueKind.Switch)
            {
                heardAt = sound.Position;
                searchUntil = Time.time + SearchSeconds;
                if (!atPanel && Time.time >= nextSwitch && inspection == null &&
                    Navigate(annex.PowerPanel, 1.74f))
                {
                    atPanel = true;
                    Voice.BeginEncounter();
                }
            }
            else if (sound.Hiding != null && (sound.Hiding.SearchPoint - transform.position).sqrMagnitude < InspectRange * InspectRange)
            {
                heardAt = sound.Hiding.SearchPoint;
                searchUntil = Time.time + SearchSeconds;
                FindHiding(Time.time);
            }
        }

        private bool WatchedBy(FirstPerson player)
        {
            if (player.IsHidden || !annex.Contains(player.transform.position))
                return false;
            Vector3 offset = model.Face.position - player.Eyes;
            return offset.sqrMagnitude < 22f * 22f &&
                Vector3.Dot(player.View.transform.forward, offset.normalized) >= 0.80f &&
                MascotBrain.Clear(player.Eyes, model.Face.position);
        }

        private bool Sees(FirstPerson player)
        {
            if (player.IsHidden || !annex.Contains(player.transform.position))
                return false;
            Vector3 delta = player.Eyes - model.Face.position;
            return delta.sqrMagnitude <= 225f && Vector3.Dot(model.Face.forward, delta.normalized) >= 0.707f &&
                MascotBrain.Clear(model.Face.position, player.Eyes);
        }

        private void TrackSight(float now, FirstPerson player)
        {
            Vector3 position = player.transform.position;
            if (now >= memoryUntil)
            {
                Voice.BeginEncounter();
                checkedHides.Clear();
            }
            heardAt = position;
            memoryUntil = now + GuardMemory;
            searchUntil = now + SearchSeconds;
            searching = false;
            if (hasGuard && (lastGuardChoice - position).sqrMagnitude < 9f)
                return;

            lastGuardChoice = position;
            Vector3 facing = player.View.transform.forward;
            facing.y = 0;
            Vector3 best = default;
            float bestScore = float.PositiveInfinity;
            foreach (Vector3 point in annex.GuardPoints())
            {
                Vector3 offset = point - position;
                if (offset.sqrMagnitude < 2.25f || !Route(point, out Vector3 candidate))
                    continue;
                float behind = Vector3.Dot(offset.normalized, facing.normalized) < 0.12f ? 15f : 0;
                float score = offset.magnitude + Vector3.Distance(candidate, transform.position) * 0.35f + behind;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            if (bestScore < float.PositiveInfinity && Navigate(best, 1.58f))
            {
                guard = best;
                hasGuard = true;
            }
        }

        private bool FindHiding(float now)
        {
            if (inspection != null)
                return true;
            HideSpot near = null;
            float best = InspectRange * InspectRange;
            foreach (HideSpot spot in world.Hides)
            {
                if (!annex.Contains(spot.SearchPoint) || checkedHides.Contains(spot))
                    continue;
                float distance = (transform.position - spot.SearchPoint).sqrMagnitude;
                if (distance < best && MascotBrain.Clear(transform.position + Vector3.up * 0.65f,
                    spot.SearchPoint + Vector3.up * 0.65f))
                {
                    best = distance;
                    near = spot;
                }
            }
            if (near == null || !Navigate(near.SearchPoint, 1.30f))
                return false;
            inspection = near;
            checkedHides.Add(near);
            inspectStarted = 0;
            inspectUntil = now + 7f;
            return true;
        }

        private void Inspect(float now, FirstPerson player)
        {
            if (now >= inspectUntil || searching && now >= searchUntil)
            {
                inspection = null;
                return;
            }
            if (!Arrived() || (inspection.SearchPoint - transform.position).sqrMagnitude > 1.85f)
                return;
            if (inspectStarted == 0)
            {
                inspectStarted = now + 0.82f;
                world.Game.Audio.Play("fabric", inspection.transform.position, 0.43f);
            }
            if (now < inspectStarted)
                return;
            inspection.SetDoor(true);
            if (player.Hiding == inspection)
                world.Game.Caught(this);
            inspection = null;
        }

        private bool Arrived() => !agent.pathPending && (!agent.hasPath ||
            agent.pathStatus != NavMeshPathStatus.PathComplete || agent.remainingDistance <= agent.stoppingDistance + 0.15f);

        private bool Navigate(Vector3 point, float speed)
        {
            if (!Route(point, out Vector3 destination))
                return false;
            agent.speed = speed;
            return agent.SetDestination(destination);
        }

        private bool Route(Vector3 point, out Vector3 destination)
        {
            destination = default;
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 1.85f, NavMesh.AllAreas) ||
                !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;
            destination = hit.position;
            return true;
        }
    }
}
