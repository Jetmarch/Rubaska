using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core.Rendering;

/// <summary>
/// Collects the directional sun, ambient light and the strongest point lights
/// of the frame, and uploads them to the arena shader.
/// </summary>
class ArenaLighting
{
    private const int ShaderMaxPointLights = 8;

    private readonly Vector4[] _lightPositions = new Vector4[ShaderMaxPointLights];
    private readonly Vector4[] _lightColors = new Vector4[ShaderMaxPointLights];
    private readonly List<PointLight> _candidates = new List<PointLight>();

    private struct PointLight
    {
        public Vector3 Position;
        public Vector3 Color;
        public float Radius;
        public float Intensity;
    }

    public Vector3 AmbientColor { get; private set; }
    public Vector3 SunDirection { get; private set; }
    public Vector3 SunColor { get; private set; }
    public float ShadowOpacity { get; private set; }
    public int MaxPointLights { get; private set; }

    public ArenaLighting()
    {
        Configure(GameConfig.Render.Lighting);
    }

    public void Configure(LightingConfig config)
    {
        AmbientColor = ToVector3(ConfigColor.Parse(config.Ambient, new Color(90, 96, 120)));
        SunColor = ToVector3(ConfigColor.Parse(config.SunColor, new Color(255, 241, 220))) * config.SunIntensity;
        ShadowOpacity = MathHelper.Clamp(config.ShadowOpacity, 0f, 1f);
        MaxPointLights = Math.Clamp(config.MaxPointLights, 0, ShaderMaxPointLights);

        float yaw = MathHelper.ToRadians(config.SunYawDegrees);
        float pitch = MathHelper.ToRadians(config.SunPitchDegrees);
        SunDirection = Vector3.Normalize(new Vector3(
            MathF.Cos(pitch) * MathF.Sin(yaw),
            MathF.Sin(pitch),
            MathF.Cos(pitch) * MathF.Cos(yaw)));
    }

    public void BeginFrame()
    {
        _candidates.Clear();
    }

    public void SubmitPointLight(Vector2 groundPosition, float height, Color color, float radius, float intensity = 1f)
    {
        if (MaxPointLights <= 0 || intensity <= 0f || radius <= 0f)
            return;

        Vector3 rgb = ToVector3(color) * intensity;
        if (rgb.LengthSquared() < 0.001f)
            return;

        _candidates.Add(new PointLight
        {
            Position = new Vector3(groundPosition.X, height, groundPosition.Y),
            Color = rgb,
            Radius = radius,
            Intensity = rgb.LengthSquared() * radius,
        });
    }

    public void Apply(Effect effect)
    {
        if (_candidates.Count > MaxPointLights)
        {
            _candidates.Sort((a, b) => b.Intensity.CompareTo(a.Intensity));
        }

        Array.Clear(_lightPositions, 0, _lightPositions.Length);
        Array.Clear(_lightColors, 0, _lightColors.Length);

        for (int i = 0; i < MaxPointLights && i < _candidates.Count; i++)
        {
            PointLight light = _candidates[i];
            _lightPositions[i] = new Vector4(light.Position, light.Radius);
            _lightColors[i] = new Vector4(light.Color, 1f);
        }

        effect.Parameters["AmbientColor"]?.SetValue(AmbientColor);
        effect.Parameters["SunDirection"]?.SetValue(SunDirection);
        effect.Parameters["SunColor"]?.SetValue(SunColor);
        effect.Parameters["PointLightPositions"]?.SetValue(_lightPositions);
        effect.Parameters["PointLightColors"]?.SetValue(_lightColors);
    }

    private static Vector3 ToVector3(Color color) => new Vector3(color.R / 255f, color.G / 255f, color.B / 255f);
}
