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
    /// Optional 3D model key baked into billboards ("procedural" or null builds
    /// the built-in procedural model; a content path selects a 3D model asset).
    /// </summary>
    public string Model { get; set; }

    /// <summary>
    /// Passive weapon type key (a file from Config/weapons/) granted at run start.
    /// When null or empty, the character starts without a passive weapon.
    /// </summary>
    public string StartingPassiveWeapon { get; set; }

    /// <summary>
    /// Active weapon type key (a file from Config/weapons/ with "active": true)
    /// equipped in the manual weapon slot at run start.
    /// </summary>
    public string StartingActiveWeapon { get; set; }

    /// <summary>
    /// Item type key (a file from Config/items/) equipped in the additional item
    /// slot at run start. When null or empty, the character starts without an item.
    /// </summary>
    public string StartingItem { get; set; }

    public float? Speed { get; set; }
    public float? MaxHealth { get; set; }

    /// <summary>Optional per-character override for the base body mass from player.json.</summary>
    public float? Mass { get; set; }

    /// <summary>
    /// Optional per-character overrides for the built-in dash ability.
    /// Unspecified fields fall back to player.json ("dash" section).
    /// </summary>
    public DashConfigOverride Dash { get; set; }

    public PlayerStats Stats { get; set; } = new PlayerStats();

    public void CopyFrom(CharacterConfig other)
    {
        Name = other.Name;
        Description = other.Description;
        SpriteSet = other.SpriteSet;
        Model = other.Model;
        StartingPassiveWeapon = other.StartingPassiveWeapon;
        StartingActiveWeapon = other.StartingActiveWeapon;
        StartingItem = other.StartingItem;
        Speed = other.Speed;
        MaxHealth = other.MaxHealth;
        Mass = other.Mass;
        if (other.Dash != null)
        {
            Dash ??= new DashConfigOverride();
            Dash.CopyFrom(other.Dash);
        }
        else
        {
            Dash = null;
        }
        Stats.CopyFrom(other.Stats);
    }
}
