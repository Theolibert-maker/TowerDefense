using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Factories;
using TowerDefense.Model.Map;
using TowerDefense.Model.Persistence;
using TowerDefense.Model.Strategies;
using TowerDefense.Model.Waves;

namespace TowerDefense.Model.Core;

public class GameSession : ObservableObject
{
    private const int BaseWaveCompletionGoldBonus = 20;
    private const int PerWaveCompletionGoldBonus = 5;

    private readonly GameMap gameMap;
    private readonly PlayerWallet wallet;
    private readonly PlayerBase playerBase;
    private readonly WaveManager waveManager;
    private readonly ITowerFactory towerFactory;
    private readonly IHighScoreRepository? highScoreRepository;

    private readonly ObservableCollection<Enemy> enemies;
    private readonly ObservableCollection<Tower> towers;
    private readonly ObservableCollection<Projectile> projectiles;

    private readonly ReadOnlyObservableCollection<Enemy> readOnlyEnemies;
    private readonly ReadOnlyObservableCollection<Tower> readOnlyTowers;
    private readonly ReadOnlyObservableCollection<Projectile> readOnlyProjectiles;

    private GameStatus status;
    private int score;
    private double gameSpeedMultiplier;
    private string playerName;
    private bool hasRecordedFinalScore;

    public GameSession(
        GameMap gameMap,
        IEnemyFactory enemyFactory,
        ITowerFactory towerFactory,
        IEnumerable<Wave> waves,
        IHighScoreRepository? highScoreRepository = null,
        string playerName = "Joueur")
    {
        if (gameMap == null)
        {
            throw new ArgumentNullException(nameof(gameMap));
        }

        if (enemyFactory == null)
        {
            throw new ArgumentNullException(nameof(enemyFactory));
        }

        if (towerFactory == null)
        {
            throw new ArgumentNullException(nameof(towerFactory));
        }

        if (waves == null)
        {
            throw new ArgumentNullException(nameof(waves));
        }

        this.gameMap = gameMap;
        this.towerFactory = towerFactory;
        this.highScoreRepository = highScoreRepository;
        this.playerName = string.IsNullOrWhiteSpace(playerName) ? "Joueur" : playerName.Trim();

        wallet = new PlayerWallet(gameMap.StartingGold);
        playerBase = new PlayerBase(gameMap.InitialBaseHealth);
        waveManager = new WaveManager(waves, enemyFactory);

        enemies = new ObservableCollection<Enemy>();
        towers = new ObservableCollection<Tower>();
        projectiles = new ObservableCollection<Projectile>();

        readOnlyEnemies = new ReadOnlyObservableCollection<Enemy>(enemies);
        readOnlyTowers = new ReadOnlyObservableCollection<Tower>(towers);
        readOnlyProjectiles = new ReadOnlyObservableCollection<Projectile>(projectiles);

        status = GameStatus.NotStarted;
        score = 0;
        gameSpeedMultiplier = 1.0;
        hasRecordedFinalScore = false;
    }

    public GameMap Map
    {
        get { return gameMap; }
    }

    public PlayerWallet Wallet
    {
        get { return wallet; }
    }

    public PlayerBase Base
    {
        get { return playerBase; }
    }

    public WaveManager Waves
    {
        get { return waveManager; }
    }

    public ITowerFactory TowerFactory
    {
        get { return towerFactory; }
    }

    public ReadOnlyObservableCollection<Enemy> Enemies
    {
        get { return readOnlyEnemies; }
    }

    public ReadOnlyObservableCollection<Tower> Towers
    {
        get { return readOnlyTowers; }
    }

    public ReadOnlyObservableCollection<Projectile> Projectiles
    {
        get { return readOnlyProjectiles; }
    }

    public GameStatus Status
    {
        get { return status; }
        private set
        {
            if (SetProperty(ref status, value))
            {
                OnPropertyChanged(nameof(IsGameOver));
                OnPropertyChanged(nameof(IsPaused));
            }
        }
    }

    public bool IsGameOver
    {
        get { return status == GameStatus.Victory || status == GameStatus.Defeat; }
    }

    public bool IsPaused
    {
        get { return status == GameStatus.Paused; }
    }

    public int Score
    {
        get { return score; }
        private set { SetProperty(ref score, value); }
    }

    public double GameSpeedMultiplier
    {
        get { return gameSpeedMultiplier; }
        private set { SetProperty(ref gameSpeedMultiplier, value); }
    }

