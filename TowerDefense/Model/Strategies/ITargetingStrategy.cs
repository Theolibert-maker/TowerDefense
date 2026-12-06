using System.Collections.Generic;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Strategies;

public interface ITargetingStrategy
{
    string Name { get; }
    Enemy? SelectTarget(WorldPosition origin, double range, IReadOnlyList<Enemy> candidates);
}