using System;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Model.Core;
using TowerDefense.Model.Map;

namespace TowerDefense.Model.Entities;

public class Enemy : ObservableObject, IMovable, IDamageable
{
    private readonly EnemyBlueprint blueprint;
    private readonly EnemyPath path;
    private int targetWaypointIndex;
    private WorldPosition position;
    private int currentHealth;
    private double distanceTraveled;
    private bool hasReachedEnd;

    private double currentSpeedMultiplier;
    private double remainingSlowDuration;

    private int poisonDamagePerSecond;
    private double remainingPoisonDuration;
    private double poisonDamageAccumulator;

    public Enemy(EnemyBlueprint blueprint, EnemyPath path)
    {
        if (blueprint == null)
        {
            throw new ArgumentNullException(nameof(blueprint));
        }

        if (path == null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        this.blueprint = blueprint;
        this.path = path;
        targetWaypointIndex = 1;
        position = path.StartPosition;
        currentHealth = blueprint.MaximumHealth;
        distanceTraveled = 0.0;
        hasReachedEnd = false;

        currentSpeedMultiplier = 1.0;
        remainingSlowDuration = 0.0;

        poisonDamagePerSecond = 0;
        remainingPoisonDuration = 0.0;
        poisonDamageAccumulator = 0.0;
    }

    public string Id
    {
        get { return blueprint.Id; }
    }

    public string Name
    {
        get { return blueprint.Name; }
    }

    public int MaximumHealth
    {
        get { return blueprint.MaximumHealth; }
    }

    public int CurrentHealth
    {
        get { return currentHealth; }
        private set
        {
            if (SetProperty(ref currentHealth, value))
            {
                OnPropertyChanged(nameof(IsAlive));
                OnPropertyChanged(nameof(HealthRatio));
            }
        }
    }

    public bool IsAlive
    {
        get { return currentHealth > 0; }
    }

    public double HealthRatio
    {
        get { return (double)currentHealth / blueprint.MaximumHealth; }
    }

    public WorldPosition Position
    {
        get { return position; }
        private set { SetProperty(ref position, value); }
    }

    public double Speed
    {
        get { return blueprint.BaseSpeed * currentSpeedMultiplier; }
    }

    public int GoldReward
    {
        get { return blueprint.GoldReward; }
    }

    public int ScoreReward
    {
        get { return blueprint.ScoreReward; }
    }

    public int BaseDamage
    {
        get { return blueprint.BaseDamage; }
    }

    public double DistanceTraveled
    {
        get { return distanceTraveled; }
    }

    public double PathProgress
    {
        get
        {
            if (path.TotalLength <= 0)
            {
                return 1.0;
            }

            return Math.Min(1.0, distanceTraveled / path.TotalLength);
        }
    }

    public bool HasReachedEnd
    {
        get { return hasReachedEnd; }
        private set { SetProperty(ref hasReachedEnd, value); }
    }

    public bool IsSlowed
    {
        get { return remainingSlowDuration > 0.0; }
    }

    public bool IsPoisoned
    {
        get { return remainingPoisonDuration > 0.0; }
    }

    public void TakeDamage(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Les dégâts infligés ne peuvent pas etre <0");
        }

        if (!IsAlive || amount == 0)
        {
            return;
        }

        CurrentHealth = Math.Max(0, currentHealth - amount);
    }

    public void ApplySlow(double speedMultiplier, double durationSeconds)
    {
        if (speedMultiplier <= 0.0 || speedMultiplier > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(speedMultiplier), "Le multiplicateur de vitesse doit etre compris dans ]0, 1]");
        }

        if (durationSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "La durée du ralentissement doit etre > 0");
        }

        bool wasSlowed = IsSlowed;
        currentSpeedMultiplier = Math.Min(currentSpeedMultiplier, speedMultiplier);
        remainingSlowDuration = Math.Max(remainingSlowDuration, durationSeconds);

        if (!wasSlowed)
        {
            OnPropertyChanged(nameof(IsSlowed));
        }

        OnPropertyChanged(nameof(Speed));
    }

    public void ApplyPoison(int damagePerSecond, double durationSeconds)
    {
        if (damagePerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damagePerSecond), "Les dégâts de poison par seconde doivent Etre > 0");
        }

        if (durationSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "La durée du poison doit etre > 0");
        }

        bool wasPoisoned = IsPoisoned;
        poisonDamagePerSecond = Math.Max(poisonDamagePerSecond, damagePerSecond);
        remainingPoisonDuration = Math.Max(remainingPoisonDuration, durationSeconds);

        if (!wasPoisoned)
        {
            OnPropertyChanged(nameof(IsPoisoned));
        }
    }

    public void Move(double deltaTime)
    {
        if (deltaTime < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime), "Le pas de temps ne peut pas etre < 0");
        }

        if (!IsAlive || HasReachedEnd || deltaTime == 0)
        {
            return;
        }

        UpdateStatusEffects(deltaTime);

        if (!IsAlive)
        {
            return;
        }

        double remainingDistance = Speed * deltaTime;

        while (remainingDistance > 0 && targetWaypointIndex < path.Waypoints.Count)
        {
            WorldPosition targetWaypoint = path.Waypoints[targetWaypointIndex];
            double segmentDistance = GeometryHelper.CalculateDistance(position, targetWaypoint);

            if (segmentDistance <= 1e-9)
            {
                Position = targetWaypoint;
                targetWaypointIndex++;
            }
            else if (remainingDistance >= segmentDistance)
            {
                Position = targetWaypoint;
                distanceTraveled += segmentDistance;
                remainingDistance -= segmentDistance;
                targetWaypointIndex++;
            }
            else
            {
                double ratio = remainingDistance / segmentDistance;
                double nextX = position.X + (targetWaypoint.X - position.X) * ratio;
                double nextY = position.Y + (targetWaypoint.Y - position.Y) * ratio;
                Position = new WorldPosition(nextX, nextY);
                distanceTraveled += remainingDistance;
                remainingDistance = 0;
            }
        }

        if (targetWaypointIndex >= path.Waypoints.Count)
        {
            HasReachedEnd = true;
        }
    }

    private void UpdateStatusEffects(double deltaTime)
    {
        if (remainingPoisonDuration > 0.0)
        {
            double activePoisonTime = Math.Min(deltaTime, remainingPoisonDuration);
            poisonDamageAccumulator += poisonDamagePerSecond * activePoisonTime;

            int integerDamage = (int)Math.Floor(poisonDamageAccumulator);
            if (integerDamage > 0)
            {
                poisonDamageAccumulator -= integerDamage;
                TakeDamage(integerDamage);
            }

            remainingPoisonDuration -= deltaTime;
            if (remainingPoisonDuration <= 0.0)
            {
                remainingPoisonDuration = 0.0;
                poisonDamagePerSecond = 0;
                poisonDamageAccumulator = 0.0;
                OnPropertyChanged(nameof(IsPoisoned));
            }
        }

        if (remainingSlowDuration > 0.0)
        {
            remainingSlowDuration -= deltaTime;
            if (remainingSlowDuration <= 0.0)
            {
                remainingSlowDuration = 0.0;
                currentSpeedMultiplier = 1.0;
                OnPropertyChanged(nameof(IsSlowed));
                OnPropertyChanged(nameof(Speed));
            }
        }
    }
}