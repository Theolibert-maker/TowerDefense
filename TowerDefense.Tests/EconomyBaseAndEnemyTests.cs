using System;
using System.Collections.Generic;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Map;
using Xunit;

namespace TowerDefense.Tests;

public class EconomyBaseAndEnemyTests
{
    private static EnemyPath CreateLShapedPath()
    {
        return new EnemyPath(new List<WorldPosition>
        {
            new WorldPosition(0.5, 0.5),
            new WorldPosition(3.5, 0.5),
            new WorldPosition(3.5, 4.5)
        });
    }

    private static EnemyBlueprint CreateGoblinBlueprint()
    {
        return new EnemyBlueprint(
            id: "goblin",
            name: "Gobelin",
            maximumHealth: 100,
            baseSpeed: 2.0,
            goldReward: 15,
            scoreReward: 50,
            baseDamage: 1);
    }

    [Fact]
    public void PlayerWallet_EarnSpendAndAfford_ShouldMaintainValidBalance()
    {
        PlayerWallet wallet = new PlayerWallet(100);

        Assert.Equal(100, wallet.Gold);
        Assert.True(wallet.CanAfford(60));
        Assert.False(wallet.CanAfford(120));

        wallet.Spend(60);
        Assert.Equal(40, wallet.Gold);

        wallet.Earn(25);
        Assert.Equal(65, wallet.Gold);

        Assert.Throws<InvalidOperationException>(() => wallet.Spend(70));
        Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Spend(-10));
        Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Earn(-5));
    }

    [Fact]
    public void PlayerBase_TakeDamage_ShouldClampAtZeroAndDetectDestruction()
    {
        PlayerBase playerBase = new PlayerBase(10);

        Assert.Equal(10, playerBase.CurrentHealth);
        Assert.False(playerBase.IsDestroyed);
        Assert.Equal(1.0, playerBase.HealthRatio, 6);

        playerBase.TakeDamage(4);
        Assert.Equal(6, playerBase.CurrentHealth);
        Assert.False(playerBase.IsDestroyed);
        Assert.Equal(0.6, playerBase.HealthRatio, 6);

        playerBase.TakeDamage(15);
        Assert.Equal(0, playerBase.CurrentHealth);
        Assert.True(playerBase.IsDestroyed);
    }

    [Fact]
    public void Enemy_MoveAlongMultiSegmentPath_ShouldFollowWaypointsAndReachEnd()
    {
        EnemyPath path = CreateLShapedPath();
        Enemy enemy = new Enemy(CreateGoblinBlueprint(), path);

        Assert.Equal(new WorldPosition(0.5, 0.5), enemy.Position);
        Assert.False(enemy.HasReachedEnd);

        enemy.Move(1.0);
        Assert.Equal(2.5, enemy.Position.X, 6);
        Assert.Equal(0.5, enemy.Position.Y, 6);
        Assert.Equal(2.0, enemy.DistanceTraveled, 6);
        Assert.False(enemy.HasReachedEnd);

        enemy.Move(1.0);
        Assert.Equal(3.5, enemy.Position.X, 6);
        Assert.Equal(1.5, enemy.Position.Y, 6);
        Assert.Equal(4.0, enemy.DistanceTraveled, 6);

        enemy.Move(2.0);
        Assert.Equal(path.EndPosition, enemy.Position);
        Assert.True(enemy.HasReachedEnd);
        Assert.Equal(1.0, enemy.PathProgress, 6);
    }

    [Fact]
    public void Enemy_TakeDamage_ShouldReduceHealthAndStopMovementWhenDead()
    {
        EnemyPath path = CreateLShapedPath();
        Enemy enemy = new Enemy(CreateGoblinBlueprint(), path);

        enemy.TakeDamage(40);
        Assert.Equal(60, enemy.CurrentHealth);
        Assert.True(enemy.IsAlive);

        enemy.TakeDamage(80);
        Assert.Equal(0, enemy.CurrentHealth);
        Assert.False(enemy.IsAlive);

        WorldPosition deathPosition = enemy.Position;
        enemy.Move(2.0);
        Assert.Equal(deathPosition, enemy.Position);
    }

    [Fact]
    public void Enemy_SlowAndPoisonEffects_ShouldAlterSpeedAndApplyDamageOverTime()
    {
        EnemyPath path = CreateLShapedPath();
        Enemy enemy = new Enemy(CreateGoblinBlueprint(), path);

        enemy.ApplySlow(speedMultiplier: 0.5, durationSeconds: 2.0);
        enemy.ApplyPoison(damagePerSecond: 10, durationSeconds: 1.5);

        Assert.True(enemy.IsSlowed);
        Assert.True(enemy.IsPoisoned);
        Assert.Equal(1.0, enemy.Speed, 6);

        enemy.Move(1.0);
        Assert.Equal(1.5, enemy.Position.X, 6);
        Assert.Equal(90, enemy.CurrentHealth);
        Assert.True(enemy.IsSlowed);
        Assert.True(enemy.IsPoisoned);

        enemy.Move(1.0);
        Assert.Equal(85, enemy.CurrentHealth);
        Assert.False(enemy.IsPoisoned);
        Assert.False(enemy.IsSlowed);
        Assert.Equal(2.0, enemy.Speed, 6);
    }
}