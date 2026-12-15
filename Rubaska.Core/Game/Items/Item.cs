using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;
using Rubaska.Core.Rendering;

namespace Rubaska.Core.Items;

/// <summary>
/// An item equipped in the player's additional item slot. The slot holds one
/// item; equipping another replaces it (OnUnequipped/OnEquipped bracket the
/// swap). Active items are engaged through the item input (see
/// <see cref="IsActive"/>); passive items work while equipped.
/// </summary>
abstract class Item
{
    protected readonly ItemConfig config;

    /// <summary>Item type key from the config file name (e.g. "shield").</summary>
    public string Type { get; }

    public string Name => config.Name;

    public Color TintColor => config.TintColor;

    /// <summary>True when the item is engaged through the item input; false for passives that work while equipped.</summary>
    public bool IsActive => config.Active;

    /// <summary>True while an active item is currently engaged (e.g. the shield is raised); drives the HUD slot highlight.</summary>
    public virtual bool IsEngaged => false;

    /// <summary>Fraction of the item's cooldown still remaining (1 = just used, 0 = ready); drives the HUD overlay.</summary>
    public virtual float CooldownRatio => 0f;

    /// <summary>True while the engaged item takes over the attack input, suppressing active-weapon attacks.</summary>
    public virtual bool SuppressesWeaponAttack => false;

    protected Item(string type, ItemConfig config)
    {
        Type = type;
        this.config = config;
    }

    /// <summary>Called when the item enters the player's item slot.</summary>
    public virtual void OnEquipped(Player player)
    {
    }

    /// <summary>Called when the item leaves the item slot (replaced or consumed).</summary>
    public virtual void OnUnequipped(Player player)
    {
    }

    public virtual void Update(GameTime gameTime, ItemContext context)
    {
    }

    /// <summary>True when the item prevents damage coming from the given world position (e.g. a raised shield cone).</summary>
    public virtual bool BlocksDamageFrom(Vector2 sourcePosition) => false;

    /// <summary>Called when the player's health reaches 0; returns true when the item saves the player from death.</summary>
    public virtual bool TryPreventDeath(Player player) => false;

    /// <summary>Drawn on the ground below units.</summary>
    public virtual void DrawUnder(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, Texture2D circleTexture)
    {
    }

    /// <summary>Drawn above the ground.</summary>
    public virtual void DrawOver(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, Texture2D circleTexture)
    {
    }
}
