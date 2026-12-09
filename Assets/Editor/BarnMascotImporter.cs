using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlayBarn
{
    // The supplied GLBs use translation-only joint nodes and tightly packed mesh attributes.
    [ScriptedImporter(5, "glb")]
    internal sealed class BarnMascotImporter : ScriptedImporter
    {
        private const string SurfaceShader = "Assets/Resources/Shaders/Interior.shader";

        private static string[] GatherDependenciesFromSourceFile(string path) => new[] { SurfaceShader };

        [Serializable] private class Model
        {
            public Node[] nodes;
            public Geometry[] meshes;
            public Accessor[] accessors;
            public View[] bufferViews;
            public SurfaceDef[] materials;
            public SceneDef[] scenes;
            public TextureDef[] textures;
            public ImageDef[] images;
            public int scene;
        }

        [Serializable] private class Node
        {
            public string name;
            public int[] children;
            public float[] matrix, translation;
            public int mesh = -1;
        }

        [Serializable] private class Geometry { public Primitive[] primitives; }
        [Serializable] private class Primitive { public Attributes attributes; public int indices, material; }
        [Serializable] private class Attributes { public int POSITION, NORMAL, COLOR_0; public int TEXCOORD_0 = -1; }
        [Serializable] private class Accessor { public int bufferView, byteOffset, count, componentType; }
        [Serializable] private class View { public int byteOffset, byteLength; }
        [Serializable] private class SurfaceDef
        {
            public string name, alphaMode;
            public PbrDef pbrMetallicRoughness;
            public TextureRef normalTexture;
        }
        [Serializable] private class PbrDef { public TextureRef baseColorTexture, metallicRoughnessTexture; public float metallicFactor = 1, roughnessFactor = 1; }
        [Serializable] private class TextureRef { public int index; public float scale = 1; }
        [Serializable] private class TextureDef { public int source; }
        [Serializable] private class ImageDef { public int bufferView; }
        [Serializable] private class SceneDef { public int[] nodes; }

        public override void OnImportAsset(AssetImportContext context)
        {
            using var file = new BinaryReader(File.OpenRead(context.assetPath));
            if (file.ReadUInt32() != 0x46546C67 || file.ReadUInt32() != 2 || file.ReadUInt32() != file.BaseStream.Length)
                throw new InvalidDataException("Expected a GLB 2 mascot model.");

            int jsonLength = file.ReadInt32();
            if (file.ReadUInt32() != 0x4E4F534A)
                throw new InvalidDataException("Missing GLB JSON chunk.");
            var model = JsonUtility.FromJson<Model>(System.Text.Encoding.UTF8.GetString(file.ReadBytes(jsonLength)));
            int binaryLength = file.ReadInt32();
            if (file.ReadUInt32() != 0x004E4942 || file.BaseStream.Position + binaryLength != file.BaseStream.Length)
                throw new InvalidDataException("Missing GLB mesh data.");
            long binaryStart = file.BaseStream.Position;

            var shader = AssetDatabase.LoadAssetAtPath<Shader>(SurfaceShader);
            if (shader == null)
                throw new InvalidDataException("Missing mascot surface shader at " + SurfaceShader);
            var materials = new Material[model.materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                SurfaceDef surface = model.materials[i];
                var material = new Material(shader) { name = surface.name };
                material.SetFloat("_VertexColors", 1);
                material.SetFloat("_Shine", 0.14f);
                if (surface.pbrMetallicRoughness is PbrDef finish)
                {
                    material.SetFloat("_Metallic", finish.metallicFactor);
                    material.SetFloat("_Smoothness", 1 - finish.roughnessFactor);
                }
                // The older articulated exports have vertex colors and no embedded images.
                if (model.textures?.Length > 0 && model.images?.Length > 0 &&
                    surface.pbrMetallicRoughness?.baseColorTexture != null)
                    ApplyMaps(material, surface, i);
                if (surface.alphaMode == "BLEND")
                {
                    material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_DepthWrite", 0);
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.renderQueue = (int)RenderQueue.Transparent;
                }
                context.AddObjectToAsset("Material" + i, material);
                materials[i] = material;
            }

            GameObject[] nodes = Array.ConvertAll(model.nodes, node => new GameObject(node.name));
            for (int i = 0; i < nodes.Length; i++)
            {
                Node node = model.nodes[i];
                Transform transform = nodes[i].transform;
                if (node.children != null)
                    foreach (int child in node.children)
                        nodes[child].transform.SetParent(transform, false);
                if (node.matrix != null)
                    transform.localPosition = new Vector3(-node.matrix[12], node.matrix[13], node.matrix[14]);
                else if (node.translation != null)
                    transform.localPosition = new Vector3(-node.translation[0], node.translation[1], node.translation[2]);
                if (node.children != null || node.mesh < 0)
                    continue;

                Primitive primitive = model.meshes[node.mesh].primitives[0];
                var mesh = new Mesh { name = node.name, indexFormat = IndexFormat.UInt32 };
                mesh.vertices = ReadVectors(primitive.attributes.POSITION);
                mesh.normals = ReadVectors(primitive.attributes.NORMAL);
                int colorIndex = primitive.attributes.COLOR_0;
                if (model.accessors[colorIndex].componentType == 5126)
                {
                    Accessor colors = Seek(colorIndex, 5126);
                    var values = new Color[colors.count];
                    for (int j = 0; j < values.Length; j++)
                        values[j] = new Color(file.ReadSingle(), file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
                    mesh.colors = values;
                }
                else
                {
                    Accessor colors = Seek(colorIndex, 5121);
                    var values = new Color32[colors.count];
                    for (int j = 0; j < values.Length; j++)
                        values[j] = new Color32(file.ReadByte(), file.ReadByte(), file.ReadByte(), file.ReadByte());
                    mesh.colors32 = values;
                }
                if (primitive.attributes.TEXCOORD_0 >= 0)
                {
                    Accessor uv = Seek(primitive.attributes.TEXCOORD_0, 5126);
                    var values = new Vector2[uv.count];
                    for (int j = 0; j < values.Length; j++)
                        values[j] = new Vector2(file.ReadSingle(), 1 - file.ReadSingle());
                    mesh.uv = values;
                }
                Accessor triangles = Seek(primitive.indices, 5125);
                var indices = new int[triangles.count];
                // Mirroring X converts handedness while keeping the authored +Z front.
                for (int j = 0; j < indices.Length; j++)
                    indices[j] = file.ReadInt32();
                mesh.triangles = indices;
                mesh.RecalculateBounds();
                nodes[i].AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = nodes[i].AddComponent<MeshRenderer>();
                renderer.sharedMaterial = materials[primitive.material];
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                context.AddObjectToAsset("Mesh" + i, mesh);
            }

            GameObject root = nodes[model.scenes[model.scene].nodes[0]];
            var parts = root.AddComponent<MascotParts>();
            parts.ConfigureFor(root.name);
            if (!parts.BindParts())
                throw new InvalidDataException("Missing joint in " + root.name);
            context.AddObjectToAsset("Mascot", root);
            context.SetMainObject(root);

            void ApplyMaps(Material material, SurfaceDef surface, int index)
            {
                Texture2D albedo = ReadImage(surface.pbrMetallicRoughness.baseColorTexture, false);
                albedo.name = surface.name + " albedo";
                albedo.Compress(true);
                albedo.Apply(false, true);
                context.AddObjectToAsset("Albedo" + index, albedo);
                material.SetTexture("_BaseMap", albedo);
                material.SetFloat("_WorldUV", 0);

                if (surface.normalTexture == null || surface.pbrMetallicRoughness.metallicRoughnessTexture == null)
                    return;
                Texture2D normal = ReadImage(surface.normalTexture, true);
                Texture2D packed = ReadImage(surface.pbrMetallicRoughness.metallicRoughnessTexture, true);
                Color32[] normals = normal.GetPixels32();
                Color32[] roughness = packed.GetPixels32();
                float metal = 0;
                for (int i = 0; i < normals.Length; i++)
                {
                    Color32 pixel = normals[i];
                    pixel.r = (byte)Mathf.Clamp(Mathf.RoundToInt(128 + (pixel.r - 128) * surface.normalTexture.scale), 0, 255);
                    // V is inverted on import, so the tangent-space Y component follows the mesh UVs.
                    pixel.g = (byte)Mathf.Clamp(Mathf.RoundToInt(128 - (pixel.g - 128) * surface.normalTexture.scale), 0, 255);
                    pixel.a = roughness[i].g;
                    metal += roughness[i].b;
                    normals[i] = pixel;
                }
                var detail = new Texture2D(normal.width, normal.height, TextureFormat.RGBA32, true, true);
                detail.name = surface.name + " normal and roughness";
                detail.SetPixels32(normals);
                detail.Apply(true);
                detail.Compress(true);
                detail.Apply(false, true);
                context.AddObjectToAsset("Detail" + index, detail);
                material.SetTexture("_NormalRoughnessMap", detail);
                material.SetFloat("_SurfaceDetail", 1);
                material.SetFloat("_Metallic", metal / (normals.Length * 255f));
                UnityEngine.Object.DestroyImmediate(packed);
                UnityEngine.Object.DestroyImmediate(normal);
            }

            Texture2D ReadImage(TextureRef image, bool linear)
            {
                View view = model.bufferViews[model.images[model.textures[image.index].source].bufferView];
                file.BaseStream.Position = binaryStart + view.byteOffset;
                var result = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear);
                if (!ImageConversion.LoadImage(result, file.ReadBytes(view.byteLength)))
                    throw new InvalidDataException("Could not decode the GLB texture.");
                return result;
            }

            Accessor Seek(int index, int componentType)
            {
                Accessor accessor = model.accessors[index];
                if (accessor.componentType != componentType)
                    throw new InvalidDataException("Unexpected GLB mesh attribute format.");
                file.BaseStream.Position = binaryStart + model.bufferViews[accessor.bufferView].byteOffset + accessor.byteOffset;
                return accessor;
            }

            Vector3[] ReadVectors(int index)
            {
                Accessor accessor = Seek(index, 5126);
                var values = new Vector3[accessor.count];
                for (int j = 0; j < values.Length; j++)
                    values[j] = new Vector3(-file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
                return values;
            }
        }
    }
}
