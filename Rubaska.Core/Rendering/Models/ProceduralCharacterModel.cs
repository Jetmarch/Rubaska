using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core.Rendering.Models;

/// <summary>
/// Lightweight placeholder gunslinger assembled from lit primitives (coat,
/// boots, hat, arms) with procedural Idle/Run/Die poses. Faces -Z at zero yaw,
/// matching the bake camera convention. Replaceable via CharacterConfig.Model.
/// </summary>
class ProceduralCharacterModel : ICharacterModel
{
    private readonly VertexBuffer _boxBuffer;
    private readonly IndexBuffer _boxIndex;
    private readonly int _boxPrimitives;

    private readonly VertexBuffer _sphereBuffer;
    private readonly IndexBuffer _sphereIndex;
    private readonly int _spherePrimitives;

    private readonly VertexBuffer _cylinderBuffer;
    private readonly IndexBuffer _cylinderIndex;
    private readonly int _cylinderPrimitives;

    private readonly Texture2D _whiteTexture;

    private static readonly Vector4 CoatColor = new Vector4(0.29f, 0.20f, 0.14f, 1f);
    private static readonly Vector4 VestColor = new Vector4(0.42f, 0.29f, 0.17f, 1f);
    private static readonly Vector4 PantsColor = new Vector4(0.62f, 0.52f, 0.36f, 1f);
    private static readonly Vector4 BootColor = new Vector4(0.20f, 0.14f, 0.10f, 1f);
    private static readonly Vector4 SkinColor = new Vector4(0.85f, 0.65f, 0.49f, 1f);
    private static readonly Vector4 HatColor = new Vector4(0.23f, 0.16f, 0.11f, 1f);
    private static readonly Vector4 BeltColor = new Vector4(0.15f, 0.10f, 0.07f, 1f);

    public ProceduralCharacterModel(GraphicsDevice device)
    {
        _whiteTexture = new Texture2D(device, 1, 1);
        _whiteTexture.SetData(new[] { Color.White });

        MeshBuilder box = new MeshBuilder();
        box.AddBox(Vector3.Zero, Vector3.One);
        box.Upload(device, out _boxBuffer, out _boxIndex);
        _boxPrimitives = box.VertexCount / 4 * 2;

        MeshBuilder sphere = new MeshBuilder();
        sphere.AddSphere(Vector3.Zero, 1f, 12, 8);
        sphere.Upload(device, out _sphereBuffer, out _sphereIndex);
        _spherePrimitives = sphere.VertexCount / 4 * 2;

        MeshBuilder cylinder = new MeshBuilder();
        cylinder.AddCylinder(new Vector3(0f, -0.5f, 0f), 1f, 1f, 14);
        cylinder.Upload(device, out _cylinderBuffer, out _cylinderIndex);
        _cylinderPrimitives = cylinder.VertexCount / 4 * 2;
    }

