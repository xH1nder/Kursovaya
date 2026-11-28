using System;
using System.Collections.Generic;
using System.IO;
using CityGeneration.Core;
using CityGeneration.Roads;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace CityGeneration.Editor
{
    public static class Stage3Setup
    {
        private const string ScenePath = "Assets/Scenes/Stage3_Blocks.unity";
        private const string CompletionKey = "CityGeneration.Stage3Setup.Completed.v3";

        [MenuItem("Coursework/Stage 3/Build Blocks And Run Tests")]
        public static void Build()
        {
            try
            {
                WriteStatus("running", "Building city blocks and development plots.");
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                EditorSceneManager.OpenScene(Stage2SetupScene.Path, OpenSceneMode.Single);
                var parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
                if (parameters == null)
                    throw new InvalidOperationException("CityParameters_Default was not found.");

                var generator = UnityEngine.Object.FindFirstObjectByType<CityGenerator>();
                if (generator == null)
                    generator = new GameObject("City Generator").AddComponent<CityGenerator>();
                generator.Parameters = parameters;
                generator.ShowCellGizmos = true;
                var data = generator.Generate();
                ValidateData(data);
                CountRoles(data, out var roadCount, out var plotCount, out var courtyardCount);

                EditorUtility.SetDirty(generator);
                EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
                EditorSceneManager.SaveScene(generator.gameObject.scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();
                ConfigureSceneView(generator, parameters);
                RenderDebugMap(data);

                EditorPrefs.SetBool(CompletionKey, true);
                WriteStatus("running", $"Roads {roadCount}, plots {plotCount}, courtyards {courtyardCount}, blocks {data.Blocks.Count}. Running EditMode tests.");
                RunEditModeTests(roadCount, plotCount, courtyardCount, data.Blocks.Count);
            }
            catch (Exception exception)
            {
                WriteStatus("error", exception.ToString());
                Debug.LogError($"[Stage 3] {exception}");
                throw;
            }
        }

        [MenuItem("Coursework/Stage 3/Reset Auto Run Flag")]
        private static void ResetAutoRunFlag()
        {
            EditorPrefs.DeleteKey(CompletionKey);
        }

        private static void ValidateData(CityData data)
        {
            if (!RoadNetworkGenerator.IsConnected(data))
                throw new InvalidOperationException("The generated road network is disconnected.");

            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                var cell = data.Cells[x, y];
                if (cell.Type == CellType.Road)
                {
                    if (cell.BlockId >= 0 || cell.Facing != RoadDirection.None)
                        throw new InvalidOperationException($"Invalid road metadata at ({x}, {y}).");
                    continue;
                }

                if (cell.Type != CellType.Plot && cell.Type != CellType.Courtyard)
                    throw new InvalidOperationException($"Unexpected cell role at ({x}, {y}): {cell.Type}.");
                if (cell.BlockId < 0 || cell.BlockId >= data.Blocks.Count)
                    throw new InvalidOperationException($"Invalid block ID at ({x}, {y}).");
                if (cell.Type == CellType.Plot && cell.Facing == RoadDirection.None)
                    throw new InvalidOperationException($"Plot has no road direction at ({x}, {y}).");
                if (cell.Type == CellType.Courtyard && cell.Facing != RoadDirection.None)
                    throw new InvalidOperationException($"Courtyard has a road direction at ({x}, {y}).");
            }
        }

        private static void ConfigureSceneView(CityGenerator generator, CityParameters parameters)
        {
            Selection.activeGameObject = generator.gameObject;
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
                return;
            sceneView.orthographic = true;
            sceneView.rotation = Quaternion.Euler(90f, 0f, 0f);
            sceneView.pivot = Vector3.zero;
            sceneView.size = Mathf.Max(parameters.Width, parameters.Height) * 0.62f;
            sceneView.Repaint();
            SceneView.RepaintAll();
        }

        private static void RenderDebugMap(CityData data)
        {
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (camera == null)
                throw new InvalidOperationException("No camera found for the Stage 3 debug map.");

            var captureRoot = new GameObject("Debug Map Capture (temporary)");
            var materials = CreateDebugMaterials();
            var directionMaterial = CreateMaterial(new Color(1f, 0.96f, 0.80f));
            materials.Add(CellType.Empty, CreateMaterial(new Color(0.48f, 0.50f, 0.52f)));
            var renderTexture = new RenderTexture(1800, 1800, 24, RenderTextureFormat.ARGB32);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;

            try
            {
                var center = new Vector3((data.Width - 1) * 0.5f, 0f, (data.Height - 1) * 0.5f);
                for (var x = 0; x < data.Width; x++)
                for (var y = 0; y < data.Height; y++)
                {
                    var cell = data.Cells[x, y];
                    var position = (new Vector3(x, 0f, y) - center) * RoadTilePlacer.CellSize;
                    var material = materials.TryGetValue(cell.Type, out var selected)
                        ? selected
                        : materials[CellType.Empty];
                    CreateDebugCube(captureRoot.transform, $"Cell ({x}, {y}) - {cell.Type}",
                        position + Vector3.up * 0.07f, new Vector3(0.82f, 0.035f, 0.82f), material);

                    if (cell.Type != CellType.Plot)
                        continue;
                    var direction = GetDirection(cell.Facing);
                    var scale = cell.Facing == RoadDirection.North || cell.Facing == RoadDirection.South
                        ? new Vector3(0.045f, 0.025f, 0.30f)
                        : new Vector3(0.30f, 0.025f, 0.045f);
                    CreateDebugCube(captureRoot.transform, $"Facing {cell.Facing}",
                        position + direction * 0.22f + Vector3.up * 0.12f, scale, directionMaterial);
                }

                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                camera.Render();
                var image = new Texture2D(1800, 1800, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1800, 1800), 0, 0);
                image.Apply();
                var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Мусор", "Скрины"));
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, "Этап 3 - Отладочная карта клеток.png"), image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(captureRoot);
                foreach (var material in materials.Values)
                    UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(directionMaterial);
            }
        }

        private static Dictionary<CellType, Material> CreateDebugMaterials()
        {
            return new Dictionary<CellType, Material>
            {
                [CellType.Road] = CreateMaterial(new Color(0.24f, 0.28f, 0.34f)),
                [CellType.Plot] = CreateMaterial(new Color(1f, 0.62f, 0.12f)),
                [CellType.Courtyard] = CreateMaterial(new Color(0.20f, 0.65f, 0.32f)),
                [CellType.Building] = CreateMaterial(new Color(0.85f, 0.25f, 0.20f)),
                [CellType.Park] = CreateMaterial(new Color(0.10f, 0.48f, 0.20f))
            };
        }

        private static Material CreateMaterial(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.05f);
            return material;
        }

        private static void CreateDebugCube(Transform parent, string name, Vector3 position,
            Vector3 scale, Material material)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = scale;
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;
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

        private static void CountRoles(CityData data, out int roads, out int plots, out int courtyards)
        {
            roads = plots = courtyards = 0;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                switch (data.Cells[x, y].Type)
                {
                    case CellType.Road:
                        roads++;
                        break;
                    case CellType.Plot:
                        plots++;
                        break;
                    case CellType.Courtyard:
                        courtyards++;
                        break;
                }
            }
        }

        private static void RunEditModeTests(int roads, int plots, int courtyards, int blocks)
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Stage3TestCallbacks(roads, plots, courtyards, blocks));
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode })
            {
                runSynchronously = true
            });
        }

        private static void WriteStatus(string state, string message)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/Stage3Setup.status.json", JsonUtility.ToJson(new SetupStatus
            {
                state = state,
                message = message,
                utcTime = DateTime.UtcNow.ToString("O")
            }, true));
        }

        private sealed class Stage3TestCallbacks : ICallbacks
        {
            private readonly int roads;
            private readonly int plots;
            private readonly int courtyards;
            private readonly int blocks;

            public Stage3TestCallbacks(int roads, int plots, int courtyards, int blocks)
            {
                this.roads = roads;
                this.plots = plots;
                this.courtyards = courtyards;
                this.blocks = blocks;
            }

            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                var message = $"Roads {roads}, plots {plots}, courtyards {courtyards}, blocks {blocks}. " +
                              $"EditMode tests: passed {result.PassCount}, failed {result.FailCount}, skipped {result.SkipCount}.";
                WriteStatus(result.FailCount == 0 ? "done" : "error", message);
                Debug.Log($"[Stage 3] {message}");
            }
        }

        [Serializable]
        private sealed class SetupStatus
        {
            public string state;
            public string message;
            public string utcTime;
        }
    }

    internal static class Stage2SetupScene
    {
        public const string Path = "Assets/Scenes/Stage2_Roads.unity";
    }

    [InitializeOnLoad]
    public static class Stage3SetupAutoRun
    {
        static Stage3SetupAutoRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorPrefs.GetBool("CityGeneration.Stage3Setup.Completed.v3", false))
                    return;
                Stage3Setup.Build();
            };
        }
    }
}
