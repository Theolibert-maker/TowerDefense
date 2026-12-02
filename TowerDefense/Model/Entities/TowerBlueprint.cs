using System;

namespace TowerDefense.Model.Entities;

public class TowerBlueprint
{
    private readonly string id;
    private readonly string name;
    private readonly int buildCost;
    private readonly double baseRange;
    private readonly int baseDamage;
    private readonly double baseCooldownSeconds;
    private readonly double projectileSpeed;
    private readonly int maximumLevel;
    private readonly int baseUpgradeCost;
    private readonly string defaultTargetingType;
    private readonly string effectType;

    public TowerBlueprint(
        string id,
        string name,
        int buildCost,
        double baseRange,
        int baseDamage,
        double baseCooldownSeconds,
        double projectileSpeed,
        int maximumLevel,
        int baseUpgradeCost,
        string defaultTargetingType,
        string effectType)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("L'id de la tour ne peut pas être vide", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("La tour doit avoir un nom", nameof(name));
        }

        if (buildCost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(buildCost), "Le coût de construction ne peut pas être négatif ou 0");
        }

        if (baseRange <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baseRange), "La portée de base doit être strictement positive");
        }

        if (baseDamage <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baseDamage), "Les dégâts de base doivent être suppérieur a 0");
        }

        if (baseCooldownSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baseCooldownSeconds), "Le temps de recharge doit être positif");
        }

        if (projectileSpeed <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(projectileSpeed), "La vitesse des projectiles doit être positive");
        }

        if (maximumLevel < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumLevel), "Le niveau maximum doit être supérieur ou égal à 1");
        }

        if (baseUpgradeCost < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baseUpgradeCost), "Le prix de l'amélioration de base ne peut pas être négatif");
        }

        if (string.IsNullOrWhiteSpace(defaultTargetingType))
        {
            throw new ArgumentException("La tour doit obligatoirement ciblé quelque chose", nameof(defaultTargetingType));
        }

        if (string.IsNullOrWhiteSpace(effectType))
        {
            throw new ArgumentException("Le type d'effet ne peut pas être vide", nameof(effectType));
        }

        this.id = id;
        this.name = name;
        this.buildCost = buildCost;
        this.baseRange = baseRange;
        this.baseDamage = baseDamage;
        this.baseCooldownSeconds = baseCooldownSeconds;
        this.projectileSpeed = projectileSpeed;
        this.maximumLevel = maximumLevel;
        this.baseUpgradeCost = baseUpgradeCost;
        this.defaultTargetingType = defaultTargetingType;
        this.effectType = effectType;
    }

    public string Id
    {
        get { return id; }
    }

    public string Name
    {
        get { return name; }
    }

    public int BuildCost
    {
        get { return buildCost; }
    }

    public double BaseRange
    {
        get { return baseRange; }
    }

    public int BaseDamage
    {
        get { return baseDamage; }
    }

    public double BaseCooldownSeconds
    {
        get { return baseCooldownSeconds; }
    }

    public double ProjectileSpeed
    {
        get { return projectileSpeed; }
    }

    public int MaximumLevel
    {
        get { return maximumLevel; }
    }

    public int BaseUpgradeCost
    {
        get { return baseUpgradeCost; }
    }

    public string DefaultTargetingType
    {
        get { return defaultTargetingType; }
    }

    public string EffectType
    {
        get { return effectType; }
    }
}