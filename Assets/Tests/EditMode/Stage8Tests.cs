using System.Collections.Generic;
using CityGeneration.Buildings;
using CityGeneration.Core;
using CityGeneration.Editor;
using CityGeneration.Roads;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityGeneration.Tests
{
    public sealed class Stage8Tests
    {
        private GameObject generatorObject;
        private CityParameters parameters;

        [TearDown]
        public void TearDown()
        {
            if (generatorObject != null)
                Object.DestroyImmediate(generatorObject);
            if (parameters != null)
                Object.DestroyImmediate(parameters);
        }

        [TestCase(1, 0f)]
        [TestCase(1, 1f)]
        [TestCase(96, 0f)]
        [TestCase(96, 1f)]
        public void Generate_ExtremeDimensionsAndDensitiesProduceValidConnectedCity(int size, float density)
        {
            CreateGenerator(size, density);

            var data = generatorObject.GetComponent<CityGenerator>().Generate();

            Assert.AreEqual(size, data.Width);
            Assert.AreEqual(size, data.Height);
            Assert.IsTrue(RoadNetworkGenerator.IsConnected(data));
            var buildingCount = 0;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                var type = data.Cells[x, y].Type;
                if (type == CellType.Building)
                    buildingCount++;
                if (type == CellType.Road)
                    Assert.AreEqual(-1, data.Cells[x, y].BuildingPrefabIndex);
            }

            if (density == 0f)
                Assert.AreEqual(0, buildingCount);
            else if (size > 1)
                Assert.Greater(buildingCount, 0);
        }

        [Test]
        public void Generate_BuildingsOccupyUniqueNonRoadCellsWithoutFootprintOverlap()
        {
            CreateGenerator(32, 1f);
            var generator = generatorObject.GetComponent<CityGenerator>();

            var data = generator.Generate();

            var buildings = generator.GeneratedCity.Find("Buildings");
            Assert.NotNull(buildings);
            var occupiedCells = new HashSet<Vector2Int>();
            var center = new Vector3((data.Width - 1) * 0.5f, 0f, (data.Height - 1) * 0.5f);
            foreach (Transform building in buildings)
            {
                var x = Mathf.RoundToInt(building.localPosition.x / RoadTilePlacer.CellSize + center.x);
                var y = Mathf.RoundToInt(building.localPosition.z / RoadTilePlacer.CellSize + center.z);
                var coordinate = new Vector2Int(x, y);
                Assert.IsTrue(data.IsInside(x, y));
                Assert.AreEqual(CellType.Building, data.Cells[x, y].Type);
                Assert.IsTrue(occupiedCells.Add(coordinate), "Two buildings occupy the same grid cell.");

                var metadata = building.GetComponent<CityAssetMetadata>();
                Assert.NotNull(metadata);
                var fittedSize = Vector3.Scale(metadata.LocalSize, building.localScale);
                Assert.LessOrEqual(fittedSize.x, BuildingPlacer.MaximumFootprint + 0.0001f);
                Assert.LessOrEqual(fittedSize.z, BuildingPlacer.MaximumFootprint + 0.0001f);
            }
            Assert.AreEqual(CountBuildings(data), occupiedCells.Count);
        }

        private void CreateGenerator(int size, float density)
        {
            var source = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage6Setup.LargePresetPath);
            Assert.NotNull(source);
            parameters = Object.Instantiate(source);
            parameters.Width = size;
            parameters.Height = size;
            parameters.BuildingDensity = density;
            parameters.EnableStaticBatching = true;
            generatorObject = new GameObject($"Stage 8 Test {size}x{size}, density {density}");
            generatorObject.AddComponent<CityGenerator>().Parameters = parameters;
        }

        private static int CountBuildings(CityData data)
        {
            var count = 0;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
                if (data.Cells[x, y].Type == CellType.Building)
                    count++;
            return count;
        }
    }
}
