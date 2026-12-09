using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlayBarn
{
    public sealed class SceneryBatch
    {
        private const float Cell = 5.5f;
        private readonly List<Mesh> generated = new List<Mesh>();

        public void Combine(Transform root)
        {
            var buckets = new Dictionary<(Material, int, int, int), List<MeshRenderer>>();
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (!renderer.enabled || filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable ||
                    renderer.GetComponentInParent<Interactable>() != null ||
                    renderer.GetComponentInParent<LODGroup>() != null ||
                    renderer.GetComponentInParent<SwitchableFixture>() != null)
                    continue;

                Vector3 at = renderer.bounds.center;
                var key = (renderer.sharedMaterial, Mathf.FloorToInt(at.x / Cell),
                    Mathf.FloorToInt(at.z / Cell), Mathf.FloorToInt(at.y / Cell));
                if (!buckets.TryGetValue(key, out List<MeshRenderer> bucket))
                {
                    bucket = new List<MeshRenderer>();
                    buckets.Add(key, bucket);
                }
                bucket.Add(renderer);
            }

            foreach (List<MeshRenderer> bucket in buckets.Values)
            {
                if (bucket.Count < 3)
                    continue;
                var instances = new CombineInstance[bucket.Count];
                for (int index = 0; index < bucket.Count; index++)
                {
                    MeshRenderer view = bucket[index];
                    instances[index].mesh = view.GetComponent<MeshFilter>().sharedMesh;
                    instances[index].transform = root.worldToLocalMatrix * view.localToWorldMatrix;
                }

                var mesh = new Mesh { name = "Static scenery", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(instances, true, true);
                mesh.UploadMeshData(true);
                generated.Add(mesh);
                Transform node = BarnArt.Node("Static scenery", root, Vector3.zero);
                node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var batch = node.gameObject.AddComponent<MeshRenderer>();
                batch.sharedMaterial = bucket[0].sharedMaterial;
                batch.shadowCastingMode = ShadowCastingMode.Off;
                batch.receiveShadows = false;
                batch.lightProbeUsage = LightProbeUsage.Off;
                batch.reflectionProbeUsage = ReflectionProbeUsage.Off;
                foreach (MeshRenderer view in bucket)
                    view.enabled = false;
            }
        }

        public void Release()
        {
            foreach (Mesh mesh in generated)
                Object.Destroy(mesh);
            generated.Clear();
        }
    }

    public sealed class SwitchableFixture : MonoBehaviour { }
}
