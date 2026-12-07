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
        private static readonly int AnnexTextureId = Shader.PropertyToID("_BarnAnnexAtlas");
        private static readonly int AnnexBoundsId = Shader.PropertyToID("_BarnAnnexBounds");
        private static readonly int AnnexOriginId = Shader.PropertyToID("_BarnAnnexOrigin");
        private static readonly int AnnexPowerId = Shader.PropertyToID("_BarnAnnexPower");
        private static readonly int WingBoundsId = Shader.PropertyToID("_BarnWingBounds");
        private static readonly Dictionary<int, Texture2D> cache = new Dictionary<int, Texture2D>();
        private const int Width = 280;
        private const int Height = 192;
        private const int Slices = 4;
        private const float FirstSliceY = 0.20f;
        private const float SliceSpacing = 1.65f;
        private static readonly int AtlasSlicesId = Shader.PropertyToID("_BarnAtlasSlices");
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
        private Vector3? annexOrigin;
        private bool annexPowered = true;

        private static readonly Vector4 ArcadeMap = new Vector4(-48, -38, 1f / 96f, 1f / 76f);
        private static readonly Vector4[] ArcadeWingBounds =
        {
            new Vector4(-23, -36, 23, 12), new Vector4(23, -30, 46, 30),
            new Vector4(-40, 12, 40, 36), new Vector4(-46, -30, -23, 12)
        };
        private static Vector4[] activeWingBounds = WingBounds;
        private static bool annexAttached;

        internal bool UsesPrebaked { get; private set; }

        public static string ResourcePath(int layout) => "BakedLighting/Shift" + layout;

        public void Add(Vector3 position, Color color, float radius) => pools.Add(new Pool(position, color, radius));

        internal void AttachArcade(Vector3 origin) => annexOrigin = origin;

        internal static int WingAt(Vector3 position)
        {
            if (annexAttached && position.z < ArcadeAnnex.EntranceZ)
                return 4;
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
            var atlas = Resources.Load<Texture2D>(ResourcePath(layout));
            UsesPrebaked = atlas != null && atlas.width == Width && atlas.height == Height * Slices;
            if (!UsesPrebaked && (!cache.TryGetValue(layout, out atlas) || atlas == null))
            {
                var timer = Stopwatch.StartNew();
                atlas = BakeAtlas(layout);
                cache[layout] = atlas;
                milliseconds = timer.ElapsedMilliseconds;
            }
            Shader.SetGlobalVector(BoundsId, map);
            Shader.SetGlobalVector(AtlasSlicesId, new Vector4(FirstSliceY, 1f / SliceSpacing, Slices, 0.5f / Height));
            Shader.SetGlobalTexture(TextureId, atlas);
            Shader.SetGlobalVector(PowerId, power);
            Shader.SetGlobalVectorArray(WingBoundsId, activeWingBounds);
            annexAttached = annexOrigin.HasValue;
            if (annexOrigin is Vector3 origin)
            {
                Shader.SetGlobalTexture(AnnexTextureId, Resources.Load<Texture2D>(ResourcePath(2)));
                Shader.SetGlobalVector(AnnexBoundsId, ArcadeMap);
                Shader.SetGlobalVector(AnnexOriginId, new Vector4(origin.x, origin.z, ArcadeAnnex.EntranceZ, 1));
                Shader.SetGlobalFloat(AnnexPowerId, annexPowered ? 1 : 0);
            }
            else
                Shader.SetGlobalVector(AnnexOriginId, Vector4.zero);
            Debug.Log($"BAKE_MS {milliseconds}");
            Debug.Log($"LIGHT_ATLAS {layout} {(UsesPrebaked ? "prebaked" : "runtime")}");
        }

        internal void SetPower(int wing, bool on)
        {
            if (wing == 4)
            {
                annexPowered = on;
                Shader.SetGlobalFloat(AnnexPowerId, on ? 1 : 0);
                return;
            }
            power[wing] = on ? 1 : 0;
            Shader.SetGlobalVector(PowerId, power);
        }

        public Texture2D BakeAtlas(int layout, bool readable = false)
        {
            // Four heights capture wall occlusion and the upper arcade walkway.
            map = layout == 2 ? ArcadeMap : OriginalMap;
            Physics.SyncTransforms();
            var pixels = new Color32[Width * Height * Slices];
            for (int slice = 0; slice < Slices; slice++)
            for (int z = 0; z < Height; z++)
            for (int x = 0; x < Width; x++)
            {
                var position = new Vector3(map.x + (x + 0.5f) / (Width * map.z), FirstSliceY + slice * SliceSpacing,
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

                pixels[x + (z + slice * Height) * Width] = light;
            }

            var atlas = new Texture2D(Width, Height * Slices, TextureFormat.RGBA32, false, true)
            {
                name = "Baked practical lights",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            atlas.SetPixels32(pixels);
            atlas.Apply(false, !readable);
            return atlas;
        }
    }
}
