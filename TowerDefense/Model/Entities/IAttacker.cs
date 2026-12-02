using System;
using System.Collections.Generic;

namespace TowerDefense.Model.Entities;

public interface IAttacker
{
    double Range { get; }
    double CooldownSeconds { get; }
    void UpdateAttack(double deltaTime, IReadOnlyList<Enemy> enemies, Action<Projectile> spawnProjectile);
}