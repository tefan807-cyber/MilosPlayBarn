using System.Collections.Generic;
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
        public const string ClawStep = "claw_step";
        public const string SwitchStep = "switch_step";
        public const string Music = "milo_music_box";
        private const int Rate = 44100;

        private static AudioClip[] clips;

        public static void Install(BarnAudio audio)
        {
            if (clips == null || clips[0] == null)
            {
                var bank = new List<AudioClip> { Knocks(), MetalDrag(), MusicBox(), DistantImpact(false), DistantImpact(true), ArcadeStep(true, 0), ArcadeStep(true, 1), ArcadeStep(true, 2), ArcadeStep(false, 0), ArcadeStep(false, 1) };
                foreach (Surface surface in System.Enum.GetValues(typeof(Surface)))
                    for (int variant = surface == Surface.Dirt ? 0 : 2; variant < FootstepPattern.Variants; variant++)
                        bank.Add(surface == Surface.Dirt ? DirtStep(variant) : SurfaceStep(surface, variant));
                clips = bank.ToArray();
            }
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

        internal static string ArcadeFootstep(bool claw, int variant) =>
            (claw ? ClawStep : SwitchStep) + (variant == 0 ? string.Empty : "_" + (variant + 1));

        private static AudioClip ArcadeStep(bool claw, int variant)
        {
            var random = new Random((claw ? 2801 : 2810) + variant);
            var samples = new float[Mathf.RoundToInt((claw ? 0.37f : 0.25f) * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / Rate;
                float echo = Mathf.Max(0, time - (claw ? 0.047f : 0.064f));
                float thump = Tone((claw ? 82f : 128f) + 7f * variant, time) * Mathf.Exp(-time * 27f);
                float strike = Noise(random) * Mathf.Exp(-time * 100f);
                float looseMetal = (Tone(claw ? 317f : 843f, echo) + 0.62f *
                    Tone(claw ? 523f : 1411f, echo)) * Mathf.Exp(-echo * (claw ? 16f : 31f));
                samples[i] = (thump * 0.53f + strike * 0.42f) * Mathf.Min(time * 570, 1) +
                    looseMetal * 0.27f * Mathf.Min(echo * 830, 1);
            }
            return Create(ArcadeFootstep(claw, variant), samples);
        }

        private static AudioClip SurfaceStep(Surface surface, int variant)
        {
            var (tone, decay, grit) = surface switch
            {
                Surface.Tile => (89f, 21f, 0.23f),
                Surface.Carpet => (56f, 31f, 0.065f),
                Surface.Steel => (136f, 14f, 0.17f),
                Surface.Wood => (69f, 18f, 0.21f),
                _ => (231f, 11f, 0.32f)
            };
            var random = new Random(7351 + (int)surface * 13 + variant);
            var samples = new float[Mathf.RoundToInt(0.39f * Rate)];
            float toeAt = 0.041f + (variant - 2) * 0.012f;
            float fundamental = tone * (0.91f + (variant - 2) * 0.075f);
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / Rate;
                float heel = Mathf.Min(time * 225, 1) * Mathf.Exp(-time * decay);
                float toe = Mathf.Max(0, time - toeAt);
                float scuff = Mathf.Min(toe * 170, 1) * Mathf.Exp(-toe * (decay + 16));
                float texture = Noise(random) * grit;
                samples[i] = (0.34f * Tone(fundamental, time) + texture * 0.78f) * heel + texture * scuff * 0.64f;
            }
            return Create("foot_" + surface + variant, samples);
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
