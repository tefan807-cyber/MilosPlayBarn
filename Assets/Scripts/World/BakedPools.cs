using System.Collections.Generic;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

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
        private static readonly int WingBoundsId = Shader.PropertyToID("_BarnWingBounds");
        private static readonly Dictionary<int, Texture2D> cache = new Dictionary<int, Texture2D>();
        private const int Width = 280;
        private const int Height = 192;
        private static readonly Vector4 OriginalMap = new Vector4(-38, -12, 1f / 104f, 1f / 71f);
        private static readonly Vector4[] WingBounds =
        {
            new Vector4(0, -7, 30, 22),
            new Vector4(30, 0, 62, 22),
            new Vector4(0, 22, 62, 56),
            new Vector4(-36, 0, 0, 22)
        };

        private readonly List<Pool> pools = new List<Pool>();
        private Vector4 map = OriginalMap;
        private Vector4 power = Vector4.one;

        private static readonly Vector4 ArcadeMap = new Vector4(-48, -38, 1f / 96f, 1f / 76f);
        private static readonly Vector4[] ArcadeWingBounds =
        {
            new Vector4(-23, -36, 23, 12), new Vector4(23, -30, 46, 30),
            new Vector4(-40, 12, 40, 36), new Vector4(-46, -30, -23, 12)
        };
        private static Vector4[] activeWingBounds = WingBounds;

        public void Add(Vector3 position, Color color, float radius) => pools.Add(new Pool(position, color, radius));

        internal static int WingAt(Vector3 position)
        {
            for (int index = 0; index < activeWingBounds.Length; index++)
            {
                Vector4 bounds = activeWingBounds[index];
                if (position.x >= bounds.x && position.z >= bounds.y && position.x <= bounds.z && position.z <= bounds.w)
                    return index;
            }
            return 0;
        }

        public void Bind(int layout)
        {
            map = layout == 2 ? ArcadeMap : OriginalMap;
            activeWingBounds = layout == 2 ? ArcadeWingBounds : WingBounds;
            long milliseconds = 0;
            if (!cache.TryGetValue(layout, out Texture2D atlas) || atlas == null)
            {
                var timer = Stopwatch.StartNew();
                atlas = Bake();
                cache[layout] = atlas;
                milliseconds = timer.ElapsedMilliseconds;
            }
            Shader.SetGlobalVector(BoundsId, map);
            Shader.SetGlobalTexture(TextureId, atlas);
            Shader.SetGlobalVector(PowerId, power);
            Shader.SetGlobalVectorArray(WingBoundsId, activeWingBounds);
            Debug.Log($"BAKE_MS {milliseconds}");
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
                var position = new Vector3(map.x + (x + 0.5f) / (Width * map.z), 1.25f,
                    map.y + (z + 0.5f) / (Height * map.w));
                Color light = Color.black;
                foreach (Pool pool in pools)
                {
                    float distanceSquared = (position - pool.Position).sqrMagnitude;
                    if (distanceSquared >= pool.Radius * pool.Radius)
                        continue;

                    float visibility = Physics.Linecast(position, pool.Position, BarnLayers.Occlusion,
                        QueryTriggerInteraction.Ignore) ? 0.10f : 1f;
                    float strength = 1 - Mathf.Sqrt(distanceSquared) / pool.Radius;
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
