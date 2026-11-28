using System;
using CityGeneration.Blocks;
using CityGeneration.Core;
using CityGeneration.Roads;
using NUnit.Framework;
using UnityEngine;

namespace CityGeneration.Tests
{
    public sealed class BlockGeneratorTests
    {
        [Test]
        public void Execute_ClassifiesRoadsPlotsAndCourtyards()
        {
            var data = CreateCrossroads();

            Execute(data);

            Assert.AreEqual(CellType.Road, data.Cells[2, 2].Type);
            Assert.AreEqual(CellType.Plot, data.Cells[1, 1].Type);
            Assert.AreEqual(RoadDirection.North, data.Cells[1, 1].Facing);
            Assert.AreEqual(RoadDirection.East, data.Cells[1, 3].Facing);
            Assert.AreEqual(RoadDirection.South, data.Cells[3, 3].Facing);
            Assert.AreEqual(CellType.Courtyard, data.Cells[0, 0].Type);

            var westData = new CityData(7, 3, 3);
            westData.SetCellType(1, 1, CellType.Road);
            Execute(westData);
            Assert.AreEqual(CellType.Plot, westData.Cells[2, 1].Type);
            Assert.AreEqual(RoadDirection.West, westData.Cells[2, 1].Facing);
            Assert.AreEqual(RoadDirection.None, data.Cells[0, 0].Facing);
            Assert.AreEqual(4, data.Blocks.Count);
        }

        [Test]
        public void Execute_WithoutRoadsCreatesSingleCourtyardBlock()
        {
            var data = new CityData(7, 4, 3);

            Execute(data);

            Assert.AreEqual(1, data.Blocks.Count);
            Assert.AreEqual(12, data.Blocks[0].CellCount);
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                Assert.AreEqual(CellType.Courtyard, data.Cells[x, y].Type);
                Assert.AreEqual(0, data.Cells[x, y].BlockId);
            }
        }

        [Test]
        public void Execute_WithOnlyRoadsCreatesNoBlocks()
        {
            var data = new CityData(7, 2, 2);
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
                data.SetCellType(x, y, CellType.Road);

            Execute(data);

            Assert.AreEqual(0, data.Blocks.Count);
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
                Assert.AreEqual(-1, data.Cells[x, y].BlockId);
        }

        [Test]
        public void Execute_AssignsConsistentBlockIdsAfterRoadGeneration()
        {
            var parameters = ScriptableObject.CreateInstance<CityParameters>();
            try
            {
                parameters.Width = 17;
                parameters.Height = 19;
                parameters.BlockSize = 5;
                parameters.RoadSkipChance = 0.5f;
                var data = new CityData(12345, 17, 19);
                var random = new System.Random(data.Seed);
                new RoadNetworkGenerator().Execute(data, parameters, random);

                new CityBlockGenerator().Execute(data, parameters, random);

                Assert.Greater(data.Blocks.Count, 1);
                var counts = new int[data.Blocks.Count];
                for (var x = 0; x < data.Width; x++)
                for (var y = 0; y < data.Height; y++)
                {
                    var cell = data.Cells[x, y];
                    if (cell.Type == CellType.Road)
                    {
                        Assert.AreEqual(-1, cell.BlockId);
                        continue;
                    }

                    Assert.GreaterOrEqual(cell.BlockId, 0);
                    Assert.Less(cell.BlockId, data.Blocks.Count);
                    Assert.IsTrue(data.Blocks[cell.BlockId].Contains(x, y));
                    counts[cell.BlockId]++;
                }

                for (var index = 0; index < data.Blocks.Count; index++)
                    Assert.AreEqual(counts[index], data.Blocks[index].CellCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parameters);
            }
        }

        [Test]
        public void Execute_ComputesNormalizedDistanceToCenter()
        {
            var data = new CityData(7, 3, 3);

            Execute(data);

            Assert.AreEqual(0f, data.Cells[1, 1].DistanceToCenter, 0.00001f);
            Assert.AreEqual(1f, data.Cells[0, 0].DistanceToCenter, 0.00001f);
            Assert.AreEqual(1f, data.Cells[2, 2].DistanceToCenter, 0.00001f);
            Assert.AreEqual((float)Math.Sqrt(0.5), data.Cells[0, 1].DistanceToCenter, 0.00001f);
        }

        [Test]
        public void Execute_RepeatedRunDoesNotDuplicateBlocksOrChangeRoles()
        {
            var data = CreateCrossroads();
            Execute(data);
            var firstBlockCount = data.Blocks.Count;
            var firstCell = data.Cells[0, 0].Clone();

            Execute(data);

            Assert.AreEqual(firstBlockCount, data.Blocks.Count);
            Assert.AreEqual(firstCell.Type, data.Cells[0, 0].Type);
            Assert.AreEqual(firstCell.BlockId, data.Cells[0, 0].BlockId);
            Assert.AreEqual(firstCell.Facing, data.Cells[0, 0].Facing);
            Assert.AreEqual(firstCell.DistanceToCenter, data.Cells[0, 0].DistanceToCenter);
        }

        private static CityData CreateCrossroads()
        {
            var data = new CityData(7, 5, 5);
            for (var coordinate = 0; coordinate < 5; coordinate++)
            {
                data.SetCellType(2, coordinate, CellType.Road);
                data.SetCellType(coordinate, 2, CellType.Road);
            }
            return data;
        }

        private static void Execute(CityData data)
        {
            var parameters = ScriptableObject.CreateInstance<CityParameters>();
            try
            {
                new CityBlockGenerator().Execute(data, parameters, new System.Random(data.Seed));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parameters);
            }
        }
    }
}
