using GeoGuard.Core;
using GeoGuard.Core.Events;
using GeoGuard.Entities;

namespace GeoGuard.Systems
{
    /// <summary>
    /// Система экономики игры.
    /// Управляет золотом, стоимостью башен и наградой за убийства.
    /// Цены сбалансированы так, чтобы прокачка существующих башен была выгоднее покупки новых.
    /// </summary>
    public class Economy
    {
        public int Gold { get; private set; } = 250; // Стартовое золото
        public int IncomePerKill { get; set; } = 15; // Награда за убийство врага

        // Cannon: 65g (средний урон), Sniper: 120g (высокий урон, большая дальность), Mage: 85g (эффекты)
        public static int GetTowerCost(TowerType type) => type switch
        {
            TowerType.Cannon => 65,
            TowerType.Sniper => 120,
            TowerType.Mage => 85,
            _ => 65
        };

        private readonly EventBus _eventBus;
        public Economy(EventBus eventBus) => _eventBus = eventBus;

        // Попытка потратить золото
        public bool TrySpend(int amount) { if (Gold >= amount) { Gold -= amount; NotifyGoldChanged(); return true; } return false; }
        // Добавление золота
        public void AddGold(int amount) { Gold += amount; NotifyGoldChanged(); }
        // Уведомление об изменении золота
        private void NotifyGoldChanged() => _eventBus.Publish(new GoldChangedEvent(Gold));
        // Проверка, хватает ли золота на башню
        public bool CanAfford(TowerType type) => Gold >= GetTowerCost(type);
    }
}