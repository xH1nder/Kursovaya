using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityGeneration.Core
{
    [DisallowMultipleComponent]
    public sealed class CityGenerator : MonoBehaviour
    {
        public const float GroundPadding = 4f;
        private const float UnityPlaneSize = 10f;

        [SerializeField] private CityParameters parameters;
        [Header("Scene")]
        [SerializeField] private Transform ground;
        [Header("Debug visualization")]
        [SerializeField] private bool showCellGizmos;
        [SerializeField, Range(0.5f, 0.95f)] private float gizmoCellSize = 0.82f;

        private readonly List<ICityGenerationStage> generationStages = new()
        {
            new CityGeneration.Roads.RoadNetworkGenerator(),
            new CityGeneration.Blocks.CityBlockGenerator(),
            new CityGeneration.Buildings.CityBuildingGenerator()
        };

        public CityData CurrentData { get; private set; }
        public Transform GeneratedCity { get; private set; }
        public CityParameters Parameters { get => parameters; set => parameters = value; }
        public Transform Ground { get => ground; set => ground = value; }
        public bool ShowCellGizmos { get => showCellGizmos; set => showCellGizmos = value; }
        public int LastStaticBatchedRenderers { get; private set; }

        [ContextMenu("Generate")]
        public CityData Generate()
        {
            if (parameters == null)
                throw new InvalidOperationException("Assign CityParameters before generating a city.");
            parameters.Validate();

            Clear();
            CurrentData = new CityData(parameters.Seed, parameters.Width, parameters.Height);
            ResizeGround(CurrentData);

            var generatedObject = new GameObject("GeneratedCity");
            GeneratedCity = generatedObject.transform;
            GeneratedCity.SetParent(transform, false);

            // All current and future stages share this single deterministic Random instance.
            var random = new System.Random(parameters.Seed);
            foreach (var stage in generationStages)
                stage.Execute(CurrentData, parameters, random);

            var roadCount = CityGeneration.Roads.RoadTilePlacer.Place(
                CurrentData, parameters, random, GeneratedCity);
            var buildingCount = CityGeneration.Buildings.BuildingPlacer.Place(
                CurrentData, parameters, random, GeneratedCity);
            var propCount = CityGeneration.Props.PropPlacer.Place(
                CurrentData, parameters, random, GeneratedCity);
            LastStaticBatchedRenderers = CityGeneration.Optimization.CityOptimizer.ApplyStaticBatching(
                GeneratedCity, parameters.EnableStaticBatching);
            Debug.Log($"[CityGenerator] Created city: {parameters.Width} x {parameters.Height}, seed {parameters.Seed}, stages {generationStages.Count}, road tiles {roadCount}, blocks {CurrentData.Blocks.Count}, buildings {buildingCount}, city objects {propCount}, static-batched renderers {LastStaticBatchedRenderers}.");
            return CurrentData;
        }

        public void ResizeGround(CityData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (ground == null)
                return;

            var cellSize = CityGeneration.Roads.RoadTilePlacer.CellSize;
            ground.localScale = new Vector3(
                (data.Width + GroundPadding) * cellSize / UnityPlaneSize,
                ground.localScale.y,
                (data.Height + GroundPadding) * cellSize / UnityPlaneSize);
        }

        [ContextMenu("Clear")]
        public void Clear()
        {
            CurrentData = null;

            // The reference is not serialized, so also find roots left by a saved scene.
            for (var index = transform.childCount - 1; index >= 0; index--)
            {
                var child = transform.GetChild(index);
                if (child != GeneratedCity && child.name != "GeneratedCity")
                    continue;

                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }

            GeneratedCity = null;
        }

        private void OnDrawGizmos()
        {
            if (!showCellGizmos || CurrentData == null)
                return;

            var center = new Vector3((CurrentData.Width - 1) * 0.5f, 0f,
                (CurrentData.Height - 1) * 0.5f);
            var cellSize = CityGeneration.Roads.RoadTilePlacer.CellSize;
            var cubeSize = new Vector3(gizmoCellSize * cellSize, 0.035f, gizmoCellSize * cellSize);

            for (var x = 0; x < CurrentData.Width; x++)
            for (var y = 0; y < CurrentData.Height; y++)
            {
                var cell = CurrentData.Cells[x, y];
                var position = (new Vector3(x, 0f, y) - center) * cellSize;
                Gizmos.color = GetCellColor(cell.Type);
                Gizmos.DrawCube(position + Vector3.up * 0.07f, cubeSize);

                if (cell.Type != CellType.Plot || cell.Facing == RoadDirection.None)
                    continue;

                var direction = GetDirection(cell.Facing);
                Gizmos.color = Color.white;
                Gizmos.DrawLine(position + Vector3.up * 0.12f,
                    position + direction * 0.32f + Vector3.up * 0.12f);
            }
        }

        private static Color GetCellColor(CellType type)
        {
            switch (type)
            {
                case CellType.Road:
                    return new Color(0.24f, 0.28f, 0.34f, 0.9f);
                case CellType.Plot:
                    return new Color(1f, 0.62f, 0.12f, 0.9f);
                case CellType.Courtyard:
                    return new Color(0.20f, 0.65f, 0.32f, 0.85f);
                case CellType.Building:
                    return new Color(0.85f, 0.25f, 0.20f, 0.9f);
                case CellType.Park:
                    return new Color(0.10f, 0.48f, 0.20f, 0.85f);
                default:
                    return new Color(0.5f, 0.5f, 0.5f, 0.75f);
            }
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
                    return Vector3.zero;
            }
        }
    }
}
