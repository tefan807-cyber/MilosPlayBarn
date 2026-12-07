using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlayBarn
{
    public sealed class BarnArt : IDisposable
    {
        private readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();
        private readonly Dictionary<(string, uint, float, float, float), Material> materials =
            new Dictionary<(string, uint, float, float, float), Material>();
        private readonly Dictionary<string, Material> arcadeMaterials = new Dictionary<string, Material>();
        private readonly BarnTextures textures = new BarnTextures();
        private static readonly Color[] Palette = Array.ConvertAll(new uint[]
        {
            0x1b1a17, 0x2b2a24, 0x3d3a30, 0x4f4a3c, 0x625c48, 0x77705a, 0x8d8570, 0xa39b84, 0xb8b09a, 0xcac2ab,
            0x6a2f2a, 0x8f4038, 0xa85a4a, 0x3f4a3a, 0x556352, 0x6d7c68, 0x8a9a84, 0x2f3a3d, 0x465559, 0x7e8c8a,
            0xb98351, 0xc2a166, 0x9b6760, 0x9bc6a2, 0xffffff
        }, Color);
        private readonly Shader interior;
        private readonly TMP_FontAsset signFont;
        public readonly Font Display;
        public readonly Font Mono;

        public readonly Material Wall;
        public readonly Material Charcoal;
        public readonly Material Ceiling;
        public readonly Material Tile;
        public readonly Material Carpet;
        public readonly Material Wood;
        public readonly Material Metal;
        public readonly Material Brass;
        public readonly Material Cream;
        public readonly Material Green;
        public readonly Material Ochre;
        public readonly Material Trim;
        public readonly Material Red;
        public readonly Material Screen;
        public readonly Material Mint;
        public readonly Material Paper;
        public readonly Material Poster;
        public readonly Material Drawing;
        public readonly Material Archive;

        public BarnArt()
        {
            interior = Resources.Load<Shader>("Shaders/Interior");
            Display = Resources.Load<Font>("Fonts/BarlowCondensed-Bold");
            Mono = Resources.Load<Font>("Fonts/IBMPlexMono-Regular");
            signFont = Resources.Load<TMP_FontAsset>("Fonts/MetalMania-SDF");
            if (signFont == null)
                throw new InvalidOperationException("Missing Metal Mania TMP font asset.");

            Wall = Material("Plaster", 0xb4ae99, 0.82f);
            Charcoal = Material("Rubber", 0x777975, 0.75f);
            Ceiling = Material("Plaster", 0x7a8179, 0.70f);
            Tile = Material("Terrazzo", 0xd3cab5, 0.83f, shine: 0.16f);
            Carpet = Material("Carpet", 0xc1a69a, 0.90f);
            Wood = Material("Wood", 0xa38c70, 1.0f);
            Metal = Material("Steel", 0x8a9791, 1.05f, shine: 0.36f);
            Brass = Material("Steel", 0xc2a166, 0.86f, shine: 0.36f);
            Cream = Material("Paper", 0xdfcdae, 0.75f);
            Green = Material("Plaster", 0x71877a, 0.90f);
            Ochre = Material("Plaster", 0xad8650, 0.90f);
            Trim = Material("Steel", 0x423f3b, 1.10f, shine: 0.27f);
            Red = Material("Fabric", 0x9b544c, 1.0f);
            Screen = Material("Noise", 0x91c5a4, 0, 0.38f, 0.33f);
            Mint = Material(null, 0xa1c9a1, 0, 0.78f);
            Paper = Material("Paper", 0xffffff, 0);
            Poster = Material("BarnabyPoster", 0xffffff, 0, 0.09f);
            Drawing = Material("ChildDrawing", 0xffffff, 0, 0.1f);
            Archive = Material("ArchiveFrame01", 0xffffff, 0, 0.78f);
        }

        public Material Material(string texture, uint tint, float repeat, float glow = 0, float shine = 0.06f)
        {
            var key = (texture, tint, repeat, glow, shine);
            if (materials.TryGetValue(key, out Material recorded))
                return recorded;
            var material = new Material(interior) { name = texture ?? "Solid colour" };
            material.SetColor("_BaseColor", NearestTint(tint));
            if (texture != null)
            {
                material.SetTexture("_BaseMap", textures.Get(texture, out Texture2D detail));
                if (detail != null)
                {
                    // Retain each surface's albedo hues through the trim colorways.
                    material.SetColor("_BaseColor", UnityEngine.Color.Lerp(UnityEngine.Color.white, NearestTint(tint), 0.32f));
                    SetSurfaceDetail(material, detail, texture == "Steel" ? 0.53f : 0.02f);
                }
            }
            material.SetFloat("_Repeat", repeat);
            material.SetFloat("_WorldUV", repeat > 0 ? 1 : 0);
            material.SetFloat("_Glow", glow);
            material.SetFloat("_Shine", Mathf.Min(shine, 0.2f));
            materials.Add(key, material);
            return material;
        }

        internal Material BarnArcadeSurface(string name, Color tint)
        {
            if (arcadeMaterials.TryGetValue(name, out Material material))
                return material;
            material = new Material(interior) { name = name };
            var map = Resources.Load<Texture2D>("BarnArcade/Textures/" + name);
            if (map != null)
            {
                map.filterMode = FilterMode.Trilinear;
                map.wrapMode = TextureWrapMode.Repeat;
                material.SetTexture("_BaseMap", map);
            }
            material.SetColor("_BaseColor", map != null ? UnityEngine.Color.white : tint);
            material.SetFloat("_WorldUV", name.StartsWith("sign_", StringComparison.Ordinal) ? 0 : 1);
            material.SetFloat("_Glow", name == "light" || name == "screen" ? 0.32f : 0);
            var detail = Resources.Load<Texture2D>("BarnArcade/SurfaceDetail/" + name);
            if (detail != null)
                SetSurfaceDetail(material, detail, name == "steel" || name == "roof" ? 0.53f : 0.02f);
            arcadeMaterials.Add(name, material);
            return material;
        }

        internal Material ArcadeAtmosphere(string name, float repeat = 1, float metallic = 0, float glow = 0)
        {
            if (arcadeMaterials.TryGetValue(name, out Material material))
                return material;
            material = new Material(interior) { name = name };
            string asset = "BarnArcade/Atmosphere/" + name;
            material.SetTexture("_BaseMap", Resources.Load<Texture2D>(asset));
            material.SetFloat("_Repeat", repeat);
            material.SetFloat("_WorldUV", repeat > 0 ? 1 : 0);
            material.SetFloat("_Glow", glow);
            Texture2D detail = Resources.Load<Texture2D>(asset + "Detail");
            if (detail != null)
                SetSurfaceDetail(material, detail, metallic);
            arcadeMaterials.Add(name, material);
            return material;
        }

        private static void SetSurfaceDetail(Material material, Texture2D detail, float metallic)
        {
            material.SetTexture("_NormalRoughnessMap", detail);
            material.SetFloat("_SurfaceDetail", 1);
            material.SetFloat("_Metallic", metallic);
        }

        private static Color NearestTint(uint tint)
        {
            Color target = Color(tint).linear;
            Color nearest = Palette[0];
            float bestDistance = float.PositiveInfinity;
            foreach (Color entry in Palette)
            {
                Color difference = entry.linear - target;
                float distance = difference.r * difference.r + difference.g * difference.g + difference.b * difference.b;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    nearest = entry;
                }
            }
            return nearest;
        }

        public void Dispose()
        {
            foreach (Material material in materials.Values)
                UnityEngine.Object.Destroy(material);
            foreach (Material material in arcadeMaterials.Values)
                UnityEngine.Object.Destroy(material);
            textures.Dispose();
        }

        public static Color Color(uint hex) =>
            new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        public static Transform Node(string name, Transform parent, Vector3 position, float yaw = 0)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.transform.localPosition = position;
            node.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return node.transform;
        }

        public Transform Box(string name, Transform parent, Vector3 position, Vector3 size, Material material,
            bool solid = false) => Shape(name, parent, PrimitiveType.Cube, position, size, material, solid);

        public Transform Shape(string name, Transform parent, PrimitiveType primitive, Vector3 position, Vector3 size,
            Material material, bool solid = false)
        {
            if (!meshes.TryGetValue(primitive, out Mesh mesh))
            {
                GameObject template = GameObject.CreatePrimitive(primitive);
                template.SetActive(false);
                mesh = template.GetComponent<MeshFilter>().sharedMesh;
                meshes.Add(primitive, mesh);
                UnityEngine.Object.Destroy(template);
            }

            Transform node = Node(name, parent, position);
            node.localScale = size;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = node.gameObject.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.lightProbeUsage = LightProbeUsage.Off;
            view.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (solid)
                node.gameObject.AddComponent<BoxCollider>();
            return node;
        }

        public TextMeshPro Type(Transform parent, string key, Vector3 position, float yaw, float height, Color color,
            float width = float.PositiveInfinity)
        {
            Transform node = Node(key, parent, position, yaw);
            var text = node.gameObject.AddComponent<TextMeshPro>();
            text.font = signFont;
            text.fontSize = 10;
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.text = Words.Get(key);
            FitText(text, height, width);
            var renderer = text.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return text;
        }

        internal static void FitText(TMP_Text text, float height, float width)
        {
            text.ForceMeshUpdate();
            Vector3 size = text.textBounds.size;
            text.transform.localScale = Vector3.one * Mathf.Min(height / Mathf.Max(0.001f, size.y),
                width / Mathf.Max(0.001f, size.x));
        }
    }
}
