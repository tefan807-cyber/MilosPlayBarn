using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    public sealed class WingDoor : Interactable
    {
        public bool IsBarred => barUntil > Time.time;
        public bool IsOpen { get; private set; }

        public override string Prompt => IsBarred ? Words.Get("door.barred") :
            Words.Get(IsOpen ? "door.close" : "door.open");
        public override string AlternatePrompt => IsBarred ? string.Empty : Words.Get("door.bar");

        internal const float DefaultBarSeconds = 6f;
        [SerializeField, Min(0.01f)] private float barSeconds = DefaultBarSeconds;
        public float BarSeconds => barSeconds;

        internal static float ReadBarSeconds(WingDoor door)
        {
            if (door != null && door.BarSeconds > 0 && !float.IsInfinity(door.BarSeconds))
                return door.BarSeconds;
            Debug.LogWarning("Could not read the office door brace duration. Using six seconds.");
            return DefaultBarSeconds;
        }
        private BarnGame game;
        private Transform hinge;
        private Transform brace;
        private NavMeshObstacle obstacle;
        private float barUntil;
        private float pryingSince;
        private float lastPry = float.NegativeInfinity;
        private float yaw;

        public void Install(BarnGame owner, Transform pivot, Transform crossbar, Vector3 size, bool startsOpen)
        {
            game = owner;
            hinge = pivot;
            brace = crossbar;
            obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0, size.y / 2, 0);
            obstacle.size = size;
            obstacle.carving = true;
            obstacle.carvingTimeToStationary = 0;
            SetOpen(startsOpen, true);
        }

        public override void Use(FirstPerson player)
        {
            if (!IsBarred)
                SetOpen(!IsOpen, false, NoiseKind.Door);
        }

        internal void OpenForTest()
        {
            if (barUntil > 0)
                ReleaseBrace();
            SetOpen(true, true);
        }

        internal void SetOfficeLatch(bool closed) => SetOpen(!closed, false, NoiseKind.Door);

        public override void Alternate(FirstPerson player)
        {
            if (IsBarred || !game.Tools.ConsumeBar())
                return;

            barUntil = Time.time + BarSeconds;
            lastPry = float.NegativeInfinity;
            SetOpen(false, true);
            brace.gameObject.SetActive(true);
            game.Audio.Play("bar", transform.position, 0.96f);
            game.Noise.Emit(transform.position + Vector3.up, 20, NoiseKind.Door);
            game.Say("tool.braced", 2.4f);
        }

        public void AllowMascotThrough(Vector3 position, float braceDelay)
        {
            if (IsOpen || (position - transform.position).sqrMagnitude >= 2.35f)
                return;

            if (IsBarred)
            {
                if (braceDelay >= BarSeconds)
                    return;

                // Give up prying if Hollow leaves the doorway instead of banking the time.
                if (Time.time - lastPry > 0.85f)
                    pryingSince = Time.time;
                lastPry = Time.time;
                if (Time.time < pryingSince + braceDelay)
                    return;

                ReleaseBrace();
                game.Audio.Play("bar", transform.position, 0.47f);
            }
            SetOpen(true, false);
        }

        private void Update()
        {
            if (barUntil > 0 && !IsBarred)
            {
                ReleaseBrace();
                game.Audio.Play("switch", transform.position, 0.36f);
            }

            if (hinge != null)
                hinge.localRotation = Quaternion.RotateTowards(hinge.localRotation,
                    Quaternion.Euler(0, yaw, 0), 535 * Time.deltaTime);
        }

        private void ReleaseBrace()
        {
            barUntil = 0;
            brace.gameObject.SetActive(false);
        }

        private void SetOpen(bool open, bool instant, NoiseKind noise = NoiseKind.Other)
        {
            IsOpen = open;
            yaw = open ? 100 : 0;
            obstacle.enabled = !open;
            if (instant)
                hinge.localRotation = Quaternion.Euler(0, yaw, 0);
            else
            {
                game.Audio.Play("door", transform.position, 0.58f);
                game.Noise.Emit(transform.position + Vector3.up, 6.6f, noise);
            }
        }
    }
}
