using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    public enum MascotState { Patrol, Investigate, Chase, Search, Return }

    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Animatronic : MonoBehaviour
    {
        public MascotState State { get; private set; }
        public Mascot Id => tuning.Id;
        public ArticulatedMascot Rig { get; private set; }
        public MascotBrain Brain { get; private set; }
        internal MascotVoice Voice { get; private set; }

        private const float SightRange = 15f;
        private const float SightHalfAngleDot = 0.70710678f;
        private const float SightMemory = 4f;

        private readonly HashSet<HideSpot> inspected = new HashSet<HideSpot>();
        private Building building;
        private BarnGame game;
        private MascotPatrol tuning;
        private NavMeshAgent agent;
        private Light beam;
        private HideSpot inspection;
        private NavMeshPath repositionPath;
        private Vector3 memory;
        private Vector3 destination;
        private Vector3 resumeDestination;
        private float nextThink;
        private float nextDoorCheck;
        private float stateUntil;
        private float pauseUntil;
        private float lastSight;
        private float lastHeard = float.NegativeInfinity;
        private bool pipLit;
        private float strideDistance;
        private readonly FootstepPattern footsteps = new FootstepPattern();
        private float inspectAt;
        private float inspectUntil;
        private int waypoint;
        private int searchStep;
        private bool routeAssigned;
        private bool resumeRoute;
        private bool officeControlled;

        public bool Install(Building world, MascotPatrol patrol, float difficulty, bool office = false)
        {
            building = world;
            game = world.Game;
            tuning = patrol;
            officeControlled = office;
            gameObject.layer = BarnLayers.Mascot;
            agent = GetComponent<NavMeshAgent>();
            agent.enabled = false;
            agent.radius = patrol.Id == Mascot.Hollow ? 0.45f : 0.38f;
            agent.height = 2f;
            agent.angularSpeed = 260;
            agent.acceleration = 9.3f;
            agent.stoppingDistance = 0.25f;
            agent.updateRotation = false;
            agent.autoRepath = true;
            agent.avoidancePriority = 23 + (int)patrol.Id * 12;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            if (!NavMesh.SamplePosition(patrol.Stops[0], out NavMeshHit spawn, 0.55f, NavMesh.AllAreas))
            {
                Debug.LogError("No patrol start on NavMesh for " + Id);
                enabled = false;
                return false;
            }

            var route = new NavMeshPath();
            for (int index = 1; index < patrol.Stops.Length; index++)
            {
                Vector3 point = patrol.Stops[index];
                if (!NavMesh.SamplePosition(point, out NavMeshHit stop, 0.55f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(spawn.position, stop.position, NavMesh.AllAreas, route) ||
                    route.status != NavMeshPathStatus.PathComplete)
                {
                    Debug.LogError($"No connected NavMesh for {Id} patrol stop {index + 1} at {point}");
                    enabled = false;
                    return false;
                }
            }

            transform.position = spawn.position;
            transform.rotation = Quaternion.Euler(0, 180, 0);
            agent.enabled = true;
            Rig = new ArticulatedMascot(transform, patrol.Id);
            Brain = MascotBrain.Install(this, game, patrol.Id);
            var mouth = BarnArt.Node("Mascot voice", Rig.Spotlight, Vector3.zero);
            Voice = mouth.gameObject.AddComponent<MascotVoice>();
            Voice.Install(game, Id);
            if (Id == Mascot.Pip)
                Rig.SetModelVisible(false);
            beam = Rig.Spotlight.gameObject.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = Brain.TorchRange;
            beam.spotAngle = Brain.SpotAngle;
            beam.innerSpotAngle = 26;
            beam.color = BarnArt.Color(patrol.Id == Mascot.Pip ? 0xc8edbbu : 0xffda9au);
            beam.shadows = LightShadows.None;
            beam.intensity = 2.1f;
            beam.enabled = false;
            nextThink = Time.time + 0.043f * (int)patrol.Id;
            if (!officeControlled)
                game.Noise.Heard += OnNoise;
            Difficulty = difficulty;
            State = MascotState.Patrol;
            return true;
        }

        public float Difficulty { get; private set; }

        public void EnableTorch(bool on)
        {
            if (beam != null)
                beam.enabled = on && Id != Mascot.Pip;
        }

        private void OnDisable()
        {
            if (game != null && game.Noise != null)
                game.Noise.Heard -= OnNoise;
        }

        private void Update()
        {
            if (!game.IsPlaying || !agent.isOnNavMesh)
                return;

            if (Id == Mascot.Pip && !officeControlled)
            {
                pipLit = LitByTorch(game.Player);
                Rig.SetModelVisible(pipLit);
                if (agent.isStopped != pipLit)
                    agent.isStopped = pipLit;
            }

            if (!officeControlled && Time.time >= nextThink)
            {
                nextThink = Time.time + 0.13f + (int)Id * 0.011f;
                if (game.TestMode)
                    Patrol();
                else
                {
                    float threatRange = Brain.CatchDistance * 2f;
                    if (!game.Player.IsHidden &&
                        (game.Player.transform.position - transform.position).sqrMagnitude <= threatRange * threatRange &&
                        MascotBrain.Clear(Rig.Face, game.Player.Eyes))
                        game.FileMascotEncounter(Id, false);
                    Think();
                }
            }
            if (!game.IsPlaying)
                return;

            float speed = agent.velocity.magnitude;
            float scan = State == MascotState.Search && speed < 0.22f
                ? Mathf.Sin(Time.time * 1.49f + (int)Id) * 29f : 0f;
            if (!pipLit)
            {
                Face(inspection != null && inspectAt > 0 ? inspection.ViewPoint.position - transform.position :
                    agent.desiredVelocity, Time.deltaTime);
                Rig.Look(scan);
            }
            Brain.Cue(speed, agent.desiredVelocity);
            if (Id != Mascot.Hollow && speed > 0.24f)
            {
                strideDistance += speed * Time.deltaTime;
                if (strideDistance >= Rig.Parts.strideMetres)
                {
                    strideDistance -= Rig.Parts.strideMetres;
                    Surface surface = FirstPerson.SurfaceUnderfoot(transform.position);
                    StepSound(surface, 0.31f, Id == Mascot.Pip ? 1.23f : 0.81f);
                }
            }
        }

        internal void StepSound(Surface surface, float gain, float pitch)
        {
            if (!Voice.CanPlayCue)
                return;
            var cue = footsteps.Next(surface, pitch, gain);
            Voice.Cue(cue.Clip, cue.Gain, cue.Pitch, isFootstep: true);
        }

        private bool LitByTorch(FirstPerson player)
        {
            if (player.IsHidden || !player.Torch.On)
                return false;
            Vector3 light = player.Torch.transform.position;
            Vector3 pipBody = transform.position + Vector3.up * 0.52f;
            return player.Torch.Covers(Rig.Face) && MascotBrain.Clear(light, Rig.Face) ||
                   player.Torch.Covers(pipBody) && MascotBrain.Clear(light, pipBody);
        }

        private void Face(Vector3 direction, float delta)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > 0.075f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), (State == MascotState.Chase ? 285 : 172) * delta);
        }

        private void OnNoise(NoiseEvent sound)
        {
            if (!game.IsPlaying || game.TestMode || !agent.isOnNavMesh || inspectAt > 0 || State == MascotState.Chase)
                return;

            if (!Brain.Hears(sound))
                return;

            if (Id == Mascot.Hollow && sound.Kind == NoiseKind.HideFidget)
            {
                InspectHeardHiding(sound);
                return;
            }

            lastHeard = Time.time;
            if (Id == Mascot.Hollow && State != MascotState.Investigate && State != MascotState.Search)
                Voice.BeginEncounter();

            if ((State == MascotState.Investigate || State == MascotState.Search)
                && (memory - sound.Position).sqrMagnitude < 0.44f)
                return;

            inspection = null;
            inspectAt = 0;
            inspected.Clear();
            Investigate(sound.Position, Brain.NoiseSpeed(sound));
        }

        internal void CancelPlayerTracking()
        {
            if (officeControlled || !agent.isOnNavMesh)
                return;
            inspection = null;
            inspectAt = 0;
            pauseUntil = 0;
            lastHeard = float.NegativeInfinity;
            inspected.Clear();
            Voice.Silence();
            GoHome(MascotState.Patrol);
        }

        private void InspectHeardHiding(NoiseEvent sound)
        {
            HideSpot spot = sound.Hiding;
            if (spot == null || game.Player.Hiding != spot || inspection == spot ||
                BakedPools.WingAt(transform.position) != BakedPools.WingAt(spot.SearchPoint))
                return;

            if (State != MascotState.Investigate && State != MascotState.Search)
                Voice.BeginEncounter();
            memory = sound.Position;
            lastHeard = Time.time;
            Enter(MascotState.Investigate, 7.6f);
            BeginInspection(spot);
        }

        private void Investigate(Vector3 point, float speed)
        {
            memory = point;
            Enter(MascotState.Investigate, 7.6f);
            agent.speed = speed * Difficulty;
            MoveTo(memory);
        }

        private void Think()
        {
            FirstPerson player = game.Player;
            bool visible = CanSee(player);
            if (!visible && State != MascotState.Chase && Brain.Control(player, out bool caught))
            {
                if (game.IsArcadeWing(transform.position))
                    agent.isStopped = true;
                if (caught)
                    game.Caught(this);
                return;
            }

            if (agent.isStopped && !pipLit)
                agent.isStopped = false;

            bool checkDoor = Time.time >= nextDoorCheck;
            if (checkDoor)
            {
                nextDoorCheck = Time.time + 0.49f;
                if (Brain.OpensDoors)
                {
                    foreach (WingDoor door in building.Doors)
                        door.AllowMascotThrough(transform.position, Brain.BraceDelay);
                    foreach (BarnArcadeDoor door in building.SlideDoors)
                        door.AllowMascotThrough(transform.position, Brain.BraceDelay);
                }
            }

            if (visible || State == MascotState.Chase)
            {
                FollowSight(player, visible);
                return;
            }

            bool tracksSound = Id == Mascot.Hollow &&
                (State == MascotState.Investigate || State == MascotState.Search) &&
                Time.time - lastHeard < 0.95f &&
                (player.transform.position - memory).sqrMagnitude < 4f;
            if (!pipLit && Brain.CanCatch(player, false, tracksSound))
            {
                game.Caught(this);
                return;
            }

            if (inspection != null)
            {
                Inspect();
                return;
            }

            if (checkDoor && Brain.ChecksHiding && State != MascotState.Search && QueueInspection(true))
                return;

            switch (State)
            {
                case MascotState.Patrol:
                    Patrol();
                    break;
                case MascotState.Investigate:
                    if (Arrived() || Time.time >= stateUntil)
                        BeginSearch();
                    break;
                case MascotState.Search:
                    Search();
                    break;
                case MascotState.Return:
                    if (Arrived() || Time.time >= stateUntil)
                    {
                        Enter(MascotState.Patrol, 0);
                        MoveTo(tuning.Stops[waypoint]);
                    }
                    break;
            }
        }

        internal bool CanSee(FirstPerson player)
        {
            if (Id == Mascot.Hollow || player.IsHidden)
                return false;

            Vector3 origin = Rig.Face;
            Vector3 offset = player.Eyes - Vector3.up * 0.20f - origin;
            float distance = offset.magnitude;
            if (distance > SightRange)
                return false;
            if (distance < 0.001f)
                return true;

            Vector3 direction = offset / distance;
            return Vector3.Dot(Rig.Spotlight.forward, direction) >= SightHalfAngleDot &&
                !Physics.Raycast(origin, direction, distance, BarnLayers.Occlusion, QueryTriggerInteraction.Ignore);
        }

        private void FollowSight(FirstPerson player, bool visible)
        {
            if (visible)
            {
                if (State != MascotState.Chase)
                {
                    inspection = null;
                    inspectAt = 0;
                    inspected.Clear();
                    Enter(MascotState.Chase, 0);
                }
                lastSight = Time.time;
                memory = player.transform.position;
                if (!pipLit && Brain.CanCatch(player, true, false))
                    game.Caught(this);
                else
                    MoveTo(memory);
                return;
            }

            float sinceSight = Time.time - lastSight;
            if (sinceSight >= SightMemory)
            {
                inspection = null;
                inspectAt = 0;
                pauseUntil = 0;
                GoHome(MascotState.Patrol);
                return;
            }

            bool recentSight = sinceSight < 0.82f;
            if (!pipLit && Brain.CanCatch(player, false, recentSight))
            {
                game.Caught(this);
                return;
            }
        }

        private void Patrol()
        {
            if (!routeAssigned)
            {
                waypoint = (waypoint + 1) % tuning.Stops.Length;
                MoveTo(tuning.Stops[waypoint]);
                pauseUntil = 0;
                return;
            }

            if (!Arrived())
                return;
            if (pauseUntil == 0)
                pauseUntil = Time.time + Brain.PatrolPause(waypoint);
            if (Time.time >= pauseUntil)
            {
                pauseUntil = 0;
                waypoint = (waypoint + 1) % tuning.Stops.Length;
                if (waypoint == 0)
                    inspected.Clear();
                MoveTo(tuning.Stops[waypoint]);
            }
        }

        private void BeginSearch()
        {
            searchStep = 0;
            pauseUntil = 0;
            Enter(MascotState.Search, Brain.Persistence * Difficulty);
            MoveTo(memory);
        }

        private void Search()
        {
            if (Time.time >= stateUntil)
            {
                GoHome();
                return;
            }

            if (!Arrived())
                return;

            if (QueueInspection(false))
                return;

            if (pauseUntil == 0)
                pauseUntil = Time.time + 0.61f;
            if (Time.time < pauseUntil)
                return;

            pauseUntil = 0;
            searchStep++;
            float angle = (searchStep * 1.91f + (int)Id * 0.71f);
            float radius = 1.4f + searchStep * 0.36f;
            MoveTo(memory + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius);
        }

        private bool QueueInspection(bool alongRoute)
        {
            HideSpot nearest = null;
            float range = 4.8f * 4.8f;
            Vector3 start = transform.position;
            Vector3 segment = routeAssigned && agent.hasPath ? agent.steeringTarget - start : Vector3.zero;
            segment = Vector3.ClampMagnitude(segment, 4.8f);
            foreach (HideSpot spot in building.Hides)
            {
                if (inspected.Contains(spot) || !Brain.CanInspect(spot))
                    continue;

                Vector3 origin = memory;
                if (alongRoute)
                {
                    float fraction = Vector3.Dot(spot.SearchPoint - start, segment) / Mathf.Max(0.001f, segment.sqrMagnitude);
                    origin = start + Mathf.Clamp01(fraction) * segment;
                    if (!MascotBrain.Clear(origin + Vector3.up * 0.70f, spot.SearchPoint + Vector3.up * 0.70f))
                        continue;
                }
                float distance = (spot.SearchPoint - origin).sqrMagnitude;
                if (distance < range)
                {
                    nearest = spot;
                    range = distance;
                }
            }

            if (nearest == null)
                return false;

            BeginInspection(nearest);
            return true;
        }

        private void BeginInspection(HideSpot spot)
        {
            inspected.Add(spot);
            inspection = spot;
            inspectAt = 0;
            inspectUntil = Time.time + 7.6f;
            resumeRoute = routeAssigned;
            resumeDestination = destination;
            pauseUntil = 0;
            MoveTo(spot.SearchPoint);
        }

        private void Inspect()
        {
            if (Time.time >= inspectUntil || State == MascotState.Search && Time.time >= stateUntil)
            {
                FinishInspection();
                return;
            }

            if (inspectAt == 0)
            {
                if (!Arrived())
                    return;
                if ((inspection.SearchPoint - transform.position).sqrMagnitude > 1.69f)
                {
                    FinishInspection();
                    return;
                }

                inspectAt = Time.time + 1.08f;
                game.Audio.Play("fabric", inspection.transform.position, 0.43f);
                return;
            }

            if (Time.time < inspectAt)
                return;

            inspection.SetDoor(true);
            if (game.Player.Hiding == inspection)
                game.Caught(this);

            FinishInspection();
        }

        private void FinishInspection()
        {
            inspection = null;
            inspectAt = 0;
            if (resumeRoute)
                MoveTo(resumeDestination);
            else
            {
                agent.ResetPath();
                routeAssigned = false;
            }
        }

        private void GoHome(MascotState state = MascotState.Return)
        {
            float distance = float.PositiveInfinity;
            for (int index = 0; index < tuning.Stops.Length; index++)
            {
                float squared = (tuning.Stops[index] - transform.position).sqrMagnitude;
                if (squared < distance)
                {
                    distance = squared;
                    waypoint = index;
                }
            }

            Enter(state, 10);
            MoveTo(tuning.Stops[waypoint]);
        }

        private void Enter(MascotState state, float stay)
        {
            bool chasing = state == MascotState.Chase;
            if (chasing != (State == MascotState.Chase))
            {
                Rig.SetAlertEyes(chasing);
                if (!chasing)
                    Brain.EndVisualChase();
                else
                    Voice.BeginEncounter();
            }

            State = state;
            stateUntil = Time.time + stay;
            agent.speed = (chasing ? Brain.Run : Brain.Walk) * Difficulty;
        }

        private bool Arrived() =>
            !routeAssigned || (!agent.pathPending && (agent.pathStatus == NavMeshPathStatus.PathInvalid ||
                agent.remainingDistance < agent.stoppingDistance + 0.36f));

        private void MoveTo(Vector3 goal)
        {
            if (!NavMesh.SamplePosition(goal, out NavMeshHit position, 2.15f, NavMesh.AllAreas))
            {
                agent.ResetPath();
                routeAssigned = false;
                return;
            }

            if (routeAssigned && agent.hasPath && (destination - position.position).sqrMagnitude < 0.105f)
                return;

            destination = position.position;
            routeAssigned = agent.SetDestination(destination);
            if (State == MascotState.Patrol)
                agent.speed = Brain.Walk * Difficulty;
        }

        internal void ClearTestArrival(Vector3 arrival, float clearance)
        {
            if (!isActiveAndEnabled || !agent.isOnNavMesh || Vector3.Distance(transform.position, arrival) >= clearance)
                return;
            foreach (Vector3 stop in tuning.Stops)
                if (Vector3.Distance(stop, arrival) > clearance + 1 && TryReposition(stop, 0.55f))
                    return;
        }

        internal bool TryReposition(Vector3 goal, float tolerance, Func<Vector3, bool> allowed = null)
        {
            if (!NavMesh.SamplePosition(goal, out NavMeshHit hit, tolerance, NavMesh.AllAreas) ||
                allowed != null && !allowed(hit.position))
                return false;

            repositionPath ??= new NavMeshPath();
            if (!agent.CalculatePath(hit.position, repositionPath) || repositionPath.status != NavMeshPathStatus.PathComplete ||
                !agent.Warp(hit.position))
                return false;

            agent.ResetPath();
            routeAssigned = false;
            Vector3 towardPlayer = game.Player.transform.position - transform.position;
            towardPlayer.y = 0;
            if (towardPlayer.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(towardPlayer);
            return true;
        }
    }
}
