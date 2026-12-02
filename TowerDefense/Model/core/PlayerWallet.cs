using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TowerDefense.Model.Core;

public class PlayerWallet : ObservableObject
{
    private int gold;

    public PlayerWallet(int initialGold)
    {
        if (initialGold < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialGold), "Les golds ne peuvent pas etre < 0");
        }

        gold = initialGold;
    }

    public int Gold
    {
        get { return gold; }
        private set { SetProperty(ref gold, value); }
    }

    public bool CanAfford(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Le montant vérifié ne peut pas etre < O");
        }

        return gold >= amount;
    }

    public void Spend(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Le montant à dépenser ne peut pas etre <0");
        }

        if (!CanAfford(amount))
        {
            throw new InvalidOperationException(
                string.Format("Or insuffisant : disponible = {0}, requis = {1}", gold, amount));
        }

        Gold = gold - amount;
    }

    public void Earn(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Le montant gagné ne peut pas etre < 0.");
        }

        Gold = gold + amount;
    }
}