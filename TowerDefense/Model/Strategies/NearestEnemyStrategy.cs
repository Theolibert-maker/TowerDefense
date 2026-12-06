using System;
using System.Collections.Generic;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Strategies;

public class NearestEnemyStrategy : ITargetingStrategy
{
    public string Name
    {
        get { return "Plus proche"; }
    }

    public Enemy? SelectTarget(WorldPosition origin, double range, IReadOnlyList<Enemy> candidates)
    {
        if (origin == null)
        {
            throw new ArgumentNullException(nameof(origin));
        }

        if (candidates == null)
        {
            throw new ArgumentNullException(nameof(candidates));
        }

        Enemy? selectedEnemy = null;
        double shortestDistance = double.MaxValue;

        for (int index = 0; index < candidates.Count; index++)
        {
            Enemy candidate = candidates[index];
            if (!candidate.IsAlive || candidate.HasReachedEnd)
            {
                continue;
            }

            if (!GeometryHelper.IsWithinRange(origin, candidate.Position, range))
            {
                continue;
            }

            double distance = GeometryHelper.CalculateDistance(origin, candidate.Position);
            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                selectedEnemy = candidate;
            }
        }

        return selectedEnemy;
    }
}