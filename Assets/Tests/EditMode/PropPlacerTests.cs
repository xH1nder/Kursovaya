using System;
using CityGeneration.Core;
using CityGeneration.Props;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityGeneration.Tests
{
    public sealed class PropPlacerTests
    {
        private CityParameters parameters;
        private GameObject parent;
        private GameObject treePrefab;
        private GameObject lampPrefab;
        private GameObject trafficLightPrefab;
        private GameObject signPrefab;

        [SetUp]
        public void SetUp()
        {
            parameters = ScriptableObject.CreateInstance<CityParameters>();
            parameters.TreeDensity = 0f;
            parameters.LampSpacing = 3;
            parent = new GameObject("Prop Placer Test");
            treePrefab = CreatePrefab("Test tree");
            lampPrefab = CreatePrefab("Test lamp");
            trafficLightPrefab = CreatePrefab("Test traffic light");
            signPrefab = CreatePrefab("Test sign");
            SetPrefabs("treePrefabs", treePrefab);
            SetPrefabs("lampPrefabs", lampPrefab);
            SetPrefabs("trafficLightPrefabs", trafficLightPrefab);
            SetPrefabs("signPrefabs", signPrefab);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(parent);
            UnityEngine.Object.DestroyImmediate(parameters);
            UnityEngine.Object.DestroyImmediate(treePrefab);
            UnityEngine.Object.DestroyImmediate(lampPrefab);
            UnityEngine.Object.DestroyImmediate(trafficLightPrefab);
            UnityEngine.Object.DestroyImmediate(signPrefab);
        }

        [Test]
        public void Place_TreeDensityZeroAndOneControlsEveryTree()
        {
            var data = new CityData(42, 8, 1);
            for (var x = 0; x < data.Width; x++)
                data.Cells[x, 0].Type = x % 2 == 0 ? CellType.Park : CellType.Courtyard;

            var emptyCount = PropPlacer.Place(data, parameters, new System.Random(42), parent.transform);
            var secondParent = new GameObject("Full Tree Placer Test");
            try
            {
                parameters.TreeDensity = 1f;
                var fullCount = PropPlacer.Place(data, parameters, new System.Random(42), secondParent.transform);

                Assert.AreEqual(0, emptyCount);
                Assert.AreEqual(8, fullCount);
                Assert.AreEqual(0, GetCategory(parent.transform, "Trees").childCount);
                Assert.AreEqual(8, GetCategory(secondParent.transform, "Trees").childCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(secondParent);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Place_StreetLightsFollowAxisAndSpacing(bool vertical)
        {
            var data = vertical ? new CityData(7, 1, 9) : new CityData(7, 9, 3);
            if (vertical)
            {
                for (var y = 0; y < data.Height; y++)
                {
                    data.Cells[0, y].Type = CellType.Road;
                    data.Cells[0, y].RoadMask = 5;
                }
            }
            else
            {
                for (var x = 0; x < data.Width; x++)
                {
                    data.Cells[x, 1].Type = CellType.Road;
                    data.Cells[x, 1].RoadMask = 10;
                }
            }

            var count = PropPlacer.Place(data, parameters, new System.Random(7), parent.transform);

            Assert.AreEqual(3, count);
            var lamps = GetCategory(parent.transform, "StreetLights");
            Assert.AreEqual(3, lamps.childCount);
            foreach (Transform lamp in lamps)
            {
                var axialPosition = vertical ? lamp.localPosition.z : lamp.localPosition.x;
                var center = vertical ? (data.Height - 1) * 0.5f : (data.Width - 1) * 0.5f;
                Assert.AreEqual(0f, (axialPosition + center) % parameters.LampSpacing, 0.0001f);
                var expectedRotation = vertical ? Quaternion.LookRotation(Vector3.right) : Quaternion.identity;
                Assert.Less(Quaternion.Angle(expectedRotation, lamp.localRotation), 0.001f);
            }
        }

        [Test]
        public void Place_FourWayIntersectionGetsFourCornerTrafficLights()
        {
            var data = new CityData(11, 3, 3);
            SetRoad(data, 1, 1, 15);

            var count = PropPlacer.Place(data, parameters, new System.Random(11), parent.transform);

            Assert.AreEqual(4, count);
            var lights = GetCategory(parent.transform, "TrafficLights");
            Assert.AreEqual(4, lights.childCount);
            Assert.AreEqual(0, GetCategory(parent.transform, "Signs").childCount);
            Assert.Less(Quaternion.Angle(Quaternion.identity, lights.GetChild(0).localRotation), 0.001f);
        }

        [Test]
        public void Place_TJunctionAlternatesTrafficLightAndSecondarySign()
        {
            var data = new CityData(12, 5, 5);
            SetRoad(data, 2, 2, 7);
            SetRoad(data, 1, 2, 11);

            var count = PropPlacer.Place(data, parameters, new System.Random(12), parent.transform);

            Assert.AreEqual(2, count);
            var lights = GetCategory(parent.transform, "TrafficLights");
            var signs = GetCategory(parent.transform, "Signs");
            Assert.AreEqual(1, lights.childCount);
            Assert.AreEqual(1, signs.childCount);
            var expectedLightRotation = Quaternion.Euler(0f, 135f, 0f) * Quaternion.LookRotation(Vector3.right);
            var expectedSignRotation = Quaternion.Euler(0f, 270f, 0f) * Quaternion.LookRotation(Vector3.forward);
            Assert.Less(Quaternion.Angle(expectedLightRotation, lights.GetChild(0).localRotation), 0.001f);
            Assert.Less(Quaternion.Angle(expectedSignRotation, signs.GetChild(0).localRotation), 0.001f);
        }

        [Test]
        public void Place_DeadEndGetsSignFacingEnteringCar()
        {
            var data = new CityData(13, 3, 3);
            SetRoad(data, 1, 1, 8);

            var count = PropPlacer.Place(data, parameters, new System.Random(13), parent.transform);

            Assert.AreEqual(1, count);
            Assert.AreEqual(0, GetCategory(parent.transform, "TrafficLights").childCount);
            var signs = GetCategory(parent.transform, "Signs");
            Assert.AreEqual(1, signs.childCount);
            var expectedRotation = Quaternion.Euler(0f, 270f, 0f) * Quaternion.LookRotation(Vector3.left);
            Assert.Less(Quaternion.Angle(expectedRotation, signs.GetChild(0).localRotation), 0.001f);
        }

        [Test]
        public void Place_BendStreetLightsFollowCombinedCoordinateSpacing()
        {
            var data = new CityData(14, 5, 5);
            SetRoad(data, 0, 0, 3);
            SetRoad(data, 1, 0, 6);
            SetRoad(data, 0, 1, 9);
            SetRoad(data, 3, 0, 12);

            var count = PropPlacer.Place(data, parameters, new System.Random(14), parent.transform);

            Assert.AreEqual(2, count);
            var lamps = GetCategory(parent.transform, "StreetLights");
            Assert.AreEqual(2, lamps.childCount);
            StringAssert.StartsWith("StreetLights (0, 0)", lamps.GetChild(0).name);
            StringAssert.StartsWith("StreetLights (3, 0)", lamps.GetChild(1).name);
        }

        [Test]
        public void PlaceRule_CustomRuleAffectsOnlyMatchingCells()
        {
            var data = new CityData(19, 2, 1);
            data.Cells[0, 0].Type = CellType.Park;
            data.Cells[1, 0].Type = CellType.Courtyard;
            var rule = new PropRule("Park trees only",
                (city, x, y) => city.Cells[x, y].Type == CellType.Park,
                p => p.TreePrefabs, p => 1f, PropPlacementMode.Tree);

            var count = PropPlacer.PlaceRule(data, parameters, new System.Random(19), parent.transform, rule);

            Assert.AreEqual(1, count);
            Assert.AreEqual(1, parent.transform.GetChild(0).childCount);
        }

        [Test]
        public void Place_SameSeedProducesSameObjectsAndTransforms()
        {
            var data = CreateMixedCity();
            var secondParent = new GameObject("Second Prop Placer Test");
            try
            {
                var firstCount = PropPlacer.Place(data, parameters, new System.Random(12345), parent.transform);
                var secondCount = PropPlacer.Place(CreateMixedCity(), parameters, new System.Random(12345), secondParent.transform);
                var firstRoot = parent.transform.Find("CityObjects");
                var secondRoot = secondParent.transform.Find("CityObjects");

                Assert.AreEqual(firstCount, secondCount);
                Assert.Greater(firstCount, 20);
                Assert.AreEqual(firstRoot.childCount, secondRoot.childCount);
                for (var category = 0; category < firstRoot.childCount; category++)
                {
                    var firstCategory = firstRoot.GetChild(category);
                    var secondCategory = secondRoot.GetChild(category);
                    Assert.AreEqual(firstCategory.name, secondCategory.name);
                    Assert.AreEqual(firstCategory.childCount, secondCategory.childCount);
                    for (var index = 0; index < firstCategory.childCount; index++)
                    {
                        var first = firstCategory.GetChild(index);
                        var second = secondCategory.GetChild(index);
                        Assert.AreEqual(first.name, second.name);
                        Assert.AreEqual(first.localPosition, second.localPosition);
                        Assert.AreEqual(first.localRotation, second.localRotation);
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(secondParent);
            }
        }

        private CityData CreateMixedCity()
        {
            parameters.TreeDensity = 0.5f;
            var data = new CityData(12345, 20, 20);
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
                data.Cells[x, y].Type = (x + y) % 4 == 0 ? CellType.Park : CellType.Courtyard;
            for (var x = 0; x < data.Width; x++)
                SetRoad(data, x, 5, 10);
            for (var y = 0; y < data.Height; y++)
                SetRoad(data, 5, y, 5);
            SetRoad(data, 5, 5, 15);
            return data;
        }

        private static void SetRoad(CityData data, int x, int y, int mask)
        {
            data.Cells[x, y].Type = CellType.Road;
            data.Cells[x, y].RoadMask = mask;
        }

        private static Transform GetCategory(Transform parent, string name)
        {
            var category = parent.Find($"CityObjects/{name}");
            Assert.NotNull(category, $"Missing category {name}.");
            return category;
        }

        private static GameObject CreatePrefab(string name)
        {
            var prefab = new GameObject(name);
            prefab.AddComponent<CityAssetMetadata>().Configure("Test", name + ".fbx", Vector3.one * 0.1f);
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
    }
}
