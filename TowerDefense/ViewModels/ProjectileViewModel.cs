using System;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Model.Entities;

namespace TowerDefense.ViewModels;

public class ProjectileViewModel : ObservableObject
{
    private const double ProjectileDiameter = 10.0;

    private readonly Projectile projectile;
    private readonly double tileSizePixels;
    private double pixelX;
    private double pixelY;

    public ProjectileViewModel(Projectile projectile, double tileSizePixels)
    {
        if (projectile == null)
        {
            throw new ArgumentNullException(nameof(projectile));
        }

        if (tileSizePixels <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tileSizePixels), "La taille d'une case en pixels doit être strictement positive.");
        }

        this.projectile = projectile;
        this.tileSizePixels = tileSizePixels;
        SyncFromModel();
    }

    public Projectile Model
    {
        get { return projectile; }
    }

    public double Diameter
    {
        get { return ProjectileDiameter; }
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

    public void SyncFromModel()
    {
        PixelX = projectile.Position.X * tileSizePixels - ProjectileDiameter / 2.0;
        PixelY = projectile.Position.Y * tileSizePixels - ProjectileDiameter / 2.0;
    }
}