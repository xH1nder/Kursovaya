using System;
using System.IO;
using CityGeneration.Core;
using CityGeneration.UI;
using CityGeneration.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CityGeneration.Editor
{
    public static class Stage6Setup
    {
        public const string ScenePath = "Assets/Scenes/Stage6_Controls.unity";
        public const string SmallPresetPath = "Assets/Settings/CityParameters_Small.asset";
        public const string MediumPresetPath = "Assets/Settings/CityParameters_Medium.asset";
        public const string LargePresetPath = "Assets/Settings/CityParameters_Large.asset";
        private const string CompletionKey = "CityGeneration.Stage6Setup.Completed.v5";

        [MenuItem("Coursework/Stage 6/Build Controls And Run Tests")]
        public static void Build()
        {
            try
            {
                WriteStatus("running", "Building runtime controls, orbit camera and city presets.");
                AssetDatabase.Refresh();
                if (SceneManager.GetActiveScene().path != Stage5Setup.ScenePath)
                    EditorSceneManager.OpenScene(Stage5Setup.ScenePath, OpenSceneMode.Single);

                var parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
                if (parameters == null)
                    throw new InvalidOperationException("CityParameters_Default was not found.");

                var small = CreatePreset(SmallPresetPath, 2026, 16, 16, 5, 0.10f, 0.80f, 0.40f, 4);
                var medium = CreatePreset(MediumPresetPath, 12345, 32, 32, 6, 0.15f, 0.85f, 0.35f, 4);
                var large = CreatePreset(LargePresetPath, 54321, 64, 64, 6, 0.12f, 0.85f, 0.40f, 4);
                var presets = new[] { small, medium, large };

                var generator = UnityEngine.Object.FindFirstObjectByType<CityGenerator>();
                if (generator == null)
                    throw new InvalidOperationException("City Generator was not found in the Stage 5 scene.");
                var ground = GameObject.Find("Ground");
                if (ground == null)
                    throw new InvalidOperationException("Ground was not found in the Stage 5 scene.");
                generator.Ground = ground.transform;
                generator.Parameters = parameters;
                generator.ShowCellGizmos = false;
                var data = generator.Generate();

                var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
                if (camera == null)
                    throw new InvalidOperationException("No camera found for the Stage 6 scene.");
                camera.orthographic = false;
                camera.fieldOfView = 45f;
                camera.nearClipPlane = 0.02f;
                camera.farClipPlane = 300f;
                var orbitCamera = camera.GetComponent<CityOrbitCamera>();
                if (orbitCamera == null)
                    orbitCamera = camera.gameObject.AddComponent<CityOrbitCamera>();
                orbitCamera.FrameCity(data);

                var panel = UnityEngine.Object.FindFirstObjectByType<CityRuntimePanel>();
                if (panel == null)
                {
                    var panelObject = new GameObject("City Runtime Panel");
                    panel = panelObject.AddComponent<CityRuntimePanel>();
                }
                panel.Configure(generator, presets, camera);
                panel.BuildInterface();
                panel.SetStatus($"Готово: {data.Width} × {data.Height}  |  Seed {data.Seed}\n" +
                                "Выберите пресет или измените параметры.");
                ValidateConfiguration(generator, panel, orbitCamera, presets);

                EditorUtility.SetDirty(generator);
                EditorUtility.SetDirty(orbitCamera);
                EditorUtility.SetDirty(panel);
                EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
                EditorSceneManager.SaveScene(generator.gameObject.scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();

                Canvas.ForceUpdateCanvases();
                Capture(camera, "Этап 6 - Интерфейс и общий вид.png");
                panel.SelectPreset(0);
                panel.RegenerateCity();
                Canvas.ForceUpdateCanvases();
                Capture(camera, "Этап 6 - Малый город через пресет (адаптивное основание).png");

                generator.Parameters = parameters;
                panel.Configure(generator, presets, camera);
                panel.BuildInterface();
                data = generator.Generate();
                orbitCamera.FrameCity(data);
                panel.SetStatus($"Готово: {data.Width} × {data.Height}  |  Seed {data.Seed}\n" +
                                "Выберите пресет или измените параметры.");
                Selection.activeObject = generator;
                EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
                EditorSceneManager.SaveScene(generator.gameObject.scene, ScenePath);
                AssetDatabase.SaveAssets();

                EditorPrefs.SetBool(CompletionKey, true);
                WriteStatus("running", "Three presets, runtime UI and orbit camera are ready. Running EditMode tests.");
                RunEditModeTests();
            }
            catch (Exception exception)
            {
                WriteStatus("error", exception.ToString());
                Debug.LogError($"[Stage 6] {exception}");
                throw;
            }
        }

        [MenuItem("Coursework/Stage 6/Select Generator &g")]
        public static void SelectGenerator()
        {
            var generator = UnityEngine.Object.FindFirstObjectByType<CityGenerator>();
            if (generator == null)
                throw new InvalidOperationException("City Generator was not found in the active scene.");
            Selection.activeObject = generator;
            EditorGUIUtility.PingObject(generator);
            EditorApplication.ExecuteMenuItem("Window/General/Inspector");
        }

        [MenuItem("Coursework/Stage 6/Reset Auto Run Flag")]
        private static void ResetAutoRunFlag()
        {
            EditorPrefs.DeleteKey(CompletionKey);
        }

        private static CityParameters CreatePreset(string path, int seed, int width, int height,
            int blockSize, float roadSkip, float buildingDensity, float treeDensity, int lampSpacing)
        {
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(Stage1Setup.ParametersPath, path))
                throw new InvalidOperationException($"Could not create preset {path}.");
            var preset = AssetDatabase.LoadAssetAtPath<CityParameters>(path);
            if (preset == null)
                throw new InvalidOperationException($"Could not load preset {path}.");

            preset.Seed = seed;
            preset.Width = width;
            preset.Height = height;
            preset.BlockSize = blockSize;
            preset.RoadSkipChance = roadSkip;
            preset.BuildingDensity = buildingDensity;
            preset.TreeDensity = treeDensity;
            preset.LampSpacing = lampSpacing;
            preset.Validate();
            EditorUtility.SetDirty(preset);
            return preset;
        }

        private static void ValidateConfiguration(CityGenerator generator, CityRuntimePanel panel,
            CityOrbitCamera orbitCamera, CityParameters[] presets)
        {
            if (generator.GeneratedCity == null || generator.CurrentData == null)
                throw new InvalidOperationException("The default city was not generated.");
            if (!panel.IsReady || panel.PresetCount != 3 || panel.Canvas == null)
                throw new InvalidOperationException("The runtime panel is incomplete.");
            if (panel.Canvas.worldCamera == null)
                throw new InvalidOperationException("The runtime canvas has no world camera.");
            if (orbitCamera == null || orbitCamera.Distance <= 0f)
                throw new InvalidOperationException("The orbit camera is not configured.");
            if (presets[0].Width != 16 || presets[1].Width != 32 || presets[2].Width != 64)
                throw new InvalidOperationException("Preset sizes do not match 16, 32 and 64.");
            foreach (var preset in presets)
            {
                preset.Validate();
                if (preset.StraightRoadPrefabs.Count == 0 || preset.LampPrefabs.Count != 1 ||
                    preset.TrafficLightPrefabs.Count != 1)
                    throw new InvalidOperationException($"Preset {preset.name} has incomplete prefab references.");
            }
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
            api.RegisterCallbacks(new Stage6TestCallbacks());
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode })
            {
                runSynchronously = true
            });
        }

        private static void WriteStatus(string state, string message)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/Stage6Setup.status.json", JsonUtility.ToJson(new SetupStatus
            {
                state = state,
                message = message,
                utcTime = DateTime.UtcNow.ToString("O")
            }, true));
        }

        private sealed class Stage6TestCallbacks : ICallbacks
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
                    Debug.LogError($"[Stage 6 test] {result.FullName}: {result.Message}");
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                var message = "Three presets, runtime UI and orbit camera are ready. " +
                              $"EditMode tests: passed {result.PassCount}, failed {result.FailCount}, skipped {result.SkipCount}.";
                WriteStatus(result.FailCount == 0 ? "done" : "error", message);
                Debug.Log($"[Stage 6] {message}");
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

    [InitializeOnLoad]
    public static class Stage6SetupAutoRun
    {
        static Stage6SetupAutoRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorPrefs.GetBool("CityGeneration.Stage6Setup.Completed.v5", false))
                    return;
                Stage6Setup.Build();
            };
        }
    }
}
