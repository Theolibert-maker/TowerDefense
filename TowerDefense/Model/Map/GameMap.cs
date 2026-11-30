using System;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Map;

public class GameMap
{
    private readonly int width;
    private readonly int height;
    private readonly MapCell[,] cells;
    private readonly EnemyPath path;
    private readonly int startingGold;
    private readonly int initialBaseHealth;

    public GameMap(
        int width,
        int height,
        CellType[,] cellTypes,
        EnemyPath path,
        int startingGold,
        int initialBaseHealth)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "La largeur de la carte doit être strictement positive.");
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), "La hauteur de la carte doit être strictement positive.");
        }

        if (cellTypes == null)
        {
            throw new ArgumentNullException(nameof(cellTypes));
        }

        if (cellTypes.GetLength(0) != width || cellTypes.GetLength(1) != height)
        {
            throw new ArgumentException("Les dimensions du tableau de types de cases ne correspondent pas à la largeur et la hauteur de la carte.", nameof(cellTypes));
        }

        if (path == null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        if (startingGold < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startingGold), "L'or de départ ne peut pas être négatif.");
        }

        if (initialBaseHealth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialBaseHealth), "Les points de vie initiaux de la base doivent être strictement positifs.");
        }

        ValidateWaypointsInsideBounds(width, height, path);

        this.width = width;
        this.height = height;
        this.path = path;
        this.startingGold = startingGold;
        this.initialBaseHealth = initialBaseHealth;

        cells = new MapCell[width, height];
        for (int column = 0; column < width; column++)
        {
            for (int row = 0; row < height; row++)
            {
                GridPosition cellPosition = new GridPosition(column, row);
                cells[column, row] = new MapCell(cellPosition, cellTypes[column, row]);
            }
        }
    }

    public int Width
    {
        get { return width; }
    }

    public int Height
    {
        get { return height; }
    }

    public EnemyPath Path
    {
        get { return path; }
    }

    public int StartingGold
    {
        get { return startingGold; }
    }

    public int InitialBaseHealth
    {
        get { return initialBaseHealth; }
    }

    public bool IsWithinBounds(GridPosition position)
    {
        if (position == null)
        {
            return false;
        }

        return position.Column >= 0 && position.Column < width &&
               position.Row >= 0 && position.Row < height;
    }

    public MapCell GetCell(GridPosition position)
    {
        if (position == null)
        {
            throw new ArgumentNullException(nameof(position));
        }

        if (!IsWithinBounds(position))
        {
            throw new ArgumentOutOfRangeException(nameof(position), string.Format("La position {0} est hors des limites de la carte.", position));
        }

        return cells[position.Column, position.Row];
    }

    public MapCell GetCell(int column, int row)
    {
        return GetCell(new GridPosition(column, row));
    }

    public bool CanBuildAt(GridPosition position)
    {
        if (!IsWithinBounds(position))
        {
            return false;
        }

        return GetCell(position).CanBuild;
    }

    public void PlaceTower(GridPosition position, ITower tower)
    {
        MapCell targetCell = GetCell(position);
        targetCell.PlaceTower(tower);
    }

    public ITower RemoveTower(GridPosition position)
    {
        MapCell targetCell = GetCell(position);
        return targetCell.RemoveTower();
    }

    private static void ValidateWaypointsInsideBounds(int mapWidth, int mapHeight, EnemyPath enemyPath)
    {
        foreach (WorldPosition waypoint in enemyPath.Waypoints)
        {
            if (waypoint.X < 0 || waypoint.X > mapWidth || waypoint.Y < 0 || waypoint.Y > mapHeight)
            {
                throw new ArgumentException(
                    string.Format("Le point de passage {0} sort des limites de la carte ({1}x{2}).", waypoint, mapWidth, mapHeight),
                    nameof(enemyPath));
            }
        }
    }
}