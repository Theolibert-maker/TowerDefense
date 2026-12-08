using System.Collections.Generic;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Persistence;

public interface IBlueprintLoader
{
    IReadOnlyList<EnemyBlueprint> LoadEnemyBlueprints(string filePath);
    IReadOnlyList<TowerBlueprint> LoadTowerBlueprints(string filePath);
}