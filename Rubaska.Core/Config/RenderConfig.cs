namespace Rubaska.Core.Config;

/// <summary>
/// Visual-only 2.5D rendering settings loaded from Config/render.json:
/// fixed orthographic camera, scene lighting and 3D-character atlas baking.
/// Gameplay simulation stays on the 2D ground plane.
/// </summary>
class RenderConfig
{
    public Camera3DConfig Camera { get; set; } = new Camera3DConfig();
    public LightingConfig Lighting { get; set; } = new LightingConfig();
    public CharacterBakeConfig Character { get; set; } = new CharacterBakeConfig();

    public void CopyFrom(RenderConfig other)
    {
        Camera ??= new Camera3DConfig();
        Camera.CopyFrom(other.Camera ?? new Camera3DConfig());

        Lighting ??= new LightingConfig();
        Lighting.CopyFrom(other.Lighting ?? new LightingConfig());

        Character ??= new CharacterBakeConfig();
        Character.CopyFrom(other.Character ?? new CharacterBakeConfig());
    }
}

class Camera3DConfig
{
    public float YawDegrees { get; set; } = 45f;
    public float PitchDegrees { get; set; } = 35.264f;
    public float OrthographicHeight { get; set; } = 480f;
    public float Distance { get; set; } = 2500f;
    public float FollowSpeed { get; set; } = 5f;
    public float ShakeDecay { get; set; } = 30f;

    public void CopyFrom(Camera3DConfig other)
    {
        YawDegrees = other.YawDegrees;
        PitchDegrees = other.PitchDegrees;
        OrthographicHeight = other.OrthographicHeight;
        Distance = other.Distance;
        FollowSpeed = other.FollowSpeed;
        ShakeDecay = other.ShakeDecay;
    }
}

class LightingConfig
{
    public string Ambient { get; set; } = "#5A6078";
    public string SunColor { get; set; } = "#FFF1DC";
    public float SunIntensity { get; set; } = 1.1f;
    public float SunYawDegrees { get; set; } = -30f;
    public float SunPitchDegrees { get; set; } = 55f;

    /// <summary>Maximum simultaneous point lights uploaded to the mesh/billboard shader.</summary>
    public int MaxPointLights { get; set; } = 8;

    /// <summary>Alpha of the soft ground shadow ellipse under characters and enemies.</summary>
    public float ShadowOpacity { get; set; } = 0.32f;

    public void CopyFrom(LightingConfig other)
    {
        Ambient = other.Ambient;
        SunColor = other.SunColor;
        SunIntensity = other.SunIntensity;
        SunYawDegrees = other.SunYawDegrees;
        SunPitchDegrees = other.SunPitchDegrees;
        MaxPointLights = other.MaxPointLights;
        ShadowOpacity = other.ShadowOpacity;
    }
}

class CharacterBakeConfig
{
    /// <summary>Number of horizontal model rotations baked around the Y axis.</summary>
    public int Directions { get; set; } = 8;

    /// <summary>Pixel size of one square frame in the baked atlas.</summary>
    public int FrameSize { get; set; } = 96;

    /// <summary>World-unit size of one baked frame side when drawn as a billboard.</summary>
    public float WorldFrameSize { get; set; } = 72f;

    public int IdleFrames { get; set; } = 8;
    public float IdleFrameTime { get; set; } = 0.12f;
    public int RunFrames { get; set; } = 10;
    public float RunFrameTime { get; set; } = 0.08f;
    public int DieFrames { get; set; } = 11;
    public float DieFrameTime { get; set; } = 0.1f;

    public void CopyFrom(CharacterBakeConfig other)
    {
        Directions = other.Directions;
        FrameSize = other.FrameSize;
        WorldFrameSize = other.WorldFrameSize;
        IdleFrames = other.IdleFrames;
        IdleFrameTime = other.IdleFrameTime;
        RunFrames = other.RunFrames;
        RunFrameTime = other.RunFrameTime;
        DieFrames = other.DieFrames;
        DieFrameTime = other.DieFrameTime;
    }
}
