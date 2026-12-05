using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlayBarn
{
    public sealed class BarnArt : IDisposable
    {
        private readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();
        private readonly Dictionary<(string, uint, float, float, float), Material> materials =
            new Dictionary<(string, uint, float, float, float), Material>();
        private readonly Shader interior;
        private readonly Material letters;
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
            letters = new Material(Resources.Load<Shader>("Shaders/WorldType"));
            Mono.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 .':/-!+?");
            letters.mainTexture = Mono.material.mainTexture;
            Font.textureRebuilt += FontRebuilt;

            Wall = Material("Plaster", 0xb4ae99, 0.63f);
            Charcoal = Material("Rubber", 0x777975, 0.55f);
            Ceiling = Material("Plaster", 0x7a8179, 0.4f);
            Tile = Material("Terrazzo", 0xd3cab5, 0.52f, shine: 0.16f);
            Carpet = Material("Carpet", 0xc1a69a, 0.43f);
            Wood = Material("Wood", 0xa38c70, 0.65f);
            Metal = Material("Steel", 0x8a9791, 0.8f, shine: 0.36f);
            Brass = Material("Steel", 0xc2a166, 0.5f, shine: 0.36f);
            Cream = Material("Paper", 0xdfcdae, 0.52f);
            Green = Material("Plaster", 0x71877a, 0.52f);
            Ochre = Material("Plaster", 0xad8650, 0.52f);
            Trim = Material("Steel", 0x423f3b, 0.9f, shine: 0.27f);
            Red = Material("Fabric", 0x9b544c, 0.65f);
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
            material.SetColor("_BaseColor", Color(tint));
            if (texture != null)
                material.SetTexture("_BaseMap", Resources.Load<Texture2D>("Art/" + texture));
            material.SetFloat("_Repeat", repeat);
            material.SetFloat("_WorldUV", repeat > 0 ? 1 : 0);
            material.SetFloat("_Glow", glow);
            material.SetFloat("_Shine", shine);
            materials.Add(key, material);
            return material;
        }

        private void FontRebuilt(Font font)
        {
            if (font == Mono)
                letters.mainTexture = Mono.material.mainTexture;
        }

        public void Dispose()
        {
            Font.textureRebuilt -= FontRebuilt;
            foreach (Material material in materials.Values)
                UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(letters);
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

        public TextMesh Type(Transform parent, string key, Vector3 position, float yaw, float height, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            Transform node = Node(key, parent, position, yaw);
            var text = node.gameObject.AddComponent<TextMesh>();
            text.font = Mono;
            text.fontSize = 52;
            text.characterSize = height;
            text.text = Words.Get(key);
            text.color = color;
            text.anchor = anchor;
            text.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
            node.GetComponent<MeshRenderer>().sharedMaterial = letters;
            return text;
        }
    }
}
