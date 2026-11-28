using System;
using CityGeneration.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CityGeneration.Editor
{
    [CustomEditor(typeof(CityGenerator))]
    public sealed class CityGeneratorEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var generator = (CityGenerator)target;

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Управление городом", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(generator.Parameters == null))
            {
                if (GUILayout.Button("Generate", GUILayout.Height(30f)))
                    Generate(generator);
                if (GUILayout.Button("Random Seed", GUILayout.Height(24f)))
                    RandomizeSeed(generator);
            }
            if (GUILayout.Button("Clear", GUILayout.Height(24f)))
                Clear(generator);

            EditorGUILayout.HelpBox(
                "В Play Mode доступны runtime-панель, пресеты и орбитальная камера. " +
                "После Generate сохраните сцену, если результат нужно оставить в редакторе.",
                MessageType.Info);
        }

        private static void Generate(CityGenerator generator)
        {
            generator.Generate();
            EditorUtility.SetDirty(generator);
            EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
        }

        private static void RandomizeSeed(CityGenerator generator)
        {
            var parameters = generator.Parameters;
            Undo.RecordObject(parameters, "Randomize City Seed");
            parameters.Seed = new System.Random().Next(0, 1000000);
            EditorUtility.SetDirty(parameters);
        }

        private static void Clear(CityGenerator generator)
        {
            generator.Clear();
            EditorUtility.SetDirty(generator);
            EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
        }
    }
}