    public string PlayerName
    {
        get { return playerName; }
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                SetProperty(ref playerName, value.Trim());
            }
        }
    }

    public void SetGameSpeedMultiplier(double multiplier)
    {
        if (multiplier <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(multiplier), "Le multiplicateur de vitesse doit etre supérieur à 0 !");
        }

        GameSpeedMultiplier = multiplier;
    }

    public bool CanBuildTower(GridPosition position, string towerId)
    {
        if (IsGameOver || position == null || string.IsNullOrWhiteSpace(towerId))
        {
            return false;
        }

        if (!towerFactory.ContainsBlueprint(towerId))
        {
            return false;
        }

        if (!gameMap.CanBuildAt(position))
        {
            return false;
        }

        TowerBlueprint blueprint = towerFactory.GetBlueprint(towerId);
        return wallet.CanAfford(blueprint.BuildCost);
    }

    public bool TryBuildTower(GridPosition position, string towerId)
    {
        if (!CanBuildTower(position, towerId))
        {
            return false;
        }

        TowerBlueprint blueprint = towerFactory.GetBlueprint(towerId);
        Tower newTower = towerFactory.CreateTower(towerId, position);

        wallet.Spend(blueprint.BuildCost);
        gameMap.PlaceTower(position, newTower);
        towers.Add(newTower);

        return true;
    }

    public bool CanUpgradeTower(GridPosition position)
    {
        if (IsGameOver || position == null || !gameMap.IsWithinBounds(position))
        {
            return false;
        }

        ITower? existingTower = gameMap.GetCell(position).OccupyingTower;
        if (existingTower is not Tower concreteTower)
        {
            return false;
        }

        return concreteTower.CanUpgrade && wallet.CanAfford(concreteTower.UpgradeCost);
    }

    public bool TryUpgradeTower(GridPosition position)
    {
        if (!CanUpgradeTower(position))
        {
            return false;
        }

        Tower concreteTower = (Tower)gameMap.GetCell(position).OccupyingTower!;
        int cost = concreteTower.UpgradeCost;

        wallet.Spend(cost);
        concreteTower.Upgrade();

        return true;
    }

    public bool CanSellTower(GridPosition position)
    {
        if (IsGameOver || position == null || !gameMap.IsWithinBounds(position))
        {
            return false;
        }

        return gameMap.GetCell(position).IsOccupied;
    }

    public bool TrySellTower(GridPosition position)
    {
        if (!CanSellTower(position))
        {
            return false;
        }

        ITower removedTower = gameMap.RemoveTower(position);
        wallet.Earn(removedTower.SellValue);

        if (removedTower is Tower concreteTower)
        {
            towers.Remove(concreteTower);
        }

        return true;
    }

    public bool TryChangeTowerTargetingStrategy(GridPosition position, ITargetingStrategy newStrategy)
    {
        if (IsGameOver || position == null || newStrategy == null || !gameMap.IsWithinBounds(position))
        {
            return false;
        }

        ITower? existingTower = gameMap.GetCell(position).OccupyingTower;
        if (existingTower is not Tower concreteTower)
        {
            return false;
        }

        concreteTower.SetTargetingStrategy(newStrategy);
        return true;
    }

    public bool StartNextWave()
    {
        if (IsGameOver || Status == GameStatus.Paused || !waveManager.CanStartNextWave)
        {
            return false;
        }

        Status = GameStatus.Playing;
        waveManager.StartNextWave();
        return true;
    }

    public void TogglePause()
    {
        if (Status == GameStatus.Playing)
        {
            Status = GameStatus.Paused;
        }
        else if (Status == GameStatus.Paused)
        {
            Status = GameStatus.Playing;
        }
    }

    public void Update(double deltaTime)
    {
        if (deltaTime < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime), "Le pas de temps ne peut pas être négatif.");
        }

        if (Status != GameStatus.Playing || deltaTime == 0)
        {
            return;
        }

        double scaledDeltaTime = deltaTime * gameSpeedMultiplier;
        bool wasWaveInProgress = waveManager.IsWaveInProgress;

        // 1. Génération des ennemis de la vague active
        waveManager.Update(scaledDeltaTime, gameMap.Path, spawnedEnemy => enemies.Add(spawnedEnemy));

        // 2. Déplacement des ennemis et résolution des dégâts sur la durée / arrivée à la base
        UpdateEnemies(scaledDeltaTime);

        // 3. Ciblage et tir des tours
        for (int index = 0; index < towers.Count; index++)
        {
            towers[index].UpdateAttack(scaledDeltaTime, enemies, projectile => projectiles.Add(projectile));
        }

        // 4. Déplacement des projectiles et résolution des impacts
        UpdateProjectiles(scaledDeltaTime);

        // 5. Bonus de fin de vague
        if (wasWaveInProgress && !waveManager.IsWaveInProgress && !playerBase.IsDestroyed)
        {
            int waveBonus = BaseWaveCompletionGoldBonus + PerWaveCompletionGoldBonus * waveManager.CurrentWaveNumber;
            wallet.Earn(waveBonus);
            Score = score + waveBonus * 2;
        }

        // 6. Vérification des conditions de défaite ou de victoire
        EvaluateEndConditions();
    }

    private void UpdateEnemies(double deltaTime)
    {
        for (int index = enemies.Count - 1; index >= 0; index--)
        {
            Enemy enemy = enemies[index];
            enemy.Move(deltaTime);

            if (!enemy.IsAlive)
            {
                RewardEnemyEliminated(enemy);
                enemies.RemoveAt(index);
            }
            else if (enemy.HasReachedEnd)
            {
                playerBase.TakeDamage(enemy.BaseDamage);
                enemies.RemoveAt(index);
            }
        }
    }

    private void UpdateProjectiles(double deltaTime)
    {
        for (int index = projectiles.Count - 1; index >= 0; index--)
        {
            Projectile projectile = projectiles[index];
            projectile.Move(deltaTime);

            Enemy target = projectile.Target;
            if (!target.IsAlive && enemies.Remove(target))
            {
                RewardEnemyEliminated(target);
            }

            if (!projectile.IsActive)
            {
                projectiles.RemoveAt(index);
            }
        }
    }

    private void RewardEnemyEliminated(Enemy defeatedEnemy)
    {
        wallet.Earn(defeatedEnemy.GoldReward);
        Score = score + defeatedEnemy.ScoreReward;
    }

    private void EvaluateEndConditions()
    {
        if (playerBase.IsDestroyed)
        {
            projectiles.Clear();
            Status = GameStatus.Defeat;
            RecordScoreOnce();
        }
        else if (waveManager.AllWavesCompleted && enemies.Count == 0)
        {
            projectiles.Clear();
            Status = GameStatus.Victory;
            RecordScoreOnce();
        }
    }

    private void RecordScoreOnce()
    {
        if (hasRecordedFinalScore || highScoreRepository == null)
        {
            return;
        }

        hasRecordedFinalScore = true;
        HighScoreEntry entry = new HighScoreEntry(
            playerName,
            score,
            DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        highScoreRepository.SaveScore(entry);
    }
}