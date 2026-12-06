using UnityEngine;
using Random = System.Random;

namespace PlayBarn
{
    internal static class BarnCues
    {
        public const string Knock = "barnaby_knocks";
        public const string Drag = "hollow_drag";
        public const string DistantMetal = "distant_metal";
        public const string CabinetCrack = "cabinet_crack";
        public const string Music = "milo_music_box";
        private const int Rate = 44100;

        private static AudioClip[] clips;

        public static void Install(BarnAudio audio)
        {
            if (clips == null || clips[0] == null)
                clips = new[] { Knocks(), MetalDrag(), MusicBox(), DistantImpact(false), DistantImpact(true),
                    DirtStep(0), DirtStep(1) };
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

        private static AudioClip DistantImpact(bool metal)
        {
            var random = new Random(metal ? 1993 : 1992);
            var samples = new float[Mathf.RoundToInt((metal ? 0.84f : 0.28f) * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / Rate;
                float ringing = metal ? Tone(178, time) + Tone(443, time) * 0.72f + Tone(718, time) * 0.28f
                    : Tone(112, time) + Tone(211, time) * 0.3f;
                float transient = Noise(random) * Mathf.Exp(-time * 110);
                samples[i] = (ringing * Mathf.Exp(-time * (metal ? 6 : 24)) * 0.16f + transient * 0.4f) *
                    Mathf.Min(1, time * 550);
            }
            return Create(metal ? DistantMetal : CabinetCrack, samples);
        }

        private static AudioClip DirtStep(int variation)
        {
            var random = new Random(2050 + variation);
            var samples = new float[Mathf.RoundToInt(0.31f * Rate)];
            float previous = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / Rate;
                previous = Mathf.Lerp(previous, Noise(random), 0.08f);
                float envelope = Mathf.Min(1, time * 340) * Mathf.Exp(-time * 14);
                float gravel = Noise(random) * Mathf.Pow(Mathf.Abs(Tone(31 + variation * 3, time)), 4);
                samples[i] = (previous * 0.52f + gravel * 0.24f) * envelope;
            }
            return Create("foot_Dirt" + variation, samples);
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
