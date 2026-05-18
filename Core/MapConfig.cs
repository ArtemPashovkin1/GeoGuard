using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace GeoGuard.Core
{
    public enum MapType { Forest, Desert, Volcano }
    public enum TileType { Grass, Road, River, Rock, Cactus, Quicksand, Lava, Bridge, Portal, Base }

    public class TileEffect
    {
        public string Type { get; set; }
        public float Value { get; set; }
        public bool BlocksTower { get; set; }
    }

    public class MapConfig
    {
        public MapType Type { get; set; }
        public List<Vector2> Waypoints { get; set; } = new();
        public Dictionary<Point, TileType> TileGrid { get; set; } = new();
        public Color ThemeColor { get; set; }
        public float TowerDamageBuff { get; set; } = 1.0f;
        public float TowerRangeBuff { get; set; } = 1.0f;
        public float TowerFireRateBuff { get; set; } = 1.0f;

        public TileEffect GetEffectAt(Point pos)
        {
            if (!TileGrid.TryGetValue(pos, out var type)) return new TileEffect { BlocksTower = false };
            return type switch
            {
                TileType.River => new TileEffect { Type = "slow", Value = 0.5f, BlocksTower = true },
                TileType.Bridge => new TileEffect { Type = "slow", Value = 0.75f, BlocksTower = false },
                TileType.Rock => new TileEffect { Type = "none", Value = 1f, BlocksTower = false },
                TileType.Cactus => new TileEffect { Type = "damage", Value = 0.15f, BlocksTower = false },
                TileType.Quicksand => new TileEffect { Type = "slow", Value = 0.50f, BlocksTower = false },
                TileType.Lava => new TileEffect { Type = "none", Value = 1f, BlocksTower = true },
                TileType.Road => new TileEffect { Type = "none", Value = 1f, BlocksTower = true },
                _ => new TileEffect { BlocksTower = false }
            };
        }
    }
}