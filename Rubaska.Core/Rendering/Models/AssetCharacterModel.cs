using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core.Rendering.Models;

/// <summary>
/// Wraps a content-pipeline <see cref="Model"/> so authored 3D assets can be
/// dropped in via CharacterConfig.Model without changing the bake pipeline.
/// </summary>
class AssetCharacterModel : ICharacterModel
{
    private readonly Model _model;
    private readonly Vector3 _scale;
    private readonly Vector3 _offset;

    public AssetCharacterModel(Model model, float targetHeight = 58f)
    {
        _model = model;

        Vector3 min = new Vector3(float.MaxValue);
        Vector3 max = new Vector3(float.MinValue);
        foreach (ModelMesh mesh in model.Meshes)
        {
            BoundingSphere sphere = mesh.BoundingSphere;
            Vector3 extent = new Vector3(sphere.Radius);
            min = Vector3.Min(min, sphere.Center - extent);
            max = Vector3.Max(max, sphere.Center + extent);
        }

        float height = MathHelper.Max(0.001f, max.Y - min.Y);
        float scale = targetHeight / height;
        _scale = new Vector3(scale);
        _offset = new Vector3(-(min.X + max.X) * 0.5f, -min.Y, -(min.Z + max.Z) * 0.5f) * scale;
    }

    public void DrawPose(GraphicsDevice device, Effect effect, Matrix viewProjection, string clip, float normalizedTime, float yawRadians)
    {
        Matrix root = Matrix.CreateRotationY(yawRadians)
            * Matrix.CreateScale(_scale)
            * Matrix.CreateTranslation(_offset);

        Matrix[] bones = new Matrix[_model.Bones.Count];
        _model.CopyAbsoluteBoneTransformsTo(bones);

        foreach (ModelMesh mesh in _model.Meshes)
        {
            foreach (ModelMeshPart part in mesh.MeshParts)
            {
                if (part.Effect is BasicEffect basic)
                {
                    basic.World = bones[mesh.ParentBone.Index] * root;
                    basic.View = Matrix.Identity;
                    basic.Projection = viewProjection;
                }
            }
            mesh.Draw();
        }
    }
}
