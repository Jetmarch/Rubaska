using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core.Rendering.Models;

/// <summary>
/// A 3D character model that can be rendered into a pose for atlas baking.
/// Implementations: <see cref="ProceduralCharacterModel"/> (built-in placeholder)
/// and <see cref="AssetCharacterModel"/> (content-pipeline Model asset).
/// </summary>
interface ICharacterModel
{
    void DrawPose(GraphicsDevice device, Effect effect, Matrix viewProjection, string clip, float normalizedTime, float yawRadians);
}
