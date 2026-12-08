using TowerDefense.Model.Map;

namespace TowerDefense.Model.Persistence;

public interface IMapLoader
{
    GameMap LoadMap(string filePath);
}