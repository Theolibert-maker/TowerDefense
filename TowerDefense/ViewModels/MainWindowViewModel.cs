using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Factories;
using TowerDefense.Model.Map;
using TowerDefense.Model.Persistence;
using TowerDefense.Model.Strategies;
using TowerDefense.Model.Waves;

namespace TowerDefense.ViewModels;

public class MainWindowViewModel : ObservableObject
{
    private const double DefaultTileSizePixels = 56.0;
    private const int DisplayedHighScoresCount = 5;

    private readonly IBlueprintLoader blueprintLoader;
    private readonly IMapLoader mapLoader;
    private readonly IWaveLoader waveLoader;
    private readonly IHighScoreRepository highScoreRepository;
    private readonly IReadOnlyList<LevelOptionViewModel> availableLevels;
    private readonly IEnemyFactory enemyFactory;
    private readonly ITowerFactory towerFactory;

    private readonly ObservableCollection<MapCellViewModel> cells;
    private readonly ObservableCollection<TowerCatalogItemViewModel> towerCatalog;
    private readonly ObservableCollection<TowerVisualViewModel> activeTowers;
    private readonly ObservableCollection<EnemyViewModel> activeEnemies;
    private readonly ObservableCollection<ProjectileViewModel> activeProjectiles;
    private readonly ObservableCollection<HighScoreEntry> highScores;
    private readonly IReadOnlyList<string> availableTargetingStrategies;

    private readonly IRelayCommand startNextWaveCommand;
    private readonly IRelayCommand togglePauseCommand;
    private readonly IRelayCommand toggleGameSpeedCommand;
    private readonly IRelayCommand restartLevelCommand;
    private readonly IRelayCommand<TowerCatalogItemViewModel> selectCatalogTowerCommand;
    private readonly IRelayCommand<MapCellViewModel> selectCellCommand;
    private readonly IRelayCommand buildSelectedTowerCommand;
    private readonly IRelayCommand upgradeSelectedTowerCommand;
    private readonly IRelayCommand sellSelectedTowerCommand;

    private LevelOptionViewModel selectedLevel;
    private GameSession session;
    private string playerName;
    private string feedbackMessage;
    private TowerCatalogItemViewModel? selectedCatalogTower;
    private MapCellViewModel? selectedCell;
    private TowerVisualViewModel? selectedTower;
    private string selectedTargetingStrategyName;

