using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using TowerDefense.Model.Persistence;
using TowerDefense.Persistence;
using TowerDefense.ViewModels;
using TowerDefense.Views;

namespace TowerDefense;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            MainWindowViewModel mainViewModel = BuildMainWindowViewModel();
            desktop.MainWindow = new MainWindow
            {
                DataContext = mainViewModel
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static MainWindowViewModel BuildMainWindowViewModel()
    {
        string baseDirectory = AppContext.BaseDirectory;
        string dataDirectory = Path.Combine(baseDirectory, "Data");

        string enemiesFilePath = Path.Combine(dataDirectory, "Entities", "enemies.txt");
        string towersFilePath = Path.Combine(dataDirectory, "Entities", "towers.txt");
        string highScoresFilePath = Path.Combine(baseDirectory, "highscores.txt");

        IBlueprintLoader blueprintLoader = new FileBlueprintLoader();
        IMapLoader mapLoader = new FileMapLoader();
        IWaveLoader waveLoader = new FileWaveLoader();
        IHighScoreRepository highScoreRepository = new FileHighScoreRepository(highScoresFilePath);

        List<LevelOptionViewModel> levels = new List<LevelOptionViewModel>
        {
            new LevelOptionViewModel(
                id: "level_1",
                displayName: "Niveau 1 - La Vallée Verdoyante",
                mapFilePath: Path.Combine(dataDirectory, "Maps", "level_1.txt"),
                wavesFilePath: Path.Combine(dataDirectory, "Waves", "level_1_waves.txt")),
            new LevelOptionViewModel(
                id: "level_2",
                displayName: "Niveau 2 - Les Méandres de Pierre",
                mapFilePath: Path.Combine(dataDirectory, "Maps", "level_2.txt"),
                wavesFilePath: Path.Combine(dataDirectory, "Waves", "level_2_waves.txt"))
        };

        return new MainWindowViewModel(
            blueprintLoader,
            mapLoader,
            waveLoader,
            highScoreRepository,
            levels,
            enemiesFilePath,
            towersFilePath);
    }
}