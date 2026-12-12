using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TowerDefense.Persistence;
using TowerDefense.ViewModels;
using Xunit;

namespace TowerDefense.Tests;

public class ViewModelTests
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

    private static MainWindowViewModel CreateTestViewModel(string tempScorePath)
    {
        List<LevelOptionViewModel> levels = new List<LevelOptionViewModel>
        {
            new LevelOptionViewModel(
                "level_1",
                "Niveau 1 - La Vallée Verdoyante",
                GetDataFilePath("Maps", "level_1.txt"),
                GetDataFilePath("Waves", "level_1_waves.txt")),
            new LevelOptionViewModel(
                "level_2",
                "Niveau 2 - Les Méandres de Pierre",
                GetDataFilePath("Maps", "level_2.txt"),
                GetDataFilePath("Waves", "level_2_waves.txt"))
        };

        return new MainWindowViewModel(
            new FileBlueprintLoader(),
            new FileMapLoader(),
            new FileWaveLoader(),
            new FileHighScoreRepository(tempScorePath),
            levels,
            GetDataFilePath("Entities", "enemies.txt"),
            GetDataFilePath("Entities", "towers.txt"));
    }

    [Fact]
    public void MainWindowViewModel_Initialization_ShouldLoadMapCatalogAndInitialHud()
    {
        string tempScorePath = Path.Combine(Path.GetTempPath(), string.Format("td_vm_{0}.txt", Guid.NewGuid()));

        try
        {
            MainWindowViewModel viewModel = CreateTestViewModel(tempScorePath);

            Assert.Equal(10, viewModel.MapWidth);
            Assert.Equal(6, viewModel.MapHeight);
            Assert.Equal(60, viewModel.Cells.Count);
            Assert.Equal(4, viewModel.TowerCatalog.Count);
            Assert.NotNull(viewModel.SelectedCatalogTower);
            Assert.Equal("archer", viewModel.SelectedCatalogTower!.Id);
            Assert.Equal(220, viewModel.Gold);
            Assert.Equal(20, viewModel.BaseHealth);
            Assert.True(viewModel.StartNextWaveCommand.CanExecute(null));
        }
        finally
        {
            if (File.Exists(tempScorePath))
            {
                File.Delete(tempScorePath);
            }
        }
    }

    [Fact]
    public void MainWindowViewModel_SelectCellBuildUpgradeChangeStrategyAndSell_ShouldWorkEndToEnd()
    {
        string tempScorePath = Path.Combine(Path.GetTempPath(), string.Format("td_vm_{0}.txt", Guid.NewGuid()));

        try
        {
            MainWindowViewModel viewModel = CreateTestViewModel(tempScorePath);

            TowerCatalogItemViewModel frostCatalogItem = viewModel.TowerCatalog.First(t => t.Id == "frost");
            viewModel.SelectCatalogTowerCommand.Execute(frostCatalogItem);
            Assert.Same(frostCatalogItem, viewModel.SelectedCatalogTower);

            MapCellViewModel buildableCell = viewModel.Cells.First(c => c.Column == 2 && c.Row == 0);
            viewModel.SelectCellCommand.Execute(buildableCell);

            Assert.Single(viewModel.ActiveTowers);
            Assert.True(buildableCell.HasTower);
            Assert.True(viewModel.HasSelectedTower);
            Assert.Equal(120, viewModel.Gold);

            viewModel.SelectedTargetingStrategyName = "Moins de PV";
            Assert.Equal("Moins de PV", viewModel.SelectedTower!.Model.TargetingStrategyName);

            Assert.True(viewModel.UpgradeSelectedTowerCommand.CanExecute(null));
            viewModel.UpgradeSelectedTowerCommand.Execute(null);
            Assert.Equal(2, viewModel.SelectedTower.Level);
            Assert.Equal(40, viewModel.Gold);

            Assert.True(viewModel.SellSelectedTowerCommand.CanExecute(null));
            viewModel.SellSelectedTowerCommand.Execute(null);
            Assert.Empty(viewModel.ActiveTowers);
            Assert.False(viewModel.HasSelectedTower);
            Assert.False(buildableCell.HasTower);
            Assert.Equal(166, viewModel.Gold);
        }
        finally
        {
            if (File.Exists(tempScorePath))
            {
                File.Delete(tempScorePath);
            }
        }
    }

    [Fact]
    public void MainWindowViewModel_SimulationAndLevelSwitch_ShouldSyncEntitiesAndResetCleanly()
    {
        string tempScorePath = Path.Combine(Path.GetTempPath(), string.Format("td_vm_{0}.txt", Guid.NewGuid()));

        try
        {
            MainWindowViewModel viewModel = CreateTestViewModel(tempScorePath);

            MapCellViewModel cell = viewModel.Cells.First(c => c.Column == 2 && c.Row == 0);
            viewModel.SelectCellCommand.Execute(cell);
            viewModel.StartNextWaveCommand.Execute(null);

            Assert.False(viewModel.StartNextWaveCommand.CanExecute(null));
            Assert.True(viewModel.TogglePauseCommand.CanExecute(null));

            viewModel.AdvanceSimulation(0.5);
            Assert.Single(viewModel.ActiveEnemies);
            Assert.True(viewModel.ActiveEnemies[0].PixelX >= 0);

            viewModel.ToggleGameSpeedCommand.Execute(null);
            Assert.Equal(2.0, viewModel.GameSpeedMultiplier);

            viewModel.TogglePauseCommand.Execute(null);
            Assert.True(viewModel.IsPaused);

            viewModel.SelectedLevel = viewModel.AvailableLevels[1];
            Assert.Equal(10, viewModel.MapWidth);
            Assert.Equal(7, viewModel.MapHeight);
            Assert.Equal(70, viewModel.Cells.Count);
            Assert.Empty(viewModel.ActiveTowers);
            Assert.Empty(viewModel.ActiveEnemies);
            Assert.Equal(260, viewModel.Gold);
        }
        finally
        {
            if (File.Exists(tempScorePath))
            {
                File.Delete(tempScorePath);
            }
        }
    }
}