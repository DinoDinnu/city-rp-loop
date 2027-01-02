using System.Collections.Generic;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace MobileRP.City
{
    /// <summary>
    /// Assembles the bazaar/market district on the generated road network:
    /// dense market stalls, chai stalls, shop fronts with interior markers,
    /// and decorative props. Props are low-poly cubes with MaterialPropertyBlock
    /// for batching. Target: build under 2 s on a low-end phone (logged).
    /// </summary>
    public sealed class BazaarBuilder : MonoBehaviour
    {
        public MapGenerator map;
        public Material propMaterial;
        public bool buildOnStart = true;

        private readonly List<Vector3> _propPositions = new List<Vector3>();
        public IReadOnlyList<Vector3> PropPositions => _propPositions;

        private void Start()
        {
            if (buildOnStart) Build();
        }

        public void Build()
        {
            if (map == null) map = FindObjectOfType<MapGenerator>();
            if (map == null) return;

            var sw = Stopwatch.StartNew();
            var root = new GameObject("BazaarDistrict");
            root.transform.SetParent(transform, false);
            int count = 0;

            float half = map.blocksX * map.blockSize * 0.5f;
            float edge = map.blockSize * 0.5f - map.roadWidth * 0.5f - map.sidewalkWidth;
            int bazaarStartX = map.blocksX / 4;
            int bazaarEndX = map.blocksX * 3 / 4;
            int bazaarStartZ = 0;
            int bazaarEndZ = map.blocksZ / 2;

            // Dense market stalls along streets in bazaar area
            for (int i = bazaarStartX; i < bazaarEndX; i++)
            {
                for (int j = bazaarStartZ; j < bazaarEndZ; j++)
                {
                    float x0 = -half + i * map.blockSize;
                    float z0 = -half + j * map.blockSize;

                    // Shop fronts facing main streets (every other block)
                    if ((i + j) % 2 == 0)
                    {
                        MakeProp(DistrictDefs.Shop,
                            new Vector3(x0 + edge, 2f, z0 + edge), Quaternion.identity, root);
                        // Interior marker just inside the shop
                        MakeProp(DistrictDefs.InteriorMarker,
                            new Vector3(x0 + edge, 0.5f, z0 + edge - 3f), Quaternion.identity, root);
                        count += 2;
                    }

                    // Market stalls lining the sidewalks
                    MakeProp(DistrictDefs.MarketStall,
                        new Vector3(x0 + map.blockSize * 0.15f, 1.1f, z0 + edge), Quaternion.identity, root);
                    MakeProp(DistrictDefs.MarketStall,
                        new Vector3(x0 + map.blockSize * 0.85f, 1.1f, z0 + edge), Quaternion.identity, root);
                    MakeProp(DistrictDefs.MarketStall,
                        new Vector3(x0 + edge, 1.1f, z0 + map.blockSize * 0.15f), Quaternion.identity, root);
                    MakeProp(DistrictDefs.MarketStall,
                        new Vector3(x0 + edge, 1.1f, z0 + map.blockSize * 0.85f), Quaternion.identity, root);
                    count += 4;

                    // Chai stalls at corners
                    if (i % 2 == 0 && j % 2 == 0)
                    {
                        MakeProp(DistrictDefs.ChaiStall,
                            new Vector3(x0 + map.blockSize * 0.5f, 1f, z0 + edge), Quaternion.identity, root);
                        count++;
                    }

                    // Street lights along bazaar streets
                    if (j == bazaarStartZ || j == bazaarEndZ - 1)
                    {
                        MakeProp(DistrictDefs.StreetLight,
                            new Vector3(x0 + map.blockSize * 0.5f, 3f, z0 + edge), Quaternion.identity, root);
                        count++;
                    }
                }
            }

            sw.Stop();
            UnityEngine.Debug.Log($"[MobileRP] Bazaar built: {count} props in {sw.ElapsedMilliseconds} ms (limit 2000 ms).");
        }

        private void MakeProp(DistrictDefs.PropDef def, Vector3 pos, Quaternion rot, GameObject root)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col); // static props: no collider cost
            go.name = def.kind.ToString();
            go.transform.SetParent(root.transform, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = def.size;
            ApplyColor(go, def.color);
            _propPositions.Add(pos);
        }

        private static readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");

        private void ApplyColor(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (propMaterial != null) r.sharedMaterial = propMaterial;
            _mpb.SetColor(ColorId, c);
            r.SetPropertyBlock(_mpb);
        }
    }
}
