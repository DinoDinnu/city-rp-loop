using UnityEngine;

namespace MobileRP.City
{
    /// <summary>
    /// Pure data definitions for downtown district props. Kept separate from
    /// the builder so definitions can be tuned/serialized by code later.
    /// All props are low-poly primitives (no textures) to keep APK size tiny.
    /// </summary>
    public static class DistrictDefs
    {
        public enum PropKind { ChaiStall, MarketStall, Shop, FlyoverPillar }

        public struct PropDef
        {
            public PropKind kind;
            public Vector3 size;
            public Color color;
        }

        // Original Indian-style city props, sized for a 60 m block grid.
        public static readonly PropDef ChaiStall = new PropDef
        {
            kind = PropKind.ChaiStall, size = new Vector3(2.5f, 2f, 2f),
            color = new Color(0.85f, 0.55f, 0.25f)
        };

        public static readonly PropDef MarketStall = new PropDef
        {
            kind = PropKind.MarketStall, size = new Vector3(3f, 2.2f, 2.5f),
            color = new Color(0.9f, 0.8f, 0.3f)
        };

        public static readonly PropDef Shop = new PropDef
        {
            kind = PropKind.Shop, size = new Vector3(6f, 4f, 5f),
            color = new Color(0.7f, 0.65f, 0.6f)
        };

        public static readonly PropDef FlyoverPillar = new PropDef
        {
            kind = PropKind.FlyoverPillar, size = new Vector3(1.5f, 6f, 1.5f),
            color = new Color(0.5f, 0.5f, 0.52f)
        };
    }
}
