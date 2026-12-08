using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using TowerDefense.Model.Combat;
using TowerDefense.Model.Core;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Strategies;

namespace TowerDefense.Model.Factories;

public class ConfigurableTowerFactory : ITowerFactory
{
    private const double DefaultSlowMultiplier = 0.5;
    private const double DefaultSlowDurationSeconds = 2.5;
    private const int DefaultPoisonDamagePerSecond = 8;
    private const double DefaultPoisonDurationSeconds = 3.0;

    private readonly Dictionary<string, TowerBlueprint> blueprintsById;
    private readonly ImmutableList<TowerBlueprint> availableBlueprints;

    public ConfigurableTowerFactory(IEnumerable<TowerBlueprint> blueprints)
    {
        if (blueprints == null)
        {
            throw new ArgumentNullException(nameof(blueprints));
        }

        blueprintsById = new Dictionary<string, TowerBlueprint>(StringComparer.OrdinalIgnoreCase);
        List<TowerBlueprint> orderedList = new List<TowerBlueprint>();

        foreach (TowerBlueprint blueprint in blueprints)
        {
            if (blueprint == null)
            {
                throw new ArgumentException("Une fiche de tour ne peut pas être null.", nameof(blueprints));
            }

            if (blueprintsById.ContainsKey(blueprint.Id))
            {
                throw new ArgumentException(
                    string.Format("Une tour a déjà cet identifiant : '{0}'.", blueprint.Id),
                    nameof(blueprints));
            }

            blueprintsById.Add(blueprint.Id, blueprint);
            orderedList.Add(blueprint);
        }

        if (orderedList.Count == 0)
        {
            throw new ArgumentException("Il doit exister au moins une tour", nameof(blueprints));
        }

        availableBlueprints = orderedList.ToImmutableList();
    }

    public IReadOnlyList<TowerBlueprint> AvailableBlueprints
    {
        get { return availableBlueprints; }
    }

    public bool ContainsBlueprint(string towerId)
    {
        if (string.IsNullOrWhiteSpace(towerId))
        {
            return false;
        }

        return blueprintsById.ContainsKey(towerId);
    }

    public TowerBlueprint GetBlueprint(string towerId)
    {
        if (string.IsNullOrWhiteSpace(towerId))
        {
            throw new ArgumentException("L'identifiant de tour ne peut pas être vide.", nameof(towerId));
        }

        if (!blueprintsById.TryGetValue(towerId, out TowerBlueprint? blueprint))
        {
            throw new KeyNotFoundException(
                string.Format("Type de tour inconnu : '{0}'.", towerId));
        }

        return blueprint;
    }

    public Tower CreateTower(string towerId, GridPosition position)
    {
        if (position == null)
        {
            throw new ArgumentNullException(nameof(position));
        }

        TowerBlueprint blueprint = GetBlueprint(towerId);
        ITargetingStrategy targetingStrategy = CreateTargetingStrategy(blueprint.DefaultTargetingType);
        IAttackBehavior attackBehavior = CreateAttackBehavior(blueprint);

        return new Tower(blueprint, position, targetingStrategy, attackBehavior);
    }

    public ITargetingStrategy CreateTargetingStrategy(string targetingType)
    {
        if (string.IsNullOrWhiteSpace(targetingType))
        {
            throw new ArgumentException("Le type de ciblage est requis", nameof(targetingType));
        }

        string normalized = targetingType.Trim();

        if (normalized.Equals("Nearest", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("Plus proche", StringComparison.OrdinalIgnoreCase))
        {
            return new NearestEnemyStrategy();
        }

        if (normalized.Equals("First", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("FirstOnPath", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("Premier sur le chemin", StringComparison.OrdinalIgnoreCase))
        {
            return new FirstOnPathStrategy();
        }

        if (normalized.Equals("LowestHealth", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("Moins de PV", StringComparison.OrdinalIgnoreCase))
        {
            return new LowestHealthStrategy();
        }

        throw new ArgumentException(
            string.Format("Stratégie de ciblage inconnue : '{0}'.", targetingType),
            nameof(targetingType));
    }

    private static IAttackBehavior CreateAttackBehavior(TowerBlueprint blueprint)
    {
        IAttackBehavior behavior = new DirectProjectileAttack(blueprint.ProjectileSpeed);
        string[] parts = blueprint.EffectType.Split(':', StringSplitOptions.RemoveEmptyEntries);
        string effectKind = parts[0].Trim();

        if (effectKind.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            return behavior;
        }

        if (effectKind.Equals("Slow", StringComparison.OrdinalIgnoreCase))
        {
            double multiplier = parts.Length > 1
                ? double.Parse(parts[1], CultureInfo.InvariantCulture)
                : DefaultSlowMultiplier;
            double duration = parts.Length > 2
                ? double.Parse(parts[2], CultureInfo.InvariantCulture)
                : DefaultSlowDurationSeconds;

            return new SlowingAttackDecorator(behavior, multiplier, duration);
        }

        if (effectKind.Equals("Poison", StringComparison.OrdinalIgnoreCase))
        {
            int damagePerSecond = parts.Length > 1
                ? int.Parse(parts[1], CultureInfo.InvariantCulture)
                : DefaultPoisonDamagePerSecond;
            double duration = parts.Length > 2
                ? double.Parse(parts[2], CultureInfo.InvariantCulture)
                : DefaultPoisonDurationSeconds;

            return new PoisonAttackDecorator(behavior, damagePerSecond, duration);
        }

        if (effectKind.Equals("SlowPoison", StringComparison.OrdinalIgnoreCase))
        {
            IAttackBehavior slowedBehavior = new SlowingAttackDecorator(
                behavior,
                DefaultSlowMultiplier,
                DefaultSlowDurationSeconds);
            return new PoisonAttackDecorator(
                slowedBehavior,
                DefaultPoisonDamagePerSecond,
                DefaultPoisonDurationSeconds);
        }

        throw new ArgumentException(
            string.Format("Type d'attaque inconnue : '{0}'", blueprint.EffectType));
    }
}