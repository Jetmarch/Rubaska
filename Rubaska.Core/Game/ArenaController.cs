using System;
using Rubaska.Core.Config;

namespace Rubaska.Core;

class CameraShakeOnPlayerDamageController
{
    private readonly Camera2D camera;

    public event EventHandler PlayerDied;

    public CameraShakeOnPlayerDamageController(Player player, Camera2D camera)
    {
        this.camera = camera;

        player.Damaged += OnPlayerDamaged;
        player.Died += OnPlayerDied;
    }

    private void OnPlayerDamaged(object sender, EventArgs e)
    {
        camera.Shake(CameraConstants.DamageShakeIntensity);
    }

    private void OnPlayerDied(object sender, EventArgs e)
    {
        PlayerDied?.Invoke(this, EventArgs.Empty);
    }
}
