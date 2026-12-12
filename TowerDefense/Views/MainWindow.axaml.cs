using System;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;
using TowerDefense.ViewModels;

namespace TowerDefense.Views;

public partial class MainWindow : Window
{
    private const double MaximumDeltaTimeSeconds = 0.1;

    private readonly DispatcherTimer gameLoopTimer;
    private readonly Stopwatch frameStopwatch;

    public MainWindow()
    {
        InitializeComponent();

        frameStopwatch = new Stopwatch();
        gameLoopTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        gameLoopTimer.Tick += OnGameLoopTick;

        Opened += OnWindowOpened;
        Closed += OnWindowClosed;
    }

    private void OnWindowOpened(object? sender, EventArgs e)
    {
        frameStopwatch.Restart();
        gameLoopTimer.Start();
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        gameLoopTimer.Stop();
        frameStopwatch.Stop();
    }

    private void OnGameLoopTick(object? sender, EventArgs e)
    {
        double elapsedSeconds = frameStopwatch.Elapsed.TotalSeconds;
        frameStopwatch.Restart();

        if (elapsedSeconds <= 0.0)
        {
            return;
        }

        double clampedDeltaTime = Math.Min(elapsedSeconds, MaximumDeltaTimeSeconds);

        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.AdvanceSimulation(clampedDeltaTime);
        }
    }
}