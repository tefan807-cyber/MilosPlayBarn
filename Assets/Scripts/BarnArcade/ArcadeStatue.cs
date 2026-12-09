using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    [RequireComponent(typeof(NavMeshAgent))]
    internal sealed partial class ArcadeStatue : MonoBehaviour
    {
        internal const float SearchSeconds = 10f;
        private const float InspectRange = 5.0f;
        private readonly HashSet<HideSpot> checkedHides = new HashSet<HideSpot>();
        private NavMeshPath path;
        private ArcadeAnnex annex;
        private Building world;
        private NoiseSystem noise;
        private NavMeshAgent agent;
        private ArcadeActorRig model;
        internal ArcadeThreatSettings Tuning { get; private set; }
        private AudioSource speech, motor, tell;
        private readonly Queue<int> pendingLines = new Queue<int>();
        private int queuedLines;
        private int footstep;
        internal float ScareSeconds => Tuning.scareSeconds;
        internal float SwitchBlackoutSeconds => Tuning.switchBlackoutSeconds;
        private bool retreating;
        private bool retreatNotified;
        private float regainUntil;
        private Vector3 previousHeading;
        private Vector3[] patrol;
        private Vector3 heardAt;
        private float nextThink;
        private float searchUntil;
        private float stride;
        private float inspectUntil;
        private float inspectStarted;
        private int waypoint;
        private int sweep;
        private bool searching;
        private HideSpot inspection;
        private float enteredAt = -1;

        internal ArcadeStatueKind Kind { get; private set; }
        internal Vector3 Destination => agent.destination;
        internal bool RuleTellPlaying => tell.isPlaying;
        internal Vector3 FacePosition => model.Face.position;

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
            Tuning = ArcadeThreatSettings.Load();
            annex = arcade;
            Kind = kind;
            patrol = stops;
            path = new NavMeshPath();
            agent = GetComponent<NavMeshAgent>();
            agent.radius = 0.39f;
            agent.height = 1.93f;
            agent.angularSpeed = 140;
            agent.speed = Tuning.patrolSpeed;
            agent.stoppingDistance = 0.30f;
            agent.autoRepath = true;
            agent.updateRotation = false;
            agent.avoidancePriority = 67 + (int)kind;
            BindPresentation();
            noise = world.Game.Noise;
            noise.Heard += Hear;
        }

        private void OnDisable()
        {
            if (noise != null)
                noise.Heard -= Hear;
            Silence();
        }

        private void Update()
        {
            if (world.Game.Office != null)
                return;
            if (!world.Game.IsPlaying || !annex.Open || !agent.isOnNavMesh)
            {
                Silence();
                return;
            }
            float now = Time.time;
            FirstPerson player = world.Game.Player;
            bool inside = annex.Contains(player.transform.position);
            if (enteredAt < 0 && inside)
            {
                enteredAt = now;
                SayOnce(1);
            }
            bool lit = Kind == ArcadeStatueKind.Claw && inside && !world.Game.TestMode && LitByTorch(player);
            if (retreating != lit)
            {
                nextThink = now;
                if (!lit)
                {
                    regainUntil = now + Tuning.regainSeconds;
                    retreatNotified = false;
                }
            }
            retreating = lit;
            SetTell(lit, true, 1);
            if (now >= nextThink)
            {
                nextThink = now + 0.13f;
                if (retreating)
                {
                    Vector3 away = transform.position - player.transform.position;
                    away.y = 0;
                    Vector3 offset = away.normalized * Tuning.retreatMetres;
                    bool canRetreat = Navigate(transform.position + offset, Tuning.retreatSpeed) ||
                        Navigate(transform.position + Quaternion.Euler(0, 55f, 0) * offset, Tuning.retreatSpeed) ||
                        Navigate(transform.position + Quaternion.Euler(0, -55f, 0) * offset, Tuning.retreatSpeed);
                    agent.isStopped = !canRetreat;
                    if (canRetreat && !retreatNotified)
                    {
                        retreatNotified = true;
                        Cue("claw_hiss", 0.54f);
                        SayOnce(2);
                    }
                }
                else
                {
                    agent.isStopped = false;
                    Think(now, player);
                }
            }
            if (!world.Game.IsPlaying)
                return;

            Vector3 heading = agent.desiredVelocity;
            heading.y = 0;
            if (heading.sqrMagnitude > 0.12f)
            {
                heading.Normalize();
                if (Kind == ArcadeStatueKind.Claw && previousHeading != Vector3.zero &&
                    Vector3.Dot(previousHeading, heading) < 0.25f)
                    Cue("claw_creak", 0.38f);
                previousHeading = heading;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading),
                    agent.angularSpeed * Time.deltaTime);
            }
            AnimateAndSound(agent.velocity.magnitude, Time.deltaTime);
        }

        private void Think(float now, FirstPerson player)
        {
            foreach (BarnArcadeDoor door in world.SlideDoors)
                door.AllowMascotThrough(transform.position, WingDoor.DefaultBarSeconds);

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
            float distance = (transform.position - player.transform.position).sqrMagnitude;
            bool close = annex.Contains(player.transform.position) && !player.IsHidden &&
                distance < Tuning.catchMetres * Tuning.catchMetres;
            if (close && MascotBrain.Clear(model.Face.position, player.Eyes))
            {
                world.Game.Caught(this);
                return;
            }
            if (Sees(player))
            {
                if (distance < Tuning.closeLineMetres * Tuning.closeLineMetres)
                    SayOnce(Kind == ArcadeStatueKind.Claw ? 3 : 2);
                heardAt = player.transform.position;
                searchUntil = now + SearchSeconds;
                searching = false;
                inspection = null;
                Navigate(heardAt, Kind == ArcadeStatueKind.Claw ? Tuning.chaseSpeed * Tuning.clawReengageMultiplier : Tuning.chaseSpeed);
                return;
            }
            bool arrived = Arrived();
            if (now < searchUntil)
            {
                if (!searching)
                {
                    searching = true;
                    sweep = 0;
                    if (Navigate(heardAt, Tuning.patrolSpeed))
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
                arrived = true;
            }
            if (arrived && !FindHiding(now))
                ContinuePatrol();
        }

        private void ContinuePatrol()
        {
            waypoint = (waypoint + 1) % patrol.Length;
            if (waypoint == 0)
                checkedHides.Clear();
            Navigate(patrol[waypoint], Tuning.patrolSpeed);
        }

        internal void ClearTestArrival(Vector3 arrival, float clearance)
        {
            if (!agent.isOnNavMesh || Vector3.Distance(transform.position, arrival) >= clearance)
                return;
            for (int i = 0; i < patrol.Length; i++)
                if (Vector3.Distance(patrol[i], arrival) > clearance && agent.Warp(patrol[i]))
                {
                    waypoint = i;
                    ContinuePatrol();
                    return;
                }
        }

        internal void CancelPlayerTracking()
        {
            searching = false;
            inspection = null;
            inspectStarted = 0;
            searchUntil = 0;
            Silence();
            if (agent.isOnNavMesh)
                Navigate(patrol[waypoint], Tuning.patrolSpeed);
        }

        private void Hear(NoiseEvent sound)
        {
            if (!world.Game.IsPlaying || world.Game.TestMode || !annex.Open || !annex.Contains(sound.Position) || !agent.isOnNavMesh)
                return;
            Vector3 ear = model.Face.position;
            if (!NoiseSystem.IsAudible(sound, ear, 24, 1.2f, MascotBrain.Clear(ear, sound.Position) ? 1 : 0.52f))
                return;

            heardAt = sound.Position;
            searchUntil = Time.time + SearchSeconds;
            if (sound.Hiding != null && (sound.Hiding.SearchPoint - transform.position).sqrMagnitude < InspectRange * InspectRange)
                FindHiding(Time.time);
        }

        private bool Sees(FirstPerson player)
        {
            if (player.IsHidden || !annex.Contains(player.transform.position))
                return false;
            Vector3 delta = player.Eyes - model.Face.position;
            return delta.sqrMagnitude <= Tuning.sightMetres * Tuning.sightMetres &&
                (Time.time < regainUntil || Vector3.Dot(model.Face.forward, delta.normalized) >= 0.707f) &&
                MascotBrain.Clear(model.Face.position, player.Eyes);
        }

        internal bool LitByTorch(FirstPerson player)
        {
            return Illuminated(model.Face.position) || Illuminated(transform.position + Vector3.up * 1.05f);

            bool Illuminated(Vector3 point) =>
                player.Torch.Covers(point) && MascotBrain.Clear(player.Eyes, point);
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

        private void BindPresentation()
        {
            model = ArcadeActorRig.Place(transform, Kind);
            speech = BarnAudio.CreateSource(Kind + " voice", model.Face, model.Face.position, true);
            motor = BarnAudio.CreateSource(Kind + " idle", model.Face, model.Face.position, true);
            tell = BarnAudio.CreateSource(Kind + " rule tell", model.Face, model.Face.position, true);
            string name = Kind == ArcadeStatueKind.Claw ? "claw_servo" : "switch_idle";
            motor.clip = ArcadeVoiceDirector.Clip(name);
            tell.clip = ArcadeVoiceDirector.Clip(Kind == ArcadeStatueKind.Claw ? "claw_grind" : "switch_hum");
            motor.loop = tell.loop = true;
        }

        internal void Silence()
        {
            speech?.Stop();
            motor?.Stop();
            tell?.Stop();
        }

        private void SayOnce(int line)
        {
            int bit = 1 << line;
            if ((queuedLines & bit) != 0 || !world.Game.ArcadeVoices.Available(Kind, line))
                return;
            queuedLines |= bit;
            pendingLines.Enqueue(line);
        }

        internal void OfficeEntry()
        {
            if (Kind != ArcadeStatueKind.Switch)
                return;
            SayOnce(5);
            if (pendingLines.Count > 0 && !speech.isPlaying)
                world.Game.ArcadeVoices.Speak(speech, Kind, pendingLines.Dequeue());
        }

        private void AnimateAndSound(float speed, float seconds, bool idleAudible = true)
        {
            model.Walk(speed, seconds);
            motor.volume = Tuning.idleGain * world.Game.Save.settings.effects;
            if (!idleAudible)
                motor.Stop();
            else if (!motor.isPlaying)
                BarnAudio.PlayConfigured(motor);
            if (!speech.isPlaying && pendingLines.Count > 0)
                world.Game.ArcadeVoices.Speak(speech, Kind, pendingLines.Dequeue());
            stride += speed * seconds;
            if (stride >= Tuning.stepMetres)
            {
                stride %= Tuning.stepMetres;
                PlayStep();
            }
        }

        private void PlayStep()
        {
            bool claw = Kind == ArcadeStatueKind.Claw;
            world.Game.Audio.Play(BarnCues.ArcadeFootstep(claw, footstep++ % (claw ? 3 : 2)),
                transform.position, Tuning.stepGain);
        }

        private void SetTell(bool active, bool claw, float emphasis)
        {
            if (!active)
            {
                tell.Stop();
                return;
            }
            tell.pitch = claw ? 1 : Mathf.Lerp(0.86f, 1.58f, emphasis);
            tell.volume = Tuning.tellGain * Mathf.Lerp(0.4f, 1, emphasis) * world.Game.Save.settings.effects;
            if (!tell.isPlaying)
                BarnAudio.PlayConfigured(tell);
        }

        private void Cue(string key, float gain)
        {
            AudioClip clip = ArcadeVoiceDirector.Clip(key);
            world.Game.Audio.Register(clip);
            world.Game.Audio.Play(key, transform.position, gain);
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
