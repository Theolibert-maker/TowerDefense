using System;

namespace TowerDefense.Model.Entities;

public class EnemyBlueprint
{
    private readonly string id;
    private readonly string name;
    private readonly int maximumHealth;
    private readonly double baseSpeed;
    private readonly int goldReward;
    private readonly int scoreReward;
    private readonly int baseDamage;

    public EnemyBlueprint(
        string id,
        string name,
        int maximumHealth,
        double baseSpeed,
        int goldReward,
        int scoreReward,
        int baseDamage)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("L'identifiant d'un ennemi ne peut pas être vide", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Le nom d'un ennemi ne peut pas être vide", nameof(name));
        }

        if (maximumHealth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumHealth), "Les points de vie maximums doivent etre >0");
        }

        if (baseSpeed <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baseSpeed), "La vitesse de base doit etre > 0");
        }

        if (goldReward < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(goldReward), "La récompense en or ne peut pas etre < 0");
        }

        if (scoreReward < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(scoreReward), "La récompense en score ne peut pas etre <0");
        }

        if (baseDamage <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baseDamage), "Les dégâts infligés à la base doivent etre > 0");
        }

        this.id = id;
        this.name = name;
        this.maximumHealth = maximumHealth;
        this.baseSpeed = baseSpeed;
        this.goldReward = goldReward;
        this.scoreReward = scoreReward;
        this.baseDamage = baseDamage;
    }

    public string Id
    {
        get { return id; }
    }

    public string Name
    {
        get { return name; }
    }

    public int MaximumHealth
    {
        get { return maximumHealth; }
    }

    public double BaseSpeed
    {
        get { return baseSpeed; }
    }

    public int GoldReward
    {
        get { return goldReward; }
    }

    public int ScoreReward
    {
        get { return scoreReward; }
    }

    public int BaseDamage
    {
        get { return baseDamage; }
    }
}