using System.Collections.Generic;
using UnityEngine;

namespace MobileRP.City
{
    /// <summary>
    /// Pure data model for a generated road grid. No GameObjects - the
    /// MapGenerator turns this into geometry. Kept separate so the generator
    /// stays fast and the network can be serialized/adjusted by code later.
    /// </summary>
    public sealed class RoadNetwork
    {
        public struct Segment
        {
            public Vector2 a;
            public Vector2 b;
            public float width;
            public bool isAlley;
        }

        public struct Crossing
        {
            public Vector2 pos;
            public float rotationDeg;
        }

        public struct TrafficLightStub
        {
            public Vector2 pos;
            public int phase; // 0 = NS green, 1 = EW green
        }

        public readonly List<Segment> segments = new List<Segment>();
        public readonly List<Crossing> crossings = new List<Crossing>();
        public readonly List<TrafficLightStub> trafficLights = new List<TrafficLightStub>();

        public float sidewalkWidth = 2f;

        public void Clear()
        {
            segments.Clear();
            crossings.Clear();
            trafficLights.Clear();
        }
    }
}
