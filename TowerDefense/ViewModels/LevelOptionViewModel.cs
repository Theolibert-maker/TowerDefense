using System;

namespace TowerDefense.ViewModels;

public class LevelOptionViewModel
{
    private readonly string id;
    private readonly string displayName;
    private readonly string mapFilePath;
    private readonly string wavesFilePath;

    public LevelOptionViewModel(string id, string displayName, string mapFilePath, string wavesFilePath)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("L'identifiant du niveau ne peut pas être vide.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Le nom d'affichage du niveau ne peut pas être vide.", nameof(displayName));
        }

        if (string.IsNullOrWhiteSpace(mapFilePath))
        {
            throw new ArgumentException("Le chemin de la carte ne peut pas être vide.", nameof(mapFilePath));
        }

        if (string.IsNullOrWhiteSpace(wavesFilePath))
        {
            throw new ArgumentException("Le chemin des vagues ne peut pas être vide.", nameof(wavesFilePath));
        }

        this.id = id;
        this.displayName = displayName;
        this.mapFilePath = mapFilePath;
        this.wavesFilePath = wavesFilePath;
    }

    public string Id
    {
        get { return id; }
    }

    public string DisplayName
    {
        get { return displayName; }
    }

    public string MapFilePath
    {
        get { return mapFilePath; }
    }

    public string WavesFilePath
    {
        get { return wavesFilePath; }
    }

    public override string ToString()
    {
        return displayName;
    }
}