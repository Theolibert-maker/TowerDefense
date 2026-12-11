using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Factories;
using TowerDefense.Model.Map;
using TowerDefense.Model.Persistence;
using TowerDefense.Model.Waves;
using TowerDefense.Persistence;
using Xunit;

namespace TowerDefense.Tests;

public class PersistenceTests
{
    private static string GetDataFilePath(params string[] relativeSegments)
    {
        string[] allSegments = new string[relativeSegments.Length + 2];
        allSegments[0] = AppContext.BaseDirectory;
        allSegments[1] = "Data";
        for (int index = 0; index < relativeSegments.Length; index++)
        {
            allSegments[index + 2] = relativeSegments[index];
        }
        return Path.Combine(allSegments);
    }

    [Fact]
    public void FileBlueprintLoader_ShouldLoadConfiguredEnemiesAndTowers()
    {
        IBlueprintLoader loader = new FileBlueprintLoader();

        IReadOnlyList<EnemyBlueprint> enemies = loader.LoadEnemyBlueprints(GetDataFilePath("Entities", "enemies.txt"));
        IReadOnlyList<TowerBlueprint> towers = loader.LoadTowerBlueprints(GetDataFilePath("Entities", "towers.txt"));

        Assert.True(enemies.Count >= 3);
        Assert.True(towers.Count >= 3);

        ConfigurableEnemyFactory enemyFactory = new ConfigurableEnemyFactory(enemies);
        ConfigurableTowerFactory towerFactory = new ConfigurableTowerFactory(towers);

        Assert.True(enemyFactory.ContainsBlueprint("goblin"));
        Assert.True(enemyFactory.ContainsBlueprint("ogre"));
        Assert.True(enemyFactory.ContainsBlueprint("dragon"));

        Assert.True(towerFactory.ContainsBlueprint("archer"));
        Assert.True(towerFactory.ContainsBlueprint("frost"));
        Assert.True(towerFactory.ContainsBlueprint("poison"));
        Assert.True(towerFactory.ContainsBlueprint("cannon"));
    }

    [Fact]
    public void FileMapLoader_ShouldLoadLevel1AndLevel2MapsAccurately()
    {
        IMapLoader mapLoader = new FileMapLoader();

        GameMap level1 = mapLoader.LoadMap(GetDataFilePath("Maps", "level_1.txt"));
        Assert.Equal(10, level1.Width);
        Assert.Equal(6, level1.Height);
        Assert.Equal(220, level1.StartingGold);
        Assert.Equal(20, level1.InitialBaseHealth);
        Assert.Equal(CellType.Spawn, level1.GetCell(0, 1).Type);
        Assert.Equal(CellType.Base, level1.GetCell(9, 4).Type);
        Assert.True(level1.CanBuildAt(new GridPosition(1, 0)));
        Assert.False(level1.CanBuildAt(new GridPosition(1, 1)));

        GameMap level2 = mapLoader.LoadMap(GetDataFilePath("Maps", "level_2.txt"));
        Assert.Equal(10, level2.Width);
        Assert.Equal(7, level2.Height);
        Assert.Equal(CellType.Blocked, level2.GetCell(0, 0).Type);
    }

    [Fact]
    public void FileWaveLoader_ShouldLoadWavesAndIntegrateWithGameSession()
    {
        IBlueprintLoader blueprintLoader = new FileBlueprintLoader();
        IMapLoader mapLoader = new FileMapLoader();
        IWaveLoader waveLoader = new FileWaveLoader();

        IEnemyFactory enemyFactory = new ConfigurableEnemyFactory(
            blueprintLoader.LoadEnemyBlueprints(GetDataFilePath("Entities", "enemies.txt")));
        ITowerFactory towerFactory = new ConfigurableTowerFactory(
            blueprintLoader.LoadTowerBlueprints(GetDataFilePath("Entities", "towers.txt")));

        GameMap level1Map = mapLoader.LoadMap(GetDataFilePath("Maps", "level_1.txt"));
        IReadOnlyList<Wave> level1Waves = waveLoader.LoadWaves(GetDataFilePath("Waves", "level_1_waves.txt"));

        Assert.Equal(4, level1Waves.Count);

        GameSession session = new GameSession(level1Map, enemyFactory, towerFactory, level1Waves);
        Assert.True(session.TryBuildTower(new GridPosition(2, 0), "archer"));
        Assert.True(session.TryBuildTower(new GridPosition(4, 2), "frost"));
        Assert.True(session.StartNextWave());

        session.Update(0.5);
        Assert.Single(session.Enemies);
        Assert.Equal(2, session.Towers.Count);
    }

    [Fact]
    public void FileHighScoreRepository_ShouldPersistAndSortTopScores()
    {
        string tempFilePath = Path.Combine(Path.GetTempPath(), string.Format("td_scores_{0}.txt", Guid.NewGuid()));

        try
        {
            IHighScoreRepository repository = new FileHighScoreRepository(tempFilePath);
            Assert.Empty(repository.LoadTopScores(5));

            repository.SaveScore(new HighScoreEntry("Theo", 450, "2026-11-27 10:00"));
            repository.SaveScore(new HighScoreEntry("Alizee", 1200, "2026-11-27 10:15"));
            repository.SaveScore(new HighScoreEntry("Rafael", 820, "2026-11-27 10:30"));

            // Nouvelle instance pour vérifier la persistance réelle sur disque
            IHighScoreRepository reloadedRepository = new FileHighScoreRepository(tempFilePath);
            ImmutableList<HighScoreEntry> topTwo = reloadedRepository.LoadTopScores(2);

            Assert.Equal(2, topTwo.Count);
            Assert.Equal("Alizee", topTwo[0].PlayerName);
            Assert.Equal(1200, topTwo[0].Score);
            Assert.Equal("Rafael", topTwo[1].PlayerName);
            Assert.Equal(820, topTwo[1].Score);
        }
        finally
        {
            if (File.Exists(tempFilePath))
            {
                File.Delete(tempFilePath);
            }
        }
    }
}