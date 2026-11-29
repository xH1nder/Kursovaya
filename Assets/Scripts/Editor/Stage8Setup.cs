using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using CityGeneration.Core;
using CityGeneration.UI;
using CityGeneration.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace CityGeneration.Editor
{
    public static class Stage8Setup
    {
        public const string ScenePath = "Assets/Scenes/Stage8_Validation.unity";
        public const string CompletionKey = "CityGeneration.Stage8Setup.Completed.v1";
        private const string BenchmarkResourcePath = "Assets/Resources/Stage8/CityParameters_Benchmark.asset";
        private const string PerformanceDirectory = "Docs/Stage8";
        private const string PerformanceTestName =
            "CityGeneration.Tests.Stage8PerformanceTests.MeasureGenerationAndFpsForFourSizes";

        [MenuItem("Coursework/Stage 8/Build Validation And Run Tests")]
        public static void Build()
        {
            try
            {
                WriteStatus("running", "Building the validation scene and measuring four city sizes.");
                AssetDatabase.Refresh();
                if (SceneManager.GetActiveScene().path != Stage7Setup.ScenePath)
                    EditorSceneManager.OpenScene(Stage7Setup.ScenePath, OpenSceneMode.Single);

                var generator = UnityEngine.Object.FindFirstObjectByType<CityGenerator>();
                var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
                var panel = UnityEngine.Object.FindFirstObjectByType<CityRuntimePanel>();
                var orbitCamera = camera == null ? null : camera.GetComponent<CityOrbitCamera>();
                if (generator == null || camera == null || panel == null || orbitCamera == null)
                    throw new InvalidOperationException("Stage 7 generator, camera, orbit camera and runtime panel are required.");

                var small = LoadPreset(Stage6Setup.SmallPresetPath);
                var medium = LoadPreset(Stage6Setup.MediumPresetPath);
                var large = LoadPreset(Stage6Setup.LargePresetPath);
                var presets = new[] { small, medium, large };
                PrepareBenchmarkParameters(large);

                var benchmarkSizes = new[]
                {
                    small,
                    medium,
                    large,
                    CreateExtraLargePreset(large)
                };
                var results = MeasureGeneration(generator, orbitCamera, benchmarkSizes);
                WriteGenerationResults(results);
                UnityEngine.Object.DestroyImmediate(benchmarkSizes[3]);

                var defaultParameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
                if (defaultParameters == null)
                    throw new InvalidOperationException("CityParameters_Default was not found.");
                generator.Parameters = defaultParameters;
                var data = generator.Generate();
                orbitCamera.FrameCity(data);
                panel.Configure(generator, presets, camera);
                panel.BuildInterface();
                panel.SetStatus($"Этап 8: {data.Width} × {data.Height}  |  Seed {data.Seed}\n" +
                                "73 EditMode-теста и PlayMode-замер 16 / 32 / 64 / 96");

                EditorUtility.SetDirty(generator);
                EditorUtility.SetDirty(panel);
                EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
                EditorSceneManager.SaveScene(generator.gameObject.scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();

                EditorPrefs.SetBool(CompletionKey, true);
                WriteStatus("running", "Validation scene is ready. Running EditMode tests.");
                RunEditModeTests();
            }
            catch (Exception exception)
            {
                WriteStatus("error", exception.ToString());
                Debug.LogError($"[Stage 8] {exception}");
                throw;
            }
        }

        [MenuItem("Coursework/Stage 8/Run PlayMode Performance Test")]
        public static void RunPlayModeTests()
        {
            WriteStatus("running", "Running the PlayMode benchmark: 60 warm-up and 180 measured frames per city.");
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Stage8TestCallbacks(TestMode.PlayMode));
            api.Execute(new ExecutionSettings(new Filter
            {
                testMode = TestMode.PlayMode,
                testNames = new[] { PerformanceTestName }
            }));
        }

        [MenuItem("Coursework/Stage 8/Open Test Runner _F10")]
        public static void OpenTestRunner()
        {
            UnityEditor.TestTools.TestRunner.TestRunnerWindow.ShowWindow();
        }

        [MenuItem("Coursework/Stage 8/Open Validation Scene _F8")]
        public static void OpenValidationScene()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Coursework/Stage 8/Refresh Camera And Interface _F7")]
        public static void RefreshCameraAndInterface()
        {
            if (SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var camera = UnityEngine.Object.FindFirstObjectByType<CityOrbitCamera>();
            var panel = UnityEngine.Object.FindFirstObjectByType<CityRuntimePanel>();
            if (camera == null || panel == null)
                throw new InvalidOperationException("Stage 8 camera and runtime panel are required.");

            var serializedCamera = new SerializedObject(camera);
            serializedCamera.FindProperty("orbitSensitivity").floatValue = 0.35f;
            serializedCamera.FindProperty("zoomSensitivity").floatValue = 1.5f;
            serializedCamera.FindProperty("freeLookSensitivity").floatValue = 0.35f;
            serializedCamera.FindProperty("freeMoveSpeed").floatValue = 12f;
            serializedCamera.ApplyModifiedPropertiesWithoutUndo();
            panel.RebuildInterface();
            panel.SetStatus("Этап 8: генерация и производительность проверены\n" +
                            "Пробел — свободная камера  |  F1 — интерфейс");
            EditorUtility.SetDirty(camera);
            EditorUtility.SetDirty(panel);
            EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
            EditorSceneManager.SaveScene(camera.gameObject.scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Stage 8] Camera settings and runtime interface refreshed without running benchmarks.");
        }

        [MenuItem("Coursework/Stage 8/Reset Auto Run Flag")]
        private static void ResetAutoRunFlag()
        {
            EditorPrefs.DeleteKey(CompletionKey);
        }

        private static CityParameters LoadPreset(string path)
        {
            var preset = AssetDatabase.LoadAssetAtPath<CityParameters>(path);
            if (preset == null)
                throw new InvalidOperationException($"Preset was not found: {path}");
            preset.Validate();
            return preset;
        }

        private static CityParameters CreateExtraLargePreset(CityParameters large)
        {
            var preset = UnityEngine.Object.Instantiate(large);
            preset.name = "CityParameters_ExtraLarge_96";
            preset.Width = 96;
            preset.Height = 96;
            preset.Validate();
            return preset;
        }

        private static void PrepareBenchmarkParameters(CityParameters large)
        {
            Directory.CreateDirectory("Assets/Resources/Stage8");
            AssetDatabase.Refresh();
            if (!File.Exists(BenchmarkResourcePath) &&
                !AssetDatabase.CopyAsset(Stage6Setup.LargePresetPath, BenchmarkResourcePath))
                throw new InvalidOperationException("Could not create the Stage 8 benchmark parameter resource.");
            var benchmark = AssetDatabase.LoadAssetAtPath<CityParameters>(BenchmarkResourcePath);
            if (benchmark == null)
                throw new InvalidOperationException("Could not load the Stage 8 benchmark parameter resource.");
            benchmark.Seed = large.Seed;
            benchmark.EnableStaticBatching = true;
            benchmark.Validate();
            EditorUtility.SetDirty(benchmark);
            AssetDatabase.SaveAssets();
        }

        private static List<GenerationResult> MeasureGeneration(CityGenerator generator,
            CityOrbitCamera camera, CityParameters[] presets)
        {
            var results = new List<GenerationResult>();
            foreach (var preset in presets)
            {
                generator.Parameters = preset;
                generator.Generate();
                var stopwatch = Stopwatch.StartNew();
                var data = generator.Generate();
                stopwatch.Stop();
                camera.FrameCity(data);
                results.Add(new GenerationResult
                {
                    preset = preset.name,
                    width = data.Width,
                    height = data.Height,
                    seed = data.Seed,
                    generationMilliseconds = stopwatch.Elapsed.TotalMilliseconds,
                    roadCells = CountCells(data, CellType.Road),
                    buildingCells = CountCells(data, CellType.Building),
                    sceneObjects = generator.GeneratedCity.GetComponentsInChildren<Transform>(false).Length - 1,
                    meshRenderers = generator.GeneratedCity.GetComponentsInChildren<MeshRenderer>(false).Length,
                    staticBatchedRenderers = generator.LastStaticBatchedRenderers
                });
                Capture(camera.GetComponent<Camera>(), $"Этап 8 - Город {data.Width}x{data.Height}.png");
                Debug.Log($"[Stage 8] Editor generation {data.Width} x {data.Height}: " +
                          $"{stopwatch.Elapsed.TotalMilliseconds:0.000} ms.");
            }
            return results;
        }

        private static void WriteGenerationResults(List<GenerationResult> results)
        {
            Directory.CreateDirectory(PerformanceDirectory);
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Preset;Width;Height;Seed;GenerationMs;RoadCells;BuildingCells;SceneObjects;MeshRenderers;StaticBatchedRenderers");
            foreach (var result in results)
            {
                csv.AppendLine(string.Join(";", result.preset,
                    result.width.ToString(CultureInfo.InvariantCulture),
                    result.height.ToString(CultureInfo.InvariantCulture),
                    result.seed.ToString(CultureInfo.InvariantCulture),
                    result.generationMilliseconds.ToString("0.000", CultureInfo.InvariantCulture),
                    result.roadCells.ToString(CultureInfo.InvariantCulture),
                    result.buildingCells.ToString(CultureInfo.InvariantCulture),
                    result.sceneObjects.ToString(CultureInfo.InvariantCulture),
                    result.meshRenderers.ToString(CultureInfo.InvariantCulture),
                    result.staticBatchedRenderers.ToString(CultureInfo.InvariantCulture)));
            }
            File.WriteAllText(Path.Combine(PerformanceDirectory, "GenerationPerformance.csv"), csv.ToString());
            File.WriteAllText(Path.Combine(PerformanceDirectory, "GenerationPerformance.json"),
                JsonUtility.ToJson(new GenerationResults { results = results.ToArray() }, true));
        }

        private static int CountCells(CityData data, CellType type)
        {
            var count = 0;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
                if (data.Cells[x, y].Type == type)
                    count++;
            return count;
        }

        private static void Capture(Camera camera, string fileName)
        {
            const int width = 1400;
            const int height = 1000;
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                camera.Render();
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..",
                    "Мусор", "Скрины"));
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, fileName), image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }

        private static void RunEditModeTests()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Stage8TestCallbacks(TestMode.EditMode));
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode })
            {
                runSynchronously = true
            });
        }

        private static void WriteStatus(string state, string message)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/Stage8Setup.status.json", JsonUtility.ToJson(new SetupStatus
            {
                state = state,
                message = message,
                utcTime = DateTime.UtcNow.ToString("O")
            }, true));
        }

        private sealed class Stage8TestCallbacks : ICallbacks
        {
            private readonly TestMode mode;

            public Stage8TestCallbacks(TestMode mode)
            {
                this.mode = mode;
            }

            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (result.FailCount > 0)
                    Debug.LogError($"[Stage 8 test] {result.FullName}: {result.Message}");
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                Directory.CreateDirectory(PerformanceDirectory);
                File.WriteAllText(Path.Combine(PerformanceDirectory, $"{mode}TestSummary.json"),
                    JsonUtility.ToJson(new TestSummary
                    {
                        mode = mode.ToString(),
                        passed = result.PassCount,
                        failed = result.FailCount,
                        skipped = result.SkipCount
                    }, true));
                var message = $"{mode} tests: passed {result.PassCount}, failed {result.FailCount}, " +
                              $"skipped {result.SkipCount}.";
                Debug.Log($"[Stage 8] {message}");

                if (mode == TestMode.EditMode && result.FailCount == 0)
                {
                    WriteStatus("running", message + " Starting PlayMode performance measurement.");
                    EditorApplication.delayCall += RunPlayModeTests;
                    return;
                }
                WriteStatus(result.FailCount == 0 ? "done" : "error", message);
            }
        }

        [Serializable]
        private sealed class GenerationResult
        {
            public string preset;
            public int width;
            public int height;
            public int seed;
            public double generationMilliseconds;
            public int roadCells;
            public int buildingCells;
            public int sceneObjects;
            public int meshRenderers;
            public int staticBatchedRenderers;
        }

        [Serializable]
        private sealed class GenerationResults
        {
            public GenerationResult[] results;
        }

        [Serializable]
        private sealed class TestSummary
        {
            public string mode;
            public int passed;
            public int failed;
            public int skipped;
        }

        [Serializable]
        private sealed class SetupStatus
        {
            public string state;
            public string message;
            public string utcTime;
        }
    }

    [InitializeOnLoad]
    public static class Stage8SetupAutoRun
    {
        static Stage8SetupAutoRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorPrefs.GetBool(Stage8Setup.CompletionKey, false))
                    return;
                Stage8Setup.Build();
            };
        }
    }
}
