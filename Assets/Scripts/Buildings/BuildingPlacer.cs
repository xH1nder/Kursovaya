using System;
using System.Collections.Generic;
using CityGeneration.Core;
using CityGeneration.Roads;
using UnityEngine;

namespace CityGeneration.Buildings
{
    /// <summary>
    /// Selects prefabs by distance-weighted height and creates one fitted building per cell.
    /// </summary>
    public static class BuildingPlacer
    {
        public const float HighBuildingHeight = 2.2f;
        public const float MaximumFootprint = 0.82f;

        public static int Place(CityData data, CityParameters parameters, System.Random random, Transform parent)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            if (parent == null)
                throw new ArgumentNullException(nameof(parent));

            var buildingsRoot = new GameObject("Buildings").transform;
            buildingsRoot.SetParent(parent, false);
            var center = new Vector3((data.Width - 1) * 0.5f, 0f, (data.Height - 1) * 0.5f);
            var commercialOptions = CreateOptions(parameters, DistrictType.Commercial);
            var suburbanOptions = CreateOptions(parameters, DistrictType.Suburban);
            var placedCount = 0;

            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                var cell = data.Cells[x, y];
                if (cell.Type != CellType.Building)
                    continue;

                // Metadata and option lists are cached once per city instead of once per plot.
                var options = cell.District == DistrictType.Suburban
                    ? suburbanOptions
                    : commercialOptions;
                if (options.Count == 0)
                    continue;

                var option = SelectWeighted(options, cell.DistanceToCenter, random);
                var instance = UnityEngine.Object.Instantiate(option.Prefab, buildingsRoot);
                instance.name = $"Building ({x}, {y}) - {option.Prefab.name}";
                instance.transform.localPosition = (new Vector3(x, 0f, y) - center) * RoadTilePlacer.CellSize
                                                   + Vector3.up * 0.025f;
                instance.transform.localRotation = GetRotation(cell.Facing);
                instance.transform.localScale = Vector3.one * GetFitScale(option.Metadata.LocalSize);
                cell.BuildingPrefabIndex = option.OriginalIndex;
                placedCount++;
            }

            return placedCount;
        }

        public static float GetFitScale(Vector3 size)
        {
            var largestSide = Mathf.Max(size.x, size.z);
            return largestSide <= 0f ? 1f : Mathf.Min(1f, MaximumFootprint / largestSide);
        }

        public static Quaternion GetRotation(RoadDirection direction)
        {
            // Kenney building fronts point along local -Z, opposite to the road vector.
            return Quaternion.LookRotation(-GetDirection(direction), Vector3.up);
        }

        private static List<BuildingOption> CreateOptions(CityParameters parameters, DistrictType district)
        {
            var prefabs = district == DistrictType.Suburban
                ? parameters.SuburbanBuildingPrefabs
                : parameters.CommercialBuildingPrefabs;
            if (prefabs.Count == 0)
            {
                prefabs = district == DistrictType.Suburban
                    ? parameters.CommercialBuildingPrefabs
                    : parameters.SuburbanBuildingPrefabs;
            }

            var options = new List<BuildingOption>();
            for (var index = 0; index < prefabs.Count; index++)
            {
                var prefab = prefabs[index];
                if (prefab == null)
                    continue;
                var metadata = prefab.GetComponent<CityAssetMetadata>();
                if (metadata == null)
                    continue;
                options.Add(new BuildingOption(prefab, metadata, index));
            }
            return options;
        }

        private static BuildingOption SelectWeighted(List<BuildingOption> options, float distance,
            System.Random random)
        {
            var normalizedDistance = Mathf.Clamp01(distance);
            var totalWeight = 0f;
            foreach (var option in options)
                totalWeight += GetWeight(option.Metadata.LocalSize.y, normalizedDistance);

            var value = (float)random.NextDouble() * totalWeight;
            foreach (var option in options)
            {
                value -= GetWeight(option.Metadata.LocalSize.y, normalizedDistance);
                if (value <= 0f)
                    return option;
            }
            return options[options.Count - 1];
        }

        private static float GetWeight(float height, float distance)
        {
            return height >= HighBuildingHeight
                ? Mathf.Lerp(5f, 0.15f, distance)
                : Mathf.Lerp(0.5f, 2.5f, distance);
        }

        private static Vector3 GetDirection(RoadDirection direction)
        {
            switch (direction)
            {
                case RoadDirection.North:
                    return Vector3.forward;
                case RoadDirection.East:
                    return Vector3.right;
                case RoadDirection.South:
                    return Vector3.back;
                case RoadDirection.West:
                    return Vector3.left;
                default:
                    return Vector3.forward;
            }
        }

        private sealed class BuildingOption
        {
            public GameObject Prefab { get; }
            public CityAssetMetadata Metadata { get; }
            public int OriginalIndex { get; }

            public BuildingOption(GameObject prefab, CityAssetMetadata metadata, int originalIndex)
            {
                Prefab = prefab;
                Metadata = metadata;
                OriginalIndex = originalIndex;
            }
        }
    }
}
