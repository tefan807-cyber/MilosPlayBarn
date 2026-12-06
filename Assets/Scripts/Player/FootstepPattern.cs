using UnityEngine;

namespace PlayBarn
{
    internal sealed class FootstepPattern
    {
        internal const int Variants = 5;
        private int previous = -1;

        internal (string Clip, float Pitch, float Gain) Next(Surface surface, float pitch, float gain)
        {
            int variant = Random.Range(0, previous < 0 ? Variants : Variants - 1);
            if (previous >= 0 && variant >= previous)
                variant++;
            previous = variant;
            return ("foot_" + surface + variant, pitch * Random.Range(0.9f, 1.1f),
                gain * Random.Range(0.94f, 1.06f));
        }
    }
}
