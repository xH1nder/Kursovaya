using System;
using CityGeneration.Buildings;
using CityGeneration.Core;
using NUnit.Framework;
using UnityEngine;

namespace CityGeneration.Tests
{
    public sealed class BuildingGeneratorTests
    {
        [Test]
        public void Execute_WithZeroDensityCreatesNoBuildings()
        {
            var data = CreatePlots(12, 12, 12345);

            Execute(data, 0f);

            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                Assert.AreNotEqual(CellType.Building, data.Cells[x, y].Type);
                Assert.AreEqual(DistrictType.None, data.Cells[x, y].District);
                Assert.AreEqual(-1, data.Cells[x, y].BuildingPrefabIndex);
            }
        }

        [Test]
        public void Execute_WithFullDensityBuildsOnlyOnPlots()
        {
            var data = CreatePlots(9, 9, 12345);
            data.SetCellType(4, 4, CellType.Road);
            data.Cells[4, 4].Facing = RoadDirection.None;

            Execute(data, 1f);

            Assert.AreEqual(CellType.Road, data.Cells[4, 4].Type);
            Assert.AreEqual(CellType.Building, data.Cells[0, 0].Type);
            Assert.AreEqual(CellType.Building, data.Cells[8, 8].Type);
            Assert.AreEqual(DistrictType.Commercial, data.Cells[3, 4].District);
            Assert.AreEqual(DistrictType.Suburban, data.Cells[0, 0].District);
        }

        [Test]
        public void Execute_DifferentSeedChangesBuildingLayout()
        {
            var first = CreatePlots(24, 24, 12345);
            var second = CreatePlots(24, 24, 54321);

            Execute(first, 0.5f);
            Execute(second, 0.5f);

            var hasDifference = false;
            for (var x = 0; x < first.Width; x++)
            for (var y = 0; y < first.Height; y++)
                hasDifference |= first.Cells[x, y].Type != second.Cells[x, y].Type;
            Assert.IsTrue(hasDifference);
        }

        [Test]
        public void Execute_RepeatedRunRestoresSameLayout()
        {
            var data = CreatePlots(16, 16, 777);
            Execute(data, 0.55f);
            var expected = data.Cells[3, 3].Clone();
            var expectedTypes = new CellType[data.Width, data.Height];
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
                expectedTypes[x, y] = data.Cells[x, y].Type;

            Execute(data, 0.55f);

            Assert.IsTrue(expected.Type == data.Cells[3, 3].Type &&
                          expected.District == data.Cells[3, 3].District &&
                          expected.BuildingPrefabIndex == data.Cells[3, 3].BuildingPrefabIndex);
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
                Assert.AreEqual(expectedTypes[x, y], data.Cells[x, y].Type);
        }

        private static CityData CreatePlots(int width, int height, int seed)
        {
            var data = new CityData(seed, width, height);
            var centerX = (width - 1) * 0.5f;
            var centerY = (height - 1) * 0.5f;
            for (var x = 0; x < width; x++)
            for (var y = 0; y < height; y++)
            {
                var cell = data.Cells[x, y];
                cell.Type = CellType.Plot;
                cell.Facing = RoadDirection.North;
                var normalizedX = (x - centerX) / Math.Max(1f, centerX);
                var normalizedY = (y - centerY) / Math.Max(1f, centerY);
                cell.DistanceToCenter = (float)Math.Sqrt(
                    (normalizedX * normalizedX + normalizedY * normalizedY) * 0.5);
            }
            return data;
        }

        private static void Execute(CityData data, float density)
        {
            var parameters = ScriptableObject.CreateInstance<CityParameters>();
            try
            {
                parameters.BuildingDensity = density;
                new CityBuildingGenerator().Execute(data, parameters, new System.Random(data.Seed));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parameters);
            }
        }
    }
}
