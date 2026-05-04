using Microsoft.Xna.Framework;
using GeoGuard.Entities;

namespace GeoGuard.Core.Events
{
    // Событие: Враг убит (передает количество золота)
    public class EnemyKilledEvent { public int GoldReward { get; } public EnemyKilledEvent(int reward) => GoldReward = reward; }
    
    // Событие: Башня установлена (передает тип и позицию)
    public class TowerPlacedEvent { public TowerType Type { get; } public Vector2 Position { get; } public TowerPlacedEvent(TowerType type, Vector2 pos) { Type = type; Position = pos; } }
    
    // Событие: Изменилось количество золота
    public class GoldChangedEvent { public int NewAmount { get; } public GoldChangedEvent(int amount) => NewAmount = amount; }
    
    // Событие: Началась новая волна
    public class WaveStartedEvent { public int WaveNumber { get; } public WaveStartedEvent(int wave) => WaveNumber = wave; }
    
    // Событие: Волна завершена
    public class WaveCompletedEvent { public int WaveNumber { get; } public WaveCompletedEvent(int wave) => WaveNumber = wave; }
}