    public MainWindowViewModel(
        IBlueprintLoader blueprintLoader,
        IMapLoader mapLoader,
        IWaveLoader waveLoader,
        IHighScoreRepository highScoreRepository,
        IReadOnlyList<LevelOptionViewModel> availableLevels,
        string enemyBlueprintsPath,
        string towerBlueprintsPath)
    {
        if (blueprintLoader == null)
        {
            throw new ArgumentNullException(nameof(blueprintLoader));
        }

        if (mapLoader == null)
        {
            throw new ArgumentNullException(nameof(mapLoader));
        }

        if (waveLoader == null)
        {
            throw new ArgumentNullException(nameof(waveLoader));
        }

        if (highScoreRepository == null)
        {
            throw new ArgumentNullException(nameof(highScoreRepository));
        }

        if (availableLevels == null || availableLevels.Count == 0)
        {
            throw new ArgumentException("Au moins un niveau doit être fourni.", nameof(availableLevels));
        }

        this.blueprintLoader = blueprintLoader;
        this.mapLoader = mapLoader;
        this.waveLoader = waveLoader;
        this.highScoreRepository = highScoreRepository;
        this.availableLevels = availableLevels;

        IReadOnlyList<EnemyBlueprint> enemyBlueprints = this.blueprintLoader.LoadEnemyBlueprints(enemyBlueprintsPath);
        IReadOnlyList<TowerBlueprint> towerBlueprints = this.blueprintLoader.LoadTowerBlueprints(towerBlueprintsPath);

        enemyFactory = new ConfigurableEnemyFactory(enemyBlueprints);
        towerFactory = new ConfigurableTowerFactory(towerBlueprints);

        cells = new ObservableCollection<MapCellViewModel>();
        towerCatalog = new ObservableCollection<TowerCatalogItemViewModel>();
        activeTowers = new ObservableCollection<TowerVisualViewModel>();
        activeEnemies = new ObservableCollection<EnemyViewModel>();
        activeProjectiles = new ObservableCollection<ProjectileViewModel>();
        highScores = new ObservableCollection<HighScoreEntry>();

        availableTargetingStrategies = new List<string>
        {
            "Plus proche",
            "Premier sur le chemin",
            "Moins de PV"
        }.AsReadOnly();

        playerName = "Commandant";
        feedbackMessage = string.Empty;
        selectedTargetingStrategyName = availableTargetingStrategies[0];
        selectedLevel = availableLevels[0];

        startNextWaveCommand = new RelayCommand(StartNextWave, CanStartNextWave);
        togglePauseCommand = new RelayCommand(TogglePause, CanTogglePause);
        toggleGameSpeedCommand = new RelayCommand(ToggleGameSpeed, CanToggleGameSpeed);
        restartLevelCommand = new RelayCommand(RestartLevel);
        selectCatalogTowerCommand = new RelayCommand<TowerCatalogItemViewModel>(SelectCatalogTower);
        selectCellCommand = new RelayCommand<MapCellViewModel>(SelectCell);
        buildSelectedTowerCommand = new RelayCommand(BuildSelectedTowerOnSelectedCell, CanBuildSelectedTowerOnSelectedCell);
        upgradeSelectedTowerCommand = new RelayCommand(UpgradeSelectedTower, CanUpgradeSelectedTower);
        sellSelectedTowerCommand = new RelayCommand(SellSelectedTower, CanSellSelectedTower);

        session = CreateSessionForLevel(selectedLevel);
        InitializeTowerCatalog();
        RebuildBoardViewModels();
        ReloadHighScores();
        NotifyAllHudPropertiesChanged();
    }

    public GameSession Session
    {
        get { return session; }
    }

    public double TileSizePixels
    {
        get { return DefaultTileSizePixels; }
    }

    public int MapWidth
    {
        get { return session.Map.Width; }
    }

    public int MapHeight
    {
        get { return session.Map.Height; }
    }

    public double BoardPixelWidth
    {
        get { return session.Map.Width * DefaultTileSizePixels; }
    }

    public double BoardPixelHeight
    {
        get { return session.Map.Height * DefaultTileSizePixels; }
    }

    public IReadOnlyList<LevelOptionViewModel> AvailableLevels
    {
        get { return availableLevels; }
    }

    public LevelOptionViewModel SelectedLevel
    {
        get { return selectedLevel; }
        set
        {
            if (value != null && SetProperty(ref selectedLevel, value))
            {
                RestartLevel();
            }
        }
    }

    public string PlayerName
    {
        get { return playerName; }
        set
        {
            if (!string.IsNullOrWhiteSpace(value) && SetProperty(ref playerName, value.Trim()))
            {
                session.PlayerName = playerName;
            }
        }
    }

    public string FeedbackMessage
    {
        get { return feedbackMessage; }
        private set { SetProperty(ref feedbackMessage, value); }
    }

    public ObservableCollection<MapCellViewModel> Cells
    {
        get { return cells; }
    }

    public ObservableCollection<TowerCatalogItemViewModel> TowerCatalog
    {
        get { return towerCatalog; }
    }

    public ObservableCollection<TowerVisualViewModel> ActiveTowers
    {
        get { return activeTowers; }
    }

    public ObservableCollection<EnemyViewModel> ActiveEnemies
    {
        get { return activeEnemies; }
    }

    public ObservableCollection<ProjectileViewModel> ActiveProjectiles
    {
        get { return activeProjectiles; }
    }

    public ObservableCollection<HighScoreEntry> HighScores
    {
        get { return highScores; }
    }

    public IReadOnlyList<string> AvailableTargetingStrategies
    {
        get { return availableTargetingStrategies; }
    }

