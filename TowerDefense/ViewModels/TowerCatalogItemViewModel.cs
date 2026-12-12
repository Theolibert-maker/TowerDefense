using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Model.Entities;

namespace TowerDefense.ViewModels;

public class TowerCatalogItemViewModel : ObservableObject
{
    private readonly TowerBlueprint blueprint;
    private bool isSelected;
    private bool canAfford;

    public TowerCatalogItemViewModel(TowerBlueprint blueprint, int availableGold)
    {
        if (blueprint == null)
        {
            throw new ArgumentNullException(nameof(blueprint));
        }

        this.blueprint = blueprint;
        isSelected = false;
        canAfford = availableGold >= blueprint.BuildCost;
    }

    public string Id
    {
        get { return blueprint.Id; }
    }

    public string Name
    {
        get { return blueprint.Name; }
    }

    public int BuildCost
    {
        get { return blueprint.BuildCost; }
    }

    public double BaseRange
    {
        get { return blueprint.BaseRange; }
    }

    public int BaseDamage
    {
        get { return blueprint.BaseDamage; }
    }

    public double BaseCooldownSeconds
    {
        get { return blueprint.BaseCooldownSeconds; }
    }

    public string AccentColorHex
    {
        get { return ResolveTowerColorHex(blueprint.Id); }
    }

    public string EffectLabel
    {
        get
        {
            if (blueprint.EffectType.StartsWith("Slow", StringComparison.OrdinalIgnoreCase))
            {
                return "Effet : Ralentissement";
            }

            if (blueprint.EffectType.StartsWith("Poison", StringComparison.OrdinalIgnoreCase))
            {
                return "Effet : Poison continu";
            }

            return "Effet : Dégâts directs";
        }
    }

    public string StatsSummary
    {
        get
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "Dégâts : {0} | Portée : {1:0.0} | Cadence : {2:0.0}s",
                blueprint.BaseDamage,
                blueprint.BaseRange,
                blueprint.BaseCooldownSeconds);
        }
    }

    public string CostLabel
    {
        get { return string.Format("{0} or", blueprint.BuildCost); }
    }

    public bool IsSelected
    {
        get { return isSelected; }
        set
        {
            if (SetProperty(ref isSelected, value))
            {
                OnPropertyChanged(nameof(CardBorderHex));
            }
        }
    }

    public bool CanAfford
    {
        get { return canAfford; }
        private set
        {
            if (SetProperty(ref canAfford, value))
            {
                OnPropertyChanged(nameof(CardOpacity));
            }
        }
    }

    public string CardBorderHex
    {
        get { return isSelected ? "#F59E0B" : "#334155"; }
    }

    public double CardOpacity
    {
        get { return canAfford ? 1.0 : 0.55; }
    }

    public void UpdateAffordability(int availableGold)
    {
        CanAfford = availableGold >= blueprint.BuildCost;
    }

    public static string ResolveTowerColorHex(string towerId)
    {
        string normalized = towerId.Trim().ToLowerInvariant();
        switch (normalized)
        {
            case "archer":
                return "#2563EB";
            case "frost":
                return "#06B6D4";
            case "poison":
                return "#16A34A";
            case "cannon":
                return "#DC2626";
            default:
                return "#7C3AED";
        }
    }
}