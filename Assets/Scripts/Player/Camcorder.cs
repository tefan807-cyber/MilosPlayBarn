using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PlayBarn
{
    public sealed class Camcorder : MonoBehaviour
    {
        internal const float Capacity = 90f;
        private const float Recharge = 0.25f;
        private const float RecordTime = 1.25f;
        internal const float MonitorRecordTime = 3f;
        private static readonly Vector3[] Original =
        {
            new Vector3(0.29f, 1.65f, -4.84f), new Vector3(6.5f, 2.96f, 19.20f),
            new Vector3(17.66f, 1.14f, 52.2f)
        };
        private static readonly Vector3[] Arcade =
        {
            new Vector3(0, 1.19f, -18.065f), new Vector3(36, 1.60f, 1.65f),
            new Vector3(0, 4.32f, 11.72f)
        };

        public bool On => monitorMode ? monitorOn : vision.enabled;
        public float Charge => remaining / Capacity;
        public bool Recording => target >= 0;
        public float Progress => recordedTime / (monitorMode ? MonitorRecordTime : RecordTime);
        public int Recorded => monitorMode ? (game.Office?.Captured == true ? 1 : 0) : game.RecordedFootage;
        private BarnGame game;
        private Light vision;
        private Volume filter;
        private VolumeProfile profile;
        private float remaining = Capacity;
        private float recordedTime;
        private int target = -1;
        private int lastSlot;
        private bool monitorMode;
        private bool monitorOn;

        internal void Install(BarnGame owner)
        {
            game = owner;
            vision = gameObject.AddComponent<Light>();
            vision.type = LightType.Spot;
            vision.range = 17;
            vision.spotAngle = 89;
            vision.innerSpotAngle = 53;
            vision.intensity = 2.2f;
            vision.color = BarnArt.Color(0xa4efb2);
            vision.shadows = LightShadows.None;
            vision.enabled = false;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var grade = profile.Add<ColorAdjustments>();
            grade.postExposure.Override(0.60f);
            grade.colorFilter.Override(BarnArt.Color(0xa5dbaf));
            grade.saturation.Override(-56f);
            filter = gameObject.AddComponent<Volume>();
            filter.sharedProfile = profile;
            filter.isGlobal = true;
            filter.priority = 10;
            filter.weight = 0;
        }

        internal void Toggle()
        {
            if (monitorMode)
            {
                monitorOn = !monitorOn;
                target = -1;
                recordedTime = 0;
                return;
            }
            if (On)
            {
                Stop();
                return;
            }
            if (remaining <= 0)
            {
                game.Say("video.battery", 2f);
                return;
            }
            vision.enabled = true;
            filter.weight = 1;
        }

        internal void Stop()
        {
            monitorOn = false;
            vision.enabled = false;
            filter.weight = 0;
            target = -1;
            recordedTime = 0;
        }

        private void Update()
        {
            if (game.IsPlaying && !monitorMode)
                Advance(Time.deltaTime);
        }

        internal void UseMonitor()
        {
            Stop();
            monitorMode = true;
        }

        internal bool RecordMonitor(float seconds, bool visible)
        {
            if (!monitorOn || !visible)
            {
                target = -1;
                recordedTime = 0;
                return false;
            }
            target = 0;
            recordedTime += seconds;
            if (recordedTime < MonitorRecordTime)
                return false;
            Stop();
            return true;
        }

        internal void Advance(float seconds)
        {
            if (!On)
            {
                remaining = Mathf.Min(Capacity, remaining + seconds * Recharge);
                return;
            }

            remaining = Mathf.Max(0f, remaining - seconds);
            if (remaining == 0)
            {
                Stop();
                game.Say("video.battery", 2.5f);
                return;
            }

            int next = FindTarget();
            int slot = game.EvidenceSlot;
            if (next != target || slot != lastSlot)
            {
                target = next;
                lastSlot = slot;
                recordedTime = 0;
            }
            if (target < 0)
                return;
            recordedTime += seconds;
            if (recordedTime >= RecordTime)
            {
                game.RecordFootage(target);
                target = -1;
                recordedTime = 0;
            }
        }

        internal int EvidenceCount => Points.Length;
        internal static Vector3 ArcadeSite(int index) => Arcade[index];
        internal Vector3 EvidencePoint(int index) => game.IsAnnex ? game.World.Annex.Point(Points[index]) : Points[index];
        private Vector3[] Points => game.IsBarnArcade ? Arcade : Original;

        private int FindTarget()
        {
            for (int i = 0; i < EvidenceCount; i++)
            {
                if (game.HasCurrentRecording(i))
                    continue;
                Vector3 point = EvidencePoint(i);
                Vector3 offset = point - transform.position;
                if (offset.sqrMagnitude <= 64f && Vector3.Dot(transform.forward, offset.normalized) >= 0.982f &&
                    MascotBrain.Clear(transform.position, point))
                    return i;
            }
            return -1;
        }

        private void OnDestroy()
        {
            if (profile != null)
                Destroy(profile);
        }
    }
}
