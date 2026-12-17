using System.Collections.Generic;
using CrcMove;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CRC3D3.FieldTweaks
{
    internal sealed class WallGeometry
    {
        private readonly List<(MeshRenderer renderer, Bounds bounds)> surfaces = new List<(MeshRenderer, Bounds)>();
        private readonly List<MeshRenderer> nearby = new List<MeshRenderer>();
        private readonly Dictionary<MeshRenderer, MeshCollider> probes = new Dictionary<MeshRenderer, MeshCollider>();
        private readonly Dictionary<Mesh, Mesh> copies = new Dictionary<Mesh, Mesh>();
        private readonly Collider[] results = new Collider[1];
        private Scene scene;
        private Vector3 origin;
        private float radius;

        internal bool IsClear(Vector3 center, Vector3 halfExtents, Quaternion rotation)
        {
            float reach = halfExtents.magnitude;
            if (!scene.IsValid())
            {
                Clear();
                scene = SceneManager.CreateScene("FieldTweaks.Walls", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
                var renderers = new List<MeshRenderer>();
                foreach (var bg in Object.FindObjectsOfType<MoveBG>())
                {
                    bg.GetComponentsInChildren(true, renderers);
                    foreach (var renderer in renderers)
                    {
                        var name = renderer.name;
                        if (name != "crc_Island_Sea" && !name.StartsWith("Occ_", System.StringComparison.Ordinal))
                            surfaces.Add((renderer, renderer.bounds));
                    }
                }
            }
            if (surfaces.Count == 0)
                return false;
            if (radius == 0f || (center - origin).magnitude + reach > radius)
                Collect(center, reach + 4f);

            foreach (var renderer in nearby)
            {
                bool cached = probes.TryGetValue(renderer, out var probe);
                if (renderer == null || !renderer.enabled || renderer.forceRenderingOff || !renderer.gameObject.activeInHierarchy)
                {
                    if (probe != null)
                        probe.enabled = false;
                    continue;
                }

                if (renderer.bounds.SqrDistance(center) > halfExtents.sqrMagnitude)
                    continue;

                if (!cached)
                {
                    probe = CreateProbe(renderer);
                    probes.Add(renderer, probe);
                }
                if (probe == null)
                    return false;
                if (!probe.enabled)
                    probe.enabled = true;
            }

            var physics = scene.GetPhysicsScene();
            return physics.IsValid() && physics.OverlapBox(center, halfExtents, results, rotation,
                ~0, QueryTriggerInteraction.Ignore) == 0;
        }

        private void Collect(Vector3 center, float range)
        {
            foreach (var renderer in nearby)
                if (probes.TryGetValue(renderer, out var probe) && probe != null)
                    probe.enabled = false;
            nearby.Clear();
            foreach (var surface in surfaces)
                if (surface.bounds.SqrDistance(center) <= range * range)
                    nearby.Add(surface.renderer);
            origin = center;
            radius = range;
        }

        private MeshCollider CreateProbe(MeshRenderer renderer)
        {
            if (!renderer.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null)
                return null;

            var mesh = filter.sharedMesh;
            var obj = new GameObject(renderer.name);
            SceneManager.MoveGameObjectToScene(obj, scene);
            var source = renderer.transform;
            obj.transform.SetPositionAndRotation(source.position, source.rotation);
            obj.transform.localScale = source.lossyScale;
            var collider = obj.AddComponent<MeshCollider>();
            try
            {
                if (!copies.TryGetValue(mesh, out var copy))
                {
                    collider.sharedMesh = mesh;
                    if (collider.bounds.size != Vector3.zero)
                        return collider;

                    copy = ReadGeometry(mesh);
                    copies.Add(mesh, copy);
                }
                collider.sharedMesh = copy;
                if (copy != null && collider.bounds.size != Vector3.zero)
                    return collider;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"壁付近の形状を取得できませんでした（{mesh.name}） {ex.Message}");
            }
            Object.Destroy(obj);
            return null;
        }

        internal void Clear()
        {
            if (scene.IsValid() && scene.isLoaded)
                SceneManager.UnloadSceneAsync(scene);
            scene = default;
            radius = 0f;
            results[0] = null;
            surfaces.Clear();
            nearby.Clear();
            probes.Clear();
            foreach (var mesh in copies.Values)
                if (mesh != null)
                    Object.Destroy(mesh);
            copies.Clear();
        }

        // 描画専用メッシュから衝突判定に必要な座標と三角形だけを取得する。
        private static Mesh ReadGeometry(Mesh source)
        {
            const VertexAttribute position = VertexAttribute.Position;
            if (source.GetVertexAttributeFormat(position) != VertexAttributeFormat.Float32 ||
                source.GetVertexAttributeDimension(position) != 3)
                return null;

            var vertices = new Vector3[source.vertexCount];
            using (var buffer = source.GetVertexBuffer(source.GetVertexAttributeStream(position)))
            {
                int stride = buffer.stride / sizeof(float);
                int offset = source.GetVertexAttributeOffset(position) / sizeof(float);
                var data = new float[vertices.Length * stride];
                buffer.GetData(data);
                for (int i = 0; i < vertices.Length; i++, offset += stride)
                    vertices[i] = new Vector3(data[offset], data[offset + 1], data[offset + 2]);
            }

            int[] triangles;
            using (var buffer = source.GetIndexBuffer())
            {
                triangles = new int[buffer.count];
                if (source.indexFormat == IndexFormat.UInt16)
                {
                    var indices = new ushort[buffer.count];
                    buffer.GetData(indices);
                    for (int i = 0; i < indices.Length; i++)
                        triangles[i] = indices[i];
                }
                else
                    buffer.GetData(triangles);
            }

            for (int i = 0; i < source.subMeshCount; i++)
            {
                var part = source.GetSubMesh(i);
                if (part.topology != MeshTopology.Triangles)
                    return null;
                if (part.baseVertex != 0)
                    for (int j = part.indexStart; j < part.indexStart + part.indexCount; j++)
                        triangles[j] += part.baseVertex;
            }

            return new Mesh
            {
                name = source.name,
                indexFormat = vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = vertices,
                triangles = triangles
            };
        }
    }
}
