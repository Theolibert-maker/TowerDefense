using System;

namespace TowerDefense.Model.Core;

public class GeometryHelper
{
    public const double DefaultCellSize = 1.0;

    private GeometryHelper()
    {
    }

    public static double CalculateDistance(WorldPosition firstPosition, WorldPosition secondPosition)
    {
        if (firstPosition == null)
        {
            throw new ArgumentNullException(nameof(firstPosition));
        }

        if (secondPosition == null)
        {
            throw new ArgumentNullException(nameof(secondPosition));
        }

        double deltaX = secondPosition.X - firstPosition.X;
        double deltaY = secondPosition.Y - firstPosition.Y;
        return Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
    }

    public static bool IsWithinRange(WorldPosition originPosition, WorldPosition targetPosition, double range)
    {
        if (range < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(range), "La portée ne peut pas être négative.");
        }

        return CalculateDistance(originPosition, targetPosition) <= range + 1e-9;
    }

    public static WorldPosition GridToWorldCenter(GridPosition gridPosition, double cellSize = DefaultCellSize)
    {
        if (gridPosition == null)
        {
            throw new ArgumentNullException(nameof(gridPosition));
        }

        if (cellSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cellSize), "La taille d'une case doit être strictement positive.");
        }

        double worldX = (gridPosition.Column + 0.5) * cellSize;
        double worldY = (gridPosition.Row + 0.5) * cellSize;
        return new WorldPosition(worldX, worldY);
    }

    public static GridPosition WorldToGrid(WorldPosition worldPosition, double cellSize = DefaultCellSize)
    {
        if (worldPosition == null)
        {
            throw new ArgumentNullException(nameof(worldPosition));
        }

        if (cellSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cellSize), "La taille d'une case doit être strictement positive.");
        }

        int column = (int)Math.Floor(worldPosition.X / cellSize);
        int row = (int)Math.Floor(worldPosition.Y / cellSize);
        return new GridPosition(column, row);
    }
}