using System;
using System.Collections.Generic;
using CityGeneration.Core;

namespace CityGeneration.Roads
{
    /// <summary>
    /// Builds a jittered road grid, removes short street fragments and restores
    /// a fragment whenever a breadth-first search detects a disconnected network.
    /// </summary>
    public sealed class RoadNetworkGenerator : ICityGenerationStage
    {
        public void Execute(CityData data, CityParameters parameters, Random random)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            ClearPreviousRoads(data);
            var verticalStreets = CreateStreetCoordinates(data.Width, parameters.BlockSize, random);
            var horizontalStreets = CreateStreetCoordinates(data.Height, parameters.BlockSize, random);

            foreach (var x in verticalStreets)
            for (var y = 0; y < data.Height; y++)
                data.SetCellType(x, y, CellType.Road);

            foreach (var y in horizontalStreets)
            for (var x = 0; x < data.Width; x++)
                data.SetCellType(x, y, CellType.Road);

            RemoveRandomFragments(data, verticalStreets, horizontalStreets,
                parameters.RoadSkipChance, random);
            UpdateRoadMasks(data);
        }

        public static int GetRoadMask(CityData data, int x, int y)
        {
            if (!data.IsInside(x, y) || data.Cells[x, y].Type != CellType.Road)
                return 0;

            var mask = 0;
            if (IsRoad(data, x, y + 1)) mask |= 1;
            if (IsRoad(data, x + 1, y)) mask |= 2;
            if (IsRoad(data, x, y - 1)) mask |= 4;
            if (IsRoad(data, x - 1, y)) mask |= 8;
            return mask;
        }

        public static bool IsConnected(CityData data)
        {
            var firstRoad = FindFirstRoad(data);
            if (firstRoad < 0)
                return true;

            var visited = FloodFill(data, firstRoad);
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                if (data.Cells[x, y].Type == CellType.Road && !visited[Index(data, x, y)])
                    return false;
            }
            return true;
        }

        private static List<int> CreateStreetCoordinates(int length, int blockSize, Random random)
        {
            var coordinates = new List<int>();
            var offset = Math.Min(blockSize / 2, length - 1);
            for (var coordinate = offset; coordinate < length; coordinate += blockSize)
                coordinates.Add(coordinate);

            if (coordinates.Count == 0)
                coordinates.Add(length / 2);

            // Shift entire streets, not individual cells, so junctions remain rectangular.
            for (var index = 0; index < coordinates.Count; index++)
            {
                var minimum = index == 0 ? 0 : coordinates[index - 1] + 1;
                var maximum = index == coordinates.Count - 1
                    ? length - 1
                    : coordinates[index + 1] - 1;
                var shifted = coordinates[index] + random.Next(-1, 2);
                coordinates[index] = Math.Clamp(shifted, minimum, maximum);
            }

            return coordinates;
        }

        private static void RemoveRandomFragments(CityData data, IReadOnlyList<int> verticalStreets,
            IReadOnlyList<int> horizontalStreets, float skipChance, Random random)
        {
            foreach (var x in verticalStreets)
                RemoveFragmentsOnStreet(data, x, horizontalStreets, true, skipChance, random);
            foreach (var y in horizontalStreets)
                RemoveFragmentsOnStreet(data, y, verticalStreets, false, skipChance, random);
        }

        private static void RemoveFragmentsOnStreet(CityData data, int fixedCoordinate,
            IReadOnlyList<int> intersections, bool vertical, float skipChance, Random random)
        {
            for (var intersection = 0; intersection < intersections.Count - 1; intersection++)
            {
                var start = intersections[intersection] + 1;
                var end = intersections[intersection + 1] - 1;
                var internalLength = end - start + 1;
                if (internalLength <= 0 || random.NextDouble() >= skipChance)
                    continue;

                var fragmentLength = random.Next(1, Math.Min(3, internalLength) + 1);
                var fragmentStart = random.Next(start, end - fragmentLength + 2);
                var fragment = new List<int>(fragmentLength);
                for (var offset = 0; offset < fragmentLength; offset++)
                {
                    var x = vertical ? fixedCoordinate : fragmentStart + offset;
                    var y = vertical ? fragmentStart + offset : fixedCoordinate;
                    if (data.Cells[x, y].Type == CellType.Road)
                        fragment.Add(Index(data, x, y));
                }

                foreach (var index in fragment)
                    data.Cells[index / data.Height, index % data.Height].Type = CellType.Empty;

                // Restoring the candidate fragment is safer than deleting a whole component.
                if (!IsConnected(data))
                {
                    foreach (var index in fragment)
                        data.Cells[index / data.Height, index % data.Height].Type = CellType.Road;
                }
            }
        }

        private static bool[] FloodFill(CityData data, int start)
        {
            var visited = new bool[data.Width * data.Height];
            var queue = new Queue<int>();
            queue.Enqueue(start);
            visited[start] = true;

            while (queue.Count > 0)
            {
                var index = queue.Dequeue();
                var x = index / data.Height;
                var y = index % data.Height;
                TryEnqueue(data, x, y + 1, visited, queue);
                TryEnqueue(data, x + 1, y, visited, queue);
                TryEnqueue(data, x, y - 1, visited, queue);
                TryEnqueue(data, x - 1, y, visited, queue);
            }
            return visited;
        }

        private static void TryEnqueue(CityData data, int x, int y, bool[] visited, Queue<int> queue)
        {
            if (!IsRoad(data, x, y))
                return;
            var index = Index(data, x, y);
            if (visited[index])
                return;
            visited[index] = true;
            queue.Enqueue(index);
        }

        private static int FindFirstRoad(CityData data)
        {
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                if (data.Cells[x, y].Type == CellType.Road)
                    return Index(data, x, y);
            }
            return -1;
        }

        private static void UpdateRoadMasks(CityData data)
        {
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
                data.Cells[x, y].RoadMask = GetRoadMask(data, x, y);
        }

        private static void ClearPreviousRoads(CityData data)
        {
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                if (data.Cells[x, y].Type == CellType.Road)
                    data.Cells[x, y].Type = CellType.Empty;
                data.Cells[x, y].RoadMask = 0;
            }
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
