namespace TowerDefense.Model.Entities;

public interface IDamageable
{
    int MaximumHealth { get; }
    int CurrentHealth { get; }
    bool IsAlive { get; }
    void TakeDamage(int amount);
}