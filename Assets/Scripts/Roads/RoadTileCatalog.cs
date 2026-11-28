using System;
using System.Collections.Generic;

namespace CityGeneration.Roads
{
    public enum RoadTileKind
    {
        Straight,
        Bend,
        TJunction,
        Crossroad,
        DeadEnd
    }

    public readonly struct RoadTileDefinition
    {
        public RoadTileKind Kind { get; }
        public float Rotation { get; }

        public RoadTileDefinition(RoadTileKind kind, float rotation)
        {
            Kind = kind;
            Rotation = rotation;
        }
    }

    /// <summary>
    /// Converts four road neighbours into a tile and a clockwise Y rotation.
    /// Bits: north = 1, east = 2, south = 4, west = 8.
    /// Kenney base prefab orientations: straight E+W, bend E+S,
    /// T junction N+E+S, dead end E.
    /// </summary>
    public static class RoadTileCatalog
    {
        private static readonly Dictionary<int, RoadTileDefinition> Tiles = new()
        {
            [0] = new RoadTileDefinition(RoadTileKind.DeadEnd, 0f),
            [1] = new RoadTileDefinition(RoadTileKind.DeadEnd, 270f),
            [2] = new RoadTileDefinition(RoadTileKind.DeadEnd, 0f),
            [3] = new RoadTileDefinition(RoadTileKind.Bend, 270f),
            [4] = new RoadTileDefinition(RoadTileKind.DeadEnd, 90f),
            [5] = new RoadTileDefinition(RoadTileKind.Straight, 90f),
            [6] = new RoadTileDefinition(RoadTileKind.Bend, 0f),
            [7] = new RoadTileDefinition(RoadTileKind.TJunction, 0f),
            [8] = new RoadTileDefinition(RoadTileKind.DeadEnd, 180f),
            [9] = new RoadTileDefinition(RoadTileKind.Bend, 180f),
            [10] = new RoadTileDefinition(RoadTileKind.Straight, 0f),
            [11] = new RoadTileDefinition(RoadTileKind.TJunction, 270f),
            [12] = new RoadTileDefinition(RoadTileKind.Bend, 90f),
            [13] = new RoadTileDefinition(RoadTileKind.TJunction, 180f),
            [14] = new RoadTileDefinition(RoadTileKind.TJunction, 90f),
            [15] = new RoadTileDefinition(RoadTileKind.Crossroad, 0f)
        };

        public static IReadOnlyDictionary<int, RoadTileDefinition> All => Tiles;

        public static RoadTileDefinition Resolve(int mask)
        {
            if (!Tiles.TryGetValue(mask, out var definition))
                throw new ArgumentOutOfRangeException(nameof(mask), "Road mask must be in the range [0, 15].");
            return definition;
        }
    }
}
