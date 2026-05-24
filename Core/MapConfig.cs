using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace GeoGuard.Core
{
    // Типы карт, которые игрок может выбрать в меню
    public enum MapType { Forest, Desert, Volcano, Test }
    
    // Виды клеток на карте: трава, дорога, река, камни, кактусы, песок, лава, мост
    public enum TileType { Grass, Road, River, Rock, Cactus, Quicksand, Lava, Bridge, Portal, Base }

    // Класс, описывающий эффект клетки (замедление, урон, запрет стройки)
    public class TileEffect
    {
        public string Type { get; set; }      // Тип эффекта: "slow", "damage", "none"
        public float Value { get; set; }      // Сила эффекта (множитель скорости или % урона)
        public bool BlocksTower { get; set; } // Можно ли строить башню на этой клетке
    }

    // Конфигурация одной карты: путь врагов, сетка тайлов, цветовая тема, баффы для башен
    public class MapConfig
    {
        public MapType Type { get; set; }
        public List<Vector2> Waypoints { get; set; } = new(); // Точки, через которые проходит путь врагов
        public Dictionary<Point, TileType> TileGrid { get; set; } = new(); // Сетка тайлов 20×11
        public Color ThemeColor { get; set; } // Основной цвет фона карты
        
        // Баффы для башен (используются на карте Вулкан)
        public float TowerDamageBuff { get; set; } = 1.0f;    // +25% урона
        public float TowerRangeBuff { get; set; } = 1.0f;     // +20% дальности
        public float TowerFireRateBuff { get; set; } = 1.0f;  // +10% скорострельности

        // Возвращает эффект клетки по координатам
        public TileEffect GetEffectAt(Point pos)
        {
            if (!TileGrid.TryGetValue(pos, out var type)) return new TileEffect { BlocksTower = false };
            return type switch
            {
                TileType.River => new TileEffect { Type = "slow", Value = 0.6f, BlocksTower = true },
                TileType.Bridge => new TileEffect { Type = "slow", Value = 0.7f, BlocksTower = false }, // Мост замедляет, но можно строить
                TileType.Rock => new TileEffect { Type = "none", Value = 1f, BlocksTower = false },     // На камни можно ставить башни
                TileType.Cactus => new TileEffect { Type = "damage", Value = 0.15f, BlocksTower = false }, // Кактус наносит 15% урона от текущего HP
                TileType.Quicksand => new TileEffect { Type = "slow", Value = 0.4f, BlocksTower = false }, // Песок замедляет на 60%
                TileType.Lava => new TileEffect { Type = "none", Value = 1f, BlocksTower = true },      // Лава блокирует стройку
                TileType.Road => new TileEffect { Type = "none", Value = 1f, BlocksTower = true },      // На дорогу нельзя строить
                _ => new TileEffect { BlocksTower = false }
            };
        }
    }
}