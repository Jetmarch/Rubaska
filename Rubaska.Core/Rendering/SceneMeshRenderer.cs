using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core.Rendering;

/// <summary>
/// Renders the opaque 3D geometry of the arena: textured ground plane, world
/// border walls and static box obstacles. Writes scene depth so billboards
/// behind obstacles or walls are occluded per pixel.
/// </summary>
class SceneMeshRenderer
{
    private GraphicsDevice _device;
    private Effect _effect;
    private VertexBuffer _groundBuffer;
    private IndexBuffer _groundIndex;
    private int _groundPrimitives;
    private Vector2 _groundSize;

    private VertexBuffer _boxBuffer;
    private IndexBuffer _boxIndex;
    private int _boxPrimitives;

    private Texture2D _floorTexture;
    private Texture2D _stoneTexture;
    private Matrix _viewProjection;

    public void LoadContent(GraphicsDevice device, Effect effect)
    {
        _device = device;
        _effect = effect;
        _floorTexture = TextureFactory.CreateFloorTexture(device, 64, 16);
        _stoneTexture = TextureFactory.CreateStoneTexture(device, 64);

        MeshBuilder box = new MeshBuilder();
        box.AddBox(Vector3.Zero, Vector3.One);
        box.Upload(device, out _boxBuffer, out _boxIndex);
        _boxPrimitives = box.VertexCount / 4 * 2;
    }

    public void SetWorldSize(float width, float height)
    {
        if (_groundSize.X == width && _groundSize.Y == height && _groundBuffer != null)
            return;

        _groundBuffer?.Dispose();
        _groundIndex?.Dispose();

        MeshBuilder ground = new MeshBuilder();
        ground.AddGroundPlane(width, height, width / 128f, height / 128f);
        ground.Upload(_device, out _groundBuffer, out _groundIndex);
        _groundPrimitives = ground.VertexCount / 4 * 2;
        _groundSize = new Vector2(width, height);
    }

    public void Draw(ArenaCamera camera, ArenaLighting lighting, IReadOnlyList<Obstacle> obstacles)
    {
        if (_groundBuffer == null)
            return;

        _device.DepthStencilState = DepthStencilState.Default;
        _device.BlendState = BlendState.Opaque;
        _device.RasterizerState = RasterizerState.CullNone;

        _viewProjection = camera.ViewProjection;
        _effect.CurrentTechnique = _effect.Techniques["LitMesh"];
        _effect.Parameters["WorldViewProj"]?.SetValue(_viewProjection);
        _effect.Parameters["CameraPosition"]?.SetValue(camera.EyePosition);
        lighting.Apply(_effect);

        _effect.Parameters["World"]?.SetValue(Matrix.Identity);
        _effect.Parameters["DiffuseTint"]?.SetValue(Vector4.One);
        _effect.Parameters["SceneTexture"]?.SetValue(_floorTexture);
        DrawMesh(_groundBuffer, _groundIndex, _groundPrimitives);

        _effect.Parameters["SceneTexture"]?.SetValue(_stoneTexture);
        DrawBorder();
        DrawObstacles(obstacles);

        _effect.Parameters["DiffuseTint"]?.SetValue(Vector4.One);
    }

    private void DrawBorder()
    {
        float w = _groundSize.X;
        float h = _groundSize.Y;
        const float thickness = 16f;
        const float wallHeight = 20f;

        DrawBox(new Vector3(w * 0.5f, wallHeight * 0.5f, -thickness * 0.5f), new Vector3(w + thickness * 2f, wallHeight, thickness), new Color(70, 64, 60));
        DrawBox(new Vector3(w * 0.5f, wallHeight * 0.5f, h + thickness * 0.5f), new Vector3(w + thickness * 2f, wallHeight, thickness), new Color(70, 64, 60));
        DrawBox(new Vector3(-thickness * 0.5f, wallHeight * 0.5f, h * 0.5f), new Vector3(thickness, wallHeight, h), new Color(70, 64, 60));
        DrawBox(new Vector3(w + thickness * 0.5f, wallHeight * 0.5f, h * 0.5f), new Vector3(thickness, wallHeight, h), new Color(70, 64, 60));
    }

    private void DrawObstacles(IReadOnlyList<Obstacle> obstacles)
    {
        if (obstacles == null)
            return;

        for (int i = 0; i < obstacles.Count; i++)
        {
            Obstacle obstacle = obstacles[i];
            DrawBox(obstacle.Center3D, new Vector3(obstacle.Bounds.Width, obstacle.Height, obstacle.Bounds.Height), obstacle.Color);
        }
    }

    private void DrawBox(Vector3 center, Vector3 size, Color tint)
    {
        Matrix world = Matrix.CreateScale(size) * Matrix.CreateTranslation(center);
        _effect.Parameters["World"]?.SetValue(world);
        _effect.Parameters["WorldViewProj"]?.SetValue(world * _viewProjection);
        _effect.Parameters["DiffuseTint"]?.SetValue(new Vector4(tint.R / 255f, tint.G / 255f, tint.B / 255f, 1f));
        DrawMesh(_boxBuffer, _boxIndex, _boxPrimitives);
    }

    private void DrawMesh(VertexBuffer vertexBuffer, IndexBuffer indexBuffer, int primitiveCount)
    {
        _device.SetVertexBuffer(vertexBuffer);
        _device.Indices = indexBuffer;
        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, primitiveCount);
        }
    }
}