    public void DrawPose(GraphicsDevice device, Effect effect, Matrix viewProjection, string clip, float t, float yawRadians)
    {
        float cycle = t * MathHelper.TwoPi;
        float bob = 0f;
        float lean = 0f;
        float legSwing = 0f;
        float armSwing = 0f;
        float fallAngle = 0f;
        float sink = 0f;

        if (clip == "Run")
        {
            bob = MathF.Abs(MathF.Sin(cycle)) * 1.8f;
            lean = 0.14f;
            legSwing = MathF.Sin(cycle) * 0.62f;
            armSwing = MathF.Sin(cycle) * 0.5f;
        }
        else if (clip == "Die")
        {
            float eased = t * t;
            fallAngle = -eased * 1.45f;
            sink = -eased * 2f;
            armSwing = -eased * 0.9f;
        }
        else
        {
            bob = MathF.Sin(cycle) * 0.6f;
            armSwing = MathF.Sin(cycle) * 0.05f;
        }

        Matrix root = Matrix.CreateRotationX(lean + fallAngle)
            * Matrix.CreateRotationY(yawRadians)
            * Matrix.CreateTranslation(0f, bob + sink, 0f);

        effect.Parameters["SceneTexture"]?.SetValue(_whiteTexture);

        DrawPart(device, effect, viewProjection, root, _boxBuffer, _boxIndex, _boxPrimitives,
            new Vector3(0f, 31f, 0f), new Vector3(15f, 22f, 10f), CoatColor);

        DrawPart(device, effect, viewProjection, root, _boxBuffer, _boxIndex, _boxPrimitives,
            new Vector3(0f, 33f, -3.5f), new Vector3(10f, 14f, 4f), VestColor);

        DrawPart(device, effect, viewProjection, root, _boxBuffer, _boxIndex, _boxPrimitives,
            new Vector3(0f, 21f, 0f), new Vector3(16f, 3.5f, 11f), BeltColor);

        DrawPart(device, effect, viewProjection, root, _sphereBuffer, _sphereIndex, _spherePrimitives,
            new Vector3(0f, 46f, -1f), new Vector3(11f, 12f, 11f), SkinColor);

        DrawPart(device, effect, viewProjection, root, _cylinderBuffer, _cylinderIndex, _cylinderPrimitives,
            new Vector3(0f, 50.5f, -1f), new Vector3(19f, 1.8f, 19f), HatColor);

        DrawPart(device, effect, viewProjection, root, _cylinderBuffer, _cylinderIndex, _cylinderPrimitives,
            new Vector3(0f, 54f, -1f), new Vector3(12f, 6f, 12f), HatColor);

        DrawLimb(device, effect, viewProjection, root, new Vector3(-4.5f, 20f, 0f), legSwing, 18f, new Vector3(5.5f, 18f, 6.5f), PantsColor, BootColor);
        DrawLimb(device, effect, viewProjection, root, new Vector3(4.5f, 20f, 0f), -legSwing, 18f, new Vector3(5.5f, 18f, 6.5f), PantsColor, BootColor);

        DrawLimb(device, effect, viewProjection, root, new Vector3(-10f, 39f, 0f), -armSwing, 17f, new Vector3(4.5f, 17f, 5f), CoatColor, SkinColor);
        DrawLimb(device, effect, viewProjection, root, new Vector3(10f, 39f, 0f), armSwing, 17f, new Vector3(4.5f, 17f, 5f), CoatColor, SkinColor);
    }

    private void DrawLimb(GraphicsDevice device, Effect effect, Matrix viewProjection, Matrix root,
        Vector3 joint, float swing, float length, Vector3 thickness, Vector4 upperColor, Vector4 tipColor)
    {
        Matrix limbLocal = Matrix.CreateRotationX(swing) * Matrix.CreateTranslation(joint);
        Vector3 center = new Vector3(0f, -length * 0.5f, 0f);
        DrawPart(device, effect, viewProjection, limbLocal * root, _boxBuffer, _boxIndex, _boxPrimitives,
            center, thickness, upperColor);

        Vector3 tipCenter = new Vector3(0f, -length + 2f, -1f);
        Vector3 tipSize = new Vector3(thickness.X + 0.6f, 4.5f, thickness.Z + 1.5f);
        DrawPart(device, effect, viewProjection, limbLocal * root, _boxBuffer, _boxIndex, _boxPrimitives,
            tipCenter, tipSize, tipColor);
    }

    private static void DrawPart(GraphicsDevice device, Effect effect, Matrix viewProjection, Matrix root,
        VertexBuffer buffer, IndexBuffer index, int primitives, Vector3 localCenter, Vector3 size, Vector4 color)
    {
        Matrix world = Matrix.CreateScale(size) * Matrix.CreateTranslation(localCenter) * root;
        effect.Parameters["World"]?.SetValue(world);
        effect.Parameters["WorldViewProj"]?.SetValue(world * viewProjection);
        effect.Parameters["DiffuseTint"]?.SetValue(color);

        device.SetVertexBuffer(buffer);
        device.Indices = index;
        foreach (EffectPass pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, primitives);
        }
    }
}
