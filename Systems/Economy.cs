using GeoGuard.Core;
using GeoGuard.Core.Events;
using GeoGuard.Entities;

namespace GeoGuard.Systems
{
    /// <summary>
    /// Система Экономики.
    /// Отслеживает золото игрока, стоимость башен и начисляет награды.
    /// </summary>
    public class Economy
    {
        public int Gold { get; private set; } = 250;
        public int IncomePerKill { get; set; } = 15;

        // Стоимость башен
        public static int GetTowerCost(TowerType type) => type switch
        {
            TowerType.Cannon => 50,
            TowerType.Sniper => 100,
            TowerType.Mage => 70,
            _ => 50
        };

        private readonly EventBus _eventBus;
        public Economy(EventBus eventBus) => _eventBus = eventBus;

        public bool TrySpend(int amount) { if (Gold >= amount) { Gold -= amount; NotifyGoldChanged(); return true; } return false; }
        public void AddGold(int amount) { Gold += amount; NotifyGoldChanged(); }
        private void NotifyGoldChanged() => _eventBus.Publish(new GoldChangedEvent(Gold));
        public bool CanAfford(TowerType type) => Gold >= GetTowerCost(type);
    }
}