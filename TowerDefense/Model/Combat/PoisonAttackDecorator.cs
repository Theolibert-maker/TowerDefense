using System;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Combat;

public class PoisonAttackDecorator : AttackBehaviorDecorator
{
    private readonly int damagePerSecond;
    private readonly double durationSeconds;

    public PoisonAttackDecorator(
        IAttackBehavior wrappedBehavior,
        int damagePerSecond,
        double durationSeconds)
        : base(wrappedBehavior)
    {
        if (damagePerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damagePerSecond), "Les dégâts de poison par seconde doivent être strictement positifs.");
        }

        if (durationSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "La durée du poison doit être strictement positive.");
        }

        this.damagePerSecond = damagePerSecond;
        this.durationSeconds = durationSeconds;
    }

    public override Projectile CreateProjectile(WorldPosition originPosition, Enemy target, int damage)
    {
        Projectile projectile = base.CreateProjectile(originPosition, target, damage);
        projectile.AddOnHitEffect(enemy => enemy.ApplyPoison(damagePerSecond, durationSeconds));
        return projectile;
    }
}