using System;
using System.IO;
using CityGeneration.Buildings;
using CityGeneration.Core;
using CityGeneration.Roads;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace CityGeneration.Editor
{
    public static class Stage4Setup
    {
        private const string ScenePath = "Assets/Scenes/Stage4_Buildings.unity";
        private const string CompletionKey = "CityGeneration.Stage4Setup.Completed.v4";

        [MenuItem("Coursework/Stage 4/Build Buildings And Run Tests")]
        public static void Build()
        {
            try
            {
                WriteStatus("running", "Building and validating city development.");
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                EditorSceneManager.OpenScene("Assets/Scenes/Stage3_Blocks.unity", OpenSceneMode.Single);
                var parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
                if (parameters == null)
                    throw new InvalidOperationException("CityParameters_Default was not found.");

                var generator = UnityEngine.Object.FindFirstObjectByType<CityGenerator>();
                if (generator == null)
                    throw new InvalidOperationException("City Generator was not found in the Stage 3 scene.");
                generator.Parameters = parameters;
                generator.ShowCellGizmos = false;
                var data = generator.Generate();
                CountRoles(data, out var roads, out var buildings, out var parks, out var vacantPlots);
                ValidateData(data, generator.GeneratedCity);

                var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
                if (camera == null)
                    throw new InvalidOperationException("No camera found for the Stage 4 scene.");
                ConfigureCamera(camera, new Vector3(23f, 27f, -27f), Vector3.zero, 45f);
                EditorUtility.SetDirty(generator);
                EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
                EditorSceneManager.SaveScene(generator.gameObject.scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();

                Capture(camera, "Этап 4 - Общий вид застройки.png");
                ConfigureCamera(camera, new Vector3(8f, 6f, -9f), new Vector3(0f, 0.6f, 0f), 52f);
                Capture(camera, "Этап 4 - Центр города.png");
                ConfigureCamera(camera, new Vector3(-22f, 7f, -22f), new Vector3(-11f, 0.4f, -11f), 52f);
                Capture(camera, "Этап 4 - Окраина города.png");

                var alternative = UnityEngine.Object.Instantiate(parameters);
                try
                {
                    alternative.Seed = 54321;
                    generator.Parameters = alternative;
                    generator.Generate();
                    ConfigureCamera(camera, new Vector3(23f, 27f, -27f), Vector3.zero, 45f);
                    Capture(camera, "Этап 4 - Другой seed 54321.png");
                }
                finally
                {
                    generator.Parameters = parameters;
                    generator.Generate();
                    UnityEngine.Object.DestroyImmediate(alternative);
                }

                EditorPrefs.SetBool(CompletionKey, true);
                WriteStatus("running", $"Roads {roads}, buildings {buildings}, parks {parks}, vacant plots {vacantPlots}. Running EditMode tests.");
                RunEditModeTests(roads, buildings, parks, vacantPlots);
            }
            catch (Exception exception)
            {
                WriteStatus("error", exception.ToString());
                Debug.LogError($"[Stage 4] {exception}");
                throw;
            }
        }

        [MenuItem("Coursework/Stage 4/Reset Auto Run Flag")]
        private static void ResetAutoRunFlag()
        {
            EditorPrefs.DeleteKey(CompletionKey);
        }

        private static void ValidateData(CityData data, Transform generatedCity)
        {
            if (!RoadNetworkGenerator.IsConnected(data))
                throw new InvalidOperationException("The generated road network is disconnected.");
            if (generatedCity == null)
                throw new InvalidOperationException("GeneratedCity was not created.");

            var buildingsRoot = generatedCity.Find("Buildings");
            if (buildingsRoot == null)
                throw new InvalidOperationException("Buildings root was not created.");

            var expectedBuildings = 0;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                var cell = data.Cells[x, y];
                if (cell.Type == CellType.Building)
                {
                    expectedBuildings++;
                    if (cell.Facing == RoadDirection.None || cell.BuildingPrefabIndex < 0)
                        throw new InvalidOperationException($"Building metadata is incomplete at ({x}, {y}).");
                }
                else if (cell.BuildingPrefabIndex >= 0)
                {
                    throw new InvalidOperationException($"Non-building cell references a prefab at ({x}, {y}).");
                }
            }

            if (expectedBuildings != buildingsRoot.childCount)
                throw new InvalidOperationException("Data and scene building counts differ.");
            foreach (Transform building in buildingsRoot)
            {
                var metadata = building.GetComponent<CityAssetMetadata>();
                if (metadata == null)
                    throw new InvalidOperationException($"Building metadata is missing on {building.name}.");
                var scale = building.localScale.x;
                var size = metadata.LocalSize * scale;
                if (size.x > BuildingPlacer.MaximumFootprint + 0.001f ||
                    size.z > BuildingPlacer.MaximumFootprint + 0.001f)
                    throw new InvalidOperationException($"Building exceeds its cell: {building.name}.");
            }
        }

        private static void CountRoles(CityData data, out int roads, out int buildings,
            out int parks, out int vacantPlots)
        {
            roads = buildings = parks = vacantPlots = 0;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                switch (data.Cells[x, y].Type)
                {
                    case CellType.Road:
                        roads++;
                        break;
                    case CellType.Building:
                        buildings++;
                        break;
                    case CellType.Park:
                        parks++;
                        break;
                    case CellType.Plot:
                        vacantPlots++;
                        break;
                }
            }
        }

        private static void ConfigureCamera(Camera camera, Vector3 position, Vector3 target, float fieldOfView)
        {
            camera.orthographic = false;
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 300f;
            camera.transform.position = position;
            camera.transform.LookAt(target);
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

        private static void RunEditModeTests(int roads, int buildings, int parks, int vacantPlots)
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Stage4TestCallbacks(roads, buildings, parks, vacantPlots));
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode })
            {
                runSynchronously = true
            });
        }

        private static void WriteStatus(string state, string message)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/Stage4Setup.status.json", JsonUtility.ToJson(new SetupStatus
            {
                state = state,
                message = message,
                utcTime = DateTime.UtcNow.ToString("O")
            }, true));
        }

        private sealed class Stage4TestCallbacks : ICallbacks
        {
            private readonly int roads;
            private readonly int buildings;
            private readonly int parks;
            private readonly int vacantPlots;

            public Stage4TestCallbacks(int roads, int buildings, int parks, int vacantPlots)
            {
                this.roads = roads;
                this.buildings = buildings;
                this.parks = parks;
                this.vacantPlots = vacantPlots;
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
                var message = $"Roads {roads}, buildings {buildings}, parks {parks}, vacant plots {vacantPlots}. " +
                              $"EditMode tests: passed {result.PassCount}, failed {result.FailCount}, skipped {result.SkipCount}.";
                WriteStatus(result.FailCount == 0 ? "done" : "error", message);
                Debug.Log($"[Stage 4] {message}");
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
    public static class Stage4SetupAutoRun
    {
        static Stage4SetupAutoRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorPrefs.GetBool("CityGeneration.Stage4Setup.Completed.v4", false))
                    return;
                Stage4Setup.Build();
            };
        }
    }
}
