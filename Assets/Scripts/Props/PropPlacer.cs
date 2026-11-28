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

            var ruleRoot = parent.Find(rule.Name);
            if (ruleRoot == null)
            {
                ruleRoot = new GameObject(rule.Name).transform;
                ruleRoot.SetParent(parent, false);
            }
            var prefabs = rule.Prefabs(parameters);
            if (prefabs == null || prefabs.Count == 0)
                return 0;

            var probability = Mathf.Clamp01(rule.Probability(parameters));
            var modelYawOffset = GetModelYawOffset(rule.PlacementMode);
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
                var poseIndex = 0;
                foreach (var pose in GetPoses(rule.PlacementMode, data, x, y, cellCenter, random))
                {
                    var instance = UnityEngine.Object.Instantiate(prefab, ruleRoot);
                    instance.name = $"{rule.Name} ({x}, {y}) - {data.Cells[x, y].Type} - {prefab.name} {++poseIndex}";
                    instance.transform.localPosition = pose.Position;
                    instance.transform.localRotation = Quaternion.Euler(0f, modelYawOffset, 0f) * pose.Rotation;
                    placedCount++;
                }
            }
            return placedCount;
        }

        private static float GetModelYawOffset(PropPlacementMode mode)
        {
            switch (mode)
            {
                case PropPlacementMode.StreetLight:
                    return 180f;
                case PropPlacementMode.CrossroadTrafficLight:
                case PropPlacementMode.SecondaryTrafficLight:
                    return 135f;
                case PropPlacementMode.SecondarySign:
                case PropPlacementMode.DeadEndSign:
                    return 270f;
                default:
                    return 0f;
            }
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
            if (cell.RoadMask == 10)
                return x % spacing == 0;
            return RoadTileCatalog.Resolve(cell.RoadMask).Kind == RoadTileKind.Bend &&
                   (x + y) % spacing == 0;
        }

        public static bool IsFourWayIntersection(CityData data, int x, int y)
        {
            var cell = data.Cells[x, y];
            return cell.Type == CellType.Road && cell.RoadMask == 15;
        }

        public static bool IsTJunction(CityData data, int x, int y)
        {
            var cell = data.Cells[x, y];
            if (cell.Type != CellType.Road)
                return false;
            return cell.RoadMask == 7 || cell.RoadMask == 11 || cell.RoadMask == 13 || cell.RoadMask == 14;
        }

        public static bool IsIntersection(CityData data, int x, int y)
        {
            return IsFourWayIntersection(data, x, y) || IsTJunction(data, x, y);
        }

        public static bool IsDeadEnd(CityData data, int x, int y)
        {
            var cell = data.Cells[x, y];
            if (cell.Type != CellType.Road)
                return false;
            return cell.RoadMask == 1 || cell.RoadMask == 2 || cell.RoadMask == 4 || cell.RoadMask == 8;
        }

        public static bool UseTrafficLightAtTJunction(int x, int y)
        {
            return (x + y) % 2 == 0;
        }

        private static IEnumerable<PropRule> CreateRules(CityParameters parameters)
        {
            yield return new PropRule("StreetLights",
                (data, x, y) => IsStreetLightCell(data, x, y, parameters.LampSpacing),
                p => p.LampPrefabs, p => 1f, PropPlacementMode.StreetLight);
            yield return new PropRule("Trees", IsTreeCell,
                p => p.TreePrefabs, p => p.TreeDensity, PropPlacementMode.Tree);
            yield return new PropRule("TrafficLights", IsFourWayIntersection,
                p => p.TrafficLightPrefabs, p => 1f, PropPlacementMode.CrossroadTrafficLight);
            yield return new PropRule("TrafficLights",
                (data, x, y) => IsTJunction(data, x, y) && UseTrafficLightAtTJunction(x, y),
                p => p.TrafficLightPrefabs, p => 1f, PropPlacementMode.SecondaryTrafficLight);
            yield return new PropRule("Signs",
                (data, x, y) => IsTJunction(data, x, y) && !UseTrafficLightAtTJunction(x, y),
                p => p.SignPrefabs, p => 1f, PropPlacementMode.SecondarySign);
            yield return new PropRule("Signs", IsDeadEnd,
                p => p.SignPrefabs, p => 1f, PropPlacementMode.DeadEndSign);
        }

        private static IEnumerable<PropPose> GetPoses(PropPlacementMode mode, CityData data,
            int x, int y, Vector3 cellCenter, System.Random random)
        {
            switch (mode)
            {
                case PropPlacementMode.Tree:
                    var jitter = new Vector3(RandomRange(random, -TreeJitter, TreeJitter), 0f,
                        RandomRange(random, -TreeJitter, TreeJitter));
                    yield return new PropPose(cellCenter + jitter + Vector3.up * GroundHeight,
                        Quaternion.Euler(0f, RandomRange(random, 0f, 360f), 0f));
                    yield break;
                case PropPlacementMode.StreetLight:
                    yield return GetStreetLightPose(data, x, y, cellCenter);
                    yield break;
                case PropPlacementMode.CrossroadTrafficLight:
                    yield return GetCornerPose(cellCenter, new Vector3(IntersectionOffset, 0f, IntersectionOffset), true);
                    yield return GetCornerPose(cellCenter, new Vector3(-IntersectionOffset, 0f, IntersectionOffset), true);
                    yield return GetCornerPose(cellCenter, new Vector3(IntersectionOffset, 0f, -IntersectionOffset), true);
                    yield return GetCornerPose(cellCenter, new Vector3(-IntersectionOffset, 0f, -IntersectionOffset), true);
                    yield break;
                case PropPlacementMode.SecondaryTrafficLight:
                case PropPlacementMode.SecondarySign:
                    var secondary = GetDirection(GetSecondaryDirection(data.Cells[x, y].RoadMask));
                    var right = Quaternion.LookRotation(-secondary, Vector3.up) * Vector3.right;
                    var secondaryOffset = (secondary + right) * IntersectionOffset;
                    // The sign/front faces the approaching car, with its back to the intersection.
                    yield return new PropPose(cellCenter + secondaryOffset + Vector3.up * GroundHeight,
                        Quaternion.LookRotation(secondary, Vector3.up));
                    yield break;
                case PropPlacementMode.DeadEndSign:
                    var end = GetDirection(GetDeadEndDirection(data.Cells[x, y].RoadMask));
                    var roadside = Quaternion.LookRotation(end, Vector3.up) * Vector3.right;
                    var endOffset = end * IntersectionOffset + roadside * 0.30f;
                    yield return new PropPose(cellCenter + endOffset + Vector3.up * GroundHeight,
                        Quaternion.LookRotation(-end, Vector3.up));
                    yield break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        private static PropPose GetStreetLightPose(CityData data, int x, int y, Vector3 cellCenter)
        {
            var mask = data.Cells[x, y].RoadMask;
            if (RoadTileCatalog.Resolve(mask).Kind == RoadTileKind.Bend)
            {
                var outerCorner = GetBendOuterCorner(mask);
                return new PropPose(cellCenter + outerCorner * IntersectionOffset + Vector3.up * GroundHeight,
                    Quaternion.LookRotation(-outerCorner, Vector3.up));
            }

            var sidewalkDirection = GetDirection(GetSidewalkDirection(data, x, y));
            return new PropPose(cellCenter + sidewalkDirection * SidewalkOffset + Vector3.up * GroundHeight,
                Quaternion.LookRotation(-sidewalkDirection, Vector3.up));
        }

        private static PropPose GetCornerPose(Vector3 cellCenter, Vector3 offset, bool faceCenter)
        {
            return new PropPose(cellCenter + offset + Vector3.up * GroundHeight,
                Quaternion.LookRotation(faceCenter ? -offset : offset, Vector3.up));
        }

        private static Vector3 GetBendOuterCorner(int mask)
        {
            switch (mask)
            {
                case 3:
                    return Vector3.forward + Vector3.right;
                case 6:
                    return Vector3.right + Vector3.back;
                case 9:
                    return Vector3.forward + Vector3.left;
                case 12:
                    return Vector3.back + Vector3.left;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mask));
            }
        }

        private static RoadDirection GetSecondaryDirection(int mask)
        {
            switch (mask)
            {
                case 7:
                    return RoadDirection.East;
                case 11:
                    return RoadDirection.North;
                case 13:
                    return RoadDirection.West;
                case 14:
                    return RoadDirection.South;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mask));
            }
        }

        private static RoadDirection GetDeadEndDirection(int mask)
        {
            switch (mask)
            {
                case 1:
                    return RoadDirection.South;
                case 2:
                    return RoadDirection.West;
                case 4:
                    return RoadDirection.North;
                case 8:
                    return RoadDirection.East;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mask));
            }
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

        private readonly struct PropPose
        {
            public Vector3 Position { get; }
            public Quaternion Rotation { get; }

            public PropPose(Vector3 position, Quaternion rotation)
            {
                Position = position;
                Rotation = rotation;
            }
        }
    }
}
