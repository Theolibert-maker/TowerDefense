using System.Collections.Generic;
using TowerDefense.Model.Waves;

namespace TowerDefense.Model.Persistence;

public interface IWaveLoader
{
    IReadOnlyList<Wave> LoadWaves(string filePath);
}