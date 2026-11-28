using CityGeneration.Core;
using CityGeneration.Editor;
using CityGeneration.UI;
using CityGeneration.View;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityGeneration.Tests
{
    public sealed class Stage6Tests
    {
        private GameObject cameraObject;
        private CityOrbitCamera orbitCamera;
        private GameObject generatorObject;
        private GameObject panelObject;
        private CityParameters parameters;

        [SetUp]
        public void SetUp()
        {
            cameraObject = new GameObject("Stage 6 Test Camera", typeof(Camera));
            orbitCamera = cameraObject.AddComponent<CityOrbitCamera>();
        }

        [TearDown]
        public void TearDown()
        {
            if (panelObject != null)
                Object.DestroyImmediate(panelObject);
            if (generatorObject != null)
                Object.DestroyImmediate(generatorObject);
            if (parameters != null)
                Object.DestroyImmediate(parameters);
            if (cameraObject != null)
                Object.DestroyImmediate(cameraObject);
        }

        [Test]
        public void OrbitCamera_RotationClampsPitchAndPreservesDistance()
        {
            orbitCamera.Orbit(20f, 1000f);

            Assert.AreEqual(65f, orbitCamera.Yaw, 0.001f);
            Assert.AreEqual(85f, orbitCamera.Pitch, 0.001f);
            Assert.AreEqual(orbitCamera.Distance,
                Vector3.Distance(cameraObject.transform.position, orbitCamera.Target), 0.001f);
        }

        [Test]
        public void OrbitCamera_ZoomClampsToConfiguredLimits()
        {
            orbitCamera.Zoom(1000f);
            Assert.AreEqual(orbitCamera.MinDistance, orbitCamera.Distance, 0.001f);

            orbitCamera.Zoom(-1000f);
            Assert.AreEqual(orbitCamera.MaxDistance, orbitCamera.Distance, 0.001f);
        }

        [Test]
        public void OrbitCamera_FrameCityAdjustsDistanceToGridSize()
        {
            orbitCamera.FrameCity(new CityData(1, 64, 32));
            Assert.AreEqual(80f, orbitCamera.Distance, 0.001f);

            orbitCamera.FrameCity(new CityData(2, 16, 16));
            Assert.AreEqual(20f, orbitCamera.Distance, 0.001f);
            Assert.AreEqual(Vector3.zero, orbitCamera.Target);
        }

        [Test]
        public void OrbitCamera_PanMovesTargetWithoutChangingHeight()
        {
            orbitCamera.Orbit(-45f, -5f);
            orbitCamera.Pan(new Vector2(10f, 0f));

            Assert.Less(orbitCamera.Target.x, 0f);
            Assert.AreEqual(0f, orbitCamera.Target.y, 0.001f);
            Assert.AreEqual(orbitCamera.Distance,
                Vector3.Distance(cameraObject.transform.position, orbitCamera.Target), 0.001f);
        }

        [Test]
        public void Stage6Presets_HaveExpectedSizesAndRequiredPrefabs()
        {
            var small = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage6Setup.SmallPresetPath);
            var medium = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage6Setup.MediumPresetPath);
            var large = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage6Setup.LargePresetPath);

            Assert.NotNull(small);
            Assert.NotNull(medium);
            Assert.NotNull(large);
            Assert.AreEqual(16, small.Width);
            Assert.AreEqual(32, medium.Width);
            Assert.AreEqual(64, large.Width);
            foreach (var preset in new[] { small, medium, large })
            {
                preset.Validate();
                Assert.Greater(preset.StraightRoadPrefabs.Count, 0);
                Assert.AreEqual(1, preset.LampPrefabs.Count);
                Assert.AreEqual(1, preset.TrafficLightPrefabs.Count);
            }
        }

        [Test]
        public void Ground_ResizesToCityDimensionsPlusFourCells()
        {
            generatorObject = new GameObject("Stage 6 Ground Test Generator");
            var generator = generatorObject.AddComponent<CityGenerator>();
            var ground = new GameObject("Stage 6 Test Ground").transform;
            ground.SetParent(generatorObject.transform, false);
            ground.localScale = Vector3.one;
            generator.Ground = ground;

            generator.ResizeGround(new CityData(1, 64, 32));
            Assert.AreEqual(6.8f, ground.localScale.x, 0.001f);
            Assert.AreEqual(3.6f, ground.localScale.z, 0.001f);
            Assert.AreEqual(1f, ground.localScale.y, 0.001f);

            generator.ResizeGround(new CityData(2, 16, 16));
            Assert.AreEqual(2f, ground.localScale.x, 0.001f);
            Assert.AreEqual(2f, ground.localScale.z, 0.001f);
        }

        [Test]
        public void RuntimePanel_BuildsControlsAndGeneratesCity()
        {
            parameters = ScriptableObject.CreateInstance<CityParameters>();
            parameters.Width = 8;
            parameters.Height = 8;
            parameters.BlockSize = 2;
            generatorObject = new GameObject("Stage 6 Test Generator");
            var generator = generatorObject.AddComponent<CityGenerator>();
            generator.Parameters = parameters;
            panelObject = new GameObject("Stage 6 Test Panel");
            var panel = panelObject.AddComponent<CityRuntimePanel>();
            panel.Configure(generator, new[] { parameters }, cameraObject.GetComponent<Camera>());

            panel.BuildInterface();
            panel.RegenerateCity();

            Assert.IsTrue(panel.IsReady);
            Assert.AreEqual(1, panel.PresetCount);
            Assert.NotNull(panel.Canvas.worldCamera);
            Assert.NotNull(generator.CurrentData);
            Assert.NotNull(generator.GeneratedCity);
            Assert.AreEqual(8, generator.CurrentData.Width);
            Assert.AreEqual(generator.transform, generator.GeneratedCity.parent);
        }
    }
}
