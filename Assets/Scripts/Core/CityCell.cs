namespace CityGeneration.Core
{
    public enum CellType
    {
        Empty,
        Road,
        Building,
        Park,
        Plot,
        Courtyard
    }

    public enum RoadDirection
    {
        None,
        North,
        East,
        South,
        West
    }

    public enum DistrictType
    {
        None,
        Commercial,
        Industrial,
        Suburban,
        Park
    }

    /// <summary>
    /// Pure data about one grid cell. It intentionally contains no Unity object references.
    /// </summary>
    public sealed class CityCell
    {
        public CellType Type { get; set; } = CellType.Empty;
        public RoadDirection Facing { get; set; } = RoadDirection.None;
        public int RoadMask { get; set; }
        public float DistanceToCenter { get; set; }
        public DistrictType District { get; set; } = DistrictType.None;
        public int BlockId { get; set; } = -1;
        public int BuildingPrefabIndex { get; set; } = -1;

        public CityCell Clone()
        {
            return new CityCell
            {
                Type = Type,
                Facing = Facing,
                RoadMask = RoadMask,
                DistanceToCenter = DistanceToCenter,
                District = District,
                BlockId = BlockId,
                BuildingPrefabIndex = BuildingPrefabIndex
            };
        }
    }
}
