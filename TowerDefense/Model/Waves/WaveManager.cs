using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Factories;
using TowerDefense.Model.Map;

namespace TowerDefense.Model.Waves;

public class WaveManager : ObservableObject
{
    private readonly ImmutableList<Wave> waves;
    private readonly IEnemyFactory enemyFactory;

    private int currentWaveIndex;
    private bool isWaveInProgress;
    private int currentEntryIndex;
    private int spawnedInCurrentEntry;
    private double timeUntilNextSpawn;

    public WaveManager(IEnumerable<Wave> waves, IEnemyFactory enemyFactory)
    {
        if (waves == null)
        {
            throw new ArgumentNullException(nameof(waves));
        }

        if (enemyFactory == null)
        {
            throw new ArgumentNullException(nameof(enemyFactory));
        }

        ImmutableList<Wave> immutableWaves = waves.ToImmutableList();
        if (immutableWaves.Count == 0)
        {
            throw new ArgumentException("Au moins une vague doit être configurée", nameof(waves));
        }

        for (int waveIndex = 0; waveIndex < immutableWaves.Count; waveIndex++)
        {
            Wave wave = immutableWaves[waveIndex];
            if (wave == null)
            {
                throw new ArgumentException("Une vague ne peut pas être null", nameof(waves));
            }

            for (int entryIndex = 0; entryIndex < wave.Entries.Count; entryIndex++)
            {
                string enemyId = wave.Entries[entryIndex].EnemyId;
                if (!enemyFactory.ContainsBlueprint(enemyId))
                {
                    throw new ArgumentException(
                        string.Format("La vague {0} référence un ennemi inconnu : '{1}'.", wave.WaveNumber, enemyId),
                        nameof(waves));
                }
            }
        }

        this.waves = immutableWaves;
        this.enemyFactory = enemyFactory;
        currentWaveIndex = -1;
        isWaveInProgress = false;
        currentEntryIndex = 0;
        spawnedInCurrentEntry = 0;
        timeUntilNextSpawn = 0.0;
    }

    public int TotalWaves
    {
        get { return waves.Count; }
    }

    public int CurrentWaveNumber
    {
        get
        {
            if (currentWaveIndex < 0)
            {
                return 0;
            }

            return waves[currentWaveIndex].WaveNumber;
        }
    }

    public bool IsWaveInProgress
    {
        get { return isWaveInProgress; }
        private set
        {
            if (SetProperty(ref isWaveInProgress, value))
            {
                OnPropertyChanged(nameof(CanStartNextWave));
                OnPropertyChanged(nameof(AllWavesCompleted));
            }
        }
    }

    public bool HasRemainingWaves
    {
        get { return currentWaveIndex + 1 < waves.Count; }
    }

    public bool CanStartNextWave
    {
        get { return !isWaveInProgress && HasRemainingWaves; }
    }

    public bool AllWavesCompleted
    {
        get { return !isWaveInProgress && !HasRemainingWaves; }
    }

    public void StartNextWave()
    {
        if (!CanStartNextWave)
        {
            throw new InvalidOperationException("Impossible d'envoyé une nouvelle vague");
        }

        currentWaveIndex++;
        Wave activeWave = waves[currentWaveIndex];
        currentEntryIndex = 0;
        spawnedInCurrentEntry = 0;
        timeUntilNextSpawn = activeWave.Entries[0].InitialDelaySeconds;

        OnPropertyChanged(nameof(CurrentWaveNumber));
        OnPropertyChanged(nameof(HasRemainingWaves));
        IsWaveInProgress = true;
    }

    public void Update(double deltaTime, EnemyPath path, Action<Enemy> onEnemySpawned)
    {
        if (deltaTime < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime), "Le pas de temps ne peut pas être négatif.");
        }

        if (path == null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        if (onEnemySpawned == null)
        {
            throw new ArgumentNullException(nameof(onEnemySpawned));
        }

        if (!isWaveInProgress || deltaTime == 0)
        {
            return;
        }

        Wave activeWave = waves[currentWaveIndex];
        double remainingTime = deltaTime;

        while (isWaveInProgress && remainingTime + 1e-9 >= timeUntilNextSpawn)
        {
            remainingTime = Math.Max(0.0, remainingTime - timeUntilNextSpawn);

            WaveEntry activeEntry = activeWave.Entries[currentEntryIndex];
            Enemy spawnedEnemy = enemyFactory.CreateEnemy(activeEntry.EnemyId, path);
            onEnemySpawned(spawnedEnemy);
            spawnedInCurrentEntry++;

            if (spawnedInCurrentEntry < activeEntry.Count)
            {
                timeUntilNextSpawn = activeEntry.SpawnIntervalSeconds;
            }
            else
            {
                currentEntryIndex++;
                if (currentEntryIndex < activeWave.Entries.Count)
                {
                    spawnedInCurrentEntry = 0;
                    timeUntilNextSpawn = activeWave.Entries[currentEntryIndex].InitialDelaySeconds;
                }
                else
                {
                    timeUntilNextSpawn = 0.0;
                    IsWaveInProgress = false;
                }
            }
        }

        if (isWaveInProgress)
        {
            timeUntilNextSpawn -= remainingTime;
        }
    }
}