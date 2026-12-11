using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using TowerDefense.Model.Persistence;

namespace TowerDefense.Persistence;

public class FileHighScoreRepository : IHighScoreRepository
{
    private const int MaximumStoredEntries = 20;
    private readonly string filePath;

    public FileHighScoreRepository(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Le chemin du fichier des Best Scores ne peut pas être vide", nameof(filePath));
        }

        this.filePath = filePath;
    }

    public ImmutableList<HighScoreEntry> LoadTopScores(int maximumCount)
    {
        if (maximumCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumCount), "Le nombre maximum de scores doit être strictement positif");
        }

        List<HighScoreEntry> entries = ReadAllEntries();
        return entries
            .OrderByDescending(entry => entry.Score)
            .Take(maximumCount)
            .ToImmutableList();
    }

    public void SaveScore(HighScoreEntry entry)
    {
        if (entry == null)
        {
            throw new ArgumentNullException(nameof(entry));
        }

        string sanitizedName = entry.PlayerName.Replace(';', ' ').Trim();
        if (string.IsNullOrEmpty(sanitizedName))
        {
            sanitizedName = "Joueur";
        }

        HighScoreEntry sanitizedEntry = new HighScoreEntry(sanitizedName, entry.Score, entry.AchievedDate);

        List<HighScoreEntry> entries = ReadAllEntries();
        entries.Add(sanitizedEntry);

        List<HighScoreEntry> sortedEntries = entries
            .OrderByDescending(item => item.Score)
            .Take(MaximumStoredEntries)
            .ToList();

        WriteAllEntries(sortedEntries);
    }

    private List<HighScoreEntry> ReadAllEntries()
    {
        List<HighScoreEntry> entries = new List<HighScoreEntry>();
        if (!File.Exists(filePath))
        {
            return entries;
        }

        using (StreamReader reader = new StreamReader(filePath))
        {
            string? rawLine;
            while ((rawLine = reader.ReadLine()) != null)
            {
                string trimmedLine = rawLine.Trim();
                if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("//"))
                {
                    continue;
                }

                string[] parts = trimmedLine.Split(';');
                if (parts.Length != 3)
                {
                    continue;
                }

                if (int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int score) && score >= 0)
                {
                    string playerName = parts[0].Trim();
                    string achievedDate = parts[2].Trim();
                    if (!string.IsNullOrEmpty(playerName) && !string.IsNullOrEmpty(achievedDate))
                    {
                        entries.Add(new HighScoreEntry(playerName, score, achievedDate));
                    }
                }
            }
        }

        return entries;
    }

    private void WriteAllEntries(List<HighScoreEntry> entries)
    {
        string? directoryPath = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directoryPath))
        {
            Directory.CreateDirectory(directoryPath);
        }

        using (StreamWriter writer = new StreamWriter(filePath, append: false))
        {
            writer.WriteLine("// NomJoueur;Score;Date");
            for (int index = 0; index < entries.Count; index++)
            {
                HighScoreEntry entry = entries[index];
                writer.WriteLine(
                    string.Format(CultureInfo.InvariantCulture, "{0};{1};{2}", entry.PlayerName, entry.Score, entry.AchievedDate));
            }
        }
    }
}