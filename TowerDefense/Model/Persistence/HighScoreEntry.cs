using System;

namespace TowerDefense.Model.Persistence;

public class HighScoreEntry
{
    private readonly string playerName;
    private readonly int score;
    private readonly string achievedDate;

    public HighScoreEntry(string playerName, int score, string achievedDate)
    {
        if (string.IsNullOrWhiteSpace(playerName))
        {
            throw new ArgumentException("Le nom du joueur ne peut pas être vide", nameof(playerName));
        }

        if (score < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "Le score être moins que 0");
        }

        if (string.IsNullOrWhiteSpace(achievedDate))
        {
            throw new ArgumentException("La date du score ne peut pas être vide", nameof(achievedDate));
        }

        this.playerName = playerName.Trim();
        this.score = score;
        this.achievedDate = achievedDate.Trim();
    }

    public string PlayerName
    {
        get { return playerName; }
    }

    public int Score
    {
        get { return score; }
    }

    public string AchievedDate
    {
        get { return achievedDate; }
    }

    public override string ToString()
    {
        return string.Format("{0} - {1} pts ({2})", playerName, score, achievedDate);
    }
}