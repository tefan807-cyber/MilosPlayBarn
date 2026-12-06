using System;
using UnityEngine;

namespace PlayBarn
{
    public enum NoiseKind { Other, Footstep, Door, HideFidget }

    public readonly struct NoiseEvent
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly NoiseKind Kind;
        public readonly HideSpot Hiding;

        public NoiseEvent(Vector3 position, float radius, NoiseKind kind, HideSpot hiding = null)
        {
            Position = position;
            Radius = radius;
            Kind = kind;
            Hiding = hiding;
        }
    }

    public sealed class NoiseSystem
    {
        public event Action<NoiseEvent> Heard;

        public void Emit(Vector3 position, float radius, NoiseKind kind = NoiseKind.Other, HideSpot hiding = null)
        {
            if (radius > 0)
                Heard?.Invoke(new NoiseEvent(position, radius, kind, hiding));
        }

        public static bool IsAudible(NoiseEvent sound, Vector3 ear, float range, float acuity, float obstruction)
        {
            float reach = Mathf.Min(range, sound.Radius * acuity) * obstruction;
            return (sound.Position - ear).sqrMagnitude <= reach * reach;
        }
    }
}
