using System;
using System.Collections.Generic;
using CityGeneration.Core;
using CityGeneration.Roads;
using UnityEngine;

namespace CityGeneration.Props
{
    /// <summary>
    /// Places city objects after roads and buildings. Every object belongs to CityObjects.
    /// </summary>
    public static class PropPlacer
    {
        public const float GroundHeight = 0.02f;
        public const float SidewalkOffset = 0.38f;
        public const float IntersectionOffset = 0.34f;
        public const float TreeJitter = 0.22f;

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

            var root = new GameObject("CityObjects").transform;
            root.SetParent(parent, false);
            var placedCount = 0;
            foreach (var rule in CreateRules(parameters))
                placedCount += PlaceRule(data, parameters, random, root, rule);
            return placedCount;
        }

        public static int PlaceRule(CityData data, CityParameters parameters, System.Random random,
            Transform parent, PropRule rule)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            if (parent == null)
                throw new ArgumentNullException(nameof(parent));
            if (rule == null)
                throw new ArgumentNullException(nameof(rule));

            var ruleRoot = new GameObject(rule.Name).transform;
            ruleRoot.SetParent(parent, false);
            var prefabs = rule.Prefabs(parameters);
            if (prefabs == null || prefabs.Count == 0)
                return 0;

            var probability = Mathf.Clamp01(rule.Probability(parameters));
            var placedCount = 0;
            var center = new Vector3((data.Width - 1) * 0.5f, 0f, (data.Height - 1) * 0.5f);
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                if (!rule.Condition(data, x, y) || random.NextDouble() >= probability)
                    continue;

                var prefab = prefabs[random.Next(prefabs.Count)];
                if (prefab == null)
                    continue;

                var cellCenter = (new Vector3(x, 0f, y) - center) * RoadTilePlacer.CellSize;
                var instance = UnityEngine.Object.Instantiate(prefab, ruleRoot);
                instance.name = $"{rule.Name} ({x}, {y}) - {data.Cells[x, y].Type} - {prefab.name}";
                SetPose(instance.transform, rule.PlacementMode, data, x, y, cellCenter, random);
                placedCount++;
            }
            return placedCount;
        }

        public static bool IsTreeCell(CityData data, int x, int y)
        {
            var type = data.Cells[x, y].Type;
            return type == CellType.Courtyard || type == CellType.Park;
        }

        public static bool IsStreetLightCell(CityData data, int x, int y, int spacing)
        {
            if (spacing < 1)
                throw new ArgumentOutOfRangeException(nameof(spacing));
            var cell = data.Cells[x, y];
            if (cell.Type != CellType.Road)
                return false;
            if (cell.RoadMask == 5)
                return y % spacing == 0;
            return cell.RoadMask == 10 && x % spacing == 0;
        }

        public static bool IsIntersection(CityData data, int x, int y)
        {
            var cell = data.Cells[x, y];
            if (cell.Type != CellType.Road)
                return false;
            var mask = cell.RoadMask;
            var directionCount = (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1) + ((mask >> 3) & 1);
            return directionCount >= 3;
        }

        private static IEnumerable<PropRule> CreateRules(CityParameters parameters)
        {
            yield return new PropRule("StreetLights",
                (data, x, y) => IsStreetLightCell(data, x, y, parameters.LampSpacing),
                p => p.LampPrefabs, p => 1f, PropPlacementMode.StreetLight);
            yield return new PropRule("Trees", IsTreeCell,
                p => p.TreePrefabs, p => p.TreeDensity, PropPlacementMode.Tree);
            yield return new PropRule("TrafficLights", IsIntersection,
                p => p.TrafficLightPrefabs, p => 1f, PropPlacementMode.TrafficLight);
            yield return new PropRule("Signs", IsIntersection,
                p => p.SignPrefabs, p => 1f, PropPlacementMode.Sign);
        }

        private static void SetPose(Transform instance, PropPlacementMode mode, CityData data,
            int x, int y, Vector3 cellCenter, System.Random random)
        {
            switch (mode)
            {
                case PropPlacementMode.Tree:
                    var jitter = new Vector3(RandomRange(random, -TreeJitter, TreeJitter), 0f,
                        RandomRange(random, -TreeJitter, TreeJitter));
                    instance.localPosition = cellCenter + jitter + Vector3.up * GroundHeight;
                    instance.localRotation = Quaternion.Euler(0f, RandomRange(random, 0f, 360f), 0f);
                    return;
                case PropPlacementMode.StreetLight:
                    var sidewalkDirection = GetSidewalkDirection(data, x, y);
                    var direction = GetDirection(sidewalkDirection);
                    instance.localPosition = cellCenter + direction * SidewalkOffset + Vector3.up * GroundHeight;
                    instance.localRotation = Quaternion.LookRotation(-direction, Vector3.up);
                    return;
                case PropPlacementMode.TrafficLight:
                    SetCornerPose(instance, cellCenter, new Vector3(IntersectionOffset, 0f, IntersectionOffset));
                    return;
                case PropPlacementMode.Sign:
                    SetCornerPose(instance, cellCenter, new Vector3(-IntersectionOffset, 0f, -IntersectionOffset));
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        private static void SetCornerPose(Transform instance, Vector3 cellCenter, Vector3 offset)
        {
            instance.localPosition = cellCenter + offset + Vector3.up * GroundHeight;
            instance.localRotation = Quaternion.LookRotation(-offset, Vector3.up);
        }

        private static RoadDirection GetSidewalkDirection(CityData data, int x, int y)
        {
            var mask = data.Cells[x, y].RoadMask;
            if (mask == 5)
                return !IsRoad(data, x + 1, y) ? RoadDirection.East : RoadDirection.West;
            return !IsRoad(data, x, y + 1) ? RoadDirection.North : RoadDirection.South;
        }

        private static bool IsRoad(CityData data, int x, int y)
        {
            return data.IsInside(x, y) && data.Cells[x, y].Type == CellType.Road;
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
                    throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }

        private static float RandomRange(System.Random random, float minimum, float maximum)
        {
            return minimum + (float)random.NextDouble() * (maximum - minimum);
        }
    }
}
