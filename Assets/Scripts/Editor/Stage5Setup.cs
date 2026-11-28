using System;
using System.IO;
using CityGeneration.Core;
using CityGeneration.Props;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace CityGeneration.Editor
{
    public static class Stage5Setup
    {
        private const string ScenePath = "Assets/Scenes/Stage5_Props.unity";
        private const string CompletionKey = "CityGeneration.Stage5Setup.Completed.v4";

        [MenuItem("Coursework/Stage 5/Build City Objects And Run Tests")]
        public static void Build()
        {
            try
            {
                WriteStatus("running", "Building and validating city objects.");
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                EditorSceneManager.OpenScene("Assets/Scenes/Stage4_Buildings.unity", OpenSceneMode.Single);
                var parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
                if (parameters == null)
                    throw new InvalidOperationException("CityParameters_Default was not found.");

                var generator = UnityEngine.Object.FindFirstObjectByType<CityGenerator>();
                if (generator == null)
                    throw new InvalidOperationException("City Generator was not found in the Stage 4 scene.");
                generator.Parameters = parameters;
                generator.ShowCellGizmos = false;
                var data = generator.Generate();
                CountObjects(generator.GeneratedCity, out var lamps, out var trees,
                    out var trafficLights, out var signs);
                Validate(data, generator.GeneratedCity, parameters, lamps, trafficLights, signs);

                var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
                if (camera == null)
                    throw new InvalidOperationException("No camera found for the Stage 5 scene.");
                ConfigureCamera(camera, new Vector3(23f, 27f, -27f), Vector3.zero, 45f);
                EditorUtility.SetDirty(generator);
                EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
                EditorSceneManager.SaveScene(generator.gameObject.scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();

                Capture(camera, "Этап 5 - Общий вид городских объектов.png");
                CaptureObject(camera, generator.GeneratedCity.Find("CityObjects/StreetLights"),
                    "Этап 5 - Фонари вдоль дороги.png", new Vector3(2.2f, 1.6f, -2.4f), 0.3f);
                CaptureObject(camera, generator.GeneratedCity.Find("CityObjects/Trees"),
                    "Этап 5 - Деревья во дворах и парках.png", new Vector3(1.7f, 1.25f, -1.9f), 0.3f);
                CaptureIntersection(camera, generator.GeneratedCity.Find("CityObjects/TrafficLights"));

                EditorPrefs.SetBool(CompletionKey, true);
                WriteStatus("running", $"Street lights {lamps}, trees {trees}, traffic lights {trafficLights}, signs {signs}. Running EditMode tests.");
                RunEditModeTests(lamps, trees, trafficLights, signs);
            }
            catch (Exception exception)
            {
                WriteStatus("error", exception.ToString());
                Debug.LogError($"[Stage 5] {exception}");
                throw;
            }
        }

        [MenuItem("Coursework/Stage 5/Reset Auto Run Flag")]
        private static void ResetAutoRunFlag()
        {
            EditorPrefs.DeleteKey(CompletionKey);
        }

        private static void Validate(CityData data, Transform generatedCity, CityParameters parameters,
            int lamps, int trafficLights, int signs)
        {
            if (generatedCity == null)
                throw new InvalidOperationException("GeneratedCity was not created.");
            var root = generatedCity.Find("CityObjects");
            if (root == null)
                throw new InvalidOperationException("CityObjects root was not created.");

            var expectedLamps = 0;
            var expectedTrafficLights = 0;
            var expectedSigns = 0;
            var treeCells = 0;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                if (PropPlacer.IsStreetLightCell(data, x, y, parameters.LampSpacing))
                    expectedLamps++;
                if (PropPlacer.IsFourWayIntersection(data, x, y))
                    expectedTrafficLights += 4;
                else if (PropPlacer.IsTJunction(data, x, y))
                {
                    if (PropPlacer.UseTrafficLightAtTJunction(x, y))
                        expectedTrafficLights++;
                    else
                        expectedSigns++;
                }
                if (PropPlacer.IsDeadEnd(data, x, y))
                    expectedSigns++;
                if (PropPlacer.IsTreeCell(data, x, y))
                    treeCells++;
            }

            if (parameters.LampPrefabs.Count > 0 && lamps != expectedLamps)
                throw new InvalidOperationException($"Expected {expectedLamps} street lights, found {lamps}.");
            if (parameters.TrafficLightPrefabs.Count > 0 && trafficLights != expectedTrafficLights)
                throw new InvalidOperationException($"Expected {expectedTrafficLights} traffic lights, found {trafficLights}.");
            if (parameters.SignPrefabs.Count > 0 && signs != expectedSigns)
                throw new InvalidOperationException($"Expected {expectedSigns} signs, found {signs}.");
            if (treeCells > 0 && parameters.TreeDensity > 0f && parameters.TreePrefabs.Count > 0 &&
                root.Find("Trees").childCount == 0)
                throw new InvalidOperationException("Trees are enabled but no trees were placed.");
        }

        private static void CountObjects(Transform generatedCity, out int lamps, out int trees,
            out int trafficLights, out int signs)
        {
            var root = generatedCity == null ? null : generatedCity.Find("CityObjects");
            lamps = CountChildren(root, "StreetLights");
            trees = CountChildren(root, "Trees");
            trafficLights = CountChildren(root, "TrafficLights");
            signs = CountChildren(root, "Signs");
        }

        private static int CountChildren(Transform root, string name)
        {
            var category = root == null ? null : root.Find(name);
            return category == null ? 0 : category.childCount;
        }

        private static void CaptureObject(Camera camera, Transform category, string fileName,
            Vector3 cameraOffset, float targetHeight)
        {
            if (category == null || category.childCount == 0)
                throw new InvalidOperationException($"No objects available for {fileName}.");
            var target = category.GetChild(0).position + Vector3.up * targetHeight;
            ConfigureCamera(camera, target + cameraOffset, target, 42f);
            Capture(camera, fileName);
        }

        private static void CaptureIntersection(Camera camera, Transform trafficLights)
        {
            if (trafficLights == null || trafficLights.childCount == 0)
                throw new InvalidOperationException("No intersection available for the Stage 5 screenshot.");
            var target = trafficLights.GetChild(0).position +
                         new Vector3(-PropPlacer.IntersectionOffset, 0.2f, -PropPlacer.IntersectionOffset);
            ConfigureCamera(camera, target + new Vector3(2.2f, 2f, -2.5f), target, 45f);
            Capture(camera, "Этап 5 - Четыре светофора на перекрёстке.png");

            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
                return;
            sceneView.orthographic = false;
            sceneView.pivot = target;
            sceneView.rotation = camera.transform.rotation;
            sceneView.size = 2.2f;
            sceneView.Repaint();
        }

        private static void ConfigureCamera(Camera camera, Vector3 position, Vector3 target, float fieldOfView)
        {
            camera.orthographic = false;
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = 0.02f;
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

        private static void RunEditModeTests(int lamps, int trees, int trafficLights, int signs)
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Stage5TestCallbacks(lamps, trees, trafficLights, signs));
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode })
            {
                runSynchronously = true
            });
        }

        private static void WriteStatus(string state, string message)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/Stage5Setup.status.json", JsonUtility.ToJson(new SetupStatus
            {
                state = state,
                message = message,
                utcTime = DateTime.UtcNow.ToString("O")
            }, true));
        }

        private sealed class Stage5TestCallbacks : ICallbacks
        {
            private readonly int lamps;
            private readonly int trees;
            private readonly int trafficLights;
            private readonly int signs;

            public Stage5TestCallbacks(int lamps, int trees, int trafficLights, int signs)
            {
                this.lamps = lamps;
                this.trees = trees;
                this.trafficLights = trafficLights;
                this.signs = signs;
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
                var message = $"Street lights {lamps}, trees {trees}, traffic lights {trafficLights}, signs {signs}. " +
                              $"EditMode tests: passed {result.PassCount}, failed {result.FailCount}, skipped {result.SkipCount}.";
                WriteStatus(result.FailCount == 0 ? "done" : "error", message);
                Debug.Log($"[Stage 5] {message}");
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
    public static class Stage5SetupAutoRun
    {
        static Stage5SetupAutoRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorPrefs.GetBool("CityGeneration.Stage5Setup.Completed.v4", false))
                    return;
                Stage5Setup.Build();
            };
        }
    }
}
