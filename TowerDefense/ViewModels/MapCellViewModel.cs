using System;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Model.Core;
using TowerDefense.Model.Map;

namespace TowerDefense.ViewModels;

public class MapCellViewModel : ObservableObject
{
    private readonly MapCell modelCell;
    private readonly double tileSizePixels;
    private bool isSelected;

    public MapCellViewModel(MapCell modelCell, double tileSizePixels)
    {
        if (modelCell == null)
        {
            throw new ArgumentNullException(nameof(modelCell));
        }

        if (tileSizePixels <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tileSizePixels), "La taille d'une case en pixels doit être strictement positive.");
        }

        this.modelCell = modelCell;
        this.tileSizePixels = tileSizePixels;
        isSelected = false;
    }

    public GridPosition GridPosition
    {
        get { return modelCell.Position; }
    }

    public int Column
    {
        get { return modelCell.Position.Column; }
    }

    public int Row
    {
        get { return modelCell.Position.Row; }
    }

    public double TileSizePixels
    {
        get { return tileSizePixels; }
    }

    public CellType CellType
    {
        get { return modelCell.Type; }
    }

    public bool HasTower
    {
        get { return modelCell.IsOccupied; }
    }

    public bool CanBuildTower
    {
        get { return modelCell.Type == CellType.Buildable && !modelCell.IsOccupied; }
    }

    public string TowerName
    {
        get { return modelCell.OccupyingTower != null ? modelCell.OccupyingTower.Name : string.Empty; }
    }

    public int TowerLevel
    {
        get { return modelCell.OccupyingTower != null ? modelCell.OccupyingTower.Level : 0; }
    }

    public bool IsSelected
    {
        get { return isSelected; }
        set
        {
            if (SetProperty(ref isSelected, value))
            {
                OnPropertyChanged(nameof(TileBorderHex));
                OnPropertyChanged(nameof(BorderThicknessValue));
            }
        }
    }

    public string CellMarker
    {
        get
        {
            if (modelCell.Type == CellType.Spawn)
            {
                return "ENTRÉE";
            }

            if (modelCell.Type == CellType.Base)
            {
                return "BASE";
            }

            if (modelCell.Type == CellType.Blocked)
            {
                return "X";
            }

            return string.Empty;
        }
    }

    public string TileBackgroundHex
    {
        get
        {
            switch (modelCell.Type)
            {
                case CellType.Spawn:
                    return "#991B1B";
                case CellType.Base:
                    return "#1D4ED8";
                case CellType.Path:
                    return "#D6B88D";
                case CellType.Blocked:
                    return "#334155";
                case CellType.Buildable:
                default:
                    return modelCell.IsOccupied ? "#2F5E38" : "#3F7D49";
            }
        }
    }

    public string TileBorderHex
    {
        get
        {
            if (isSelected)
            {
                return "#FACC15";
            }

            return modelCell.Type == CellType.Buildable ? "#2B5933" : "#64748B";
        }
    }

    public double BorderThicknessValue
    {
        get { return isSelected ? 2.5 : 1.0; }
    }

    public void RefreshState()
    {
        OnPropertyChanged(nameof(HasTower));
        OnPropertyChanged(nameof(CanBuildTower));
        OnPropertyChanged(nameof(TowerName));
        OnPropertyChanged(nameof(TowerLevel));
        OnPropertyChanged(nameof(TileBackgroundHex));
        OnPropertyChanged(nameof(TileBorderHex));
    }
}