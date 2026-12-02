using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Model.Core;

namespace TowerDefense.Model.Entities;

public class Projectile : ObservableObject, IMovable
{
    private const double ImpactRadius = 0.15;

    private readonly Enemy target;
    private readonly double speed;
    private readonly int damage;
    private readonly List<Action<Enemy>> onHitEffects;
    private WorldPosition position;
    private bool hasHit;

    public Projectile(WorldPosition originPosition, Enemy target, double speed, int damage)
    {
        if (originPosition == null)
        {
            throw new ArgumentNullException(nameof(originPosition));
        }

        if (target == null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        if (speed <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(speed), "La vitesse du projectile doit être positive");
        }

        if (damage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damage), "Les dégâts du projectile ne peuvent pas être négatifs");
        }

        position = originPosition;
        this.target = target;
        this.speed = speed;
        this.damage = damage;
        onHitEffects = new List<Action<Enemy>>();
        hasHit = false;
    }

    public WorldPosition Position
    {
        get { return position; }
        private set { SetProperty(ref position, value); }
    }

    public Enemy Target
    {
        get { return target; }
    }

    public double Speed
    {
        get { return speed; }
    }

    public int Damage
    {
        get { return damage; }
    }

    public bool HasHit
    {
        get { return hasHit; }
        private set
        {
            if (SetProperty(ref hasHit, value))
            {
                OnPropertyChanged(nameof(IsActive));
            }
        }
    }

    public bool IsActive
    {
        get { return !hasHit && target.IsAlive && !target.HasReachedEnd; }
    }

    public void AddOnHitEffect(Action<Enemy> effect)
    {
        if (effect == null)
        {
            throw new ArgumentNullException(nameof(effect));
        }

        onHitEffects.Add(effect);
    }

    public void Move(double deltaTime)
    {
        if (deltaTime < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime), "Le saut de temps ne peut pas être négatif");
        }

        if (!IsActive || deltaTime == 0)
        {
            return;
        }

        double distanceToTarget = GeometryHelper.CalculateDistance(position, target.Position);
        double stepDistance = speed * deltaTime;

        if (stepDistance >= distanceToTarget || distanceToTarget <= ImpactRadius)
        {
            Position = target.Position;
            HasHit = true;
            ApplyImpact();
        }
        else
        {
            double ratio = stepDistance / distanceToTarget;
            double nextX = position.X + (target.Position.X - position.X) * ratio;
            double nextY = position.Y + (target.Position.Y - position.Y) * ratio;
            Position = new WorldPosition(nextX, nextY);
        }
    }

    private void ApplyImpact()
    {
        if (!target.IsAlive)
        {
            return;
        }

        target.TakeDamage(damage);

        if (target.IsAlive)
        {
            for (int index = 0; index < onHitEffects.Count; index++)
            {
                onHitEffects[index](target);
            }
        }
    }
}