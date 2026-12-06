using System;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlayBarn
{
    // The supplied GLBs use translation-only joint nodes and tightly packed mesh attributes.
    [ScriptedImporter(1, "glb")]
    internal sealed class BarnMascotImporter : ScriptedImporter
    {
        [Serializable] private class Model
        {
            public Node[] nodes;
            public Geometry[] meshes;
            public Accessor[] accessors;
            public View[] bufferViews;
            public SurfaceDef[] materials;
            public SceneDef[] scenes;
            public int scene;
        }

        [Serializable] private class Node
        {
            public string name;
            public int[] children;
            public float[] matrix;
            public int mesh = -1;
        }

        [Serializable] private class Geometry { public Primitive[] primitives; }
        [Serializable] private class Primitive { public Attributes attributes; public int indices, material; }
        [Serializable] private class Attributes { public int POSITION, NORMAL, COLOR_0; }
        [Serializable] private class Accessor { public int bufferView, byteOffset, count, componentType; }
        [Serializable] private class View { public int byteOffset; }
        [Serializable] private class SurfaceDef { public string name, alphaMode; }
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

            var shader = Shader.Find("PlayBarn/Interior");
            context.DependsOnSourceAsset("Assets/Resources/Shaders/Interior.shader");
            var materials = new Material[model.materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                SurfaceDef surface = model.materials[i];
                var material = new Material(shader) { name = surface.name };
                material.SetFloat("_VertexColors", 1);
                material.SetFloat("_Shine", 0.14f);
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
                    transform.localPosition = new Vector3(node.matrix[12], node.matrix[13], node.matrix[14]);
                if (node.children != null || node.mesh < 0)
                    continue;

                Primitive primitive = model.meshes[node.mesh].primitives[0];
                var mesh = new Mesh { name = node.name, indexFormat = IndexFormat.UInt32 };
                mesh.vertices = ReadVectors(primitive.attributes.POSITION);
                mesh.normals = ReadVectors(primitive.attributes.NORMAL);
                Accessor colors = Seek(primitive.attributes.COLOR_0, 5121);
                var vertexColors = new Color32[colors.count];
                for (int j = 0; j < vertexColors.Length; j++)
                    vertexColors[j] = new Color32(file.ReadByte(), file.ReadByte(), file.ReadByte(), file.ReadByte());
                mesh.colors32 = vertexColors;
                Accessor triangles = Seek(primitive.indices, 5125);
                var indices = new int[triangles.count];
                // Keep the authored +Z front and reverse winding for Unity's convention.
                for (int j = 0; j < indices.Length; j += 3)
                {
                    indices[j] = file.ReadInt32();
                    indices[j + 2] = file.ReadInt32();
                    indices[j + 1] = file.ReadInt32();
                }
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
                    values[j] = new Vector3(file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
                return values;
            }
        }
    }
}
