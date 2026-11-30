using TowerDefense.Model.Core;

namespace TowerDefense.Model.Entities;

public interface ITower
{
    string Id { get; }
    string Name { get; }
    GridPosition GridPosition { get; }
    WorldPosition WorldPosition { get; }
    int Level { get; }
    int UpgradeCost { get; }
    bool CanUpgrade { get; }
    int SellValue { get; }
    double Range { get; }
    int Damage { get; }
    double CooldownSeconds { get; }
    string TargetingStrategyName { get; }
}