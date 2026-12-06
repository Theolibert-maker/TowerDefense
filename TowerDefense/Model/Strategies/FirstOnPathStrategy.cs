using System;
using System.Collections.Generic;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Strategies;

public class FirstOnPathStrategy : ITargetingStrategy
{
    public string Name
    {
        get { return "Premier sur le chemin"; }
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
        double highestDistanceTraveled = -1.0;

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

            if (candidate.DistanceTraveled > highestDistanceTraveled)
            {
                highestDistanceTraveled = candidate.DistanceTraveled;
                selectedEnemy = candidate;
            }
        }

        return selectedEnemy;
    }
}