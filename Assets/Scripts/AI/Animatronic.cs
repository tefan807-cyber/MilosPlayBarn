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
        public MascotRig Rig { get; private set; }

        private readonly HashSet<HideSpot> inspected = new HashSet<HideSpot>();
        private Building building;
        private BarnGame game;
        private MascotPatrol tuning;
        private NavMeshAgent agent;
        private Light beam;
        private HideSpot inspection;
        private Vector3 memory;
        private Vector3 destination;
        private float nextThink;
        private float nextCall;
        private float nextDoorCheck;
        private float stateUntil;
        private float pauseUntil;
        private float lastSight;
        private float inspectAt;
        private int waypoint;
        private int searchStep;
        private bool routeAssigned;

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
            Rig = new MascotRig(world.Art, transform, patrol.Id);
            beam = Rig.Spotlight.gameObject.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = tuning.Torch;
            beam.spotAngle = 53;
            beam.innerSpotAngle = 26;
            beam.color = BarnArt.Color(patrol.Id == Mascot.Pip ? 0xc8edbbu : 0xffda9au);
            beam.shadows = LightShadows.None;
            beam.intensity = 2.1f;
            beam.enabled = false;
            nextCall = Time.time + 0.9f + (int)patrol.Id * 1.12f;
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

            float scan = State == MascotState.Search && agent.velocity.sqrMagnitude < 0.05f
                ? Mathf.Sin(Time.time * 1.49f + (int)Id) * 29f : 0f;
            Face(inspection != null && inspectAt > 0 ? inspection.ViewPoint.position - transform.position :
                agent.desiredVelocity, Time.deltaTime);
            Rig.Motion(agent.velocity.magnitude, scan, State == MascotState.Chase, Time.deltaTime);
            Tell();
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

            Vector3 ear = Rig.Face;
            bool wall = Physics.Linecast(ear, sound.Position, BarnLayers.Occlusion, QueryTriggerInteraction.Ignore);
            if (!NoiseSystem.IsAudible(sound, ear, tuning.Hearing * Difficulty, tuning.Gain,
                    wall ? 0.57f : 1f))
                return;

            if (State == MascotState.Chase && Time.time - lastSight < 0.63f)
                return;

            if ((State == MascotState.Investigate || State == MascotState.Search)
                && (memory - sound.Position).sqrMagnitude < 0.44f)
                return;

            memory = sound.Position;
            inspection = null;
            inspected.Clear();
            Enter(MascotState.Investigate, 7.6f);
            MoveTo(memory);
        }

        private bool Visible()
        {
            FirstPerson player = game.Player;
            if (player.IsHidden || !beam.enabled)
                return false;

            Transform torch = Rig.Spotlight;
            Vector3 target = player.Eyes - Vector3.up * 0.21f;
            Vector3 delta = target - torch.position;
            float range = tuning.Torch;
            if (delta.sqrMagnitude > range * range || Vector3.Dot(torch.forward, delta.normalized) < 0.892f)
                return false;

            return !Physics.Linecast(torch.position, target, BarnLayers.Occlusion, QueryTriggerInteraction.Ignore);
        }

        private void Think()
        {
            if (Time.time >= nextDoorCheck)
            {
                nextDoorCheck = Time.time + 0.49f;
                foreach (WingDoor door in building.Doors)
                    door.AllowMascotThrough(transform.position);
            }

            if (inspection != null)
            {
                Inspect();
                return;
            }

            if (State == MascotState.Chase && Time.time - lastSight < 0.82f && !game.Player.IsHidden &&
                (transform.position - game.Player.transform.position).sqrMagnitude < 0.95f &&
                !Physics.Linecast(transform.position + Vector3.up * 0.75f, game.Player.Eyes,
                    BarnLayers.Occlusion, QueryTriggerInteraction.Ignore))
            {
                game.Caught(this);
                return;
            }

            if (State != MascotState.Patrol && State != MascotState.Return && Visible())
            {
                if (State != MascotState.Chase)
                    Enter(MascotState.Chase, 0);
                lastSight = Time.time;
                memory = game.Player.transform.position;
                MoveTo(memory);

                if ((transform.position - memory).sqrMagnitude < 1.17f)
                    game.Caught(this);
                return;
            }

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
                pauseUntil = Time.time + (waypoint % 3 == 0 ? 3.15f : 0.85f) + (int)Id * 0.27f;
            if (Time.time >= pauseUntil)
            {
                pauseUntil = 0;
                waypoint = (waypoint + 1) % tuning.Stops.Length;
                MoveTo(tuning.Stops[waypoint]);
            }
        }

        private void BeginSearch()
        {
            searchStep = 0;
            pauseUntil = 0;
            Enter(MascotState.Search, tuning.Persistence * Difficulty);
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

            if (tuning.ChecksHiding && QueueInspection())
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

        private bool QueueInspection()
        {
            HideSpot nearest = null;
            float range = 4.84f;
            foreach (HideSpot spot in building.Hides)
            {
                if (inspected.Contains(spot))
                    continue;
                float distance = (spot.SearchPoint - memory).sqrMagnitude;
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
            pauseUntil = 0;
            MoveTo(nearest.SearchPoint);
            return true;
        }

        private void Inspect()
        {
            if (Time.time >= stateUntil)
            {
                inspection = null;
                inspectAt = 0;
                GoHome();
                return;
            }

            if (inspectAt == 0)
            {
                if (!Arrived())
                    return;
                if ((inspection.SearchPoint - transform.position).sqrMagnitude > 1.69f)
                {
                    inspection = null;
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

            inspection = null;
            inspectAt = 0;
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
            agent.speed = (state == MascotState.Chase ? tuning.Run :
                state == MascotState.Investigate ? tuning.Walk * 1.42f : tuning.Walk) * Difficulty;
            if (state == MascotState.Chase)
                game.Audio.Play("tell_" + Id, Rig.Face, 0.79f, 1.11f);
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
                agent.speed = tuning.Walk * Difficulty;
        }

        private void Tell()
        {
            if (Time.time < nextCall || agent.velocity.sqrMagnitude < 0.11f)
                return;

            bool charging = State == MascotState.Chase;
            game.Audio.Play("tell_" + Id, transform.position + Vector3.up * 1.27f, charging ? 0.68f : 0.52f,
                charging ? 1.13f : 1);
            nextCall = Time.time + (charging ? tuning.CallInterval * 0.51f : tuning.CallInterval);
        }
    }
}
