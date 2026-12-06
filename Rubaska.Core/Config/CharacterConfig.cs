namespace Rubaska.Core.Config;

/// <summary>
/// Balance data for a single playable character, loaded from
/// Config/characters/&lt;type&gt;.json. Speed and max health override the global
/// defaults from player.json only when specified; the stat modifiers become
/// the player's starting <see cref="PlayerStats"/> values.
/// </summary>
class CharacterConfig
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>
    /// Content-relative path to the sprite set folder containing Idle/Run/Die
    /// textures (e.g. "Sprites/Player"). When null or missing, the default
    /// player sprite set is used.
    /// </summary>
    public string SpriteSet { get; set; }

    /// <summary>
    /// Weapon type key (a file from Config/weapons/) granted at run start.
    /// When null, the arena default weapon is used.
    /// </summary>
    public string StartingWeapon { get; set; }

    public float? Speed { get; set; }
    public float? MaxHealth { get; set; }

    public PlayerStats Stats { get; set; } = new PlayerStats();

    public void CopyFrom(CharacterConfig other)
    {
        Name = other.Name;
        Description = other.Description;
        SpriteSet = other.SpriteSet;
        StartingWeapon = other.StartingWeapon;
        Speed = other.Speed;
        MaxHealth = other.MaxHealth;
        Stats.CopyFrom(other.Stats);
    }
}
