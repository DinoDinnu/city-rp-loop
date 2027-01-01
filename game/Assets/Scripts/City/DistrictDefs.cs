using UnityEngine;

namespace MobileRP.City
{
    /// <summary>
    /// Pure data definitions for district props. Kept separate from
    /// the builders so definitions can be tuned/serialized by code later.
    /// All props are low-poly primitives (no textures) to keep APK size tiny.
    /// </summary>
    public static class DistrictDefs
    {
        public enum PropKind
        {
            ChaiStall, MarketStall, Shop, FlyoverPillar,
            House, ApartmentBlock, BoundaryWall, Tree, StreetLight, InteriorMarker,
            // Docks props
            Warehouse, Crane, ShippingContainer, DockLight, Bollard,
            // Beach props
            BeachShack, PalmTree, LifeguardTower, BeachUmbrella, FishingBoat,
            // Highway ring props
            HighwayRoad, HighwayPillar, HighwaySign, TollBooth, GasStation,
            // Outskirts props
            Farmhouse, Factory, PowerLines, WindTurbine, VillageHouse, Temple, Dhaba
        }

        public struct PropDef
        {
            public PropKind kind;
            public Vector3 size;
            public Color color;
        }

        // Downtown / commercial props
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

        // Residential props
        public static readonly PropDef House = new PropDef
        {
            kind = PropKind.House, size = new Vector3(10f, 5f, 12f),
            color = new Color(0.9f, 0.85f, 0.75f)
        };

        public static readonly PropDef ApartmentBlock = new PropDef
        {
            kind = PropKind.ApartmentBlock, size = new Vector3(14f, 12f, 16f),
            color = new Color(0.75f, 0.7f, 0.65f)
        };

        public static readonly PropDef BoundaryWall = new PropDef
        {
            kind = PropKind.BoundaryWall, size = new Vector3(1f, 2.5f, 10f),
            color = new Color(0.55f, 0.5f, 0.45f)
        };

        public static readonly PropDef Tree = new PropDef
        {
            kind = PropKind.Tree, size = new Vector3(3f, 5f, 3f),
            color = new Color(0.2f, 0.5f, 0.2f)
        };

        public static readonly PropDef StreetLight = new PropDef
        {
            kind = PropKind.StreetLight, size = new Vector3(0.3f, 6f, 0.3f),
            color = new Color(0.9f, 0.9f, 0.7f)
        };

        public static readonly PropDef InteriorMarker = new PropDef
        {
            kind = PropKind.InteriorMarker, size = new Vector3(1f, 1f, 1f),
            color = new Color(0f, 1f, 0f, 0.5f)
        };
    }
}
