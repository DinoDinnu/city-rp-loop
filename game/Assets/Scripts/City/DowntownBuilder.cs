using System.Collections.Generic;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace MobileRP.City
{
    /// <summary>
    /// Assembles the downtown district on the generated road network:
    /// chai stalls and market stalls along sidewalks, shops facing streets,
    /// and an elevated flyover (deck + pillars) over the central avenue.
    /// Props are individual low-poly cubes with colliders stripped (static,
    /// non-interactive) and colored via MaterialPropertyBlock so they batch
    /// with no per-prop material instances. Target: build under 2 s on a
    /// low-end phone (logged).
    /// </summary>
    public sealed class DowntownBuilder : MonoBehaviour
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
            var root = new GameObject("DowntownDistrict");
            root.transform.SetParent(transform, false);
            int count = 0;

            float half = map.blocksX * map.blockSize * 0.5f;
            float edge = map.blockSize * 0.5f - map.roadWidth * 0.5f - map.sidewalkWidth;

            // Shops + stalls along block edges (skip center avenue for flyover).
            for (int i = 0; i < map.blocksX; i++)
            {
                for (int j = 0; j < map.blocksZ; j++)
                {
                    float x0 = -half + i * map.blockSize;
                    float z0 = -half + j * map.blockSize;
                    bool center = i == map.blocksX / 2 - 1 || j == map.blocksZ / 2 - 1;

                    // One shop per block corner facing the street.
                    MakeProp(DistrictDefs.Shop,
                        new Vector3(x0 + edge, 2f, z0 + edge), Quaternion.identity, root);
                    count++;

                    if (!center)
                    {
                        // Two stalls per block, alternating chai/market.
                        MakeProp((i + j) % 2 == 0 ? DistrictDefs.ChaiStall : DistrictDefs.MarketStall,
                            new Vector3(x0 + map.blockSize * 0.25f, 1f, z0 + edge), Quaternion.identity, root);
                        MakeProp((i + j) % 2 == 0 ? DistrictDefs.MarketStall : DistrictDefs.ChaiStall,
                            new Vector3(x0 + edge, 1f, z0 + map.blockSize * 0.25f), Quaternion.identity, root);
                        count += 2;
                    }
                }
            }

            // Flyover: deck over the central vertical avenue + pillars.
            float avenueX = -half + (map.blocksX / 2) * map.blockSize;
            var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "FlyoverDeck";
            deck.transform.SetParent(root.transform, false);
            deck.transform.position = new Vector3(avenueX, 6.5f, 0f);
            deck.transform.localScale = new Vector3(9f, 0.6f, map.blocksZ * map.blockSize);
            ApplyColor(deck, DistrictDefs.FlyoverPillar.color);
            count++;

            for (float z = -half; z <= half; z += map.blockSize)
            {
                MakeProp(DistrictDefs.FlyoverPillar,
                    new Vector3(avenueX + 4f, 3f, z), Quaternion.identity, root);
                count++;
            }

            sw.Stop();
            UnityEngine.Debug.Log($"[MobileRP] Downtown built: {count} props in {sw.ElapsedMilliseconds} ms (limit 2000 ms).");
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
            // Use factory to ensure URP Lit material with _BaseColor
            PropMaterialFactory.ApplyToRenderer(r);
            // Property block keeps props batchable: no material instantiation.
            _mpb.SetColor(ColorId, c);
            r.SetPropertyBlock(_mpb);
        }
    }
}

