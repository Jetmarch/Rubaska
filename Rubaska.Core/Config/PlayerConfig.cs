namespace Rubaska.Core.Config;

class PlayerConfig
{
    public float Speed { get; set; } = 320f;
    public float MaxHealth { get; set; } = 5f;
    public float MaxPowerUpTime { get; set; } = 6f;
    public float Mass { get; set; } = 10f;
    public DashConfig Dash { get; set; } = new DashConfig();
    public CollisionConfig Collision { get; set; } = new CollisionConfig();
    public TimeSlowdownConfig DamageTimeSlowdown { get; set; } = new TimeSlowdownConfig();

    public void CopyFrom(PlayerConfig other)
    {
        Speed = other.Speed;
        MaxHealth = other.MaxHealth;
        MaxPowerUpTime = other.MaxPowerUpTime;
        Mass = other.Mass;
        Dash.CopyFrom(other.Dash);
        Collision.CopyFrom(other.Collision);
        DamageTimeSlowdown.CopyFrom(other.DamageTimeSlowdown);
    }
}