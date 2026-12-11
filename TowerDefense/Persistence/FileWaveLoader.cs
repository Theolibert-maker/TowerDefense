using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TowerDefense.Model.Persistence;
using TowerDefense.Model.Waves;

namespace TowerDefense.Persistence;

public class FileWaveLoader : IWaveLoader
{
    public IReadOnlyList<Wave> LoadWaves(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Le chemin du fichier des waves ne peut pas être vide.", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                string.Format("Le fichier de configuration des waves est introuvable : '{0}'", filePath),
                filePath);
        }

        List<Wave> waves = new List<Wave>();
        int currentWaveNumber = -1;
        List<WaveEntry> currentEntries = new List<WaveEntry>();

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
                    string directive = parts[0].Trim().ToUpperInvariant();

                    if (directive == "WAVE")
                    {
                        if (parts.Length != 2)
                        {
                            throw new FormatException(
                                string.Format("Ligne {0} invalide : 'WAVE;Numero' attendu", lineNumber));
                        }

                        if (currentWaveNumber > 0)
                        {
                            waves.Add(new Wave(currentWaveNumber, currentEntries));
                            currentEntries = new List<WaveEntry>();
                        }

                        currentWaveNumber = int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                    }
                    else if (directive == "SPAWN")
                    {
                        if (currentWaveNumber <= 0)
                        {
                            throw new FormatException(
                                string.Format("Ligne {0} : directive 'SPAWN' rencontrée avant toute directive 'WAVE'", lineNumber));
                        }

                        if (parts.Length != 4 && parts.Length != 5)
                        {
                            throw new FormatException(
                                string.Format("Ligne {0} invalide : 'SPAWN;EnemyId;Count;Interval;[InitialDelay]' attendu", lineNumber));
                        }

                        string enemyId = parts[1].Trim();
                        int count = int.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);
                        double intervalSeconds = double.Parse(parts[3].Trim(), CultureInfo.InvariantCulture);
                        double initialDelaySeconds = parts.Length == 5
                            ? double.Parse(parts[4].Trim(), CultureInfo.InvariantCulture)
                            : 0.0;

                        currentEntries.Add(new WaveEntry(enemyId, count, intervalSeconds, initialDelaySeconds));
                    }
                    else
                    {
                        throw new FormatException(
                            string.Format("Directive inconnue '{0}' à la ligne {1}", directive, lineNumber));
                    }
                }
            }

            if (currentWaveNumber > 0)
            {
                waves.Add(new Wave(currentWaveNumber, currentEntries));
            }
        }
        catch (Exception exception) when (exception is FormatException || exception is OverflowException || exception is ArgumentException)
        {
            throw new InvalidDataException(
                string.Format("Erreur de format dans le fichier des waves '{0}' : {1}", filePath, exception.Message),
                exception);
        }
        if (waves.Count == 0)
        {
            throw new InvalidDataException(
                string.Format("Aucune wave correcte n'a été trouvée dans '{0}'", filePath));
        }

        return waves;
    }
}