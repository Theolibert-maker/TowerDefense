using System.Collections.Generic;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Map;

namespace TowerDefense.Model.Factories;

public interface IEnemyFactory
{
    IReadOnlyList<EnemyBlueprint> AvailableBlueprints { get; }
    bool ContainsBlueprint(string enemyId);
    EnemyBlueprint GetBlueprint(string enemyId);
    Enemy CreateEnemy(string enemyId, EnemyPath path);
}