    public TowerCatalogItemViewModel? SelectedCatalogTower
    {
        get { return selectedCatalogTower; }
        private set
        {
            if (SetProperty(ref selectedCatalogTower, value))
            {
                for (int index = 0; index < towerCatalog.Count; index++)
                {
                    towerCatalog[index].IsSelected = ReferenceEquals(towerCatalog[index], value);
                }

                buildSelectedTowerCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public MapCellViewModel? SelectedCell
    {
        get { return selectedCell; }
        private set
        {
            if (selectedCell != null)
            {
                selectedCell.IsSelected = false;
            }

            if (SetProperty(ref selectedCell, value))
            {
                if (selectedCell != null)
                {
                    selectedCell.IsSelected = true;
                }

                OnPropertyChanged(nameof(SelectedCellSummary));
                buildSelectedTowerCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public TowerVisualViewModel? SelectedTower
    {
        get { return selectedTower; }
        private set
        {
            if (selectedTower != null)
            {
                selectedTower.IsSelected = false;
            }

            if (SetProperty(ref selectedTower, value))
            {
                if (selectedTower != null)
                {
                    selectedTower.IsSelected = true;
                    selectedTargetingStrategyName = selectedTower.Model.TargetingStrategyName;
                    OnPropertyChanged(nameof(SelectedTargetingStrategyName));
                }

                NotifySelectedTowerInspectorChanged();
                upgradeSelectedTowerCommand.NotifyCanExecuteChanged();
                sellSelectedTowerCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string SelectedTargetingStrategyName
    {
        get { return selectedTargetingStrategyName; }
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            if (SetProperty(ref selectedTargetingStrategyName, value) && selectedTower != null)
            {
                ITargetingStrategy newStrategy = towerFactory.CreateTargetingStrategy(value);
                if (session.TryChangeTowerTargetingStrategy(selectedTower.GridPosition, newStrategy))
                {
                    selectedTower.RefreshState();
                    NotifySelectedTowerInspectorChanged();
                    FeedbackMessage = string.Format(
                        "Ciblage de '{0}' réglé sur : {1}.",
                        selectedTower.Name,
                        newStrategy.Name);
                }
            }
        }
    }

    public bool HasSelectedTower
    {
        get { return selectedTower != null; }
    }

    public string SelectedCellSummary
    {
        get
        {
            if (selectedCell == null)
            {
                return "Aucune case sélectionnée";
            }

            return string.Format("Case ({0}, {1})", selectedCell.Column, selectedCell.Row);
        }
    }

    public string SelectedTowerTitle
    {
        get
        {
            if (selectedTower == null)
            {
                return "Aucune tour sélectionnée";
            }

            return string.Format("{0} (Niveau {1})", selectedTower.Name, selectedTower.Level);
        }
    }

    public string SelectedTowerStatsText
    {
        get
        {
            if (selectedTower == null)
            {
                return "Cliquez sur une case constructible pour bâtir ou sur une tour pour l'inspecter.";
            }

            Tower model = selectedTower.Model;
            return string.Format(
                CultureInfo.InvariantCulture,
                "Dégâts : {0} | Portée : {1:0.00} | Cadence : {2:0.00}s",
                model.Damage,
                model.Range,
                model.CooldownSeconds);
        }
    }

    public string SelectedTowerUpgradeText
    {
        get
        {
            if (selectedTower == null)
            {
                return "Améliorer";
            }

            Tower model = selectedTower.Model;
            return model.CanUpgrade
                ? string.Format("Améliorer ({0} or)", model.UpgradeCost)
                : "Niveau maximum";
        }
    }

    public string SelectedTowerSellText
    {
        get
        {
            if (selectedTower == null)
            {
                return "Revendre";
            }

            return string.Format("Revendre (+{0} or)", selectedTower.Model.SellValue);
        }
    }

    public int Gold
    {
        get { return session.Wallet.Gold; }
    }

    public int BaseHealth
    {
        get { return session.Base.CurrentHealth; }
    }

    public int BaseMaxHealth
    {
        get { return session.Base.MaximumHealth; }
    }

    public string BaseHealthText
    {
        get { return string.Format("{0} / {1}", session.Base.CurrentHealth, session.Base.MaximumHealth); }
    }

    public int Score
    {
        get { return session.Score; }
    }

    public string CurrentWaveText
    {
        get
        {
            int displayedWave = session.Waves.CurrentWaveNumber == 0 ? 1 : session.Waves.CurrentWaveNumber;
            return string.Format("Vague {0} / {1}", displayedWave, session.Waves.TotalWaves);
        }
    }

    public bool IsGameOver
    {
        get { return session.IsGameOver; }
    }

    public bool IsVictory
    {
        get { return session.Status == GameStatus.Victory; }
    }

    public bool IsDefeat
    {
        get { return session.Status == GameStatus.Defeat; }
    }

    public bool IsPaused
    {
        get { return session.IsPaused; }
    }

    public string StatusText
    {
        get
        {
            switch (session.Status)
            {
                case GameStatus.NotStarted:
                    return "Préparation — Placez vos défenses puis lancez la vague 1";
                case GameStatus.Playing:
                    return session.Waves.IsWaveInProgress ? "Vague en cours" : "Vague repoussée — Prêt pour la suivante";
                case GameStatus.Paused:
                    return "Jeu en pause";
                case GameStatus.Victory:
                    return "VICTOIRE ! Toutes les vagues ont été repoussées.";
                case GameStatus.Defeat:
                    return "DÉFAITE ! Votre base a été détruite.";
                default:
                    return string.Empty;
            }
        }
    }

    public string StartWaveButtonText
    {
        get
        {
            if (session.IsGameOver)
            {
                return "Partie terminée";
            }

            if (session.Waves.IsWaveInProgress)
            {
                return "Vague en cours...";
            }

            if (session.Waves.HasRemainingWaves)
            {
                return string.Format("Lancer la vague {0}", session.Waves.CurrentWaveNumber + 1);
            }

            return "Dernière vague";
        }
    }

    public string PauseButtonText
    {
        get { return session.IsPaused ? "Reprendre" : "Pause"; }
    }

    public double GameSpeedMultiplier
    {
        get { return session.GameSpeedMultiplier; }
    }

    public string SpeedButtonText
    {
        get
        {
            return string.Format(CultureInfo.InvariantCulture, "Vitesse : {0:0.#}x", session.GameSpeedMultiplier);
        }
    }

    public IRelayCommand StartNextWaveCommand
    {
        get { return startNextWaveCommand; }
    }

    public IRelayCommand TogglePauseCommand
    {
        get { return togglePauseCommand; }
    }

    public IRelayCommand ToggleGameSpeedCommand
    {
        get { return toggleGameSpeedCommand; }
    }

    public IRelayCommand RestartLevelCommand
    {
        get { return restartLevelCommand; }
    }

    public IRelayCommand<TowerCatalogItemViewModel> SelectCatalogTowerCommand
    {
        get { return selectCatalogTowerCommand; }
    }

    public IRelayCommand<MapCellViewModel> SelectCellCommand
    {
        get { return selectCellCommand; }
    }

    public IRelayCommand BuildSelectedTowerCommand
    {
        get { return buildSelectedTowerCommand; }
    }

    public IRelayCommand UpgradeSelectedTowerCommand
    {
        get { return upgradeSelectedTowerCommand; }
    }

    public IRelayCommand SellSelectedTowerCommand
    {
        get { return sellSelectedTowerCommand; }
    }

    public void AdvanceSimulation(double deltaTime)
    {
        bool wasGameOver = session.IsGameOver;
        session.Update(deltaTime);

        SynchronizeEntitiesFromSession();
        RefreshCatalogAffordability();
        NotifyAllHudPropertiesChanged();
        NotifyActionCommandsChanged();

        if (!wasGameOver && session.IsGameOver)
        {
            ReloadHighScores();
            FeedbackMessage = session.Status == GameStatus.Victory
                ? string.Format("Félicitations {0} ! Score final : {1} pts.", playerName, session.Score)
                : string.Format("Partie terminée. Score final : {0} pts.", session.Score);
        }
    }

    private void SelectCatalogTower(TowerCatalogItemViewModel? item)
    {
        if (item == null)
        {
            return;
        }

        SelectedCatalogTower = item;
        FeedbackMessage = string.Format("Tour sélectionnée : {0} ({1} or).", item.Name, item.BuildCost);
    }

    private void SelectCell(MapCellViewModel? cell)
    {
        SelectedCell = cell;
        if (cell == null)
        {
            SelectedTower = null;
            return;
        }

        if (cell.HasTower)
        {
            SelectedTower = activeTowers.FirstOrDefault(t => t.GridPosition.Equals(cell.GridPosition));
            if (selectedTower != null)
            {
                FeedbackMessage = string.Format("Inspection de '{0}' en ({1}, {2}).", selectedTower.Name, cell.Column, cell.Row);
            }
            return;
        }

        SelectedTower = null;

        if (cell.CellType == CellType.Buildable && selectedCatalogTower != null)
        {
            TryBuildTowerAt(cell, selectedCatalogTower);
        }
        else if (cell.CellType != CellType.Buildable)
        {
            FeedbackMessage = "Impossible de construire sur cette case.";
        }
    }

    private bool CanBuildSelectedTowerOnSelectedCell()
    {
        if (selectedCell == null || selectedCatalogTower == null)
        {
            return false;
        }

        return session.CanBuildTower(selectedCell.GridPosition, selectedCatalogTower.Id);
    }

    private void BuildSelectedTowerOnSelectedCell()
    {
        if (selectedCell == null || selectedCatalogTower == null)
        {
            return;
        }

        TryBuildTowerAt(selectedCell, selectedCatalogTower);
    }

    private void TryBuildTowerAt(MapCellViewModel targetCell, TowerCatalogItemViewModel catalogItem)
    {
        if (!session.CanBuildTower(targetCell.GridPosition, catalogItem.Id))
        {
            if (!session.Wallet.CanAfford(catalogItem.BuildCost))
            {
                FeedbackMessage = string.Format(
                    "Or insuffisant pour {0} ({1} or requis, {2} disponible).",
                    catalogItem.Name,
                    catalogItem.BuildCost,
                    session.Wallet.Gold);
            }
            return;
        }

        if (session.TryBuildTower(targetCell.GridPosition, catalogItem.Id))
        {
            targetCell.RefreshState();
            Tower createdTower = session.Towers[session.Towers.Count - 1];
            TowerVisualViewModel visualTower = new TowerVisualViewModel(createdTower, DefaultTileSizePixels);
            activeTowers.Add(visualTower);
            SelectedTower = visualTower;

            RefreshCatalogAffordability();
            NotifyAllHudPropertiesChanged();
            NotifyActionCommandsChanged();

            FeedbackMessage = string.Format(
                "{0} construite en ({1}, {2}).",
                catalogItem.Name,
                targetCell.Column,
                targetCell.Row);
        }
    }

    private bool CanUpgradeSelectedTower()
    {
        if (selectedTower == null)
        {
            return false;
        }

        return session.CanUpgradeTower(selectedTower.GridPosition);
    }

    private void UpgradeSelectedTower()
    {
        if (selectedTower == null || !CanUpgradeSelectedTower())
        {
            return;
        }

        GridPosition position = selectedTower.GridPosition;
        if (session.TryUpgradeTower(position))
        {
            selectedTower.RefreshState();
            selectedCell?.RefreshState();
            NotifySelectedTowerInspectorChanged();
            RefreshCatalogAffordability();
            NotifyAllHudPropertiesChanged();
            NotifyActionCommandsChanged();

            FeedbackMessage = string.Format(
                "{0} améliorée au niveau {1} !",
                selectedTower.Name,
                selectedTower.Level);
        }
    }

    private bool CanSellSelectedTower()
    {
        if (selectedTower == null)
        {
            return false;
        }

        return session.CanSellTower(selectedTower.GridPosition);
    }

    private void SellSelectedTower()
    {
        if (selectedTower == null || !CanSellSelectedTower())
        {
            return;
        }

        TowerVisualViewModel towerToSell = selectedTower;
        int refund = towerToSell.Model.SellValue;
        string soldName = towerToSell.Name;

        if (session.TrySellTower(towerToSell.GridPosition))
        {
            activeTowers.Remove(towerToSell);
            SelectedTower = null;
            selectedCell?.RefreshState();
            RefreshCatalogAffordability();
            NotifyAllHudPropertiesChanged();
            NotifyActionCommandsChanged();

            FeedbackMessage = string.Format("{0} revendue (+{1} or).", soldName, refund);
        }
    }

    private bool CanStartNextWave()
    {
        return !session.IsGameOver && !session.IsPaused && session.Waves.CanStartNextWave;
    }

    private void StartNextWave()
    {
        if (session.StartNextWave())
        {
            NotifyAllHudPropertiesChanged();
            NotifyActionCommandsChanged();
            FeedbackMessage = string.Format("Vague {0} lancée !", session.Waves.CurrentWaveNumber);
        }
    }

    private bool CanTogglePause()
    {
        return session.Status == GameStatus.Playing || session.Status == GameStatus.Paused;
    }

    private void TogglePause()
    {
        session.TogglePause();
        NotifyAllHudPropertiesChanged();
        NotifyActionCommandsChanged();
    }

    private bool CanToggleGameSpeed()
    {
        return !session.IsGameOver;
    }

    private void ToggleGameSpeed()
    {
        double nextSpeed = session.GameSpeedMultiplier < 1.5 ? 2.0 : 1.0;
        session.SetGameSpeedMultiplier(nextSpeed);
        OnPropertyChanged(nameof(GameSpeedMultiplier));
        OnPropertyChanged(nameof(SpeedButtonText));
    }

    private void RestartLevel()
    {
        session = CreateSessionForLevel(selectedLevel);
        OnPropertyChanged(nameof(Session));
        OnPropertyChanged(nameof(MapWidth));
        OnPropertyChanged(nameof(MapHeight));
        OnPropertyChanged(nameof(BoardPixelWidth));
        OnPropertyChanged(nameof(BoardPixelHeight));

        RebuildBoardViewModels();
        RefreshCatalogAffordability();
        NotifyAllHudPropertiesChanged();
        NotifyActionCommandsChanged();
        FeedbackMessage = string.Format("Niveau chargé : {0}.", selectedLevel.DisplayName);
    }

    private GameSession CreateSessionForLevel(LevelOptionViewModel level)
    {
        GameMap map = mapLoader.LoadMap(level.MapFilePath);
        IReadOnlyList<Wave> waves = waveLoader.LoadWaves(level.WavesFilePath);
        return new GameSession(map, enemyFactory, towerFactory, waves, highScoreRepository, playerName);
    }

    private void InitializeTowerCatalog()
    {
        towerCatalog.Clear();
        IReadOnlyList<TowerBlueprint> blueprints = towerFactory.AvailableBlueprints;
        for (int index = 0; index < blueprints.Count; index++)
        {
            towerCatalog.Add(new TowerCatalogItemViewModel(blueprints[index], session.Wallet.Gold));
        }

        if (towerCatalog.Count > 0)
        {
            SelectedCatalogTower = towerCatalog[0];
        }
    }

    private void RebuildBoardViewModels()
    {
        SelectedTower = null;
        SelectedCell = null;
        activeTowers.Clear();
        activeEnemies.Clear();
        activeProjectiles.Clear();
        cells.Clear();

        for (int row = 0; row < session.Map.Height; row++)
        {
            for (int column = 0; column < session.Map.Width; column++)
            {
                MapCell modelCell = session.Map.GetCell(column, row);
                cells.Add(new MapCellViewModel(modelCell, DefaultTileSizePixels));
            }
        }
    }

    private void SynchronizeEntitiesFromSession()
    {
        for (int index = activeEnemies.Count - 1; index >= 0; index--)
        {
            if (!session.Enemies.Contains(activeEnemies[index].Model))
            {
                activeEnemies.RemoveAt(index);
            }
        }

        for (int index = 0; index < session.Enemies.Count; index++)
        {
            Enemy modelEnemy = session.Enemies[index];
            EnemyViewModel? existing = activeEnemies.FirstOrDefault(vm => ReferenceEquals(vm.Model, modelEnemy));
            if (existing == null)
            {
                activeEnemies.Add(new EnemyViewModel(modelEnemy, DefaultTileSizePixels));
            }
            else
            {
                existing.SyncFromModel();
            }
        }

        for (int index = activeProjectiles.Count - 1; index >= 0; index--)
        {
            if (!session.Projectiles.Contains(activeProjectiles[index].Model))
            {
                activeProjectiles.RemoveAt(index);
            }
        }

        for (int index = 0; index < session.Projectiles.Count; index++)
        {
            Projectile modelProjectile = session.Projectiles[index];
            ProjectileViewModel? existing = activeProjectiles.FirstOrDefault(vm => ReferenceEquals(vm.Model, modelProjectile));
            if (existing == null)
            {
                activeProjectiles.Add(new ProjectileViewModel(modelProjectile, DefaultTileSizePixels));
            }
            else
            {
                existing.SyncFromModel();
            }
        }
    }

    private void RefreshCatalogAffordability()
    {
        int currentGold = session.Wallet.Gold;
        for (int index = 0; index < towerCatalog.Count; index++)
        {
            towerCatalog[index].UpdateAffordability(currentGold);
        }
    }

    private void ReloadHighScores()
    {
        highScores.Clear();
        ImmutableList<HighScoreEntry> topScores = highScoreRepository.LoadTopScores(DisplayedHighScoresCount);
        for (int index = 0; index < topScores.Count; index++)
        {
            highScores.Add(topScores[index]);
        }
    }

    private void NotifySelectedTowerInspectorChanged()
    {
        OnPropertyChanged(nameof(HasSelectedTower));
        OnPropertyChanged(nameof(SelectedTowerTitle));
        OnPropertyChanged(nameof(SelectedTowerStatsText));
        OnPropertyChanged(nameof(SelectedTowerUpgradeText));
        OnPropertyChanged(nameof(SelectedTowerSellText));
    }

    private void NotifyAllHudPropertiesChanged()
    {
        OnPropertyChanged(nameof(Gold));
        OnPropertyChanged(nameof(BaseHealth));
        OnPropertyChanged(nameof(BaseMaxHealth));
        OnPropertyChanged(nameof(BaseHealthText));
        OnPropertyChanged(nameof(Score));
        OnPropertyChanged(nameof(CurrentWaveText));
        OnPropertyChanged(nameof(IsGameOver));
        OnPropertyChanged(nameof(IsVictory));
        OnPropertyChanged(nameof(IsDefeat));
        OnPropertyChanged(nameof(IsPaused));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StartWaveButtonText));
        OnPropertyChanged(nameof(PauseButtonText));
        OnPropertyChanged(nameof(GameSpeedMultiplier));
        OnPropertyChanged(nameof(SpeedButtonText));
        NotifySelectedTowerInspectorChanged();
    }

    private void NotifyActionCommandsChanged()
    {
        startNextWaveCommand.NotifyCanExecuteChanged();
        togglePauseCommand.NotifyCanExecuteChanged();
        toggleGameSpeedCommand.NotifyCanExecuteChanged();
        buildSelectedTowerCommand.NotifyCanExecuteChanged();
        upgradeSelectedTowerCommand.NotifyCanExecuteChanged();
        sellSelectedTowerCommand.NotifyCanExecuteChanged();
    }
}