using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Map;

namespace TowerDefense.Model.Factories;

public class ConfigurableEnemyFactory : IEnemyFactory
{
    private readonly Dictionary<string, EnemyBlueprint> blueprintsById;
    private readonly ImmutableList<EnemyBlueprint> availableBlueprints;

    public ConfigurableEnemyFactory(IEnumerable<EnemyBlueprint> blueprints)
    {
        if (blueprints == null)
        {
            throw new ArgumentNullException(nameof(blueprints));
        }

        blueprintsById = new Dictionary<string, EnemyBlueprint>(StringComparer.OrdinalIgnoreCase);
        List<EnemyBlueprint> orderedList = new List<EnemyBlueprint>();

        foreach (EnemyBlueprint blueprint in blueprints)
        {
            if (blueprint == null)
            {
                throw new ArgumentException("Une fiche d'ennemi doit exister", nameof(blueprints));
            }

            if (blueprintsById.ContainsKey(blueprint.Id))
            {
                throw new ArgumentException(
                    string.Format("Un ennemi a déjà cet identifiant : '{0}'", blueprint.Id),
                    nameof(blueprints));
            }

            blueprintsById.Add(blueprint.Id, blueprint);
            orderedList.Add(blueprint);
        }

        if (orderedList.Count == 0)
        {
            throw new ArgumentException("Il doit existé au moins un ennemi", nameof(blueprints));
        }

        availableBlueprints = orderedList.ToImmutableList();
    }

    public IReadOnlyList<EnemyBlueprint> AvailableBlueprints
    {
        get { return availableBlueprints; }
    }

    public bool ContainsBlueprint(string enemyId)
    {
        if (string.IsNullOrWhiteSpace(enemyId))
        {
            return false;
        }

        return blueprintsById.ContainsKey(enemyId);
    }

    public EnemyBlueprint GetBlueprint(string enemyId)
    {
        if (string.IsNullOrWhiteSpace(enemyId))
        {
            throw new ArgumentException("L'identifiant d'ennemi ne peut pas être vide.", nameof(enemyId));
        }

        if (!blueprintsById.TryGetValue(enemyId, out EnemyBlueprint? blueprint))
        {
            throw new KeyNotFoundException(
                string.Format("Type d'ennemi inconnu : '{0}'", enemyId));
        }

        return blueprint;
    }

    public Enemy CreateEnemy(string enemyId, EnemyPath path)
    {
        if (path == null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        EnemyBlueprint blueprint = GetBlueprint(enemyId);
        return new Enemy(blueprint, path);
    }
}