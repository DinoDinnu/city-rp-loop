using System.Collections.Generic;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace MobileRP.City
{
    /// <summary>
    /// Builds combined low-poly meshes for roads, sidewalks, and crossings
    /// from RoadNetwork data. Uses a single shared material and combines
    /// meshes per type to minimize draw calls. No new textures required.
    /// Target: generation under 1 s on low-end phone (logged).
    /// </summary>
    public sealed class RoadMeshBuilder : MonoBehaviour
    {
        [Header("References")]
        public MapGenerator mapGenerator;
        public Material roadMaterial;

        [Header("Mesh Settings")]
        public bool buildOnStart = true;
        public float roadThickness = 0.15f;
        public float sidewalkHeight = 0.25f; // roadThickness + curb
        public float crossingHeight = 0.15f; // same as road surface
        public float uvScale = 1f;

        private GameObject _roadsRoot;
        private GameObject _sidewalksRoot;
        private GameObject _crossingsRoot;

        private void Start()
        {
            if (buildOnStart) Build();
        }

        public void Build()
        {
            var sw = Stopwatch.StartNew();

            if (mapGenerator == null) mapGenerator = FindObjectOfType<MapGenerator>();
            if (mapGenerator == null) return;

            var network = mapGenerator.Network;
            if (network == null || network.segments.Count == 0) return;

            Clear();

            _roadsRoot = new GameObject("Roads");
            _roadsRoot.transform.SetParent(transform, false);
            _sidewalksRoot = new GameObject("Sidewalks");
            _sidewalksRoot.transform.SetParent(transform, false);
            _crossingsRoot = new GameObject("Crossings");
            _crossingsRoot.transform.SetParent(transform, false);

            BuildRoads(network);
            BuildSidewalks(network);
            BuildCrossings(network);

            sw.Stop();
            UnityEngine.Debug.Log($"[MobileRP] RoadMeshBuilder: built roads/sidewalks/crossings in {sw.ElapsedMilliseconds} ms (limit 1000 ms).");
        }

        private void Clear()
        {
            if (_roadsRoot != null) Destroy(_roadsRoot);
            if (_sidewalksRoot != null) Destroy(_sidewalksRoot);
            if (_crossingsRoot != null) Destroy(_crossingsRoot);
        }

        private void BuildRoads(RoadNetwork network)
        {
            var mesh = new Mesh();
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            foreach (var seg in network.segments)
            {
                if (seg.isAlley) continue; // alleys handled separately or skipped for now
                AddRoadSegment(seg, vertices, uvs, triangles);
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("RoadMesh");
            go.transform.SetParent(_roadsRoot.transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (roadMaterial == null)
            {
                roadMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                UnityEngine.Debug.LogWarning("[MobileRP] RoadMeshBuilder: roadMaterial was null, created default URP Lit material.");
            }
            mr.sharedMaterial = roadMaterial;
        }

        private void AddRoadSegment(RoadNetwork.Segment seg, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            Vector3 a = new Vector3(seg.a.x, roadThickness, seg.a.y);
            Vector3 b = new Vector3(seg.b.x, roadThickness, seg.b.y);
            Vector3 dir = (b - a).normalized;
            Vector3 right = new Vector3(-dir.z, 0f, dir.x);
            float halfW = seg.width * 0.5f;

            int baseIdx = vertices.Count;
            // 4 corners of the road quad
            vertices.Add(a - right * halfW);
            vertices.Add(a + right * halfW);
            vertices.Add(b + right * halfW);
            vertices.Add(b - right * halfW);

            float len = Vector3.Distance(a, b);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, len * uvScale));
            uvs.Add(new Vector2(0f, len * uvScale));

            triangles.Add(baseIdx);
            triangles.Add(baseIdx + 1);
            triangles.Add(baseIdx + 2);
            triangles.Add(baseIdx);
            triangles.Add(baseIdx + 2);
            triangles.Add(baseIdx + 3);
        }

        private void BuildSidewalks(RoadNetwork network)
        {
            var mesh = new Mesh();
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            foreach (var seg in network.segments)
            {
                if (seg.isAlley) continue;
                AddSidewalkSegment(seg, network.sidewalkWidth, vertices, uvs, triangles);
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("SidewalkMesh");
            go.transform.SetParent(_sidewalksRoot.transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = roadMaterial; // same atlas, different UV region
        }

        private void AddSidewalkSegment(RoadNetwork.Segment seg, float swWidth, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            Vector3 a = new Vector3(seg.a.x, sidewalkHeight, seg.a.y);
            Vector3 b = new Vector3(seg.b.x, sidewalkHeight, seg.b.y);
            Vector3 dir = (b - a).normalized;
            Vector3 right = new Vector3(-dir.z, 0f, dir.x);
            float halfRoad = seg.width * 0.5f;
            float inner = halfRoad;
            float outer = halfRoad + swWidth;

            int baseIdx = vertices.Count;
            // Two quads: left and right sidewalk
            // Left sidewalk (negative right)
            vertices.Add(a - right * outer);
            vertices.Add(a - right * inner);
            vertices.Add(b - right * inner);
            vertices.Add(b - right * outer);
            // Right sidewalk (positive right)
            vertices.Add(a + right * inner);
            vertices.Add(a + right * outer);
            vertices.Add(b + right * outer);
            vertices.Add(b + right * inner);

            float len = Vector3.Distance(a, b);
            // UVs for left sidewalk
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, len * uvScale));
            uvs.Add(new Vector2(0f, len * uvScale));
            // UVs for right sidewalk
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, len * uvScale));
            uvs.Add(new Vector2(0f, len * uvScale));

            // Left sidewalk triangles
            triangles.Add(baseIdx);
            triangles.Add(baseIdx + 1);
            triangles.Add(baseIdx + 2);
            triangles.Add(baseIdx);
            triangles.Add(baseIdx + 2);
            triangles.Add(baseIdx + 3);
            // Right sidewalk triangles
            triangles.Add(baseIdx + 4);
            triangles.Add(baseIdx + 5);
            triangles.Add(baseIdx + 6);
            triangles.Add(baseIdx + 4);
            triangles.Add(baseIdx + 6);
            triangles.Add(baseIdx + 7);
        }

        private void BuildCrossings(RoadNetwork network)
        {
            var mesh = new Mesh();
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            foreach (var crossing in network.crossings)
            {
                AddCrossing(crossing, vertices, uvs, triangles);
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("CrossingMesh");
            go.transform.SetParent(_crossingsRoot.transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = roadMaterial;
        }

        private void AddCrossing(RoadNetwork.Crossing c, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            // Simple square crossing at intersection
            float size = 10f; // crossing size, matches road width roughly
            Vector3 center = new Vector3(c.pos.x, crossingHeight, c.pos.y);
            float half = size * 0.5f;
            float rad = c.rotationDeg * Mathf.Deg2Rad;
            float cs = Mathf.Cos(rad);
            float sn = Mathf.Sin(rad);

            Vector3[] localCorners = new Vector3[4]
            {
                new Vector3(-half, 0f, -half),
                new Vector3( half, 0f, -half),
                new Vector3( half, 0f,  half),
                new Vector3(-half, 0f,  half)
            };

            int baseIdx = vertices.Count;
            for (int i = 0; i < 4; i++)
            {
                Vector3 v = localCorners[i];
                Vector3 rotated = new Vector3(v.x * cs - v.z * sn, 0f, v.x * sn + v.z * cs);
                vertices.Add(center + rotated);
                uvs.Add(new Vector2((i % 2 == 0) ? 0f : 1f, (i < 2) ? 0f : 1f));
            }

            triangles.Add(baseIdx);
            triangles.Add(baseIdx + 1);
            triangles.Add(baseIdx + 2);
            triangles.Add(baseIdx);
            triangles.Add(baseIdx + 2);
            triangles.Add(baseIdx + 3);
        }

        private void OnDestroy()
        {
            Clear();
        }
    }
}
