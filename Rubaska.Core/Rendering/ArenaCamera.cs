using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core.Rendering;

/// <summary>
/// Fixed-angle orthographic 3D camera for the 2.5D arena. Gameplay coordinates
/// (Vector2) map onto the ground plane (X, 0, Z); visual height maps to world Y.
/// Updated after all game logic.
/// </summary>
class ArenaCamera
{
    private static readonly Random Random = new Random();

    private Camera3DConfig _config = new Camera3DConfig();
    private float _shake;
    private Vector2 _focus;
    private Vector2 _groundMin;
    private Vector2 _groundMax;

    public Vector2 ViewSize { get; set; } = new Vector2(800f, 480f);
    public Rectangle WorldBounds { get; set; }
    public bool ClampToWorld { get; set; } = true;

    public Vector2 Target { get; set; }
    public Vector2 TargetVelocity { get; set; }
    public float LookaheadTime { get; set; }

    public Vector2 Focus => _focus;
    public Vector3 EyePosition { get; private set; }
    public Vector3 Forward { get; private set; } = -Vector3.UnitY;
    public Vector3 Right { get; private set; } = Vector3.UnitX;
    public Vector3 Up { get; private set; } = Vector3.UnitY;

    public Matrix View { get; private set; } = Matrix.Identity;
    public Matrix Projection { get; private set; } = Matrix.Identity;
    public Matrix ViewProjection => View * Projection;

    public ArenaCamera(Rectangle worldBounds)
    {
        WorldBounds = worldBounds;
    }

    public void Configure(Camera3DConfig config, bool snapToTarget = false)
    {
        _config = config;
        RebuildMatrices(Vector3.Zero);
        if (snapToTarget)
            _focus = Target;
        ClampFocus();
        RebuildMatrices(Vector3.Zero);
    }

    public void Shake(float intensity)
    {
        _shake = Math.Max(_shake, intensity);
    }

    public void ResetShake()
    {
        _shake = 0f;
    }

    public void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Vector2 desired = Target + TargetVelocity * LookaheadTime;
        float t = MathHelper.Clamp(_config.FollowSpeed * deltaTime, 0f, 1f);
        _focus = Vector2.Lerp(_focus, desired, t);
        ClampFocus();

        Vector3 shakeOffset = Vector3.Zero;
        if (_shake > 0f)
        {
            shakeOffset = (Right * ((float)Random.NextDouble() * 2f - 1f)
                + Up * ((float)Random.NextDouble() * 2f - 1f)) * _shake;
            _shake = Math.Max(0f, _shake - _config.ShakeDecay * deltaTime);
        }

