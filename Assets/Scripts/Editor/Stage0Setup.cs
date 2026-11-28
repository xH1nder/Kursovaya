using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityGeneration.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CityGeneration.Editor
{
    public static class Stage0Setup
    {
        public const string ModelRoot = "Assets/Models/ThirdParty/Kenney";
        private const string MaterialRoot = "Assets/Materials/Kenney";
        private const string PrefabRoot = "Assets/Prefabs";
        private const string ScenePath = "Assets/Scenes/Stage0_Test.unity";
        private const string CompletionKey = "CityGeneration.Stage0Setup.Completed.v1";
        private static readonly string[] Packs = { "Commercial", "Roads", "Industrial", "Suburban" };

        [MenuItem("Coursework/Stage 0/Build Kenney Assets")]
        public static void Build()
        {
            try
            {
                WriteStatus("running", "Stage 0 setup started.");
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                ConfigureTextures();
                ConfigureModels();
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

                var materials = CreateMaterials();
                var prefabs = CreatePrefabs(materials);
                var measurements = MeasureRoadTiles(prefabs);
                CreateTestScene(prefabs);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorPrefs.SetBool(CompletionKey, true);
                WriteStatus("done", $"Created {prefabs.Count} prefabs. Road tile: {measurements.x:F3} x {measurements.z:F3}.");
                Debug.Log($"[Stage 0] Completed: {prefabs.Count} prefabs; road tile {measurements.x:F3} x {measurements.z:F3}.");

                var showcasePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"{PrefabRoot}/Buildings/Commercial/building-a.prefab");
                Selection.activeObject = showcasePrefab;
                EditorGUIUtility.PingObject(showcasePrefab);
                EditorUtility.FocusProjectWindow();
            }
            catch (Exception exception)
            {
                WriteStatus("error", exception.ToString());
                Debug.LogError($"[Stage 0] {exception}");
                throw;
            }
        }

        [MenuItem("Coursework/Stage 0/Reset Auto Run Flag")]
        private static void ResetAutoRunFlag()
        {
            EditorPrefs.DeleteKey(CompletionKey);
        }

        private static void ConfigureTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ModelRoot }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                    continue;

                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.alphaIsTransparency = false;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureModels()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelRoot }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                    continue;

                importer.globalScale = 1f;
                importer.useFileScale = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                importer.isReadable = true;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.optimizeMeshPolygons = true;
                importer.optimizeMeshVertices = true;
                importer.SaveAndReimport();
            }
        }

        private static Dictionary<string, Material> CreateMaterials()
        {
            Directory.CreateDirectory(MaterialRoot);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("URP/Lit shader was not found.");

            var materials = new Dictionary<string, Material>();
            foreach (var pack in Packs)
            {
                var textureDirectory = $"{ModelRoot}/{pack}/Textures";
                var texturePaths = AssetDatabase.FindAssets("t:Texture2D", new[] { textureDirectory })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);

                foreach (var texturePath in texturePaths)
                {
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                    var textureName = Path.GetFileNameWithoutExtension(texturePath);
                    var suffix = textureName == "colormap"
                        ? "Base"
                        : string.Join("_", textureName.Split('-').Select(PartToTitle));
                    var materialPath = $"{MaterialRoot}/{pack}_{suffix}.mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (material == null)
                    {
                        material = new Material(shader);
                        AssetDatabase.CreateAsset(material, materialPath);
                    }

                    material.shader = shader;
                    material.SetTexture("_BaseMap", texture);
                    material.SetColor("_BaseColor", Color.white);
                    material.SetFloat("_Metallic", 0f);
                    material.SetFloat("_Smoothness", 0.15f);
                    material.enableInstancing = true;
                    EditorUtility.SetDirty(material);
                    materials[$"{pack}/{textureName}"] = material;
                }
            }

            return materials;
        }

        private static string PartToTitle(string value)
        {
            return string.IsNullOrEmpty(value) ? value : char.ToUpperInvariant(value[0]) + value[1..];
        }

        private static Dictionary<string, GameObject> CreatePrefabs(IReadOnlyDictionary<string, Material> materials)
        {
            var prefabs = new Dictionary<string, GameObject>();
            foreach (var pack in Packs)
            {
                var packRoot = $"{ModelRoot}/{pack}";
                var modelPaths = AssetDatabase.FindAssets("t:Model", new[] { packRoot })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(path => path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                foreach (var modelPath in modelPaths)
                {
                    var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                    if (modelAsset == null)
                        throw new InvalidOperationException($"Could not load model: {modelPath}");

                    var modelName = Path.GetFileNameWithoutExtension(modelPath);
                    var prefabPath = GetPrefabPath(pack, modelName);
                    Directory.CreateDirectory(Path.GetDirectoryName(prefabPath) ?? PrefabRoot);

                    var root = new GameObject(modelName);
                    var model = UnityEngine.Object.Instantiate(modelAsset);
                    model.name = "Model";
                    model.transform.SetParent(root.transform, false);

                    var material = materials[$"{pack}/colormap"];
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                        renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();

                    if (TryGetBounds(model, out var bounds))
                    {
                        var offset = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                        model.transform.localPosition -= offset;
                        var metadata = root.AddComponent<CityAssetMetadata>();
                        metadata.Configure(pack, modelPath, bounds.size);
                    }

                    var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    UnityEngine.Object.DestroyImmediate(root);
                    prefabs[$"{pack}/{modelName}"] = prefab;
                }
            }

            Debug.Log($"[Stage 0] Saved {prefabs.Count} prefabs.");
            return prefabs;
        }

        private static string GetPrefabPath(string pack, string modelName)
        {
            if (pack == "Commercial")
            {
                return modelName.StartsWith("detail-", StringComparison.Ordinal)
                    ? $"{PrefabRoot}/Props/Commercial/{modelName}.prefab"
                    : $"{PrefabRoot}/Buildings/Commercial/{modelName}.prefab";
            }

            if (pack == "Industrial")
            {
                return modelName.StartsWith("building-", StringComparison.Ordinal)
                    ? $"{PrefabRoot}/Buildings/Industrial/{modelName}.prefab"
                    : $"{PrefabRoot}/Props/Industrial/{modelName}.prefab";
            }

            if (pack == "Suburban")
            {
                if (modelName.StartsWith("building-type-", StringComparison.Ordinal))
                    return $"{PrefabRoot}/Buildings/Suburban/{modelName}.prefab";
                if (modelName.StartsWith("tree-", StringComparison.Ordinal))
                    return $"{PrefabRoot}/Props/Nature/{modelName}.prefab";
                return $"{PrefabRoot}/Props/Suburban/{modelName}.prefab";
            }

            if (modelName.StartsWith("road-sign-", StringComparison.Ordinal))
                return $"{PrefabRoot}/Props/Roads/{modelName}.prefab";

            return modelName.StartsWith("road-", StringComparison.Ordinal) ||
                   modelName.StartsWith("bridge-", StringComparison.Ordinal) ||
                   modelName.StartsWith("tile-", StringComparison.Ordinal)
                ? $"{PrefabRoot}/Roads/{modelName}.prefab"
                : $"{PrefabRoot}/Props/Roads/{modelName}.prefab";
        }

        private static bool TryGetBounds(GameObject instance, out Bounds bounds)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                bounds = default;
                return false;
            }

            bounds = renderers[0].bounds;
            for (var index = 1; index < renderers.Length; index++)
                bounds.Encapsulate(renderers[index].bounds);
            return true;
        }

        private static Vector3 MeasureRoadTiles(IReadOnlyDictionary<string, GameObject> prefabs)
        {
            var instance = PrefabUtility.InstantiatePrefab(prefabs["Roads/road-straight"]) as GameObject;
            if (instance == null || !TryGetBounds(instance, out var bounds))
                throw new InvalidOperationException("Could not measure road-straight bounds.");
            UnityEngine.Object.DestroyImmediate(instance);

            var settingsDirectory = "Assets/Settings";
            Directory.CreateDirectory(settingsDirectory);
            var report = new RoadTileMeasurements
            {
                source = "Assets/Models/ThirdParty/Kenney/Roads/road-straight.fbx",
                width = bounds.size.x,
                height = bounds.size.y,
                depth = bounds.size.z,
                recommendedCellSize = Mathf.Max(bounds.size.x, bounds.size.z)
            };
            File.WriteAllText($"{settingsDirectory}/RoadTileMeasurements.json", JsonUtility.ToJson(report, true));
            return bounds.size;
        }

        private static void CreateTestScene(IReadOnlyDictionary<string, GameObject> prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Stage 0 - Kenney Asset Test");

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localPosition = new Vector3(0f, -0.025f, 0f);
            ground.transform.localScale = new Vector3(1.4f, 1f, 1.4f);
            var groundMaterial = CreateGroundMaterial();
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;

            Place(prefabs["Roads/road-crossroad"], root.transform, new Vector3(0f, 0f, 0f), 0f);
            Place(prefabs["Roads/road-straight"], root.transform, new Vector3(1f, 0f, 0f), 0f);
            Place(prefabs["Roads/road-bend"], root.transform, new Vector3(-1f, 0f, 0f), 0f);
            Place(prefabs["Commercial/building-a"], root.transform, new Vector3(-3f, 0f, 1f), 0f);
            Place(prefabs["Commercial/building-skyscraper-a"], root.transform, new Vector3(-3f, 0f, 3f), 0f);
            Place(prefabs["Industrial/building-a"], root.transform, new Vector3(0f, 0f, 3f), 0f);
            Place(prefabs["Suburban/building-type-a"], root.transform, new Vector3(3f, 0f, 1f), 0f);
            Place(prefabs["Suburban/tree-large"], root.transform, new Vector3(4f, 0f, 2.5f), 0f);
            Place(prefabs["Suburban/tree-small"], root.transform, new Vector3(3.4f, 0f, 3f), 0f);
            Place(prefabs["Roads/light-square"], root.transform, new Vector3(1.3f, 0f, 1f), 0f);

            var lightObject = new GameObject("Sun");
            lightObject.transform.SetParent(root.transform, false);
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

            var cameraObject = new GameObject("Showcase Camera");
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.8f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.075f, 0.09f, 0.12f);
            cameraObject.transform.position = new Vector3(8f, 9f, -11f);
            cameraObject.transform.LookAt(new Vector3(0f, 0.5f, 1f));
            cameraObject.AddComponent<UniversalAdditionalCameraData>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            RenderShowcase(camera);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static Material CreateGroundMaterial()
        {
            const string path = "Assets/Materials/Stage0_Ground.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", new Color(0.16f, 0.19f, 0.22f));
            material.SetFloat("_Smoothness", 0.05f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Place(GameObject prefab, Transform parent, Vector3 position, float rotation)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, rotation, 0f);
        }

        private static void RenderShowcase(Camera camera)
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
                var screenshotDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Мусор", "Скрины"));
                Directory.CreateDirectory(screenshotDirectory);
                File.WriteAllBytes(Path.Combine(screenshotDirectory, "Этап 0 - Тестовая сцена с моделями Kenney.png"), image.EncodeToPNG());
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

        private static void WriteStatus(string state, string message)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/Stage0Setup.status.json", JsonUtility.ToJson(new SetupStatus
            {
                state = state,
                message = message,
                utcTime = DateTime.UtcNow.ToString("O")
            }, true));
        }

        [Serializable]
        private sealed class SetupStatus
        {
            public string state;
            public string message;
            public string utcTime;
        }

        [Serializable]
        private sealed class RoadTileMeasurements
        {
            public string source;
            public float width;
            public float height;
            public float depth;
            public float recommendedCellSize;
        }
    }

    [InitializeOnLoad]
    public static class Stage0SetupAutoRun
    {
        static Stage0SetupAutoRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorPrefs.GetBool("CityGeneration.Stage0Setup.Completed.v1", false))
                    return;
                Stage0Setup.Build();
            };
        }
    }
}
