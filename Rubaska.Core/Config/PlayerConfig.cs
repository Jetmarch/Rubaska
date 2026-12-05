namespace Rubaska.Core.Config;

class PlayerConfig
{
    public float Speed { get; set; } = 320f;
    public float MaxHealth { get; set; } = 5f;
    public float MaxPowerUpTime { get; set; } = 6f;

    public void CopyFrom(PlayerConfig other)
    {
        Speed = other.Speed;
        MaxHealth = other.MaxHealth;
        MaxPowerUpTime = other.MaxPowerUpTime;
    }
}