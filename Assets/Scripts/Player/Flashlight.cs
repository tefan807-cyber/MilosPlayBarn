using UnityEngine;

namespace PlayBarn
{
    public sealed class Flashlight : MonoBehaviour
    {
        internal const float Capacity = 120f;
        private const float RechargeRate = 0.35f;
        public float Charge => remaining / capacity;
        public bool On => beam.enabled;
        private float remaining = Capacity;
        private float capacity = Capacity;
        private float recharge = RechargeRate;
        private float restartFraction;
        private bool depleted;
        private Light beam;
        private BarnGame game;
        private const float Intensity = 1.5f;

        public void Install(BarnGame owner)
        {
            game = owner;
            beam = gameObject.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = 25;
            beam.spotAngle = 73;
            beam.innerSpotAngle = 45;
            beam.color = BarnArt.Color(0xffe9bf);
            beam.intensity = 0;
            beam.shadows = LightShadows.None;
            beam.enabled = false;
        }

        internal void ConfigureOffice(ArcadeThreatSettings tuning)
        {
            remaining = capacity = tuning.flashlightBatterySeconds;
            recharge = tuning.flashlightRechargeRate;
            restartFraction = tuning.flashlightRestartFraction;
        }

        public void Toggle()
        {
            if (beam.enabled)
                Extinguish();
            else if (!depleted && remaining > 0)
            {
                beam.enabled = true;
                UpdateBeam();
            }
            else
            {
                game.Say("battery.empty", 2.5f);
                return;
            }
            game.Audio.Play("switch", transform.position, 0.26f);
            game.Noise.Emit(transform.position, 2.1f);
        }

        public void Extinguish()
        {
            beam.enabled = false;
            beam.intensity = 0;
        }

        internal bool Covers(Vector3 point)
        {
            Vector3 offset = point - beam.transform.position;
            float threshold = Mathf.Cos(beam.spotAngle * 0.5f * Mathf.Deg2Rad);
            return On && offset.sqrMagnitude <= beam.range * beam.range &&
                   Vector3.Dot(beam.transform.forward, offset.normalized) >= threshold;
        }

        private void Update()
        {
            if (game.IsPlaying)
                Advance(Time.deltaTime);
        }

        internal void Advance(float seconds)
        {
            if (!beam.enabled)
            {
                remaining = Mathf.Min(capacity, remaining + seconds * recharge);
                if (depleted && Charge >= restartFraction)
                    depleted = false;
                return;
            }

            remaining = Mathf.Max(0, remaining - seconds);
            if (remaining == 0)
            {
                depleted = restartFraction > 0;
                Extinguish();
                game.Audio.Play("static", transform.position, 0.43f, 0.77f, spatial: false);
                game.Say("battery.empty", 3.2f);
                return;
            }
            UpdateBeam();
        }

        private void UpdateBeam()
        {
            float sputter = Mathf.PerlinNoise(8.8f, Time.time * 13.6f);
            beam.intensity = Charge >= 0.18f ? Intensity : Intensity * (sputter > 0.62f ? 0.25f : 0.69f);
        }
    }
}
