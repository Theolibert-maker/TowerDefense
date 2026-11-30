using System;

namespace TowerDefense.Model.Core;

public class GridPosition
{
    private readonly int column;
    private readonly int row;

    public GridPosition(int column, int row)
    {
        if (column < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(column), "La colonne ne peut pas être négative.");
        }

        if (row < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(row), "La ligne ne peut pas être négative.");
        }

        this.column = column;
        this.row = row;
    }

    public int Column
    {
        get { return column; }
    }

    public int Row
    {
        get { return row; }
    }

    public override bool Equals(object? other)
    {
        if (other == null || GetType() != other.GetType())
        {
            return false;
        }

        GridPosition otherPosition = (GridPosition)other;
        return column == otherPosition.column && row == otherPosition.row;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(column, row);
    }

    public override string ToString()
    {
        return string.Format("({0}, {1})", column, row);
    }
}