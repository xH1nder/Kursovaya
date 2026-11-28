using System;
using System.Collections.Generic;
using CityGeneration.Core;
using UnityEngine;

namespace CityGeneration.Roads
{
    /// <summary>
    /// Creates scene objects only after the road data network is complete.
    /// </summary>
    public static class RoadTilePlacer
    {
        public const float CellSize = 1f;

        public static int Place(CityData data, CityParameters parameters, System.Random random, Transform parent)
        {
            var placedCount = 0;
            var center = new Vector3((data.Width - 1) * 0.5f, 0f, (data.Height - 1) * 0.5f);
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                var cell = data.Cells[x, y];
                if (cell.Type != CellType.Road)
                    continue;

                var definition = RoadTileCatalog.Resolve(cell.RoadMask);
                var prefabs = GetPrefabs(parameters, definition.Kind);
                if (prefabs.Count == 0)
                    continue;

                var prefab = prefabs[random.Next(prefabs.Count)];
                if (prefab == null)
                    continue;

                var instance = UnityEngine.Object.Instantiate(prefab, parent);
                instance.name = $"Road ({x}, {y}) - {definition.Kind}, mask {cell.RoadMask}";
                instance.transform.localPosition = (new Vector3(x, 0f, y) - center) * CellSize;
                instance.transform.localRotation = Quaternion.Euler(0f, definition.Rotation, 0f);
                placedCount++;
            }
            return placedCount;
        }

        private static IReadOnlyList<GameObject> GetPrefabs(CityParameters parameters, RoadTileKind kind)
        {
            switch (kind)
            {
                case RoadTileKind.Straight:
                    return parameters.StraightRoadPrefabs;
                case RoadTileKind.Bend:
                    return parameters.BendRoadPrefabs;
                case RoadTileKind.TJunction:
                    return parameters.TJunctionRoadPrefabs;
                case RoadTileKind.Crossroad:
                    return parameters.CrossroadPrefabs;
                case RoadTileKind.DeadEnd:
                    return parameters.DeadEndRoadPrefabs;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
