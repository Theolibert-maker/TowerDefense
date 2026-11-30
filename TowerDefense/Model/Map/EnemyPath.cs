using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TowerDefense.Model.Core;

namespace TowerDefense.Model.Map;

public class EnemyPath
{
    private readonly ImmutableList<WorldPosition> waypoints;
    private readonly double totalLength;

    public EnemyPath(IEnumerable<WorldPosition> waypoints)
    {
        if (waypoints == null)
        {
            throw new ArgumentNullException(nameof(waypoints));
        }

        ImmutableList<WorldPosition> immutableWaypoints = waypoints.ToImmutableList();

        if (immutableWaypoints.Count < 2)
        {
            throw new ArgumentException("Un chemin doit contenir au moins deux points de passage (départ et arrivée).", nameof(waypoints));
        }

        for (int index = 0; index < immutableWaypoints.Count; index++)
        {
            if (immutableWaypoints[index] == null)
            {
                throw new ArgumentException("Un point de passage du chemin ne peut pas être null.", nameof(waypoints));
            }
        }

        this.waypoints = immutableWaypoints;
        totalLength = ComputeTotalLength(immutableWaypoints);
    }

    public ImmutableList<WorldPosition> Waypoints
    {
        get { return waypoints; }
    }

    public WorldPosition StartPosition
    {
        get { return waypoints[0]; }
    }

    public WorldPosition EndPosition
    {
        get { return waypoints[waypoints.Count - 1]; }
    }

    public int SegmentCount
    {
        get { return waypoints.Count - 1; }
    }

    public double TotalLength
    {
        get { return totalLength; }
    }

    private static double ComputeTotalLength(ImmutableList<WorldPosition> pathWaypoints)
    {
        double length = 0.0;
        for (int index = 0; index < pathWaypoints.Count - 1; index++)
        {
            length += GeometryHelper.CalculateDistance(pathWaypoints[index], pathWaypoints[index + 1]);
        }
        return length;
    }
}