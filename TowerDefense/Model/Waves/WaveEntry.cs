using System;

namespace TowerDefense.Model.Waves;

public class WaveEntry
{
    private readonly string enemyId;
    private readonly int count;
    private readonly double spawnIntervalSeconds;
    private readonly double initialDelaySeconds;

    public WaveEntry(
        string enemyId,
        int count,
        double spawnIntervalSeconds,
        double initialDelaySeconds = 0.0)
    {
        if (string.IsNullOrWhiteSpace(enemyId))
        {
            throw new ArgumentException("L'identifiant d'un ennemi dans une vague ne peut pas être vide.", nameof(enemyId));
        }

        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "Le nombre d'ennemis doit être suppérieur à 0");
        }

        if (spawnIntervalSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(spawnIntervalSeconds), "Le temps de respawn doit etre positif");
        }

        if (initialDelaySeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialDelaySeconds), "Le délai de base ne peut pas être négatif");
        }

        this.enemyId = enemyId;
        this.count = count;
        this.spawnIntervalSeconds = spawnIntervalSeconds;
        this.initialDelaySeconds = initialDelaySeconds;
    }

    public string EnemyId
    {
        get { return enemyId; }
    }

    public int Count
    {
        get { return count; }
    }

    public double SpawnIntervalSeconds
    {
        get { return spawnIntervalSeconds; }
    }

    public double InitialDelaySeconds
    {
        get { return initialDelaySeconds; }
    }
}