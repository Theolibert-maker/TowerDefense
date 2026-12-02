using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Model.Combat;
using TowerDefense.Model.Core;
using TowerDefense.Model.Strategies;

namespace TowerDefense.Model.Entities;

public class Tower : ObservableObject, ITower, IAttacker
{
    private const double SellRefundRatio = 0.7;
    private const double DamageGrowthPerLevel = 0.35;
    private const double RangeGrowthPerLevel = 0.25;
    private const double CooldownMultiplierPerLevel = 0.9;

    private readonly TowerBlueprint blueprint;
    private readonly GridPosition gridPosition;
    private readonly WorldPosition worldPosition;
    private readonly IAttackBehavior attackBehavior;

    private ITargetingStrategy targetingStrategy;
    private int level;
    private int totalInvestedGold;
    private double remainingCooldown;

    public Tower(
        TowerBlueprint blueprint,
        GridPosition gridPosition,
        ITargetingStrategy initialTargetingStrategy,
        IAttackBehavior attackBehavior)
    {
        if (blueprint == null)
        {
            throw new ArgumentNullException(nameof(blueprint));
        }

        if (gridPosition == null)
        {
            throw new ArgumentNullException(nameof(gridPosition));
        }

        if (initialTargetingStrategy == null)
        {
            throw new ArgumentNullException(nameof(initialTargetingStrategy));
        }

        if (attackBehavior == null)
        {
            throw new ArgumentNullException(nameof(attackBehavior));
        }

        this.blueprint = blueprint;
        this.gridPosition = gridPosition;
        worldPosition = GeometryHelper.GridToWorldCenter(gridPosition);
        targetingStrategy = initialTargetingStrategy;
        this.attackBehavior = attackBehavior;

        level = 1;
        totalInvestedGold = blueprint.BuildCost;
        remainingCooldown = 0.0;
    }

    public string Id
    {
        get { return blueprint.Id; }
    }

    public string Name
    {
        get { return blueprint.Name; }
    }

    public GridPosition GridPosition
    {
        get { return gridPosition; }
    }

    public WorldPosition WorldPosition
    {
        get { return worldPosition; }
    }

    public int Level
    {
        get { return level; }
        private set
        {
            if (SetProperty(ref level, value))
            {
                OnPropertyChanged(nameof(CanUpgrade));
                OnPropertyChanged(nameof(UpgradeCost));
                OnPropertyChanged(nameof(SellValue));
                OnPropertyChanged(nameof(Range));
                OnPropertyChanged(nameof(Damage));
                OnPropertyChanged(nameof(CooldownSeconds));
            }
        }
    }

    public bool CanUpgrade
    {
        get { return level < blueprint.MaximumLevel; }
    }

    public int UpgradeCost
    {
        get
        {
            if (!CanUpgrade)
            {
                return 0;
            }

            return blueprint.BaseUpgradeCost * level;
        }
    }

    public int SellValue
    {
        get { return (int)Math.Round(totalInvestedGold * SellRefundRatio); }
    }

    public double Range
    {
        get { return blueprint.BaseRange + RangeGrowthPerLevel * (level - 1); }
    }

    public int Damage
    {
        get { return (int)Math.Round(blueprint.BaseDamage * (1.0 + DamageGrowthPerLevel * (level - 1))); }
    }

    public double CooldownSeconds
    {
        get { return blueprint.BaseCooldownSeconds * Math.Pow(CooldownMultiplierPerLevel, level - 1); }
    }

    public string TargetingStrategyName
    {
        get { return targetingStrategy.Name; }
    }

    public ITargetingStrategy TargetingStrategy
    {
        get { return targetingStrategy; }
    }

    public void SetTargetingStrategy(ITargetingStrategy newStrategy)
    {
        if (newStrategy == null)
        {
            throw new ArgumentNullException(nameof(newStrategy));
        }

        if (SetProperty(ref targetingStrategy, newStrategy))
        {
            OnPropertyChanged(nameof(TargetingStrategyName));
        }
    }

    public void Upgrade()
    {
        if (!CanUpgrade)
        {
            throw new InvalidOperationException(
                string.Format("La tour '{0}' est à son niveau max ({1}).", Name, blueprint.MaximumLevel));
        }

        totalInvestedGold += UpgradeCost;
        Level = level + 1;
    }

    public void UpdateAttack(double deltaTime, IReadOnlyList<Enemy> enemies, Action<Projectile> spawnProjectile)
    {
        if (deltaTime < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime), "Le saut de temps ne peut pas être négatif");
        }

        if (enemies == null)
        {
            throw new ArgumentNullException(nameof(enemies));
        }

        if (spawnProjectile == null)
        {
            throw new ArgumentNullException(nameof(spawnProjectile));
        }

        if (remainingCooldown > 0.0)
        {
            remainingCooldown = Math.Max(0.0, remainingCooldown - deltaTime);
        }

        if (remainingCooldown > 0.0)
        {
            return;
        }

        Enemy? target = targetingStrategy.SelectTarget(worldPosition, Range, enemies);
        if (target == null)
        {
            return;
        }

        Projectile projectile = attackBehavior.CreateProjectile(worldPosition, target, Damage);
        spawnProjectile(projectile);
        remainingCooldown = CooldownSeconds;
    }
}