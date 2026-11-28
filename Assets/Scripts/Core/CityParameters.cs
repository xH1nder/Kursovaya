using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityGeneration.Core
{
    [CreateAssetMenu(fileName = "CityParameters", menuName = "City Generation/City Parameters")]
    public sealed class CityParameters : ScriptableObject
    {
        [Header("Seed and grid")]
        [SerializeField] private int seed = 12345;
        [Min(1)] [SerializeField] private int width = 32;
        [Min(1)] [SerializeField] private int height = 32;
        [Min(2)] [SerializeField] private int blockSize = 6;

        [Header("Generation probabilities")]
        [Range(0f, 1f)] [SerializeField] private float roadSkipChance = 0.15f;
        [Range(0f, 1f)] [SerializeField] private float buildingDensity = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float treeDensity = 0.35f;
        [Min(1)] [SerializeField] private int lampSpacing = 4;

        [Header("Optimization")]
        [SerializeField] private bool enableStaticBatching = true;

        [Header("Road prefabs")]
        [SerializeField] private List<GameObject> straightRoadPrefabs = new();
        [SerializeField] private List<GameObject> bendRoadPrefabs = new();
        [SerializeField] private List<GameObject> tJunctionRoadPrefabs = new();
        [SerializeField] private List<GameObject> crossroadPrefabs = new();
        [SerializeField] private List<GameObject> deadEndRoadPrefabs = new();

        [Header("Building prefabs")]
        [SerializeField] private List<GameObject> commercialBuildingPrefabs = new();
        [SerializeField] private List<GameObject> industrialBuildingPrefabs = new();
        [SerializeField] private List<GameObject> suburbanBuildingPrefabs = new();

        [Header("City object prefabs")]
        [SerializeField] private List<GameObject> treePrefabs = new();
        [SerializeField] private List<GameObject> lampPrefabs = new();
        [SerializeField] private List<GameObject> trafficLightPrefabs = new();
        [SerializeField] private List<GameObject> signPrefabs = new();

        public int Seed { get => seed; set => seed = value; }
        public int Width { get => width; set => width = value; }
        public int Height { get => height; set => height = value; }
        public int BlockSize { get => blockSize; set => blockSize = value; }
        public float RoadSkipChance { get => roadSkipChance; set => roadSkipChance = value; }
        public float BuildingDensity { get => buildingDensity; set => buildingDensity = value; }
        public float TreeDensity { get => treeDensity; set => treeDensity = value; }
        public int LampSpacing { get => lampSpacing; set => lampSpacing = value; }
        public bool EnableStaticBatching { get => enableStaticBatching; set => enableStaticBatching = value; }

        public IReadOnlyList<GameObject> StraightRoadPrefabs => straightRoadPrefabs;
        public IReadOnlyList<GameObject> BendRoadPrefabs => bendRoadPrefabs;
        public IReadOnlyList<GameObject> TJunctionRoadPrefabs => tJunctionRoadPrefabs;
        public IReadOnlyList<GameObject> CrossroadPrefabs => crossroadPrefabs;
        public IReadOnlyList<GameObject> DeadEndRoadPrefabs => deadEndRoadPrefabs;
        public IReadOnlyList<GameObject> CommercialBuildingPrefabs => commercialBuildingPrefabs;
        public IReadOnlyList<GameObject> IndustrialBuildingPrefabs => industrialBuildingPrefabs;
        public IReadOnlyList<GameObject> SuburbanBuildingPrefabs => suburbanBuildingPrefabs;
        public IReadOnlyList<GameObject> TreePrefabs => treePrefabs;
        public IReadOnlyList<GameObject> LampPrefabs => lampPrefabs;
        public IReadOnlyList<GameObject> TrafficLightPrefabs => trafficLightPrefabs;
        public IReadOnlyList<GameObject> SignPrefabs => signPrefabs;

        public void Validate()
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "City width must be positive.");
            if (height <= 0)
                throw new ArgumentOutOfRangeException(nameof(height), "City height must be positive.");
            if (blockSize < 2)
                throw new ArgumentOutOfRangeException(nameof(blockSize), "Block size must be at least 2.");
            ValidateProbability(roadSkipChance, nameof(roadSkipChance));
            ValidateProbability(buildingDensity, nameof(buildingDensity));
            ValidateProbability(treeDensity, nameof(treeDensity));
            if (lampSpacing < 1)
                throw new ArgumentOutOfRangeException(nameof(lampSpacing), "Lamp spacing must be at least 1.");
        }

        private static void ValidateProbability(float value, string name)
        {
            if (value < 0f || value > 1f || float.IsNaN(value))
                throw new ArgumentOutOfRangeException(name, "Probability must be in the range [0, 1].");
        }

        private void OnValidate()
        {
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);
            blockSize = Mathf.Max(2, blockSize);
            roadSkipChance = Mathf.Clamp01(roadSkipChance);
            buildingDensity = Mathf.Clamp01(buildingDensity);
            treeDensity = Mathf.Clamp01(treeDensity);
            lampSpacing = Mathf.Max(1, lampSpacing);
        }
    }
}
