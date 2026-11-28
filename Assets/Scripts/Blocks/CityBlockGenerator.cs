using System;
using System.Collections.Generic;
using CityGeneration.Core;

namespace CityGeneration.Blocks
{
    /// <summary>
    /// Finds connected city blocks, marks road-facing development plots and
    /// classifies every remaining non-road cell as a courtyard.
    /// </summary>
    public sealed class CityBlockGenerator : ICityGenerationStage
    {
        public void Execute(CityData data, CityParameters parameters, Random random)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            data.Blocks.Clear();
            ResetNonRoadCells(data);
            FindBlocks(data);
            ClassifyCells(data);
        }

        private static void ResetNonRoadCells(CityData data)
        {
            var centerX = (data.Width - 1) * 0.5f;
            var centerY = (data.Height - 1) * 0.5f;
            var halfWidth = Math.Max(1f, centerX);
            var halfHeight = Math.Max(1f, centerY);

            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                var cell = data.Cells[x, y];
                cell.Facing = RoadDirection.None;
                cell.BlockId = -1;

                var normalizedX = (x - centerX) / halfWidth;
                var normalizedY = (y - centerY) / halfHeight;
                cell.DistanceToCenter = (float)Math.Sqrt(
                    (normalizedX * normalizedX + normalizedY * normalizedY) * 0.5f);

                if (cell.Type != CellType.Road)
                    cell.Type = CellType.Courtyard;
            }
        }

        private static void FindBlocks(CityData data)
        {
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                if (data.Cells[x, y].Type != CellType.Road && data.Cells[x, y].BlockId < 0)
                    FloodFillBlock(data, x, y);
            }
        }

        private static void FloodFillBlock(CityData data, int startX, int startY)
        {
            var block = new CityBlock(data.Blocks.Count, startX, startY);
            data.Blocks.Add(block);

            var queue = new Queue<int>();
            data.Cells[startX, startY].BlockId = block.Id;
            queue.Enqueue(Index(data, startX, startY));

            while (queue.Count > 0)
            {
                var index = queue.Dequeue();
                var x = index / data.Height;
                var y = index % data.Height;
                block.Include(x, y);

                TryEnqueue(data, block.Id, x, y + 1, queue);
                TryEnqueue(data, block.Id, x + 1, y, queue);
                TryEnqueue(data, block.Id, x, y - 1, queue);
                TryEnqueue(data, block.Id, x - 1, y, queue);
            }
        }

        private static void TryEnqueue(CityData data, int blockId, int x, int y, Queue<int> queue)
        {
            if (!data.IsInside(x, y))
                return;
            var cell = data.Cells[x, y];
            if (cell.Type == CellType.Road || cell.BlockId >= 0)
                return;

            cell.BlockId = blockId;
            queue.Enqueue(Index(data, x, y));
        }

        private static void ClassifyCells(CityData data)
        {
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                var cell = data.Cells[x, y];
                if (cell.Type == CellType.Road)
                    continue;

                if (TryGetRoadDirection(data, x, y, out var direction))
                {
                    cell.Type = CellType.Plot;
                    cell.Facing = direction;
                }
            }
        }

        private static bool TryGetRoadDirection(CityData data, int x, int y, out RoadDirection direction)
        {
            // Fixed priority keeps corner plots deterministic when two roads are adjacent.
            if (IsRoad(data, x, y + 1))
            {
                direction = RoadDirection.North;
                return true;
            }
            if (IsRoad(data, x + 1, y))
            {
                direction = RoadDirection.East;
                return true;
            }
            if (IsRoad(data, x, y - 1))
            {
                direction = RoadDirection.South;
                return true;
            }
            if (IsRoad(data, x - 1, y))
            {
                direction = RoadDirection.West;
                return true;
            }

            direction = RoadDirection.None;
            return false;
        }

        private static bool IsRoad(CityData data, int x, int y)
        {
            return data.IsInside(x, y) && data.Cells[x, y].Type == CellType.Road;
        }

        private static int Index(CityData data, int x, int y)
        {
            return x * data.Height + y;
        }
    }
}
