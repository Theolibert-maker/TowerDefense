using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TowerDefense.Model.Entities;
using TowerDefense.Model.Persistence;

namespace TowerDefense.Persistence;

public class FileBlueprintLoader : IBlueprintLoader
{
    public IReadOnlyList<EnemyBlueprint> LoadEnemyBlueprints(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Le chemin du fichier des ennemis ne peut pas etre vide", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                string.Format("Le fichier de configuration des ennemis est introuvable : '{0}'", filePath),
                filePath);
        }

        List<EnemyBlueprint> blueprints = new List<EnemyBlueprint>();

        try
        {
            using (StreamReader reader = new StreamReader(filePath))
            {
                int lineNumber = 0;
                string? rawLine;
                while ((rawLine = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    string trimmedLine = rawLine.Trim();
                    if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("//"))
                    {
                        continue;
                    }

                    string[] parts = trimmedLine.Split(';');
                    if (parts.Length != 7)
                    {
                        throw new FormatException(
                            string.Format("Ligne {0} invalide dans '{1}' : 7 colonnes sont attendues (Id;Nom;PV;Vitesse;Or;Score;DegatsBase)", lineNumber, filePath));
                    }

                    string id = parts[0].Trim();
                    string name = parts[1].Trim();
                    int maximumHealth = int.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);
                    double baseSpeed = double.Parse(parts[3].Trim(), CultureInfo.InvariantCulture);
                    int goldReward = int.Parse(parts[4].Trim(), CultureInfo.InvariantCulture);
                    int scoreReward = int.Parse(parts[5].Trim(), CultureInfo.InvariantCulture);
                    int baseDamage = int.Parse(parts[6].Trim(), CultureInfo.InvariantCulture);

                    blueprints.Add(new EnemyBlueprint(
                        id,
                        name,
                        maximumHealth,
                        baseSpeed,
                        goldReward,
                        scoreReward,
                        baseDamage));
                }
            }
        }
        catch (Exception exception) when (exception is FormatException || exception is OverflowException || exception is ArgumentException)
        {
            throw new InvalidDataException(
                string.Format("Erreur de format lors de la lecture des ennemis dans '{0}' : {1}", filePath, exception.Message),
                exception);
        }

        if (blueprints.Count == 0)
        {
            throw new InvalidDataException(
                string.Format("Aucun type d'ennemi comme celui ci n'a été trouvé dans '{0}'", filePath));
        }

        return blueprints;
    }

    public IReadOnlyList<TowerBlueprint> LoadTowerBlueprints(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Le chemin du fichier des tours ne peut pas etre vide", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                string.Format("Le fichier de configuration des tours est introuvable : '{0}'", filePath),
                filePath);
        }

        List<TowerBlueprint> blueprints = new List<TowerBlueprint>();

        try
        {
            using (StreamReader reader = new StreamReader(filePath))
            {
                int lineNumber = 0;
                string? rawLine;
                while ((rawLine = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    string trimmedLine = rawLine.Trim();
                    if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("//"))
                    {
                        continue;
                    }

                    string[] parts = trimmedLine.Split(';');
                    if (parts.Length != 11)
                    {
                        throw new FormatException(
                            string.Format("Ligne {0} invalide dans '{1}' : 11 colonnes sont attendues.", lineNumber, filePath));
                    }

                    string id = parts[0].Trim();
                    string name = parts[1].Trim();
                    int buildCost = int.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);
                    double baseRange = double.Parse(parts[3].Trim(), CultureInfo.InvariantCulture);
                    int baseDamage = int.Parse(parts[4].Trim(), CultureInfo.InvariantCulture);
                    double baseCooldownSeconds = double.Parse(parts[5].Trim(), CultureInfo.InvariantCulture);
                    double projectileSpeed = double.Parse(parts[6].Trim(), CultureInfo.InvariantCulture);
                    int maximumLevel = int.Parse(parts[7].Trim(), CultureInfo.InvariantCulture);
                    int baseUpgradeCost = int.Parse(parts[8].Trim(), CultureInfo.InvariantCulture);
                    string defaultTargetingType = parts[9].Trim();
                    string effectType = parts[10].Trim();

                    blueprints.Add(new TowerBlueprint(
                        id,
                        name,
                        buildCost,
                        baseRange,
                        baseDamage,
                        baseCooldownSeconds,
                        projectileSpeed,
                        maximumLevel,
                        baseUpgradeCost,
                        defaultTargetingType,
                        effectType));
                }
            }
        }
        catch (Exception exception) when (exception is FormatException || exception is OverflowException || exception is ArgumentException)
        {
            throw new InvalidDataException(
                string.Format("Erreur de format lors de la lecture des tours dans '{0}' : {1}", filePath, exception.Message),
                exception);
        }

        if (blueprints.Count == 0)
        {
            throw new InvalidDataException(
                string.Format("Aucune type de tour correcte n'a été trouvé dans '{0}'.", filePath));
        }

        return blueprints;
    }
}