using System;
using CityGeneration.Core;
using UnityEngine;

namespace CityGeneration.Buildings
{
    /// <summary>
    /// Selects which road-facing plots are developed. No scene objects are created here.
    /// </summary>
    public sealed class CityBuildingGenerator : ICityGenerationStage
    {
        private const float NoiseScale = 0.18f;
        private const float ParkNoiseThreshold = 0.28f;
        private const float CommercialRadius = 0.55f;

        public void Execute(CityData data, CityParameters parameters, System.Random random)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            var noiseOffset = Math.Abs((long)data.Seed) % 10000;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                var cell = data.Cells[x, y];
                if (cell.Type == CellType.Road || cell.Facing == RoadDirection.None)
                    continue;

                // Buildings and parks retain Facing, so a repeated run can restore the plot.
                cell.Type = CellType.Plot;
                cell.District = DistrictType.None;
                cell.BuildingPrefabIndex = -1;

                var noise = Mathf.PerlinNoise((x + noiseOffset) * NoiseScale,
                    (y + noiseOffset * 0.37f) * NoiseScale);
                if (random.NextDouble() >= parameters.BuildingDensity)
                {
                    cell.Type = noise < ParkNoiseThreshold ? CellType.Park : CellType.Plot;
                    continue;
                }

                cell.Type = CellType.Building;
                cell.District = cell.DistanceToCenter <= CommercialRadius
                    ? DistrictType.Commercial
                    : DistrictType.Suburban;
            }
        }
    }
}
