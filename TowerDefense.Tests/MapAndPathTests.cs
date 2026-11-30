using System;
using System.Collections.Generic;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Map;
using Xunit;

namespace TowerDefense.Tests;

public class MapAndPathTests
{
    private class StubTower : ITower
    {
        public StubTower(GridPosition gridPosition)
        {
            GridPosition = gridPosition;
            WorldPosition = GeometryHelper.GridToWorldCenter(gridPosition);
        }

        public string Id => "archer_tower";
        public string Name => "Tour Archère";
        public GridPosition GridPosition { get; }
        public WorldPosition WorldPosition { get; }
        public int Level => 1;
        public int UpgradeCost => 75;
        public bool CanUpgrade => true;
        public int SellValue => 40;
        public double Range => 2.5;
        public int Damage => 15;
        public double CooldownSeconds => 1.0;
        public string TargetingStrategyName => "Plus proche";
    }

    [Fact]
    public void GridPosition_EqualityAndImmutability_ShouldWorkCorrectly()
    {
        GridPosition firstPosition = new GridPosition(2, 3);
        GridPosition secondPosition = new GridPosition(2, 3);
        GridPosition differentPosition = new GridPosition(3, 2);

        Assert.Equal(firstPosition, secondPosition);
        Assert.Equal(firstPosition.GetHashCode(), secondPosition.GetHashCode());
        Assert.NotEqual(firstPosition, differentPosition);
        Assert.Equal("(2, 3)", firstPosition.ToString());
    }

    [Fact]
    public void GridPosition_NegativeCoordinates_ShouldThrowException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridPosition(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridPosition(0, -1));
    }

    [Fact]
    public void WorldPosition_Translate_ShouldReturnNewInstanceWithoutMutatingOriginal()
    {
        WorldPosition original = new WorldPosition(1.5, 2.5);
        WorldPosition translated = original.Translate(2.0, -1.0);

        Assert.Equal(1.5, original.X);
        Assert.Equal(2.5, original.Y);
        Assert.Equal(3.5, translated.X);
        Assert.Equal(1.5, translated.Y);
    }

    [Fact]
    public void GeometryHelper_ConversionsAndDistances_ShouldComputeAccurateValues()
    {
        GridPosition gridPosition = new GridPosition(2, 4);
        WorldPosition center = GeometryHelper.GridToWorldCenter(gridPosition);

        Assert.Equal(2.5, center.X);
        Assert.Equal(4.5, center.Y);
        Assert.Equal(gridPosition, GeometryHelper.WorldToGrid(center));

        WorldPosition target = new WorldPosition(5.5, 8.5);
        Assert.Equal(5.0, GeometryHelper.CalculateDistance(center, target), 6);
        Assert.True(GeometryHelper.IsWithinRange(center, target, 5.0));
        Assert.False(GeometryHelper.IsWithinRange(center, target, 4.9));
    }

    [Fact]
    public void EnemyPath_ValidWaypoints_ShouldCalculateLengthAndEndpoints()
    {
        List<WorldPosition> waypoints = new List<WorldPosition>
        {
            new WorldPosition(0.5, 1.5),
            new WorldPosition(3.5, 1.5),
            new WorldPosition(3.5, 5.5)
        };

        EnemyPath path = new EnemyPath(waypoints);

        Assert.Equal(waypoints[0], path.StartPosition);
        Assert.Equal(waypoints[2], path.EndPosition);
        Assert.Equal(2, path.SegmentCount);
        Assert.Equal(7.0, path.TotalLength, 6);
    }

    [Fact]
    public void EnemyPath_LessThanTwoWaypoints_ShouldThrowException()
    {
        List<WorldPosition> singlePoint = new List<WorldPosition>
        {
            new WorldPosition(0.5, 0.5)
        };

        Assert.Throws<ArgumentException>(() => new EnemyPath(singlePoint));
    }

    [Fact]
    public void GameMap_BuildAndRemoveTower_ShouldEnforceCellRules()
    {
        CellType[,] layout = new CellType[3, 3]
        {
            { CellType.Spawn, CellType.Buildable, CellType.Blocked },
            { CellType.Path, CellType.Buildable, CellType.Blocked },
            { CellType.Base, CellType.Buildable, CellType.Blocked }
        };

        EnemyPath path = new EnemyPath(new List<WorldPosition>
        {
            GeometryHelper.GridToWorldCenter(new GridPosition(0, 0)),
            GeometryHelper.GridToWorldCenter(new GridPosition(1, 0)),
            GeometryHelper.GridToWorldCenter(new GridPosition(2, 0))
        });

        GameMap map = new GameMap(3, 3, layout, path, startingGold: 150, initialBaseHealth: 20);

        GridPosition buildablePosition = new GridPosition(1, 1);
        GridPosition pathPosition = new GridPosition(1, 0);
        GridPosition blockedPosition = new GridPosition(2, 2);

        Assert.True(map.CanBuildAt(buildablePosition));
        Assert.False(map.CanBuildAt(pathPosition));
        Assert.False(map.CanBuildAt(blockedPosition));

        ITower tower = new StubTower(buildablePosition);
        map.PlaceTower(buildablePosition, tower);

        Assert.False(map.CanBuildAt(buildablePosition));
        Assert.True(map.GetCell(buildablePosition).IsOccupied);
        Assert.Same(tower, map.GetCell(buildablePosition).OccupyingTower);

        Assert.Throws<InvalidOperationException>(() => map.PlaceTower(buildablePosition, new StubTower(buildablePosition)));
        Assert.Throws<InvalidOperationException>(() => map.PlaceTower(pathPosition, new StubTower(pathPosition)));

        ITower removed = map.RemoveTower(buildablePosition);
        Assert.Same(tower, removed);
        Assert.True(map.CanBuildAt(buildablePosition));
    }
}