using System;

namespace TowerDefense.Model.Core;

public class WorldPosition
{
    private readonly double x;
    private readonly double y;

    public WorldPosition(double x, double y)
    {
        this.x = x;
        this.y = y;
    }

    public double X
    {
        get { return x; }
    }

    public double Y
    {
        get { return y; }
    }

    public WorldPosition Translate(double deltaX, double deltaY)
    {
        return new WorldPosition(x + deltaX, y + deltaY);
    }

    public override bool Equals(object? other)
    {
        if (other == null || GetType() != other.GetType())
        {
            return false;
        }

        WorldPosition otherPosition = (WorldPosition)other;
        return x.Equals(otherPosition.x) && y.Equals(otherPosition.y);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(x, y);
    }

    public override string ToString()
    {
        return string.Format("({0:F2}, {1:F2})", x, y);
    }
}