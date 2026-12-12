using System;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.ViewModels;

public class TowerVisualViewModel : ObservableObject
{
    private readonly Tower tower;
    private readonly double tileSizePixels;
    private bool isSelected;

    public TowerVisualViewModel(Tower tower, double tileSizePixels)
    {
        if (tower == null)
        {
            throw new ArgumentNullException(nameof(tower));
        }

        if (tileSizePixels <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tileSizePixels), "La taille d'une case en pixels doit être strictement positive.");
        }

        this.tower = tower;
        this.tileSizePixels = tileSizePixels;
        isSelected = false;
    }

    public Tower Model
    {
        get { return tower; }
    }

    public GridPosition GridPosition
    {
        get { return tower.GridPosition; }
    }

    public string Name
    {
        get { return tower.Name; }
    }

    public int Level
    {
        get { return tower.Level; }
    }

    public string LevelBadge
    {
        get { return string.Format("Niv.{0}", tower.Level); }
    }

    public double DiameterPixels
    {
        get { return tileSizePixels * 0.68; }
    }

    public double TopLeftPixelX
    {
        get { return tower.WorldPosition.X * tileSizePixels - DiameterPixels / 2.0; }
    }

    public double TopLeftPixelY
    {
        get { return tower.WorldPosition.Y * tileSizePixels - DiameterPixels / 2.0; }
    }

    public double RangeDiameterPixels
    {
        get { return tower.Range * 2.0 * tileSizePixels; }
    }

    public double RangeTopLeftX
    {
        get { return tower.WorldPosition.X * tileSizePixels - tower.Range * tileSizePixels; }
    }

    public double RangeTopLeftY
    {
        get { return tower.WorldPosition.Y * tileSizePixels - tower.Range * tileSizePixels; }
    }

    public string FillColorHex
    {
        get { return TowerCatalogItemViewModel.ResolveTowerColorHex(tower.Id); }
    }

    public bool IsSelected
    {
        get { return isSelected; }
        set { SetProperty(ref isSelected, value); }
    }

    public void RefreshState()
    {
        OnPropertyChanged(nameof(Level));
        OnPropertyChanged(nameof(LevelBadge));
        OnPropertyChanged(nameof(RangeDiameterPixels));
        OnPropertyChanged(nameof(RangeTopLeftX));
        OnPropertyChanged(nameof(RangeTopLeftY));
    }
}