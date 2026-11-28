using UnityEngine;

namespace CityGeneration.Core
{
    /// <summary>
    /// Describes a source asset in grid units without coupling generation code to Unity objects.
    /// </summary>
    public sealed class CityAssetMetadata : MonoBehaviour
    {
        [SerializeField] private string pack;
        [SerializeField] private string sourceModel;
        [SerializeField] private Vector3 localSize;
        [SerializeField] private Vector2Int footprintInCells;

        public string Pack => pack;
        public string SourceModel => sourceModel;
        public Vector3 LocalSize => localSize;
        public Vector2Int FootprintInCells => footprintInCells;

        public void Configure(string packName, string modelPath, Vector3 size)
        {
            pack = packName;
            sourceModel = modelPath;
            localSize = size;
            footprintInCells = new Vector2Int(
                Mathf.Max(1, Mathf.CeilToInt(size.x)),
                Mathf.Max(1, Mathf.CeilToInt(size.z)));
        }
    }
}
