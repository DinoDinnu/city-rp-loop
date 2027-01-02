using UnityEngine;
using Debug = UnityEngine.Debug;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace MobileRP.City
{
    /// <summary>
    /// Code-generated road grid: main streets every 'blockSize' metres,
    /// sidewalks along each street, crossings at intersections, alleys
    /// mid-block, and traffic-light stubs at major intersections.
    /// All parameters are public so the city is adjustable by code.
    /// Target: generation under 2 s on a low-end phone (logged).
    /// </summary>
    public sealed class MapGenerator : MonoBehaviour
    {
        [Header("Grid parameters (adjustable by code)")]
        public int blocksX = 8;
        public int blocksZ = 8;
        public float blockSize = 60f;
        public float roadWidth = 8f;
        public float sidewalkWidth = 2f;
        public float alleyWidth = 3f;
        public bool generateOnStart = true;

        public RoadNetwork Network { get; } = new RoadNetwork();

        private void Start()
        {
            if (generateOnStart) Generate();
        }

        public void Generate()
        {
            var sw = Stopwatch.StartNew();
            Network.Clear();
            Network.sidewalkWidth = sidewalkWidth;

            float half = blocksX * blockSize * 0.5f;
            int cols = blocksX + 1;
            int rows = blocksZ + 1;

            // Vertical + horizontal main streets.
            for (int i = 0; i < cols; i++)
            {
                float x = -half + i * blockSize;
                Network.segments.Add(new RoadNetwork.Segment
                { a = new Vector2(x, -half), b = new Vector2(x, half), width = roadWidth });
            }
            for (int j = 0; j < rows; j++)
            {
                float z = -half + j * blockSize;
                Network.segments.Add(new RoadNetwork.Segment
                { a = new Vector2(-half, z), b = new Vector2(half, z), width = roadWidth });
            }

            // Crossings + traffic-light stubs at intersections.
            for (int i = 0; i < cols; i++)
            {
                for (int j = 0; j < rows; j++)
                {
                    var pos = new Vector2(-half + i * blockSize, -half + j * blockSize);
                    // Compute crossing rotation from road segments that pass through this intersection.
                    // Use vector averaging with folding (opposite directions cancel) so the crossing
                    // aligns with the dominant road line instead of skewing diagonal.
                    Vector2 sumDir = Vector2.zero;
                    foreach (var seg in Network.segments)
                    {
                        // Vertical segment (constant x)
                        if (Mathf.Approximately(seg.a.x, seg.b.x) && Mathf.Approximately(seg.a.x, pos.x))
                        {
                            float minZ = Mathf.Min(seg.a.y, seg.b.y);
                            float maxZ = Mathf.Max(seg.a.y, seg.b.y);
                            if (pos.y >= minZ - 0.01f && pos.y <= maxZ + 0.01f)
                            {
                                Vector2 dir = (seg.b - seg.a).normalized;
                                // Fold opposite directions: map to upper half-plane (y > 0, or y == 0 && x > 0)
                                if (dir.y < 0f || (Mathf.Approximately(dir.y, 0f) && dir.x < 0f))
                                    dir = -dir;
                                sumDir += dir;
                            }
                        }
                        // Horizontal segment (constant z)
                        else if (Mathf.Approximately(seg.a.y, seg.b.y) && Mathf.Approximately(seg.a.y, pos.y))
                        {
                            float minX = Mathf.Min(seg.a.x, seg.b.x);
                            float maxX = Mathf.Max(seg.a.x, seg.b.x);
                            if (pos.x >= minX - 0.01f && pos.x <= maxX + 0.01f)
                            {
                                Vector2 dir = (seg.b - seg.a).normalized;
                                if (dir.y < 0f || (Mathf.Approximately(dir.y, 0f) && dir.x < 0f))
                                    dir = -dir;
                                sumDir += dir;
                            }
                        }
                    }
                    float rotationDeg = 0f;
                    if (sumDir.sqrMagnitude > 1e-6f)
                        rotationDeg = Mathf.Atan2(sumDir.x, sumDir.y) * Mathf.Rad2Deg; // angle from +Y (north)
                    Network.crossings.Add(new RoadNetwork.Crossing { pos = pos, rotationDeg = rotationDeg });
                    if (i % 2 == 0 && j % 2 == 0)
                        Network.trafficLights.Add(new RoadNetwork.TrafficLightStub
                        { pos = pos, phase = (i + j) % 2 });
                }
            }

            // One alley per block, splitting it in half (alternating axis).
            for (int i = 0; i < blocksX; i++)
            {
                for (int j = 0; j < blocksZ; j++)
                {
                    float x0 = -half + i * blockSize;
                    float z0 = -half + j * blockSize;
                    if ((i + j) % 2 == 0)
                        Network.segments.Add(new RoadNetwork.Segment
                        {
                            a = new Vector2(x0 + blockSize * 0.5f, z0),
                            b = new Vector2(x0 + blockSize * 0.5f, z0 + blockSize),
                            width = alleyWidth, isAlley = true
                        });
                    else
                        Network.segments.Add(new RoadNetwork.Segment
                        {
                            a = new Vector2(x0, z0 + blockSize * 0.5f),
                            b = new Vector2(x0 + blockSize, z0 + blockSize * 0.5f),
                            width = alleyWidth, isAlley = true
                        });
                }
            }

            sw.Stop();
            UnityEngine.Debug.Log($"[MobileRP] RoadNetwork generated: {Network.segments.Count} segments, " +
                      $"{Network.crossings.Count} crossings, {Network.trafficLights.Count} light stubs " +
                      $"in {sw.ElapsedMilliseconds} ms (limit 2000 ms).");

            // Build visual meshes from the network
            var builder = GetComponent<RoadMeshBuilder>();
            if (builder == null) builder = gameObject.AddComponent<RoadMeshBuilder>();
            builder.mapGenerator = this;
            if (builder.roadMaterial == null)
            {
                builder.roadMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            }
            builder.Build();
        }
    }
}

