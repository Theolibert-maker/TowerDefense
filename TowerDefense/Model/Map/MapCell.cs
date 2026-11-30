using System;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Map;

public class MapCell
{
    private readonly GridPosition position;
    private readonly CellType type;
    private ITower? occupyingTower;

    public MapCell(GridPosition position, CellType type)
    {
        if (position == null)
        {
            throw new ArgumentNullException(nameof(position));
        }

        this.position = position;
        this.type = type;
        occupyingTower = null;
    }

    public GridPosition Position
    {
        get { return position; }
    }

    public CellType Type
    {
        get { return type; }
    }

    public ITower? OccupyingTower
    {
        get { return occupyingTower; }
    }

    public bool IsOccupied
    {
        get { return occupyingTower != null; }
    }

    public bool CanBuild
    {
        get { return type == CellType.Buildable && occupyingTower == null; }
    }

    public void PlaceTower(ITower tower)
    {
        if (tower == null)
        {
            throw new ArgumentNullException(nameof(tower));
        }

        if (!CanBuild)
        {
            throw new InvalidOperationException(
                string.Format("Impossible de placer une tour sur la case {0} (type : {1}, occupée : {2}).", position, type, IsOccupied));
        }

        occupyingTower = tower;
    }

    public ITower RemoveTower()
    {
        if (occupyingTower == null)
        {
            throw new InvalidOperationException(
                string.Format("Aucune tour n'est présente sur la case {0}.", position));
        }

        ITower removedTower = occupyingTower;
        occupyingTower = null;
        return removedTower;
    }
}