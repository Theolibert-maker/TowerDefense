using System;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Combat;

public class SlowingAttackDecorator : AttackBehaviorDecorator
{
    private readonly double speedMultiplier;
    private readonly double durationSeconds;

    public SlowingAttackDecorator(
        IAttackBehavior wrappedBehavior,
        double speedMultiplier,
        double durationSeconds)
        : base(wrappedBehavior)
    {
        if (speedMultiplier <= 0.0 || speedMultiplier > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(speedMultiplier), "Le multiplicateur de vitesse doit être compris dans ]0, 1].");
        }

        if (durationSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "La durée du ralentissement doit être strictement positive.");
        }

        this.speedMultiplier = speedMultiplier;
        this.durationSeconds = durationSeconds;
    }

    public override Projectile CreateProjectile(WorldPosition originPosition, Enemy target, int damage)
    {
        Projectile projectile = base.CreateProjectile(originPosition, target, damage);
        projectile.AddOnHitEffect(enemy => enemy.ApplySlow(speedMultiplier, durationSeconds));
        return projectile;
    }
}