using GeoGuard.Core;
using GeoGuard.Core.Events;
using GeoGuard.Entities;

namespace GeoGuard.Systems
{
    /// <summary>
    /// Система экономики: золото, стоимость башен и улучшений.
    /// </summary>
    public class Economy
    {
        public int Gold { get; private set; } = 250; // Стартовое золото
        public int IncomePerKill { get; set; } = 15;

        // Стоимость башен в зависимости от типа
        public static int GetTowerCost(TowerType type) => type switch
        {
            TowerType.Cannon => 50,
            TowerType.Sniper => 100,
            TowerType.Summoner => 80,
            TowerType.Mage => 70,
            _ => 50
        };

        private readonly EventBus _eventBus;
        public Economy(EventBus eventBus) => _eventBus = eventBus;

        // Попытка потратить золото
        public bool TrySpend(int amount) { if (Gold >= amount) { Gold -= amount; NotifyGoldChanged(); return true; } return false; }
        
        // Добавление золота
        public void AddGold(int amount) { Gold += amount; NotifyGoldChanged(); }
        
        private void NotifyGoldChanged() => _eventBus.Publish(new GoldChangedEvent(Gold));
        
        public bool CanAfford(TowerType type) => Gold >= GetTowerCost(type);
    }
}