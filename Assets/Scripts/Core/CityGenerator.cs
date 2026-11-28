using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityGeneration.Core
{
    [DisallowMultipleComponent]
    public sealed class CityGenerator : MonoBehaviour
    {
        [SerializeField] private CityParameters parameters;

        private readonly List<ICityGenerationStage> generationStages = new()
        {
            new CityGeneration.Roads.RoadNetworkGenerator()
        };

        public CityData CurrentData { get; private set; }
        public Transform GeneratedCity { get; private set; }
        public CityParameters Parameters { get => parameters; set => parameters = value; }

        [ContextMenu("Generate")]
        public CityData Generate()
        {
            if (parameters == null)
                throw new InvalidOperationException("Assign CityParameters before generating a city.");
            parameters.Validate();

            Clear();
            CurrentData = new CityData(parameters.Seed, parameters.Width, parameters.Height);

            var generatedObject = new GameObject("GeneratedCity");
            GeneratedCity = generatedObject.transform;
            GeneratedCity.SetParent(transform, false);

            // All current and future stages share this single deterministic Random instance.
            var random = new System.Random(parameters.Seed);
            foreach (var stage in generationStages)
                stage.Execute(CurrentData, parameters, random);

            var roadCount = CityGeneration.Roads.RoadTilePlacer.Place(
                CurrentData, parameters, random, GeneratedCity);
            Debug.Log($"[CityGenerator] Created city: {parameters.Width} x {parameters.Height}, seed {parameters.Seed}, stages {generationStages.Count}, road tiles {roadCount}.");
            return CurrentData;
        }

        [ContextMenu("Clear")]
        public void Clear()
        {
            CurrentData = null;
            if (GeneratedCity == null)
                return;

            var objectToDestroy = GeneratedCity.gameObject;
            GeneratedCity = null;
            if (Application.isPlaying)
                Destroy(objectToDestroy);
            else
                DestroyImmediate(objectToDestroy);
        }
    }
}
