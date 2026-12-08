using System.Collections.Generic;
using System.Collections.Immutable;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Factories;
using TowerDefense.Model.Map;
using TowerDefense.Model.Persistence;
using TowerDefense.Model.Strategies;
using TowerDefense.Model.Waves;
using Xunit;

namespace TowerDefense.Tests;

public class WaveAndSessionTests
{
    private class InMemoryHighScoreRepository : IHighScoreRepository
    {
        private readonly List<HighScoreEntry> entries = new List<HighScoreEntry>();

        public ImmutableList<HighScoreEntry> LoadTopScores(int maximumCount)
        {
            return entries.ToImmutableList();
        }

        public void SaveScore(HighScoreEntry entry)
        {
            entries.Add(entry);
        }
    }

    private static GameMap CreateSimpleTestMap(int startingGold = 150, int initialBaseHealth = 5)
    {
        // Carte 5x3 : chemin horizontal sur la ligne 1 de (0,1) vers (4,1)
        CellType[,] layout = new CellType[5, 3];
        for (int column = 0; column < 5; column++)
        {
            for (int row = 0; row < 3; row++)
            {
                layout[column, row] = CellType.Buildable;
            }
        }

        layout[0, 1] = CellType.Spawn;
        layout[1, 1] = CellType.Path;
        layout[2, 1] = CellType.Path;
        layout[3, 1] = CellType.Path;
        layout[4, 1] = CellType.Base;

        EnemyPath path = new EnemyPath(new List<WorldPosition>
        {
            GeometryHelper.GridToWorldCenter(new GridPosition(0, 1)),
            GeometryHelper.GridToWorldCenter(new GridPosition(4, 1))
        });

        return new GameMap(5, 3, layout, path, startingGold, initialBaseHealth);
    }

    private static IEnemyFactory CreateTestEnemyFactory()
    {
        List<EnemyBlueprint> blueprints = new List<EnemyBlueprint>
        {
            new EnemyBlueprint("goblin", "Gobelin", maximumHealth: 40, baseSpeed: 1.5, goldReward: 20, scoreReward: 50, baseDamage: 2),
            new EnemyBlueprint("ogre", "Ogre", maximumHealth: 150, baseSpeed: 0.8, goldReward: 45, scoreReward: 120, baseDamage: 5)
        };
        return new ConfigurableEnemyFactory(blueprints);
    }

    private static ITowerFactory CreateTestTowerFactory()
    {
        List<TowerBlueprint> blueprints = new List<TowerBlueprint>
        {
            new TowerBlueprint(
                id: "archer",
                name: "Tour Archère",
                buildCost: 100,
                baseRange: 3.0,
                baseDamage: 25,
                baseCooldownSeconds: 0.5,
                projectileSpeed: 12.0,
                maximumLevel: 3,
                baseUpgradeCost: 75,
                defaultTargetingType: "Nearest",
                effectType: "None"),
            new TowerBlueprint(
                id: "frost",
                name: "Tour de Givre",
                buildCost: 120,
                baseRange: 2.5,
                baseDamage: 10,
                baseCooldownSeconds: 1.0,
                projectileSpeed: 10.0,
                maximumLevel: 3,
                baseUpgradeCost: 90,
                defaultTargetingType: "First",
                effectType: "Slow")
        };
        return new ConfigurableTowerFactory(blueprints);
    }

    [Fact]
    public void Factories_ShouldCreateConfiguredEnemiesAndTowersWithDecorators()
    {
        IEnemyFactory enemyFactory = CreateTestEnemyFactory();
        ITowerFactory towerFactory = CreateTestTowerFactory();
        GameMap map = CreateSimpleTestMap();

        Enemy goblin = enemyFactory.CreateEnemy("goblin", map.Path);
        Assert.Equal("Gobelin", goblin.Name);
        Assert.Equal(40, goblin.MaximumHealth);

        Tower frostTower = towerFactory.CreateTower("frost", new GridPosition(2, 0));
        Assert.Equal("Tour de Givre", frostTower.Name);
        Assert.Equal("Premier sur le chemin", frostTower.TargetingStrategyName);

        List<Projectile> projectiles = new List<Projectile>();
        frostTower.UpdateAttack(0.1, new List<Enemy> { goblin }, p => projectiles.Add(p));
        Assert.Single(projectiles);

        // Vérifie que le décorateur de ralentissement a bien été appliqué par la fabrique
        projectiles[0].Move(1.0);
        Assert.True(goblin.IsSlowed);
    }

