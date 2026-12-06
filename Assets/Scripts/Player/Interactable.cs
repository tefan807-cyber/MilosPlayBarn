using UnityEngine;

namespace PlayBarn
{
    public abstract class Interactable : MonoBehaviour
    {
        public abstract string Prompt { get; }
        public virtual string AlternatePrompt => string.Empty;
        public abstract void Use(FirstPerson player);
        public virtual void Alternate(FirstPerson player) { }
    }

    public static class BarnLayers
    {
        public const int Solid = 0;
        public const int Device = 8;
        public const int Player = 9;
        public const int Mascot = 10;
        public const int Loose = 11;
        public const int Occlusion = (1 << Solid) | (1 << Device);
    }

    public enum Surface { Tile, Carpet, Steel, Wood, Glass, Dirt }

    public sealed class FloorSurface : MonoBehaviour
    {
        public Surface Kind;
    }
}
