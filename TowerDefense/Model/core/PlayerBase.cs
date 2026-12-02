using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TowerDefense.Model.Core;

public class PlayerBase : ObservableObject
{
    private readonly int maximumHealth;
    private int currentHealth;

    public PlayerBase(int maximumHealth)
    {
        if (maximumHealth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumHealth), "Les points de vie maximums de la base doivent être strictement positifs.");
        }

        this.maximumHealth = maximumHealth;
        currentHealth = maximumHealth;
    }

    public int MaximumHealth
    {
        get { return maximumHealth; }
    }

    public int CurrentHealth
    {
        get { return currentHealth; }
        private set
        {
            if (SetProperty(ref currentHealth, value))
            {
                OnPropertyChanged(nameof(IsDestroyed));
                OnPropertyChanged(nameof(HealthRatio));
            }
        }
    }

    public bool IsDestroyed
    {
        get { return currentHealth <= 0; }
    }

    public double HealthRatio
    {
        get { return (double)currentHealth / maximumHealth; }
    }

    public void TakeDamage(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Les dégâts infligés à la base ne peuvent pas etre <0");
        }

        if (IsDestroyed || amount == 0)
        {
            return;
        }

        CurrentHealth = Math.Max(0, currentHealth - amount);
    }
}