    [Fact]
    public void GameSession_BuildUpgradeAndSellTower_ShouldUpdateWalletAndMap()
    {
        GameMap map = CreateSimpleTestMap(startingGold: 200);
        IEnemyFactory enemyFactory = CreateTestEnemyFactory();
        ITowerFactory towerFactory = CreateTestTowerFactory();
        List<Wave> waves = new List<Wave>
        {
            new Wave(1, new List<WaveEntry> { new WaveEntry("goblin", 2, 1.0) })
        };

        GameSession session = new GameSession(map, enemyFactory, towerFactory, waves);
        GridPosition buildPosition = new GridPosition(2, 0);

        Assert.True(session.TryBuildTower(buildPosition, "archer"));
        Assert.Single(session.Towers);
        Assert.Equal(100, session.Wallet.Gold);

        // Changement de stratégie de ciblage en cours de partie
        Assert.True(session.TryChangeTowerTargetingStrategy(buildPosition, new LowestHealthStrategy()));
        Assert.Equal("Moins de PV", session.Towers[0].TargetingStrategyName);

        // Amélioration de la tour (coût = 75)
        Assert.True(session.TryUpgradeTower(buildPosition));
        Assert.Equal(2, session.Towers[0].Level);
        Assert.Equal(25, session.Wallet.Gold);

        // Revente de la tour (investi = 175 -> 70% = 122 avec Math.Round)
        Assert.True(session.TrySellTower(buildPosition));
        Assert.Empty(session.Towers);
        Assert.True(map.CanBuildAt(buildPosition));
        Assert.Equal(147, session.Wallet.Gold);
    }

    [Fact]
    public void GameSession_CompleteDefenseUntilVictory_ShouldRewardGoldAndSaveHighScore()
    {
        GameMap map = CreateSimpleTestMap(startingGold: 200, initialBaseHealth: 10);
        IEnemyFactory enemyFactory = CreateTestEnemyFactory();
        ITowerFactory towerFactory = CreateTestTowerFactory();
        InMemoryHighScoreRepository scoreRepository = new InMemoryHighScoreRepository();

        List<Wave> waves = new List<Wave>
        {
            new Wave(1, new List<WaveEntry> { new WaveEntry("goblin", 2, 1.0) })
        };

        GameSession session = new GameSession(
            map,
            enemyFactory,
            towerFactory,
            waves,
            scoreRepository,
            playerName: "Alizee");

        // Construction de deux tours archères autour du chemin
        Assert.True(session.TryBuildTower(new GridPosition(1, 0), "archer"));
        Assert.True(session.TryBuildTower(new GridPosition(2, 2), "archer"));
        Assert.Equal(0, session.Wallet.Gold);

        Assert.True(session.StartNextWave());
        Assert.Equal(GameStatus.Playing, session.Status);

        // Simulation par pas de 0.1s jusqu'à la fin de la partie (max 15 secondes simulées)
        for (int step = 0; step < 150 && !session.IsGameOver; step++)
        {
            session.Update(0.1);
        }

        Assert.Equal(GameStatus.Victory, session.Status);
        Assert.Equal(10, session.Base.CurrentHealth);
        // 2 gobelins (2 x 20 or) + bonus fin de vague 1 (25 or) = 65 or
        Assert.Equal(65, session.Wallet.Gold);
        Assert.True(session.Score > 0);

        ImmutableList<HighScoreEntry> savedScores = scoreRepository.LoadTopScores(10);
        Assert.Single(savedScores);
        Assert.Equal("Alizee", savedScores[0].PlayerName);
        Assert.Equal(session.Score, savedScores[0].Score);
    }

    [Fact]
    public void GameSession_UndefendedBase_ShouldTransitionToDefeat()
    {
        GameMap map = CreateSimpleTestMap(startingGold: 100, initialBaseHealth: 3);
        IEnemyFactory enemyFactory = CreateTestEnemyFactory();
        ITowerFactory towerFactory = CreateTestTowerFactory();

        List<Wave> waves = new List<Wave>
        {
            new Wave(1, new List<WaveEntry> { new WaveEntry("goblin", 2, 0.5) })
        };

        GameSession session = new GameSession(map, enemyFactory, towerFactory, waves);
        session.StartNextWave();

        for (int step = 0; step < 100 && !session.IsGameOver; step++)
        {
            session.Update(0.1);
        }

        Assert.Equal(GameStatus.Defeat, session.Status);
        Assert.True(session.Base.IsDestroyed);
    }
}