        RebuildMatrices(shakeOffset);
    }

    /// <summary>
    /// Converts a screen-space input vector (+X right, +Y down) into a ground-plane
    /// world vector, preserving magnitude for analog sticks. W (-Y) moves away from the camera (up-screen).
    /// </summary>
    public Vector2 ScreenToGroundDirection(Vector2 screenDirection)
    {
        Vector2 rightGround = new Vector2(Right.X, Right.Z);
        Vector2 forwardGround = new Vector2(Forward.X, Forward.Z);
        if (rightGround.LengthSquared() < 1e-6f || forwardGround.LengthSquared() < 1e-6f)
            return Vector2.Zero;

        rightGround.Normalize();
        forwardGround.Normalize();
        return rightGround * screenDirection.X - forwardGround * screenDirection.Y;
    }

    public float GetDepth(Vector2 groundPosition, float height = 0f)
    {
        Vector3 world = new Vector3(groundPosition.X, height, groundPosition.Y);
        return Vector3.Dot(world - EyePosition, Forward);
    }

    /// <summary>Projects a point in virtual screen coordinates (0..ViewSize) onto the Y=0 ground plane.</summary>
    public Vector2? GetGroundPoint(Vector2 screenPosition)
    {
        if (ViewSize.X <= 0f || ViewSize.Y <= 0f)
            return null;

        float ndcX = screenPosition.X / ViewSize.X * 2f - 1f;
        float ndcY = 1f - screenPosition.Y / ViewSize.Y * 2f;
        Matrix inverse = Matrix.Invert(ViewProjection);

        Vector3 nearPoint = Vector3.Transform(new Vector3(ndcX, ndcY, 0f), inverse);
        Vector3 farPoint = Vector3.Transform(new Vector3(ndcX, ndcY, 1f), inverse);
        Vector3 direction = farPoint - nearPoint;

        if (MathF.Abs(direction.Y) < 1e-6f)
            return null;

        float t = -nearPoint.Y / direction.Y;
        Vector3 hit = nearPoint + direction * t;
        return new Vector2(hit.X, hit.Z);
    }

    public Vector2 WorldToScreen(Vector3 worldPosition)
    {
        Vector3 projected = Vector3.Transform(worldPosition, ViewProjection);
        return new Vector2(
            (projected.X + 1f) * 0.5f * ViewSize.X,
            (1f - projected.Y) * 0.5f * ViewSize.Y);
    }

    private void RebuildMatrices(Vector3 shakeOffset)
    {
        float yaw = MathHelper.ToRadians(_config.YawDegrees);
        float pitch = MathHelper.ToRadians(_config.PitchDegrees);
        float cosPitch = MathF.Cos(pitch);

        Vector3 viewDirection = new Vector3(
            cosPitch * MathF.Sin(yaw),
            MathF.Sin(pitch),
            cosPitch * MathF.Cos(yaw));

        Vector3 focus3D = new Vector3(_focus.X, 0f, _focus.Y);
        EyePosition = focus3D + viewDirection * _config.Distance + shakeOffset;

        Vector3 target3D = focus3D + shakeOffset;
        View = Matrix.CreateLookAt(EyePosition, target3D, Vector3.Up);

        float height = MathF.Max(16f, _config.OrthographicHeight);
        float width = height * (ViewSize.X / MathF.Max(1f, ViewSize.Y));
        Projection = Matrix.CreateOrthographicOffCenter(
            -width * 0.5f, width * 0.5f,
            -height * 0.5f, height * 0.5f,
            1f, _config.Distance * 3f);

        Forward = Vector3.Normalize(target3D - EyePosition);
        Right = Vector3.Normalize(Vector3.Cross(Vector3.Up, -Forward));
        Up = Vector3.Cross(-Forward, Right);

        UpdateGroundExtents();
    }

    private void UpdateGroundExtents()
    {
        Vector2 center = _focus;
        _groundMin = Vector2.Zero;
        _groundMax = Vector2.Zero;

        Span<Vector2> corners = stackalloc Vector2[4]
        {
            GetGroundPoint(Vector2.Zero) ?? Vector2.Zero,
            GetGroundPoint(new Vector2(ViewSize.X, 0f)) ?? Vector2.Zero,
            GetGroundPoint(new Vector2(0f, ViewSize.Y)) ?? Vector2.Zero,
            GetGroundPoint(ViewSize) ?? Vector2.Zero,
        };

        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 offset = corners[i] - center;
            _groundMin = Vector2.Min(_groundMin, offset);
            _groundMax = Vector2.Max(_groundMax, offset);
        }
    }

    private void ClampFocus()
    {
        if (!ClampToWorld)
            return;

        _focus.X = ClampAxis(_focus.X, WorldBounds.Left, WorldBounds.Right, _groundMin.X, _groundMax.X);
        _focus.Y = ClampAxis(_focus.Y, WorldBounds.Top, WorldBounds.Bottom, _groundMin.Y, _groundMax.Y);
    }

    private static float ClampAxis(float value, float min, float max, float viewMin, float viewMax)
    {
        float low = min - viewMin;
        float high = max - viewMax;
        if (low > high)
            return (min + max) * 0.5f;

        return MathHelper.Clamp(value, low, high);
    }
}
