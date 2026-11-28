using System;
using CityGeneration.Core;
using CityGeneration.Roads;
using NUnit.Framework;
using UnityEngine;

namespace CityGeneration.Tests
{
    public sealed class RoadNetworkTests
    {
        [Test]
        public void Catalog_ContainsExactlySixteenMasks()
        {
            Assert.AreEqual(16, RoadTileCatalog.All.Count);
            for (var mask = 0; mask < 16; mask++)
            {
                var tile = RoadTileCatalog.Resolve(mask);
                Assert.IsTrue(Enum.IsDefined(typeof(RoadTileKind), tile.Kind));
                Assert.AreEqual(0f, tile.Rotation % 90f);
            }
        }

        [TestCase(1, RoadTileKind.DeadEnd, 0f)]
        [TestCase(3, RoadTileKind.Bend, 0f)]
        [TestCase(5, RoadTileKind.Straight, 0f)]
        [TestCase(6, RoadTileKind.Bend, 90f)]
        [TestCase(10, RoadTileKind.Straight, 90f)]
        [TestCase(11, RoadTileKind.TJunction, 0f)]
        [TestCase(14, RoadTileKind.TJunction, 180f)]
        [TestCase(15, RoadTileKind.Crossroad, 0f)]
        public void Catalog_MapsMaskToExpectedTile(int mask, RoadTileKind kind, float rotation)
        {
            var tile = RoadTileCatalog.Resolve(mask);
            Assert.AreEqual(kind, tile.Kind);
            Assert.AreEqual(rotation, tile.Rotation);
        }

        [Test]
        public void Generate_IsConnectedForDifferentSeedsAndSkipChances()
        {
            foreach (var seed in new[] { 0, 1, 12345, 987654 })
            foreach (var skipChance in new[] { 0f, 0.5f, 1f })
            {
                var data = Generate(seed, 29, 31, 6, skipChance);
                Assert.Greater(CountRoads(data), 0);
                Assert.IsTrue(RoadNetworkGenerator.IsConnected(data),
                    $"Disconnected roads: seed {seed}, skip chance {skipChance}.");
            }
        }

        [Test]
        public void Generate_SameSeedProducesSameRoadMasks()
        {
            var first = Generate(12345, 32, 32, 6, 0.5f);
            var second = Generate(12345, 32, 32, 6, 0.5f);

            Assert.IsTrue(first.ContentEquals(second));
        }

        [Test]
        public void Generate_MinimumGridRemainsValid()
        {
            var data = Generate(42, 1, 1, 2, 1f);

            Assert.AreEqual(CellType.Road, data.Cells[0, 0].Type);
            Assert.AreEqual(0, data.Cells[0, 0].RoadMask);
            Assert.IsTrue(RoadNetworkGenerator.IsConnected(data));
        }

        [Test]
        public void GetRoadMask_UsesNorthEastSouthWestBits()
        {
            var data = new CityData(1, 3, 3);
            data.SetCellType(1, 1, CellType.Road);
            data.SetCellType(1, 2, CellType.Road);
            data.SetCellType(2, 1, CellType.Road);
            data.SetCellType(0, 1, CellType.Road);

            Assert.AreEqual(11, RoadNetworkGenerator.GetRoadMask(data, 1, 1));
        }

        private static CityData Generate(int seed, int width, int height, int blockSize, float skipChance)
        {
            var parameters = ScriptableObject.CreateInstance<CityParameters>();
            try
            {
                parameters.Width = width;
                parameters.Height = height;
                parameters.BlockSize = blockSize;
                parameters.RoadSkipChance = skipChance;
                var data = new CityData(seed, width, height);
                new RoadNetworkGenerator().Execute(data, parameters, new System.Random(seed));
                return data;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parameters);
            }
        }

        private static int CountRoads(CityData data)
        {
            var count = 0;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                if (data.Cells[x, y].Type == CellType.Road)
                    count++;
            }
            return count;
        }
    }
}
