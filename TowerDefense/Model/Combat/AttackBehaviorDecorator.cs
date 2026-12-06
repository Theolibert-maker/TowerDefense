using System;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Combat;

public abstract class AttackBehaviorDecorator : IAttackBehavior
{
    private readonly IAttackBehavior wrappedBehavior;

    public AttackBehaviorDecorator(IAttackBehavior wrappedBehavior)
    {
        if (wrappedBehavior == null)
        {
            throw new ArgumentNullException(nameof(wrappedBehavior));
        }

        this.wrappedBehavior = wrappedBehavior;
    }

    public virtual Projectile CreateProjectile(WorldPosition originPosition, Enemy target, int damage)
    {
        return wrappedBehavior.CreateProjectile(originPosition, target, damage);
    }
}