using System;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Model.Entities;

namespace TowerDefense.ViewModels;

public class EnemyViewModel : ObservableObject
{
    private readonly Enemy enemy;
    private readonly double tileSizePixels;
    private readonly double diameterPixels;

    private double pixelX;
    private double pixelY;
    private double healthBarWidth;
    private string statusBadge;

    public EnemyViewModel(Enemy enemy, double tileSizePixels)
    {
        if (enemy == null)
        {
            throw new ArgumentNullException(nameof(enemy));
        }

        if (tileSizePixels <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tileSizePixels), "La taille d'une case en pixels doit être strictement positive.");
        }

        this.enemy = enemy;
        this.tileSizePixels = tileSizePixels;
        diameterPixels = ResolveEnemyDiameter(enemy.Id, tileSizePixels);
        statusBadge = string.Empty;

        SyncFromModel();
    }

    public Enemy Model
    {
        get { return enemy; }
    }

    public string Name
    {
        get { return enemy.Name; }
    }

    public double DiameterPixels
    {
        get { return diameterPixels; }
    }

    public double HealthBarMaxWidth
    {
        get { return Math.Max(26.0, diameterPixels + 6.0); }
    }

    public double PixelX
    {
        get { return pixelX; }
        private set { SetProperty(ref pixelX, value); }
    }

    public double PixelY
    {
        get { return pixelY; }
        private set { SetProperty(ref pixelY, value); }
    }

    public double HealthBarWidth
    {
        get { return healthBarWidth; }
        private set { SetProperty(ref healthBarWidth, value); }
    }

    public string StatusBadge
    {
        get { return statusBadge; }
        private set { SetProperty(ref statusBadge, value); }
    }

    public string FillColorHex
    {
        get
        {
            string normalized = enemy.Id.Trim().ToLowerInvariant();
            switch (normalized)
            {
                case "goblin":
                    return "#84CC16";
                case "soldat":
                    return "#F97316";
                case "ogre":
                    return "#A855F7";
                case "dragon":
                    return "#EF4444";
                default:
                    return "#E11D48";
            }
        }
    }

    public string ShortLabel
    {
        get { return enemy.Name.Length > 0 ? enemy.Name.Substring(0, 1).ToUpperInvariant() : "E"; }
    }

    public void SyncFromModel()
    {
        PixelX = enemy.Position.X * tileSizePixels - diameterPixels / 2.0;
        PixelY = enemy.Position.Y * tileSizePixels - diameterPixels / 2.0;
        HealthBarWidth = Math.Max(0.0, HealthBarMaxWidth * enemy.HealthRatio);

        if (enemy.IsSlowed && enemy.IsPoisoned)
        {
            StatusBadge = "GEL+PSN";
        }
        else if (enemy.IsSlowed)
        {
            StatusBadge = "GEL";
        }
        else if (enemy.IsPoisoned)
        {
            StatusBadge = "PSN";
        }
        else
        {
            StatusBadge = string.Empty;
        }
    }

    private static double ResolveEnemyDiameter(string enemyId, double tileSizePixels)
    {
        string normalized = enemyId.Trim().ToLowerInvariant();
        switch (normalized)
        {
            case "goblin":
                return tileSizePixels * 0.42;
            case "soldat":
                return tileSizePixels * 0.50;
            case "ogre":
                return tileSizePixels * 0.62;
            case "dragon":
                return tileSizePixels * 0.72;
            default:
                return tileSizePixels * 0.48;
        }
    }
}