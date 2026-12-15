using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core.Rendering;

/// <summary>
/// Sprite atlas baked from a 3D character model: rows of (direction) frames
/// grouped by clip (Idle / Run / Die), drawn as world-space billboards.
/// </summary>
class BakedCharacterSet
{
    private readonly struct ClipInfo
    {
        public readonly int RowOffset;
        public readonly int FrameCount;
        public readonly float FrameTime;
        public readonly bool IsLooping;

        public ClipInfo(int rowOffset, int frameCount, float frameTime, bool isLooping)
        {
            RowOffset = rowOffset;
            FrameCount = frameCount;
            FrameTime = frameTime;
            IsLooping = isLooping;
        }
    }

    private readonly Dictionary<string, ClipInfo> _clips = new Dictionary<string, ClipInfo>(StringComparer.OrdinalIgnoreCase);

    public Texture2D Atlas { get; }
    public int Directions { get; }
    public float WorldFrameSize { get; }
    public Vector2 Origin => new Vector2(WorldFrameSize * 0.5f, WorldFrameSize);

    public BakedCharacterSet(Texture2D atlas, CharacterBakeConfig config)
    {
        Atlas = atlas;
        Directions = Math.Max(1, config.Directions);
        WorldFrameSize = MathF.Max(8f, config.WorldFrameSize);

        _clips["Idle"] = new ClipInfo(0, Math.Max(1, config.IdleFrames), MathF.Max(0.01f, config.IdleFrameTime), true);
        _clips["Run"] = new ClipInfo(Directions, Math.Max(1, config.RunFrames), MathF.Max(0.01f, config.RunFrameTime), true);
        _clips["Die"] = new ClipInfo(Directions * 2, Math.Max(1, config.DieFrames), MathF.Max(0.01f, config.DieFrameTime), false);
    }

    public int GetFrameCount(string clip) => _clips.TryGetValue(clip, out ClipInfo info) ? info.FrameCount : 1;
    public float GetFrameTime(string clip) => _clips.TryGetValue(clip, out ClipInfo info) ? info.FrameTime : 0.1f;
    public bool IsLooping(string clip) => _clips.TryGetValue(clip, out ClipInfo info) && info.IsLooping;

    public Rectangle GetFrame(string clip, int frameIndex, int direction)
    {
        ClipInfo info = _clips.TryGetValue(clip, out ClipInfo found) ? found : _clips["Idle"];
        int frame = Math.Clamp(frameIndex, 0, info.FrameCount - 1);
        int dir = ((direction % Directions) + Directions) % Directions;
        int size = Atlas.Height / (Directions * 3);

        return new Rectangle(frame * size, (info.RowOffset + dir) * size, size, size);
    }

    /// <summary>Maps a world-space movement/aim direction to the baked camera-relative rotation index.</summary>
    public int GetDirectionIndex(Vector2 direction, ArenaCamera camera)
    {
        if (direction.LengthSquared() < 0.0001f)
            return 0;

        Vector2 dir = Vector2.Normalize(direction);
        Vector2 screenRight = Vector2.Normalize(new Vector2(camera.Right.X, camera.Right.Z));
        Vector2 screenForward = Vector2.Normalize(new Vector2(camera.Forward.X, camera.Forward.Z));

        float angle = MathF.Atan2(Vector2.Dot(dir, screenRight), Vector2.Dot(dir, screenForward));
        float step = MathHelper.TwoPi / Directions;
        int index = (int)MathF.Round(angle / step);
        return ((index % Directions) + Directions) % Directions;
    }
}
