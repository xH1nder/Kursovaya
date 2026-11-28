using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityGeneration.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace CityGeneration.Editor
{
    public static class Stage1Setup
    {
        public const string ParametersPath = "Assets/Settings/CityParameters_Default.asset";
        private const string ScenePath = "Assets/Scenes/Stage1_Core.unity";
        private const string CompletionKey = "CityGeneration.Stage1Setup.Completed.v1";

        [MenuItem("Coursework/Stage 1/Create Core Assets And Run Tests")]
        public static void Build()
        {
            try
            {
                WriteStatus("running", "Creating CityParameters and Stage1_Core scene.");
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                var parameters = CreateDefaultParameters();
                CreateGeneratorScene(parameters);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                RunEditModeTests(parameters);
            }
            catch (Exception exception)
            {
                WriteStatus("error", exception.ToString());
                Debug.LogError($"[Stage 1] {exception}");
                throw;
            }
        }

        private static CityParameters CreateDefaultParameters()
        {
            var parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(ParametersPath);
            if (parameters == null)
            {
                parameters = ScriptableObject.CreateInstance<CityParameters>();
                AssetDatabase.CreateAsset(parameters, ParametersPath);
            }

            var serialized = new SerializedObject(parameters);
            SetList(serialized, "straightRoadPrefabs", "Assets/Prefabs/Roads", "road-straight");
            SetList(serialized, "bendRoadPrefabs", "Assets/Prefabs/Roads", "road-bend");
            SetList(serialized, "tJunctionRoadPrefabs", "Assets/Prefabs/Roads", "road-intersection");
            SetList(serialized, "crossroadPrefabs", "Assets/Prefabs/Roads", "road-crossroad");
            SetList(serialized, "deadEndRoadPrefabs", "Assets/Prefabs/Roads", "road-end");
            SetList(serialized, "commercialBuildingPrefabs", "Assets/Prefabs/Buildings/Commercial");
            SetList(serialized, "industrialBuildingPrefabs", "Assets/Prefabs/Buildings/Industrial");
            SetList(serialized, "suburbanBuildingPrefabs", "Assets/Prefabs/Buildings/Suburban");
            SetList(serialized, "treePrefabs", "Assets/Prefabs/Props/Nature", "tree-large", "tree-small");
            SetList(serialized, "lampPrefabs", "Assets/Prefabs/Props/Roads",
                "light-square", "light-square-double", "light-square-cross",
                "light-curved", "light-curved-double", "light-curved-cross");
            SetList(serialized, "trafficLightPrefabs", "Assets/Prefabs/Props/Roads",
                "traffic-light", "traffic-light-object-vertical", "traffic-light-object-horizontal");
            SetList(serialized, "signPrefabs", "Assets/Prefabs/Props/Roads",
                "road-sign-stop", "road-sign-street", "road-sign-warning", "road-sign-empty");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(parameters);
            return parameters;
        }

        private static void SetList(SerializedObject serialized, string propertyName, string folder, params string[] names)
        {
            var prefabs = names.Length > 0
                ? names.Select(name => AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{name}.prefab")).ToList()
                : LoadPrefabs(folder);

            if (prefabs.Any(prefab => prefab == null))
                throw new InvalidOperationException($"Missing prefab while populating {propertyName}.");

            var property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new MissingFieldException(propertyName);
            property.arraySize = prefabs.Count;
            for (var index = 0; index < prefabs.Count; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = prefabs[index];
        }

        private static List<GameObject> LoadPrefabs(string folder)
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .Select(path => AssetDatabase.LoadAssetAtPath<GameObject>(path))
                .ToList();
        }

        private static void CreateGeneratorScene(CityParameters parameters)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Stage0_Test.unity", OpenSceneMode.Single);
            var generator = UnityEngine.Object.FindFirstObjectByType<CityGenerator>();
            if (generator == null)
                generator = new GameObject("City Generator").AddComponent<CityGenerator>();
            generator.Parameters = parameters;
            EditorUtility.SetDirty(generator);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void RunEditModeTests(CityParameters parameters)
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            var callbacks = new Stage1TestCallbacks(parameters);
            api.RegisterCallbacks(callbacks);
            var settings = new ExecutionSettings(new Filter { testMode = TestMode.EditMode })
            {
                runSynchronously = true
            };
            api.Execute(settings);
        }

        public static void ShowParameters(CityParameters parameters)
        {
            parameters = AssetDatabase.LoadAssetAtPath<CityParameters>(ParametersPath);
            Selection.activeObject = parameters;
            EditorGUIUtility.PingObject(parameters);
            var inspectorType = typeof(EditorWindow).Assembly.GetType("UnityEditor.InspectorWindow");
            if (inspectorType != null)
            {
                var inspector = EditorWindow.GetWindow(inspectorType, true, "Inspector - CityParameters_Default");
                inspector.position = new Rect(900, 55, 620, 780);
                inspector.ShowUtility();
                inspector.Focus();
            }
        }

        private static void WriteStatus(string state, string message)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/Stage1Setup.status.json", JsonUtility.ToJson(new SetupStatus
            {
                state = state,
                message = message,
                utcTime = DateTime.UtcNow.ToString("O")
            }, true));
        }

        private sealed class Stage1TestCallbacks : ICallbacks
        {
            private readonly CityParameters parameters;

            public Stage1TestCallbacks(CityParameters parameters)
            {
                this.parameters = parameters;
            }

            public void RunStarted(ITestAdaptor testsToRun)
            {
                WriteStatus("running", "EditMode tests are running.");
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                var message = $"EditMode tests: passed {result.PassCount}, failed {result.FailCount}, skipped {result.SkipCount}.";
                WriteStatus(result.FailCount == 0 ? "done" : "error", message);
                Debug.Log($"[Stage 1] {message}");
                if (result.FailCount == 0)
                {
                    EditorPrefs.SetBool(CompletionKey, true);
                    ShowParameters(parameters);
                }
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
    public static class Stage1SetupAutoRun
    {
        static Stage1SetupAutoRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorPrefs.GetBool("CityGeneration.Stage1Setup.Completed.v1", false))
                    return;
                Stage1Setup.Build();
            };
        }
    }
}
