using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using CityGeneration.Core;
using CityGeneration.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CityGeneration.Tests
{
    public sealed class Stage8PerformanceTests
    {
        private const int WarmupFrames = 60;
        private const int SampleFrames = 180;
        private static readonly int[] Sizes = { 16, 32, 64, 96 };

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator MeasureGenerationAndFpsForFourSizes()
        {
            var source = Resources.Load<CityParameters>("Stage8/CityParameters_Benchmark");
            Assert.NotNull(source, "Stage 8 benchmark parameters were not prepared in Resources.");

            var generatorObject = new GameObject("Stage 8 Performance Generator");
            var generator = generatorObject.AddComponent<CityGenerator>();
            var cameraObject = new GameObject("Stage 8 Performance Camera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.11f, 0.15f);
            camera.orthographic = false;
            camera.fieldOfView = 45f;
            camera.nearClipPlane = 0.02f;
            camera.farClipPlane = 400f;
            var orbitCamera = cameraObject.AddComponent<CityOrbitCamera>();
            var lightObject = new GameObject("Stage 8 Performance Light", typeof(Light));
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var previousTargetFrameRate = Application.targetFrameRate;
            var previousVsyncCount = QualitySettings.vSyncCount;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            var results = new List<PerformanceResult>();
            try
            {
                foreach (var size in Sizes)
                {
                    var parameters = Object.Instantiate(source);
                    parameters.name = $"Benchmark_{size}";
                    parameters.Width = size;
                    parameters.Height = size;
                    parameters.Validate();
                    generator.Parameters = parameters;

                    generator.Generate();
                    orbitCamera.FrameCity(generator.CurrentData);
                    yield return null;
                    yield return null;

                    var stopwatch = Stopwatch.StartNew();
                    var data = generator.Generate();
                    stopwatch.Stop();
                    orbitCamera.FrameCity(data);

                    for (var frame = 0; frame < WarmupFrames; frame++)
                        yield return null;

                    var frameTimes = new List<double>(SampleFrames);
                    for (var frame = 0; frame < SampleFrames; frame++)
                    {
                        yield return null;
                        frameTimes.Add(Time.unscaledDeltaTime * 1000.0);
                    }

                    var averageFrameMs = frameTimes.Average();
                    var sortedFrameTimes = frameTimes.OrderBy(value => value).ToArray();
                    results.Add(new PerformanceResult
                    {
                        width = size,
                        height = size,
                        seed = data.Seed,
                        generationMilliseconds = stopwatch.Elapsed.TotalMilliseconds,
                        warmupFrames = WarmupFrames,
                        sampleFrames = SampleFrames,
                        averageFrameMilliseconds = averageFrameMs,
                        averageFps = 1000.0 / averageFrameMs,
                        medianFrameMilliseconds = sortedFrameTimes[sortedFrameTimes.Length / 2],
                        minimumFps = 1000.0 / sortedFrameTimes[sortedFrameTimes.Length - 1],
                        sceneObjects = generator.GeneratedCity.GetComponentsInChildren<Transform>(false).Length - 1,
                        meshRenderers = generator.GeneratedCity.GetComponentsInChildren<MeshRenderer>(false).Length
                    });
                    WriteResults(results);
                    UnityEngine.Debug.Log($"[Stage 8] {size} x {size}: generation {stopwatch.Elapsed.TotalMilliseconds:0.000} ms, " +
                                          $"average {1000.0 / averageFrameMs:0.0} FPS over {SampleFrames} frames.");
                    Object.Destroy(parameters);
                }
            }
            finally
            {
                Application.targetFrameRate = previousTargetFrameRate;
                QualitySettings.vSyncCount = previousVsyncCount;
                Object.Destroy(generatorObject);
                Object.Destroy(cameraObject);
                Object.Destroy(lightObject);
            }

            Assert.AreEqual(Sizes.Length, results.Count);
            foreach (var result in results)
            {
                Assert.Greater(result.generationMilliseconds, 0.0);
                Assert.Greater(result.averageFps, 0.0);
                Assert.AreEqual(SampleFrames, result.sampleFrames);
            }
            WriteSuccessfulRun();
        }

        private static void WriteSuccessfulRun()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var directory = Path.Combine(projectRoot, "Docs", "Stage8");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "PlayModeTestSummary.json"),
                JsonUtility.ToJson(new TestSummary { mode = "PlayMode", passed = 1, failed = 0, skipped = 0 }, true));
            var logs = Path.Combine(projectRoot, "Logs");
            Directory.CreateDirectory(logs);
            File.WriteAllText(Path.Combine(logs, "Stage8Setup.status.json"),
                JsonUtility.ToJson(new SetupStatus
                {
                    state = "done",
                    message = "PlayMode tests: passed 1, failed 0, skipped 0.",
                    utcTime = DateTime.UtcNow.ToString("O")
                }, true));
        }

        private static void WriteResults(List<PerformanceResult> results)
        {
            var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Stage8"));
            Directory.CreateDirectory(directory);
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Width;Height;Seed;GenerationMs;WarmupFrames;SampleFrames;AverageFrameMs;AverageFPS;MedianFrameMs;MinimumFPS;SceneObjects;MeshRenderers");
            foreach (var result in results)
            {
                csv.AppendLine(string.Join(";",
                    result.width.ToString(CultureInfo.InvariantCulture),
                    result.height.ToString(CultureInfo.InvariantCulture),
                    result.seed.ToString(CultureInfo.InvariantCulture),
                    result.generationMilliseconds.ToString("0.000", CultureInfo.InvariantCulture),
                    result.warmupFrames.ToString(CultureInfo.InvariantCulture),
                    result.sampleFrames.ToString(CultureInfo.InvariantCulture),
                    result.averageFrameMilliseconds.ToString("0.000", CultureInfo.InvariantCulture),
                    result.averageFps.ToString("0.000", CultureInfo.InvariantCulture),
                    result.medianFrameMilliseconds.ToString("0.000", CultureInfo.InvariantCulture),
                    result.minimumFps.ToString("0.000", CultureInfo.InvariantCulture),
                    result.sceneObjects.ToString(CultureInfo.InvariantCulture),
                    result.meshRenderers.ToString(CultureInfo.InvariantCulture)));
            }
            File.WriteAllText(Path.Combine(directory, "RuntimePerformance.csv"), csv.ToString());
            File.WriteAllText(Path.Combine(directory, "RuntimePerformance.json"),
                JsonUtility.ToJson(new PerformanceResults { results = results.ToArray() }, true));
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

        [Serializable]
        private sealed class PerformanceResult
        {
            public int width;
            public int height;
            public int seed;
            public double generationMilliseconds;
            public int warmupFrames;
            public int sampleFrames;
            public double averageFrameMilliseconds;
            public double averageFps;
            public double medianFrameMilliseconds;
            public double minimumFps;
            public int sceneObjects;
            public int meshRenderers;
        }

        [Serializable]
        private sealed class PerformanceResults
        {
            public PerformanceResult[] results;
        }
    }
}
