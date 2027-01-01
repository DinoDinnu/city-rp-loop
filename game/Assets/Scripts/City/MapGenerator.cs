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
                    Network.crossings.Add(new RoadNetwork.Crossing { pos = pos, rotationDeg = 0f });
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
            Debug.Log($"[MobileRP] RoadNetwork generated: {Network.segments.Count} segments, " +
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
