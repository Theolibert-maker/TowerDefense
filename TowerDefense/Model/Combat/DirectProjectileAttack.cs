using System;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Combat;

public class DirectProjectileAttack : IAttackBehavior
{
    private readonly double projectileSpeed;

    public DirectProjectileAttack(double projectileSpeed)
    {
        if (projectileSpeed <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(projectileSpeed), "La vitesse des projectiles doit être strictement positive.");
        }

        this.projectileSpeed = projectileSpeed;
    }

    public Projectile CreateProjectile(WorldPosition originPosition, Enemy target, int damage)
    {
        return new Projectile(originPosition, target, projectileSpeed, damage);
    }
}