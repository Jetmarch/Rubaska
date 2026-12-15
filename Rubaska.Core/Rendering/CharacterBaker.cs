using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;
using Rubaska.Core.Rendering.Models;

namespace Rubaska.Core.Rendering;

/// <summary>
/// Renders a 3D character model under the arena's orthographic pitch into a
/// sprite atlas (directions x animation frames) once at load/reload time.
/// </summary>
static class CharacterBaker
{
    public static BakedCharacterSet Bake(GraphicsDevice device, ContentManager content, Effect effect,
        string modelKey, Camera3DConfig cameraConfig, CharacterBakeConfig bakeConfig)
    {
        int directions = Math.Max(1, bakeConfig.Directions);
        int frameSize = Math.Clamp(bakeConfig.FrameSize, 16, 512);
        int maxFrames = Math.Max(1, Math.Max(bakeConfig.IdleFrames, Math.Max(bakeConfig.RunFrames, bakeConfig.DieFrames)));

        ICharacterModel model = CharacterModelFactory.Create(device, content, modelKey);

        RenderTarget2D atlas = new RenderTarget2D(device, frameSize * maxFrames, frameSize * directions * 3,
            false, SurfaceFormat.Color, DepthFormat.Depth24);

        RenderTargetBinding[] previousTargets = device.GetRenderTargets();
        Viewport previousViewport = device.Viewport;

        device.SetRenderTarget(atlas);
        device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
        device.RasterizerState = RasterizerState.CullNone;
        device.DepthStencilState = DepthStencilState.Default;
        device.BlendState = BlendState.Opaque;

        effect.CurrentTechnique = effect.Techniques["LitMesh"];
        SetBakeLighting(effect);

        float pitch = MathHelper.ToRadians(cameraConfig.PitchDegrees);
        Vector3 target = new Vector3(0f, bakeConfig.WorldFrameSize * 0.48f, 0f);
        Vector3 eye = target + new Vector3(0f, MathF.Sin(pitch), MathF.Cos(pitch)) * 500f;
        Matrix view = Matrix.CreateLookAt(eye, target, Vector3.Up);
        float half = bakeConfig.WorldFrameSize * 0.5f;
        Matrix projection = Matrix.CreateOrthographicOffCenter(-half, half, -half, half, 1f, 1000f);
        Matrix viewProjection = view * projection;

        string[] clips = { "Idle", "Run", "Die" };
        int[] frameCounts = { bakeConfig.IdleFrames, bakeConfig.RunFrames, bakeConfig.DieFrames };

        for (int clipIndex = 0; clipIndex < clips.Length; clipIndex++)
        {
            int frames = Math.Max(1, frameCounts[clipIndex]);
            for (int dir = 0; dir < directions; dir++)
            {
                float yaw = -dir * (MathHelper.TwoPi / directions);
                for (int frame = 0; frame < frames; frame++)
                {
                    float t = frames > 1 ? frame / (float)frames : 0f;
                    device.Viewport = new Viewport(frame * frameSize, (clipIndex * directions + dir) * frameSize, frameSize, frameSize);
                    device.Clear(ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
                    model.DrawPose(device, effect, viewProjection, clips[clipIndex], t, yaw);
                }
            }
        }

        device.SetRenderTargets(previousTargets);
        device.Viewport = previousViewport;

        return new BakedCharacterSet(atlas, bakeConfig);
    }

    private static void SetBakeLighting(Effect effect)
    {
        effect.Parameters["AmbientColor"]?.SetValue(new Vector3(0.55f, 0.56f, 0.62f));
        effect.Parameters["SunDirection"]?.SetValue(Vector3.Normalize(new Vector3(-0.35f, 0.85f, -0.4f)));
        effect.Parameters["SunColor"]?.SetValue(new Vector3(0.9f, 0.87f, 0.82f));
        effect.Parameters["DiffuseTint"]?.SetValue(Vector4.One);
        effect.Parameters["CameraPosition"]?.SetValue(new Vector3(0f, 0f, 500f));

        Vector4[] empty = new Vector4[8];
        effect.Parameters["PointLightPositions"]?.SetValue(empty);
        effect.Parameters["PointLightColors"]?.SetValue(empty);
    }
}
