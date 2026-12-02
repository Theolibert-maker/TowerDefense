using TowerDefense.Model.Core;

namespace TowerDefense.Model.Entities;

public interface IMovable
{
    WorldPosition Position { get; }
    double Speed { get; }
    void Move(double deltaTime);
}