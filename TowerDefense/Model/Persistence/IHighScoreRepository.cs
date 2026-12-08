using System.Collections.Immutable;

namespace TowerDefense.Model.Persistence;

public interface IHighScoreRepository
{
    ImmutableList<HighScoreEntry> LoadTopScores(int maximumCount);
    void SaveScore(HighScoreEntry entry);
}