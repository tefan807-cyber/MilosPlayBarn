using System;
using UnityEngine;

namespace PlayBarn
{
    public readonly struct NoiseEvent
    {
        public readonly Vector3 Position;
        public readonly float Radius;

        public NoiseEvent(Vector3 position, float radius)
        {
            Position = position;
            Radius = radius;
        }
    }

    public sealed class NoiseSystem
    {
        public event Action<NoiseEvent> Heard;

        public void Emit(Vector3 position, float radius)
        {
            if (radius > 0)
                Heard?.Invoke(new NoiseEvent(position, radius));
        }

        public static bool IsAudible(NoiseEvent sound, Vector3 ear, float range, float acuity, float obstruction)
        {
            float reach = Mathf.Min(range, sound.Radius * acuity) * obstruction;
            return (sound.Position - ear).sqrMagnitude <= reach * reach;
        }
    }
}
