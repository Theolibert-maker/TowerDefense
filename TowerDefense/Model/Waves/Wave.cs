using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace TowerDefense.Model.Waves;

public class Wave
{
    private readonly int waveNumber;
    private readonly ImmutableList<WaveEntry> entries;
    private readonly int totalEnemyCount;

    public Wave(int waveNumber, IEnumerable<WaveEntry> entries)
    {
        if (waveNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(waveNumber), "La numéro de la vague doit être supérieur à 0");
        }

        if (entries == null)
        {
            throw new ArgumentNullException(nameof(entries));
        }

        ImmutableList<WaveEntry> immutableEntries = entries.ToImmutableList();
        if (immutableEntries.Count == 0)
        {
            throw new ArgumentException("Une vague doit avoir minimum une entrée", nameof(entries));
        }

        int totalCount = 0;
        for (int index = 0; index < immutableEntries.Count; index++)
        {
            if (immutableEntries[index] == null)
            {
                throw new ArgumentException("Une entrée de vague ne peut etre 0", nameof(entries));
            }
            totalCount += immutableEntries[index].Count;
        }

        this.waveNumber = waveNumber;
        this.entries = immutableEntries;
        totalEnemyCount = totalCount;
    }

    public int WaveNumber
    {
        get { return waveNumber; }
    }

    public ImmutableList<WaveEntry> Entries
    {
        get { return entries; }
    }

    public int TotalEnemyCount
    {
        get { return totalEnemyCount; }
    }
}