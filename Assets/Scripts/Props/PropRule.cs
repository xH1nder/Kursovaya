using System;
using System.Collections.Generic;
using CityGeneration.Core;
using UnityEngine;

namespace CityGeneration.Props
{
    public enum PropPlacementMode
    {
        Tree,
        StreetLight,
        CrossroadTrafficLight,
        SecondaryTrafficLight,
        SecondarySign,
        DeadEndSign
    }

    /// <summary>
    /// A reusable placement rule: cell condition, prefab list and probability.
    /// </summary>
    public sealed class PropRule
    {
        public string Name { get; }
        public Func<CityData, int, int, bool> Condition { get; }
        public Func<CityParameters, IReadOnlyList<GameObject>> Prefabs { get; }
        public Func<CityParameters, float> Probability { get; }
        public PropPlacementMode PlacementMode { get; }

        public PropRule(string name, Func<CityData, int, int, bool> condition,
            Func<CityParameters, IReadOnlyList<GameObject>> prefabs,
            Func<CityParameters, float> probability, PropPlacementMode placementMode)
        {
            Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Rule name is required.", nameof(name)) : name;
            Condition = condition ?? throw new ArgumentNullException(nameof(condition));
            Prefabs = prefabs ?? throw new ArgumentNullException(nameof(prefabs));
            Probability = probability ?? throw new ArgumentNullException(nameof(probability));
            PlacementMode = placementMode;
        }
    }
}
