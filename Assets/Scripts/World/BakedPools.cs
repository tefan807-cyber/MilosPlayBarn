using System.Collections.Generic;
using UnityEngine;

namespace PlayBarn
{
    public sealed class BakedPools
    {
        private readonly struct Pool
        {
            public readonly Vector3 Position;
            public readonly Color Color;
            public readonly float Radius;

            public Pool(Vector3 position, Color color, float radius)
            {
                Position = position;
                Color = color;
                Radius = radius;
            }
        }

        private static readonly int TextureId = Shader.PropertyToID("_BarnAtlas");
        private static readonly int BoundsId = Shader.PropertyToID("_BarnBounds");
        private static readonly int PowerId = Shader.PropertyToID("_BarnPower");
        private static readonly Dictionary<int, Texture2D> cache = new Dictionary<int, Texture2D>();
        private const int Width = 192;
        private const int Height = 176;
        private static readonly Vector4 Map = new Vector4(-16, -9, 1f / 72f, 1f / 61f);

        private readonly List<Pool> pools = new List<Pool>();
        private Vector4 power = Vector4.one;

        public void Add(Vector3 position, Color color, float radius) => pools.Add(new Pool(position, color, radius));

        public void Bind(int layout)
        {
            if (!cache.TryGetValue(layout, out Texture2D atlas) || atlas == null)
            {
                atlas = Bake();
                cache[layout] = atlas;
            }
            Shader.SetGlobalVector(BoundsId, Map);
            Shader.SetGlobalTexture(TextureId, atlas);
            Shader.SetGlobalVector(PowerId, power);
        }

        public void Blackout(int wing)
        {
            power[wing] = 0;
            Shader.SetGlobalVector(PowerId, power);
        }

        private Texture2D Bake()
        {
            // An XZ irradiance field is shared by the arcade geometry, props and mascots.
            // Wall occlusion is sampled once per layout, so practical fixtures need no realtime lights.
            Physics.SyncTransforms();
            var pixels = new Color32[Width * Height];
            for (int z = 0; z < Height; z++)
            for (int x = 0; x < Width; x++)
            {
                var position = new Vector3(Map.x + (x + 0.5f) / (Width * Map.z), 1.25f,
                    Map.y + (z + 0.5f) / (Height * Map.w));
                Color light = Color.black;
                foreach (Pool pool in pools)
                {
                    float distance = Vector3.Distance(position, pool.Position);
                    if (distance >= pool.Radius)
                        continue;

                    float visibility = Physics.Linecast(position, pool.Position, BarnLayers.Occlusion,
                        QueryTriggerInteraction.Ignore) ? 0.10f : 1f;
                    float strength = 1 - distance / pool.Radius;
                    light += pool.Color * (strength * strength * visibility);
                }

                pixels[x + z * Width] = light;
            }

            var atlas = new Texture2D(Width, Height, TextureFormat.RGBA32, false, true)
            {
                name = "Baked practical lights",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            atlas.SetPixels32(pixels);
            atlas.Apply(false, true);
            return atlas;
        }
    }
}
