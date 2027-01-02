using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MobileRP.City;

namespace MobileRP.City.Tests
{
    /// <summary>
    /// Unit test verifying MapGenerator completes road network generation within the 2000 ms limit.
    /// </summary>
    public class MapGeneratorTimingTests
    {
        [Test]
        public void MapGenerator_GeneratesRoadNetwork_Under2000ms()
        {
            // Arrange
            var go = new GameObject("MapGeneratorTest");
            var generator = go.AddComponent<MapGenerator>();
            generator.blocksX = 8;
            generator.blocksZ = 8;
            generator.blockSize = 60f;
            generator.roadWidth = 8f;
            generator.sidewalkWidth = 2f;
            generator.alleyWidth = 3f;
            generator.generateOnStart = false;
            
            // Act
            var sw = Stopwatch.StartNew();
            generator.Generate();
            sw.Stop();
            
            // Assert
            Assert.Less(sw.ElapsedMilliseconds, 2000,
                $"MapGenerator took {sw.ElapsedMilliseconds} ms, exceeding 2000 ms limit.");
            
            // Cleanup
            Object.DestroyImmediate(go);
        }
    }
}