using UnityEngine;

namespace PlayBarn
{
    public sealed class Flashlight : MonoBehaviour
    {
        public float Charge => remaining / capacity;
        public bool On => beam.enabled;
        private float remaining;
        private float capacity;
        private Light beam;
        private BarnGame game;
        private const float Intensity = 1.5f;

        public void Install(BarnGame owner, float seconds)
        {
            game = owner;
            remaining = capacity = seconds;
            beam = gameObject.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = 25;
            beam.spotAngle = 73;
            beam.innerSpotAngle = 45;
            beam.color = BarnArt.Color(0xffe9bf);
            beam.intensity = Intensity;
            beam.shadows = LightShadows.None;
            beam.enabled = false;
        }

        public void Toggle()
        {
            if (remaining <= 0)
            {
                game.Say("battery.empty", 2.5f);
                return;
            }

            beam.enabled = !beam.enabled;
            game.Audio.Play("switch", transform.position, 0.26f);
            game.Noise.Emit(transform.position, 2.1f);
        }

        public void Extinguish() => beam.enabled = false;

        internal bool Covers(Vector3 point)
        {
            Vector3 offset = point - beam.transform.position;
            float threshold = Mathf.Cos(beam.spotAngle * 0.5f * Mathf.Deg2Rad);
            return On && offset.sqrMagnitude <= beam.range * beam.range &&
                   Vector3.Dot(beam.transform.forward, offset.normalized) >= threshold;
        }

        private void Update()
        {
            if (!game.IsPlaying || !beam.enabled)
                return;

            remaining = Mathf.Max(0, remaining - Time.deltaTime);
            if (remaining <= 0)
            {
                beam.enabled = false;
                game.Say("battery.empty", 3.2f);
            }
            else if (Charge < 0.18f)
            {
                float sputter = Mathf.PerlinNoise(8.8f, Time.time * 13.6f);
                beam.intensity = Intensity * (sputter > 0.62f ? 0.32f : 0.68f);
            }
        }
    }
}
