using UnityEngine;
using Random = System.Random;

namespace PlayBarn
{
    internal static class BarnCues
    {
        public const string Knock = "barnaby_knocks";
        public const string Click = "pip_click";
        public const string Drag = "hollow_drag";
        public const string Scream = "mascot_scream";
        public const string Music = "milo_music_box";
        private const int Rate = 44100;

        private static AudioClip[] clips;

        public static void Install(BarnAudio audio)
        {
            if (clips == null || clips[0] == null)
                clips = new[] { Knocks(), BeakClick(), MetalDrag(), MusicBox(), ScreamClip() };
            foreach (AudioClip clip in clips)
                audio.Register(clip);
        }

        private static AudioClip Knocks()
        {
            var random = new Random(1986);
            var samples = new float[Mathf.RoundToInt(0.96f * Rate)];
            int length = Mathf.RoundToInt(0.06f * Rate);
            for (int knock = 0; knock < 3; knock++)
            {
                int start = Mathf.RoundToInt(knock * 0.45f * Rate);
                for (int index = 0; index < length; index++)
                {
                    float time = (float)index / Rate;
                    float body = Tone(180, time) * Mathf.Exp(-time * 55);
                    float impact = Noise(random) * Mathf.Exp(-time * 160);
                    samples[start + index] = (body * 0.65f + impact * 0.24f) * Mathf.Min(1, time * 1500);
                }
            }
            return Create(Knock, samples);
        }

        private static AudioClip BeakClick()
        {
            var random = new Random(1987);
            var samples = new float[Mathf.RoundToInt(0.008f * Rate)];
            for (int index = 0; index < samples.Length; index++)
            {
                float time = (float)index / Rate;
                samples[index] = (Tone(1400, time) * 0.56f + Noise(random) * 0.34f) * Mathf.Exp(-time * 590);
            }
            return Create(Click, samples);
        }

        private static AudioClip MetalDrag()
        {
            var random = new Random(1988);
            var samples = new float[Mathf.RoundToInt(0.4f * Rate)];
            float low = 0;
            for (int index = 0; index < samples.Length; index++)
            {
                float time = (float)index / Rate;
                low = Mathf.Lerp(low, Noise(random), 0.026f);
                float envelope = Mathf.Sin(Mathf.PI * time / 0.4f) * Mathf.Min(1, time / 0.13f);
                samples[index] = (low * 1.5f + Tone(90, time) * 0.28f) * envelope;
            }
            return Create(Drag, samples);
        }

        private static AudioClip MusicBox()
        {
            float[] notes = { 880, 1046.502f, 1318.51f, 1760 };
            int length = Mathf.RoundToInt(0.18f * Rate);
            var samples = new float[notes.Length * length];
            for (int note = 0; note < notes.Length; note++)
            for (int index = 0; index < length; index++)
            {
                float time = (float)index / Rate;
                samples[note * length + index] = Tone(notes[note], time) * 0.53f * Mathf.Exp(-time * 25);
            }
            return Create(Music, samples);
        }

        private static AudioClip ScreamClip()
        {
            var random = new Random(1989);
            const float duration = 0.72f;
            var samples = new float[Mathf.RoundToInt(duration * Rate)];
            float phase = 0;
            float grit = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / Rate;
                float swell = Mathf.Sin(Mathf.PI * time / duration);
                float pitch = 335 + 405 * swell + 26 * Tone(13, time);
                phase += 2 * Mathf.PI * pitch / Rate;
                grit = Mathf.Lerp(grit, Noise(random), 0.36f);
                float voice = Mathf.Sin(phase) * 0.41f + Mathf.Sin(phase * 2.07f) * 0.21f +
                    Mathf.Sin(phase * 3.02f) * 0.13f + grit * 0.28f;
                float envelope = Mathf.Min(1, time * 125) * Mathf.Pow(1 - time / duration, 0.85f);
                samples[i] = Mathf.Clamp(voice * envelope, -0.94f, 0.94f);
            }
            return Create(Scream, samples);
        }

        private static AudioClip Create(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Tone(float frequency, float time) => Mathf.Sin(2 * Mathf.PI * frequency * time);
        private static float Noise(Random random) => (float)random.NextDouble() * 2 - 1;
    }
}
