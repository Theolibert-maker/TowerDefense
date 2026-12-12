using System;
using System.Collections.Generic;
using TowerDefense.Model.Combat;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Map;
using TowerDefense.Model.Strategies;
using Xunit;

namespace TowerDefense.Tests;

public class CombatAndStrategyTests
{
    private static EnemyPath CreateStraightPath()
    {
        return new EnemyPath(new List<WorldPosition>
        {
            new WorldPosition(0.5, 0.5),
            new WorldPosition(8.5, 0.5)
        });
    }

    private static Enemy CreateEnemyAtDistance(EnemyPath path, int health, double distanceToMove)
    {
        EnemyBlueprint blueprint = new EnemyBlueprint(
            id: "test_enemy",
            name: "Ennemi Test",
            maximumHealth: health,
            baseSpeed: 1.0,
            goldReward: 10,
            scoreReward: 20,
            baseDamage: 1);

        Enemy enemy = new Enemy(blueprint, path);
        if (distanceToMove > 0)
        {
            enemy.Move(distanceToMove);
        }
        return enemy;
    }

    private static TowerBlueprint CreateArcherBlueprint()
    {
        return new TowerBlueprint(
            id: "archer",
            name: "Tour Archère",
            buildCost: 100,
            baseRange: 3.5,
            baseDamage: 20,
            baseCooldownSeconds: 1.0,
            projectileSpeed: 10.0,
            maximumLevel: 3,
            baseUpgradeCost: 80,
            defaultTargetingType: "Nearest",
            effectType: "None");
    }

    [Fact]
    public void TargetingStrategies_ShouldSelectExpectedEnemyWithinRange()
    {
        EnemyPath path = CreateStraightPath();
        WorldPosition towerOrigin = GeometryHelper.GridToWorldCenter(new GridPosition(2, 1));
        double range = 3.5;

        Enemy enemy1 = CreateEnemyAtDistance(path, health: 80, distanceToMove: 1.0);
        Enemy enemy2 = CreateEnemyAtDistance(path, health: 30, distanceToMove: 2.0);
        Enemy enemy3 = CreateEnemyAtDistance(path, health: 100, distanceToMove: 4.0);
        Enemy enemy4OutOfRange = CreateEnemyAtDistance(path, health: 10, distanceToMove: 7.0);

        List<Enemy> enemies = new List<Enemy> { enemy1, enemy2, enemy3, enemy4OutOfRange };

        ITargetingStrategy nearestStrategy = new NearestEnemyStrategy();
        ITargetingStrategy firstStrategy = new FirstOnPathStrategy();
        ITargetingStrategy lowestHealthStrategy = new LowestHealthStrategy();

        Assert.Same(enemy2, nearestStrategy.SelectTarget(towerOrigin, range, enemies));
        Assert.Same(enemy3, firstStrategy.SelectTarget(towerOrigin, range, enemies));
        Assert.Same(enemy2, lowestHealthStrategy.SelectTarget(towerOrigin, range, enemies));
    }

    [Fact]
    public void DecoratedAttackBehavior_ShouldApplyDirectDamageSlowAndPoisonOnImpact()
    {
        EnemyPath path = CreateStraightPath();
        Enemy target = CreateEnemyAtDistance(path, health: 100, distanceToMove: 0.0);

        IAttackBehavior baseAttack = new DirectProjectileAttack(projectileSpeed: 5.0);
        IAttackBehavior frostAttack = new SlowingAttackDecorator(baseAttack, speedMultiplier: 0.5, durationSeconds: 3.0);
        IAttackBehavior frostPoisonAttack = new PoisonAttackDecorator(frostAttack, damagePerSecond: 10, durationSeconds: 2.0);

        WorldPosition origin = new WorldPosition(0.5, 1.5);
        Projectile projectile = frostPoisonAttack.CreateProjectile(origin, target, damage: 25);

        Assert.True(projectile.IsActive);
        Assert.False(projectile.HasHit);

        projectile.Move(0.2);

        Assert.True(projectile.HasHit);
        Assert.False(projectile.IsActive);
        Assert.Equal(75, target.CurrentHealth);
        Assert.True(target.IsSlowed);
        Assert.True(target.IsPoisoned);
        Assert.Equal(0.5, target.Speed, 6);
    }

    [Fact]
    public void Tower_UpgradeAndSellValue_ShouldScaleStatsAndEnforceMaxLevel()
    {
        Tower tower = new Tower(
            CreateArcherBlueprint(),
            new GridPosition(1, 1),
            new NearestEnemyStrategy(),
            new DirectProjectileAttack(10.0));

        Assert.Equal(1, tower.Level);
        Assert.True(tower.CanUpgrade);
        Assert.Equal(80, tower.UpgradeCost);
        Assert.Equal(70, tower.SellValue);
        Assert.Equal(20, tower.Damage);

        tower.Upgrade();
        Assert.Equal(2, tower.Level);
        Assert.True(tower.CanUpgrade);
        Assert.Equal(160, tower.UpgradeCost);
        Assert.Equal(126, tower.SellValue);
        Assert.Equal(27, tower.Damage);
        Assert.Equal(3.75, tower.Range, 6);

        tower.Upgrade();
        Assert.Equal(3, tower.Level);
        Assert.False(tower.CanUpgrade);
        Assert.Equal(0, tower.UpgradeCost);

        Assert.Throws<InvalidOperationException>(() => tower.Upgrade());
    }

    [Fact]
    public void Tower_UpdateAttackAndStrategyChange_ShouldRespectCooldownAndSpawnProjectiles()
    {
        EnemyPath path = CreateStraightPath();
        Enemy nearEnemy = CreateEnemyAtDistance(path, health: 100, distanceToMove: 1.0);
        Enemy frontEnemy = CreateEnemyAtDistance(path, health: 100, distanceToMove: 3.0);
        List<Enemy> enemies = new List<Enemy> { nearEnemy, frontEnemy };

        Tower tower = new Tower(
            CreateArcherBlueprint(),
            new GridPosition(1, 1),
            new NearestEnemyStrategy(),
            new DirectProjectileAttack(10.0));

        List<Projectile> spawnedProjectiles = new List<Projectile>();

        tower.UpdateAttack(0.1, enemies, projectile => spawnedProjectiles.Add(projectile));
        Assert.Single(spawnedProjectiles);
        Assert.Same(nearEnemy, spawnedProjectiles[0].Target);

        tower.UpdateAttack(0.5, enemies, projectile => spawnedProjectiles.Add(projectile));
        Assert.Single(spawnedProjectiles);

        tower.SetTargetingStrategy(new FirstOnPathStrategy());
        Assert.Equal("Premier sur le chemin", tower.TargetingStrategyName);

        tower.UpdateAttack(0.5, enemies, projectile => spawnedProjectiles.Add(projectile));
        Assert.Equal(2, spawnedProjectiles.Count);
        Assert.Same(frontEnemy, spawnedProjectiles[1].Target);
    }
}