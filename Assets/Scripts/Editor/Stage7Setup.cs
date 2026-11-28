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
    public static class Stage7Setup
    {
        public const string ScenePath = "Assets/Scenes/Stage7_Optimized.unity";
        public const string CompletionKey = "CityGeneration.Stage7Setup.Completed.v1";
        private const string PerformanceDirectory = "Docs/Stage7";

        [MenuItem("Coursework/Stage 7/Build Optimization And Run Tests")]
        public static void Build()
        {
            try
            {
                WriteStatus("running", "Building the optimized city scene and measuring generation time.");
                AssetDatabase.Refresh();
                if (SceneManager.GetActiveScene().path != Stage6Setup.ScenePath)
                    EditorSceneManager.OpenScene(Stage6Setup.ScenePath, OpenSceneMode.Single);

                var defaultParameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
                if (defaultParameters == null)
                    throw new InvalidOperationException("CityParameters_Default was not found.");
                var presets = new[]
                {
                    AssetDatabase.LoadAssetAtPath<CityParameters>(Stage6Setup.SmallPresetPath),
                    AssetDatabase.LoadAssetAtPath<CityParameters>(Stage6Setup.MediumPresetPath),
                    AssetDatabase.LoadAssetAtPath<CityParameters>(Stage6Setup.LargePresetPath)
                };
                defaultParameters.EnableStaticBatching = true;
                EditorUtility.SetDirty(defaultParameters);
                foreach (var preset in presets)
                {
                    if (preset == null)
                        throw new InvalidOperationException("One of the Stage 6 presets was not found.");
                    preset.EnableStaticBatching = true;
                    preset.Validate();
                    EditorUtility.SetDirty(preset);
                }
                var instancedMaterialCount = EnableGpuInstancing();

                var generator = UnityEngine.Object.FindFirstObjectByType<CityGenerator>();
                var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
                var panel = UnityEngine.Object.FindFirstObjectByType<CityRuntimePanel>();
                if (generator == null || camera == null || panel == null)
                    throw new InvalidOperationException("Stage 6 generator, camera and runtime panel are required.");
                var orbitCamera = camera.GetComponent<CityOrbitCamera>();
                if (orbitCamera == null)
                    throw new InvalidOperationException("CityOrbitCamera was not found.");

                var results = MeasureGeneration(generator, panel, orbitCamera, presets);
                WritePerformanceResults(results);

                generator.Parameters = defaultParameters;
                var data = generator.Generate();
                orbitCamera.FrameCity(data);
                panel.Configure(generator, presets, camera);
                panel.BuildInterface();
                panel.SetStatus($"Готово: {data.Width} × {data.Height}  |  Seed {data.Seed}\n" +
                                $"Static Batch: {generator.LastStaticBatchedRenderers}  |  GPU Instancing: {instancedMaterialCount} материалов");
                if (generator.LastStaticBatchedRenderers <= 0)
                    throw new InvalidOperationException("Static batching did not process the generated city.");

                EditorUtility.SetDirty(generator);
                EditorUtility.SetDirty(panel);
                EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
                EditorSceneManager.SaveScene(generator.gameObject.scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();

                EditorPrefs.SetBool(CompletionKey, true);
                WriteStatus("running", "Optimization and performance measurements are ready. Running EditMode tests.");
                RunEditModeTests();
            }
            catch (Exception exception)
            {
                WriteStatus("error", exception.ToString());
                Debug.LogError($"[Stage 7] {exception}");
                throw;
            }
        }

        [MenuItem("Coursework/Stage 7/Reset Auto Run Flag")]
        private static void ResetAutoRunFlag()
        {
            EditorPrefs.DeleteKey(CompletionKey);
        }

        private static List<PerformanceResult> MeasureGeneration(CityGenerator generator,
            CityRuntimePanel panel, CityOrbitCamera camera, CityParameters[] presets)
        {
            var results = new List<PerformanceResult>();
            for (var index = 0; index < presets.Length; index++)
            {
                panel.SelectPreset(index);
                generator.Generate(); // Warm-up; the measured run also includes cleanup of this city.

                var stopwatch = Stopwatch.StartNew();
                var data = generator.Generate();
                stopwatch.Stop();
                camera.FrameCity(data);
                panel.SetStatus($"{presets[index].name.Replace("CityParameters_", string.Empty)}: {data.Width} × {data.Height}\n" +
                                $"Повторная генерация: {stopwatch.Elapsed.TotalMilliseconds:0.0} мс  |  " +
                                $"Static Batch: {generator.LastStaticBatchedRenderers}");

                results.Add(new PerformanceResult
                {
                    preset = presets[index].name,
                    width = data.Width,
                    height = data.Height,
                    seed = data.Seed,
                    elapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds,
                    roadCells = CountCells(data, CellType.Road),
                    buildingCells = CountCells(data, CellType.Building),
                    sceneObjects = generator.GeneratedCity.GetComponentsInChildren<Transform>(false).Length - 1,
                    meshRenderers = generator.GeneratedCity.GetComponentsInChildren<MeshRenderer>(false).Length,
                    staticBatchedRenderers = generator.LastStaticBatchedRenderers
                });

                if (index == presets.Length - 1)
                {
                    Canvas.ForceUpdateCanvases();
                    Capture(camera.GetComponent<Camera>(), "Этап 7 - Большой город и оптимизация.png");
                }
            }
            return results;
        }

        private static int EnableGpuInstancing()
        {
            var count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials/Kenney" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                    continue;
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                count++;
            }
            if (count == 0)
                throw new InvalidOperationException("No Kenney materials were found.");
            return count;
        }

        private static void WritePerformanceResults(List<PerformanceResult> results)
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
                    result.elapsedMilliseconds.ToString("0.000", CultureInfo.InvariantCulture),
                    result.roadCells.ToString(CultureInfo.InvariantCulture),
                    result.buildingCells.ToString(CultureInfo.InvariantCulture),
                    result.sceneObjects.ToString(CultureInfo.InvariantCulture),
                    result.meshRenderers.ToString(CultureInfo.InvariantCulture),
                    result.staticBatchedRenderers.ToString(CultureInfo.InvariantCulture)));
            }
            File.WriteAllText(Path.Combine(PerformanceDirectory, "GenerationPerformance.csv"), csv.ToString());
            File.WriteAllText(Path.Combine(PerformanceDirectory, "GenerationPerformance.json"),
                JsonUtility.ToJson(new PerformanceResults { results = results.ToArray() }, true));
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
            const int width = 1600;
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
            api.RegisterCallbacks(new Stage7TestCallbacks());
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode })
            {
                runSynchronously = true
            });
        }

        private static void WriteStatus(string state, string message)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/Stage7Setup.status.json", JsonUtility.ToJson(new SetupStatus
            {
                state = state,
                message = message,
                utcTime = DateTime.UtcNow.ToString("O")
            }, true));
        }

        private sealed class Stage7TestCallbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (result.FailCount > 0)
                    Debug.LogError($"[Stage 7 test] {result.FullName}: {result.Message}");
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                var message = "Static batching, GPU instancing and cached building options are ready. " +
                              $"EditMode tests: passed {result.PassCount}, failed {result.FailCount}, skipped {result.SkipCount}.";
                WriteStatus(result.FailCount == 0 ? "done" : "error", message);
                Debug.Log($"[Stage 7] {message}");
            }
        }

        [Serializable]
        private sealed class PerformanceResult
        {
            public string preset;
            public int width;
            public int height;
            public int seed;
            public double elapsedMilliseconds;
            public int roadCells;
            public int buildingCells;
            public int sceneObjects;
            public int meshRenderers;
            public int staticBatchedRenderers;
        }

        [Serializable]
        private sealed class PerformanceResults
        {
            public PerformanceResult[] results;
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
    public static class Stage7SetupAutoRun
    {
        static Stage7SetupAutoRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorPrefs.GetBool(Stage7Setup.CompletionKey, false))
                    return;
                Stage7Setup.Build();
            };
        }
    }
}
