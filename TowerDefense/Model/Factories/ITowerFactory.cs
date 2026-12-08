using System.Collections.Generic;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Strategies;

namespace TowerDefense.Model.Factories;

public interface ITowerFactory
{
    IReadOnlyList<TowerBlueprint> AvailableBlueprints { get; }
    bool ContainsBlueprint(string towerId);
    TowerBlueprint GetBlueprint(string towerId);
    Tower CreateTower(string towerId, GridPosition position);
    ITargetingStrategy CreateTargetingStrategy(string targetingType);
}