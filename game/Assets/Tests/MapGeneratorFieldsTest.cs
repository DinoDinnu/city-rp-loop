using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using MobileRP.City;

namespace MobileRP.Tests
{
    /// <summary>
    /// Compile-time/unit verification that MapGenerator exposes the required
    /// public fields with sane default values.
    /// </summary>
    public class MapGeneratorFieldsTest
    {
        [Test]
        public void MapGenerator_HasRequiredPublicFields_WithSaneDefaults()
        {
            var type = typeof(MapGenerator);

            // blocksX
            var blocksXField = type.GetField("blocksX", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(blocksXField, "MapGenerator.blocksX must be a public instance field");
            Assert.AreEqual(typeof(int), blocksXField.FieldType);
            var instance = new GameObject().AddComponent<MapGenerator>();
            Assert.GreaterOrEqual((int)blocksXField.GetValue(instance), 1, "blocksX default should be >= 1");
            Assert.LessOrEqual((int)blocksXField.GetValue(instance), 100, "blocksX default should be <= 100");
            Object.DestroyImmediate(instance.gameObject);

            // blocksZ
            var blocksZField = type.GetField("blocksZ", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(blocksZField, "MapGenerator.blocksZ must be a public instance field");
            Assert.AreEqual(typeof(int), blocksZField.FieldType);
            instance = new GameObject().AddComponent<MapGenerator>();
            Assert.GreaterOrEqual((int)blocksZField.GetValue(instance), 1);
            Assert.LessOrEqual((int)blocksZField.GetValue(instance), 100);
            Object.DestroyImmediate(instance.gameObject);

            // blockSize
            var blockSizeField = type.GetField("blockSize", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(blockSizeField, "MapGenerator.blockSize must be a public instance field");
            Assert.AreEqual(typeof(float), blockSizeField.FieldType);
            instance = new GameObject().AddComponent<MapGenerator>();
            Assert.Greater((float)blockSizeField.GetValue(instance), 0f, "blockSize default should be > 0");
            Assert.LessOrEqual((float)blockSizeField.GetValue(instance), 500f);
            Object.DestroyImmediate(instance.gameObject);

            // roadWidth
            var roadWidthField = type.GetField("roadWidth", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(roadWidthField, "MapGenerator.roadWidth must be a public instance field");
            Assert.AreEqual(typeof(float), roadWidthField.FieldType);
            instance = new GameObject().AddComponent<MapGenerator>();
            Assert.Greater((float)roadWidthField.GetValue(instance), 0f);
            Assert.LessOrEqual((float)roadWidthField.GetValue(instance), 100f);
            Object.DestroyImmediate(instance.gameObject);

            // sidewalkWidth
            var sidewalkWidthField = type.GetField("sidewalkWidth", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(sidewalkWidthField, "MapGenerator.sidewalkWidth must be a public instance field");
            Assert.AreEqual(typeof(float), sidewalkWidthField.FieldType);
            instance = new GameObject().AddComponent<MapGenerator>();
            Assert.GreaterOrEqual((float)sidewalkWidthField.GetValue(instance), 0f);
            Assert.LessOrEqual((float)sidewalkWidthField.GetValue(instance), 50f);
            Object.DestroyImmediate(instance.gameObject);
        }
    }
}