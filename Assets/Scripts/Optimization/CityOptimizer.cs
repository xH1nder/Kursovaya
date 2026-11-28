using System;
using UnityEngine;

namespace CityGeneration.Optimization
{
    /// <summary>
    /// Rendering optimizations for a completed city. Generation data remains unchanged.
    /// </summary>
    public static class CityOptimizer
    {
        public static int ApplyStaticBatching(Transform generatedCity, bool enabled)
        {
            if (generatedCity == null)
                throw new ArgumentNullException(nameof(generatedCity));
            if (!enabled)
                return 0;

            var renderers = generatedCity.GetComponentsInChildren<MeshRenderer>(false);
            if (renderers.Length == 0)
                return 0;

            StaticBatchingUtility.Combine(generatedCity.gameObject);
            return renderers.Length;
        }
    }
}
