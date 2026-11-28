using System;
using System.IO;
using CityGeneration.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CityGeneration.Editor
{
    public static class Stage2Setup
    {
        private const string ScenePath = "Assets/Scenes/Stage2_Roads.unity";
        private const string CompletionKey = "CityGeneration.Stage2Setup.Completed.v4";

        [MenuItem("Coursework/Stage 2/Build Road Network And Run Tests")]
        public static void Build()
        {
            try
            {
                WriteStatus("running", "Creating and validating the road network.");
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                var parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
                if (parameters == null)
                    throw new InvalidOperationException("CityParameters_Default was not found. Run Stage 1 first.");

                var generator = CreateScene(parameters);
                // Creating a new scene can unload a previously loaded asset instance.
                parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
                if (parameters == null)
                    throw new InvalidOperationException("Could not reload CityParameters_Default after scene creation.");
                generator.Parameters = parameters;
                var data = generator.Generate();
                var roadCount = CountRoads(data);
                if (!Roads.RoadNetworkGenerator.IsConnected(data))
                    throw new InvalidOperationException("The generated road network is disconnected.");

                EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
                EditorSceneManager.SaveScene(generator.gameObject.scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();
                RenderTopView(parameters);
                ConfigureSceneView(parameters);
                EditorPrefs.SetBool(CompletionKey, true);
                WriteStatus("running", $"Created {roadCount} connected road tiles. Running EditMode tests.");
                RunEditModeTests(roadCount);
                RenderMaskCatalog();
            }
            catch (Exception exception)
            {
                WriteStatus("error", exception.ToString());
                Debug.LogError($"[Stage 2] {exception}");
                throw;
            }
        }

        [MenuItem("Coursework/Stage 2/Reset Auto Run Flag")]
        private static void ResetAutoRunFlag()
        {
            EditorPrefs.DeleteKey(CompletionKey);
        }

        private static CityGenerator CreateScene(CityParameters parameters)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var generator = new GameObject("City Generator").AddComponent<CityGenerator>();
            generator.Parameters = parameters;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localPosition = new Vector3(0f, -0.025f, 0f);
            ground.transform.localScale = new Vector3(
                (parameters.Width + CityGenerator.GroundPadding) / 10f, 1f,
                (parameters.Height + CityGenerator.GroundPadding) / 10f);
            generator.Ground = ground.transform;
            ground.GetComponent<MeshRenderer>().sharedMaterial = CreateGroundMaterial();

            var lightObject = new GameObject("Sun");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.intensity = 1.35f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.65f, 0.72f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.42f, 0.50f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.18f, 0.22f);

            var cameraObject = new GameObject("Road Network Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, Mathf.Max(parameters.Width, parameters.Height), 0f);
            cameraObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(parameters.Width, parameters.Height) * 0.55f + 1f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = Mathf.Max(parameters.Width, parameters.Height) * 3f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.075f, 0.09f, 0.12f);
            cameraObject.AddComponent<UniversalAdditionalCameraData>();
            return generator;
        }

        private static Material CreateGroundMaterial()
        {
            const string path = "Assets/Materials/Stage2_Ground.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", new Color(0.12f, 0.15f, 0.17f));
            material.SetFloat("_Smoothness", 0.05f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void RenderTopView(CityParameters parameters)
        {
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            const int resolution = 1800;
            var renderTexture = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.ARGB32);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                camera.Render();
                var image = new Texture2D(resolution, resolution, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0);
                image.Apply();
                var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Мусор", "Скрины"));
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, "Этап 2 - Связная сеть дорог сверху.png"), image.EncodeToPNG());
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

        [MenuItem("Coursework/Stage 2/Render Mask Catalog")]
        public static void RenderMaskCatalog()
        {
            var parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
            var root = new GameObject("Road Mask Catalog").transform;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localPosition = new Vector3(0f, -0.03f, 0f);
            ground.transform.localScale = new Vector3(1.2f, 1f, 1.2f);
            ground.GetComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stage2_Ground.mat");

            var lightObject = new GameObject("Sun");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.4f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -25f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.7f, 0.75f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.4f, 0.45f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.2f, 0.23f);

            for (var mask = 0; mask < 16; mask++)
            {
                var definition = Roads.RoadTileCatalog.Resolve(mask);
                var data = new CityData(mask, 1, 1);
                data.Cells[0, 0].Type = CellType.Road;
                data.Cells[0, 0].RoadMask = mask;
                Roads.RoadTilePlacer.Place(data, parameters, new System.Random(mask), root);
                var position = new Vector3((mask % 4 - 1.5f) * 2f, 0f, (mask / 4 - 1.5f) * 2f);
                root.GetChild(root.childCount - 1).localPosition = position;

                var labelObject = new GameObject($"Mask {mask}");
                labelObject.transform.SetParent(root, false);
                labelObject.transform.localPosition = position + new Vector3(0f, 0.08f, -0.78f);
                labelObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var label = labelObject.AddComponent<TextMesh>();
                label.text = $"{mask}: {definition.Kind}, {definition.Rotation}°";
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.fontSize = 48;
                label.characterSize = 0.045f;
                label.color = Color.white;
            }

            var cameraObject = new GameObject("Mask Catalog Camera");
            cameraObject.transform.position = new Vector3(0f, 10f, 0f);
            cameraObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.075f, 0.09f, 0.12f);
            cameraObject.AddComponent<UniversalAdditionalCameraData>();

            const int resolution = 1800;
            var renderTexture = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.ARGB32);
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                camera.Render();
                var image = new Texture2D(resolution, resolution, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0);
                image.Apply();
                var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Мусор", "Скрины"));
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, "Этап 2 - Таблица 16 дорожных масок.png"), image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(Stage1Setup.ParametersPath);
            ConfigureSceneView(parameters);
        }

        private static void ConfigureSceneView(CityParameters parameters)
        {
            Selection.activeGameObject = UnityEngine.Object.FindFirstObjectByType<CityGenerator>()?.gameObject;
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
                return;
            sceneView.orthographic = true;
            sceneView.rotation = Quaternion.Euler(90f, 0f, 0f);
            sceneView.pivot = Vector3.zero;
            sceneView.size = Mathf.Max(parameters.Width, parameters.Height) * 0.62f;
            sceneView.Repaint();
        }

        private static int CountRoads(CityData data)
        {
            var count = 0;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
            {
                if (data.Cells[x, y].Type == CellType.Road)
                    count++;
            }
            return count;
        }

        private static void RunEditModeTests(int roadCount)
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Stage2TestCallbacks(roadCount));
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode })
            {
                runSynchronously = true
            });
        }

        private static void WriteStatus(string state, string message)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/Stage2Setup.status.json", JsonUtility.ToJson(new SetupStatus
            {
                state = state,
                message = message,
                utcTime = DateTime.UtcNow.ToString("O")
            }, true));
        }

        private sealed class Stage2TestCallbacks : ICallbacks
        {
            private readonly int roadCount;

            public Stage2TestCallbacks(int roadCount)
            {
                this.roadCount = roadCount;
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
                var message = $"Road tiles: {roadCount}. EditMode tests: passed {result.PassCount}, failed {result.FailCount}, skipped {result.SkipCount}.";
                WriteStatus(result.FailCount == 0 ? "done" : "error", message);
                Debug.Log($"[Stage 2] {message}");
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
    public static class Stage2SetupAutoRun
    {
        static Stage2SetupAutoRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorPrefs.GetBool("CityGeneration.Stage2Setup.Completed.v4", false))
                    return;
                Stage2Setup.Build();
            };
        }
    }
}
