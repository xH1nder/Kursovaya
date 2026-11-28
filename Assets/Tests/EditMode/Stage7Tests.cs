using System;
using CityGeneration.Core;
using CityGeneration.Editor;
using CityGeneration.Optimization;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityGeneration.Tests
{
    public sealed class Stage7Tests
    {
        private GameObject generatorObject;
        private CityParameters parameters;

        [TearDown]
        public void TearDown()
        {
            if (generatorObject != null)
                UnityEngine.Object.DestroyImmediate(generatorObject);
            if (parameters != null)
                UnityEngine.Object.DestroyImmediate(parameters);
        }

        [Test]
        public void Parameters_RejectInvalidDimensionsDensitiesAndSpacing()
        {
            parameters = ScriptableObject.CreateInstance<CityParameters>();
            parameters.Width = 0;
            Assert.Throws<ArgumentOutOfRangeException>(() => parameters.Validate());
            parameters.Width = 1;
            parameters.Height = -1;
            Assert.Throws<ArgumentOutOfRangeException>(() => parameters.Validate());
            parameters.Height = 1;
            parameters.BlockSize = 1;
            Assert.Throws<ArgumentOutOfRangeException>(() => parameters.Validate());
            parameters.BlockSize = 2;
            parameters.BuildingDensity = -0.01f;
            Assert.Throws<ArgumentOutOfRangeException>(() => parameters.Validate());
            parameters.BuildingDensity = 1.01f;
            Assert.Throws<ArgumentOutOfRangeException>(() => parameters.Validate());
            parameters.BuildingDensity = float.NaN;
            Assert.Throws<ArgumentOutOfRangeException>(() => parameters.Validate());
            parameters.BuildingDensity = 0.5f;
            parameters.LampSpacing = 0;
            Assert.Throws<ArgumentOutOfRangeException>(() => parameters.Validate());
        }

        [Test]
        public void Optimizer_DisabledOrEmptyCityReturnsZeroWithoutChangingHierarchy()
        {
            generatorObject = new GameObject("Stage 7 Optimizer Test");
            var root = new GameObject("GeneratedCity").transform;
            root.SetParent(generatorObject.transform, false);

            Assert.AreEqual(0, CityOptimizer.ApplyStaticBatching(root, false));
            Assert.AreEqual(0, CityOptimizer.ApplyStaticBatching(root, true));
            Assert.AreEqual(generatorObject.transform, root.parent);
            Assert.AreEqual(1, generatorObject.transform.childCount);
        }

        [Test]
        public void GeneratedCity_StaticBatchingCanBeEnabledAndDisabledOnRegeneration()
        {
            var source = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
            Assert.NotNull(source);
            parameters = UnityEngine.Object.Instantiate(source);
            parameters.Width = 16;
            parameters.Height = 16;
            parameters.BlockSize = 5;
            generatorObject = new GameObject("Stage 7 City Test");
            var generator = generatorObject.AddComponent<CityGenerator>();
            generator.Parameters = parameters;

            parameters.EnableStaticBatching = true;
            var first = generator.Generate();
            Assert.NotNull(first);
            Assert.Greater(generator.LastStaticBatchedRenderers, 0);
            Assert.AreEqual(generator.transform, generator.GeneratedCity.parent);
            var rendererCount = generator.GeneratedCity.GetComponentsInChildren<MeshRenderer>(false).Length;

            parameters.EnableStaticBatching = false;
            generator.Generate();
            Assert.AreEqual(0, generator.LastStaticBatchedRenderers);
            Assert.AreEqual(1, generatorObject.transform.childCount);
            Assert.AreEqual(rendererCount,
                generator.GeneratedCity.GetComponentsInChildren<MeshRenderer>(false).Length);
        }

        [Test]
        public void KenneyMaterials_HaveGpuInstancingEnabled()
        {
            var guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials/Kenney" });
            Assert.IsNotEmpty(guids);
            foreach (var guid in guids)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.NotNull(material);
                Assert.IsTrue(material.enableInstancing, $"{material.name} must support GPU Instancing.");
            }
        }
    }
}
