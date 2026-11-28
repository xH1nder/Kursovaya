using System;
using CityGeneration.Buildings;
using CityGeneration.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityGeneration.Tests
{
    public sealed class BuildingPlacerTests
    {
        private CityParameters parameters;
        private GameObject parent;
        private GameObject lowPrefab;
        private GameObject highPrefab;

        [SetUp]
        public void SetUp()
        {
            parameters = ScriptableObject.CreateInstance<CityParameters>();
            parent = new GameObject("Building Placer Test");
            lowPrefab = CreatePrefab("Low test building", new Vector3(1.4f, 1f, 1.2f));
            highPrefab = CreatePrefab("High test building", new Vector3(1.2f, 4f, 1.4f));
            SetPrefabs("commercialBuildingPrefabs", lowPrefab, highPrefab);
            SetPrefabs("suburbanBuildingPrefabs", lowPrefab);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(parent);
            UnityEngine.Object.DestroyImmediate(parameters);
            UnityEngine.Object.DestroyImmediate(lowPrefab);
            UnityEngine.Object.DestroyImmediate(highPrefab);
        }

        [Test]
        public void GetRotation_FacesAllFourRoadDirections()
        {
            AssertRotation(RoadDirection.North, 180f);
            AssertRotation(RoadDirection.East, 270f);
            AssertRotation(RoadDirection.South, 0f);
            AssertRotation(RoadDirection.West, 90f);
        }

        [Test]
        public void GetFitScale_PreventsHorizontalOverlap()
        {
            var scale = BuildingPlacer.GetFitScale(new Vector3(2f, 4f, 1f));

            Assert.AreEqual(0.41f, scale, 0.0001f);
            Assert.LessOrEqual(2f * scale, BuildingPlacer.MaximumFootprint + 0.0001f);
            Assert.AreEqual(1f, BuildingPlacer.GetFitScale(new Vector3(0.5f, 2f, 0.5f)));
        }

        [Test]
        public void Place_CreatesOneObjectPerBuildingAndStoresPrefabIndex()
        {
            var data = new CityData(42, 2, 2);
            foreach (var direction in new[] { RoadDirection.North, RoadDirection.East,
                         RoadDirection.South, RoadDirection.West })
            {
                var index = (int)direction - 1;
                var cell = data.Cells[index % 2, index / 2];
                cell.Type = CellType.Building;
                cell.Facing = direction;
                cell.District = DistrictType.Commercial;
            }

            var count = BuildingPlacer.Place(data, parameters, new System.Random(42), parent.transform);

            Assert.AreEqual(4, count);
            Assert.AreEqual(1, parent.transform.childCount);
            Assert.AreEqual(4, parent.transform.GetChild(0).childCount);
            for (var x = 0; x < 2; x++)
            for (var y = 0; y < 2; y++)
                Assert.GreaterOrEqual(data.Cells[x, y].BuildingPrefabIndex, 0);
        }

        [Test]
        public void Place_SameSeedSelectsSamePrefabs()
        {
            var first = CreateBuildingStrip(60, 0.5f);
            var second = CreateBuildingStrip(60, 0.5f);
            var secondParent = new GameObject("Second Building Placer Test");
            try
            {
                BuildingPlacer.Place(first, parameters, new System.Random(99), parent.transform);
                BuildingPlacer.Place(second, parameters, new System.Random(99), secondParent.transform);

                for (var x = 0; x < first.Width; x++)
                    Assert.AreEqual(first.Cells[x, 0].BuildingPrefabIndex,
                        second.Cells[x, 0].BuildingPrefabIndex);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(secondParent);
            }
        }

        [Test]
        public void Place_HighBuildingsAreMoreFrequentAtCenter()
        {
            var data = new CityData(400, 400, 1);
            for (var x = 0; x < data.Width; x++)
            {
                var cell = data.Cells[x, 0];
                cell.Type = CellType.Building;
                cell.Facing = RoadDirection.North;
                cell.District = DistrictType.Commercial;
                cell.DistanceToCenter = x < 200 ? 0f : 1f;
            }

            BuildingPlacer.Place(data, parameters, new System.Random(12345), parent.transform);

            var centerHigh = CountHigh(data, 0, 200);
            var edgeHigh = CountHigh(data, 200, 400);
            Assert.Greater(centerHigh, edgeHigh * 2);
        }

        private static int CountHigh(CityData data, int start, int end)
        {
            var count = 0;
            for (var x = start; x < end; x++)
            {
                if (data.Cells[x, 0].BuildingPrefabIndex == 1)
                    count++;
            }
            return count;
        }

        private static CityData CreateBuildingStrip(int width, float distance)
        {
            var data = new CityData(99, width, 1);
            for (var x = 0; x < width; x++)
            {
                data.Cells[x, 0].Type = CellType.Building;
                data.Cells[x, 0].Facing = RoadDirection.North;
                data.Cells[x, 0].District = DistrictType.Commercial;
                data.Cells[x, 0].DistanceToCenter = distance;
            }
            return data;
        }

        private static GameObject CreatePrefab(string name, Vector3 size)
        {
            var prefab = new GameObject(name);
            prefab.AddComponent<CityAssetMetadata>().Configure("Test", name + ".fbx", size);
            return prefab;
        }

        private void SetPrefabs(string propertyName, params GameObject[] prefabs)
        {
            var serialized = new SerializedObject(parameters);
            var property = serialized.FindProperty(propertyName);
            property.arraySize = prefabs.Length;
            for (var index = 0; index < prefabs.Length; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = prefabs[index];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssertRotation(RoadDirection direction, float expectedAngle)
        {
            var rotation = BuildingPlacer.GetRotation(direction);
            Assert.AreEqual(expectedAngle, rotation.eulerAngles.y, 0.001f);

            var expectedDirection = direction switch
            {
                RoadDirection.North => Vector3.forward,
                RoadDirection.East => Vector3.right,
                RoadDirection.South => Vector3.back,
                RoadDirection.West => Vector3.left,
                _ => Vector3.zero
            };
            var actualFront = rotation * Vector3.back;
            Assert.Less((actualFront - expectedDirection).magnitude, 0.001f);
        }
    }
}
