using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;

namespace TowerDefense.Model.Combat;

public interface IAttackBehavior
{
    Projectile CreateProjectile(WorldPosition originPosition, Enemy target, int damage);
}