using System;

namespace CityGeneration.Core
{
    /// <summary>
    /// A connected group of non-road cells. Bounds remain useful for irregular blocks
    /// created when optional road fragments are removed.
    /// </summary>
    public sealed class CityBlock
    {
        public int Id { get; }
        public int MinX { get; private set; }
        public int MinY { get; private set; }
        public int MaxX { get; private set; }
        public int MaxY { get; private set; }
        public int CellCount { get; private set; }
        public int Width => MaxX - MinX + 1;
        public int Height => MaxY - MinY + 1;

        public CityBlock(int id, int startX, int startY)
        {
            Id = id;
            MinX = startX;
            MinY = startY;
            MaxX = startX;
            MaxY = startY;
        }

        public void Include(int x, int y)
        {
            MinX = Math.Min(MinX, x);
            MinY = Math.Min(MinY, y);
            MaxX = Math.Max(MaxX, x);
            MaxY = Math.Max(MaxY, y);
            CellCount++;
        }

        public bool Contains(int x, int y)
        {
            return x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;
        }

        public bool ContentEquals(CityBlock other)
        {
            return other != null && Id == other.Id && MinX == other.MinX && MinY == other.MinY &&
                   MaxX == other.MaxX && MaxY == other.MaxY && CellCount == other.CellCount;
        }
    }
}
