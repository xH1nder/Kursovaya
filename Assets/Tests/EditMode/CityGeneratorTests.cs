using CityGeneration.Core;
using NUnit.Framework;
using UnityEngine;

namespace CityGeneration.Tests
{
    public sealed class CityGeneratorTests
    {
        private GameObject generatorObject;
        private CityGenerator generator;
        private CityParameters parameters;

        [SetUp]
        public void SetUp()
        {
            parameters = ScriptableObject.CreateInstance<CityParameters>();
            parameters.Seed = 12345;
            parameters.Width = 8;
            parameters.Height = 6;
            generatorObject = new GameObject("CityGenerator Test");
            generator = generatorObject.AddComponent<CityGenerator>();
            generator.Parameters = parameters;
        }

        [TearDown]
        public void TearDown()
        {
            if (generator != null)
                generator.Clear();
            if (generatorObject != null)
                Object.DestroyImmediate(generatorObject);
            if (parameters != null)
                Object.DestroyImmediate(parameters);
        }

        [Test]
        public void Generate_CreatesGridOfRequestedSize()
        {
            var data = generator.Generate();

            Assert.AreEqual(8, data.Width);
            Assert.AreEqual(6, data.Height);
            Assert.NotNull(generator.GeneratedCity);
            Assert.AreEqual("GeneratedCity", generator.GeneratedCity.name);
            Assert.NotNull(generator.GeneratedCity.Find("CityObjects"));
        }

        [Test]
        public void Generate_SameSeed_ReturnsEqualCityData()
        {
            var first = generator.Generate();
            var second = generator.Generate();

            Assert.AreNotSame(first, second);
            Assert.IsTrue(first.ContentEquals(second));
        }

        [Test]
        public void Generate_DifferentSeed_ProducesDifferentMetadata()
        {
            var first = generator.Generate();
            parameters.Seed = 54321;
            var second = generator.Generate();

            Assert.IsFalse(first.ContentEquals(second));
        }

        [Test]
        public void Generate_WithSavedGeneratedRoot_DoesNotDuplicateCity()
        {
            var savedRoot = new GameObject("GeneratedCity");
            savedRoot.transform.SetParent(generatorObject.transform, false);

            generator.Generate();

            var generatedRootCount = 0;
            foreach (Transform child in generatorObject.transform)
            {
                if (child.name == "GeneratedCity")
                    generatedRootCount++;
            }
            Assert.AreEqual(1, generatedRootCount);
        }

        [Test]
        public void Clear_RemovesDataAndGeneratedRoot()
        {
            generator.Generate();
            generator.Clear();

            Assert.IsNull(generator.CurrentData);
            Assert.IsNull(generator.GeneratedCity);
            Assert.AreEqual(0, generatorObject.transform.childCount);
        }
    }
}
