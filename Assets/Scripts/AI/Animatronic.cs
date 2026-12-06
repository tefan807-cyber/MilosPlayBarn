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

        private readonly HashSet<HideSpot> inspected = new HashSet<HideSpot>();
        private Building building;
        private BarnGame game;
        private MascotPatrol tuning;
        private NavMeshAgent agent;
        private Light beam;
        private HideSpot inspection;
        private HideSpot lastSeenHide;
        private NavMeshPath repositionPath;
        private Vector3 memory;
        private Vector3 destination;
        private Vector3 resumeDestination;
        private float nextThink;
        private float nextDoorCheck;
        private float stateUntil;
        private float pauseUntil;
        private float lastSight;
        private float inspectAt;
        private float inspectUntil;
        private int waypoint;
        private int searchStep;
        private bool routeAssigned;
        private bool resumeRoute;

        public bool Install(Building world, MascotPatrol patrol, float difficulty)
        {
            building = world;
            game = world.Game;
            tuning = patrol;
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
            game.Noise.Heard += OnNoise;
            Difficulty = difficulty;
            State = MascotState.Patrol;
            return true;
        }

        public float Difficulty { get; private set; }

        public void EnableTorch(bool on)
        {
            if (beam != null)
                beam.enabled = on;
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

            if (Time.time >= nextThink)
            {
                nextThink = Time.time + 0.13f + (int)Id * 0.011f;
                Think();
            }
            if (!game.IsPlaying)
                return;

            float speed = agent.velocity.magnitude;
            float scan = State == MascotState.Search && speed < 0.22f
                ? Mathf.Sin(Time.time * 1.49f + (int)Id) * 29f : 0f;
            Face(inspection != null && inspectAt > 0 ? inspection.ViewPoint.position - transform.position :
                agent.desiredVelocity, Time.deltaTime);
            Rig.Look(scan);
            Brain.Cue(speed, agent.desiredVelocity);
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
            if (!game.IsPlaying || !agent.isOnNavMesh || inspectAt > 0)
                return;

            if (!Brain.Hears(sound))
                return;

            if (State == MascotState.Chase && Time.time - lastSight < 0.63f)
                return;

            if ((State == MascotState.Investigate || State == MascotState.Search)
                && (memory - sound.Position).sqrMagnitude < 0.44f)
                return;

            inspection = null;
            inspectAt = 0;
            inspected.Clear();
            Investigate(sound.Position, Brain.NoiseSpeed(sound));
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
            if (Brain.Control(player, out bool caught))
            {
                if (game.IsBarnArcade)
                    agent.isStopped = true;
                if (caught)
                    game.Caught(this);
                return;
            }

            if (agent.isStopped)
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

            MascotSense sense = Brain.Sense(player);
            bool recentSight = State == MascotState.Chase && Time.time - lastSight < 0.82f;
            if (Brain.CanCatch(player, sense, recentSight))
            {
                game.Caught(this);
                return;
            }

            if (inspection != null)
            {
                Inspect();
                return;
            }

            if (sense == MascotSense.Player)
            {
                if (State != MascotState.Chase)
                {
                    inspected.Clear();
                    Enter(MascotState.Chase, 0);
                }
                lastSight = Time.time;
                lastSeenHide = null;
                memory = player.transform.position;
                MoveTo(memory);
                return;
            }

            if (Brain.RemembersHides && recentSight && player.IsHidden &&
                (player.Hiding.SearchPoint - memory).sqrMagnitude < 2.5f * 2.5f &&
                MascotBrain.Clear(Rig.Face, player.Hiding.SearchPoint + Vector3.up))
                lastSeenHide = player.Hiding;

            if (sense == MascotSense.Light && State != MascotState.Chase)
            {
                Investigate(player.transform.position, Brain.Walk);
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
                case MascotState.Chase:
                    if (Time.time - lastSight > 0.9f)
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
                if (inspected.Contains(spot) || !Brain.CanInspect(spot, lastSeenHide))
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

            inspected.Add(nearest);
            inspection = nearest;
            inspectAt = 0;
            inspectUntil = Time.time + 7.6f;
            resumeRoute = routeAssigned;
            resumeDestination = destination;
            pauseUntil = 0;
            MoveTo(nearest.SearchPoint);
            return true;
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

        private void GoHome()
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

            Enter(MascotState.Return, 10);
            MoveTo(tuning.Stops[waypoint]);
        }

        private void Enter(MascotState state, float stay)
        {
            State = state;
            stateUntil = Time.time + stay;
            agent.speed = (state == MascotState.Chase ? Brain.Run : Brain.Walk) * Difficulty;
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
