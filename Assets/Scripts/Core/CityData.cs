using System;
using System.Collections.Generic;

namespace CityGeneration.Core
{
    /// <summary>
    /// The complete generated city as data, before any scene objects are created.
    /// </summary>
    public sealed class CityData
    {
        public int Seed { get; }
        public int Width { get; }
        public int Height { get; }
        public CityCell[,] Cells { get; }
        public List<CityBlock> Blocks { get; } = new();

        public CityData(int seed, int width, int height)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Width must be positive.");
            if (height <= 0)
                throw new ArgumentOutOfRangeException(nameof(height), "Height must be positive.");

            Seed = seed;
            Width = width;
            Height = height;
            Cells = new CityCell[width, height];

            for (var x = 0; x < width; x++)
            for (var y = 0; y < height; y++)
                Cells[x, y] = new CityCell();
        }

        public bool IsInside(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        public CityCell GetCell(int x, int y)
        {
            EnsureInside(x, y);
            return Cells[x, y];
        }

        public void SetCellType(int x, int y, CellType type)
        {
            EnsureInside(x, y);
            Cells[x, y].Type = type;
        }

        public bool ContentEquals(CityData other)
        {
            if (other == null || Seed != other.Seed || Width != other.Width || Height != other.Height)
                return false;

            for (var x = 0; x < Width; x++)
            for (var y = 0; y < Height; y++)
            {
                var left = Cells[x, y];
                var right = other.Cells[x, y];
                if (left.Type != right.Type ||
                    left.Facing != right.Facing ||
                    left.RoadMask != right.RoadMask ||
                    left.District != right.District ||
                    left.BlockId != right.BlockId ||
                    left.BuildingPrefabIndex != right.BuildingPrefabIndex ||
                    !left.DistanceToCenter.Equals(right.DistanceToCenter))
                    return false;
            }

            if (Blocks.Count != other.Blocks.Count)
                return false;
            for (var index = 0; index < Blocks.Count; index++)
            {
                if (!Blocks[index].ContentEquals(other.Blocks[index]))
                    return false;
            }

            return true;
        }

        private void EnsureInside(int x, int y)
        {
            if (!IsInside(x, y))
                throw new ArgumentOutOfRangeException($"Cell ({x}, {y}) is outside {Width} x {Height}.");
        }
    }
}
