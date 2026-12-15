using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core.Rendering;

/// <summary>
/// Draws camera-facing 3D billboards and ground-plane decals in world space.
/// Opaque character/enemy sprites use alpha clipping + depth writes (batched by
/// texture, correct mutual and obstacle occlusion for 1000+ enemies). Transparent
/// sprites, beams, particles and ground decals are depth-tested without depth
/// writes and sorted back-to-front.
/// </summary>
class BillboardRenderer
{
    private const int MaxBatchQuads = 2048;

    private struct UnitItem
    {
        public Texture2D Texture;
        public VertexPositionColorTexture V0;
        public VertexPositionColorTexture V1;
        public VertexPositionColorTexture V2;
        public VertexPositionColorTexture V3;
    }

    private struct TransparentItem
    {
        public Texture2D Texture;
        public float Depth;
        public int Sequence;
        public bool IsDecal;
        public bool Additive;
        public VertexPositionColorTexture V0;
        public VertexPositionColorTexture V1;
        public VertexPositionColorTexture V2;
        public VertexPositionColorTexture V3;
    }

    private readonly List<UnitItem> _unitItems = new List<UnitItem>(1024);
    private readonly List<TransparentItem> _transparentItems = new List<TransparentItem>(2048);

    private readonly VertexPositionColorTexture[] _vertices = new VertexPositionColorTexture[MaxBatchQuads * 4];
    private readonly short[] _indices = new short[MaxBatchQuads * 6];

    private GraphicsDevice _device;
    private Effect _effect;
    private VertexBuffer _vertexBuffer;
    private IndexBuffer _indexBuffer;

    public void LoadContent(GraphicsDevice device, Effect effect)
    {
        _device = device;
        _effect = effect;

        for (int i = 0; i < MaxBatchQuads; i++)
        {
            short v = (short)(i * 4);
            int idx = i * 6;
            _indices[idx] = v;
            _indices[idx + 1] = (short)(v + 1);
            _indices[idx + 2] = (short)(v + 2);
            _indices[idx + 3] = v;
            _indices[idx + 4] = (short)(v + 2);
            _indices[idx + 5] = (short)(v + 3);
        }

        _vertexBuffer = new VertexBuffer(device, typeof(VertexPositionColorTexture), _vertices.Length, BufferUsage.WriteOnly);
        _indexBuffer = new IndexBuffer(device, IndexElementSize.SixteenBits, _indices.Length, BufferUsage.WriteOnly);
        _indexBuffer.SetData(_indices);
    }

    public void BeginFrame()
    {
        _unitItems.Clear();
        _transparentItems.Clear();
    }

    /// <summary>Queues an opaque-clipped billboard (character/enemy body) with depth writes.</summary>
    public void DrawUnit(ArenaCamera camera, Texture2D texture, Rectangle? source,
        Vector2 groundPosition, float height, float width, float worldHeight, Color color, bool flipX = false)
    {
        if (texture == null)
            return;

        Vector3 anchor = new Vector3(groundPosition.X, height, groundPosition.Y);
        BuildQuad(camera, anchor, width, worldHeight, 0.5f, 1f, 0f, texture, source, color, flipX,
            out VertexPositionColorTexture v0, out VertexPositionColorTexture v1,
            out VertexPositionColorTexture v2, out VertexPositionColorTexture v3);

        _unitItems.Add(new UnitItem { Texture = texture, V0 = v0, V1 = v1, V2 = v2, V3 = v3 });
    }

    /// <summary>Queues a 3D beam segment between two world points, expanded perpendicular to the camera view.</summary>
    public void DrawBeam3D(ArenaCamera camera, Texture2D texture, Vector3 start, Vector3 end, float thickness, Color color, bool additive = true)
    {
        if (texture == null)
            return;

        Vector3 axis = end - start;
        float length = axis.Length();
        if (length < 0.001f)
            return;

        axis /= length;
        Vector3 side = Vector3.Cross(axis, -camera.Forward);
        if (side.LengthSquared() < 0.0001f)
            side = camera.Up;
        side = Vector3.Normalize(side) * (thickness * 0.5f);

        GetUv(texture, null, out Vector2 uv0, out Vector2 uv1);
        VertexPositionColorTexture v0 = new VertexPositionColorTexture(start - side, color, uv0);
        VertexPositionColorTexture v1 = new VertexPositionColorTexture(end - side, color, new Vector2(uv1.X, uv0.Y));
        VertexPositionColorTexture v2 = new VertexPositionColorTexture(end + side, color, uv1);
        VertexPositionColorTexture v3 = new VertexPositionColorTexture(start + side, color, new Vector2(uv0.X, uv1.Y));

        Vector3 mid = (start + end) * 0.5f;
        _transparentItems.Add(new TransparentItem
        {
            Texture = texture,
            Depth = Vector3.Dot(mid - camera.EyePosition, camera.Forward),
            Sequence = _transparentItems.Count,
            IsDecal = false,
            Additive = additive,
            V0 = v0, V1 = v1, V2 = v2, V3 = v3,
        });
    }

    /// <summary>Queues a camera-facing billboard (projectile, orb, particle, beam, lightning segment).</summary>
    public void DrawSprite(ArenaCamera camera, Texture2D texture, Rectangle? source,
        Vector2 groundPosition, float height, float width, float worldHeight,
        Vector2 pivot, float screenRotation, Color color, bool additive = false)
    {
        if (texture == null)
            return;

        Vector3 anchor = new Vector3(groundPosition.X, height, groundPosition.Y);
        BuildQuad(camera, anchor, width, worldHeight, pivot.X, pivot.Y, screenRotation, texture, source, color, false,
            out VertexPositionColorTexture v0, out VertexPositionColorTexture v1,
            out VertexPositionColorTexture v2, out VertexPositionColorTexture v3);

        _transparentItems.Add(new TransparentItem
        {
            Texture = texture,
            Depth = camera.GetDepth(groundPosition, height),
            Sequence = _transparentItems.Count,
            IsDecal = false,
            Additive = additive,
            V0 = v0, V1 = v1, V2 = v2, V3 = v3,
        });
    }

    /// <summary>Queues a flat quad lying on the ground plane (blob shadow, aura, damage zone, shield, melee arc).</summary>
    public void DrawGroundDecal(Texture2D texture, Rectangle? source,
        Vector2 groundPosition, float yOffset, float worldWidth, float worldDepth,
        float groundRotation, Color color, bool additive = false)
    {
        if (texture == null)
            return;

        float cos = MathF.Cos(groundRotation);
        float sin = MathF.Sin(groundRotation);
        Vector3 ax = new Vector3(cos, 0f, sin) * (worldWidth * 0.5f);
        Vector3 az = new Vector3(-sin, 0f, cos) * (worldDepth * 0.5f);
        Vector3 center = new Vector3(groundPosition.X, yOffset, groundPosition.Y);

        GetUv(texture, source, out Vector2 uv0, out Vector2 uv1);

        VertexPositionColorTexture v0 = new VertexPositionColorTexture(center - ax - az, color, uv0);
        VertexPositionColorTexture v1 = new VertexPositionColorTexture(center + ax - az, color, new Vector2(uv1.X, uv0.Y));
        VertexPositionColorTexture v2 = new VertexPositionColorTexture(center + ax + az, color, uv1);
        VertexPositionColorTexture v3 = new VertexPositionColorTexture(center - ax + az, color, new Vector2(uv0.X, uv1.Y));

        _transparentItems.Add(new TransparentItem
        {
            Texture = texture,
            Depth = 100000f + yOffset,
            Sequence = _transparentItems.Count,
            IsDecal = true,
            Additive = additive,
            V0 = v0, V1 = v1, V2 = v2, V3 = v3,
        });
    }

    public void Flush(ArenaCamera camera, ArenaLighting lighting)
    {
        Matrix viewProjection = camera.ViewProjection;

        _effect.CurrentTechnique = _effect.Techniques["Billboard"];
        _effect.Parameters["World"]?.SetValue(Matrix.Identity);
        _effect.Parameters["WorldViewProj"]?.SetValue(viewProjection);
        _effect.Parameters["CameraPosition"]?.SetValue(camera.EyePosition);
        lighting.Apply(_effect);

        _device.RasterizerState = RasterizerState.CullNone;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.BlendState = BlendState.AlphaBlend;
        _effect.Parameters["AlphaClip"]?.SetValue(0.35f);

        if (_unitItems.Count > 0)
        {
            _unitItems.Sort((a, b) => RuntimeHelpers.GetHashCode(a.Texture).CompareTo(RuntimeHelpers.GetHashCode(b.Texture)));

            int count = 0;
            Texture2D batchTexture = _unitItems[0].Texture;
            for (int i = 0; i < _unitItems.Count; i++)
            {
                if (count > 0 && (_unitItems[i].Texture != batchTexture || count == MaxBatchQuads))
                {
                    DrawBatch(batchTexture, count);
                    count = 0;
                    batchTexture = _unitItems[i].Texture;
                }

                WriteVertices(count * 4, _unitItems[i].V0, _unitItems[i].V1, _unitItems[i].V2, _unitItems[i].V3);
                count++;
            }

            if (count > 0)
                DrawBatch(batchTexture, count);
        }

        _effect.Parameters["AlphaClip"]?.SetValue(0f);
        _device.DepthStencilState = DepthStencilState.DepthRead;

        if (_transparentItems.Count > 0)
        {
            _transparentItems.Sort((a, b) =>
            {
                if (a.IsDecal != b.IsDecal)
                    return a.IsDecal ? -1 : 1;
                if (a.Additive != b.Additive)
                    return a.Additive ? 1 : -1;
                int byDepth = b.Depth.CompareTo(a.Depth);
                return byDepth != 0 ? byDepth : a.Sequence.CompareTo(b.Sequence);
            });

            _effect.CurrentTechnique = _effect.Techniques["GroundDecal"];
            int count = 0;
            bool batchDecal = true;
            bool batchAdditive = false;
            Texture2D batchTexture = null;

            for (int i = 0; i < _transparentItems.Count; i++)
            {
                TransparentItem item = _transparentItems[i];
                bool modeChanged = count > 0 && (item.IsDecal != batchDecal || item.Additive != batchAdditive);
                if (modeChanged || (count > 0 && (item.Texture != batchTexture || count == MaxBatchQuads)))
                {
                    _device.BlendState = batchAdditive ? BlendState.Additive : BlendState.AlphaBlend;
                    DrawBatch(batchTexture, count);
                    count = 0;
                }

                if (count == 0)
                {
                    batchDecal = item.IsDecal;
                    batchAdditive = item.Additive;
                    batchTexture = item.Texture;
                    _effect.CurrentTechnique = batchDecal
                        ? _effect.Techniques["GroundDecal"]
                        : _effect.Techniques["Billboard"];
                    _device.BlendState = batchAdditive ? BlendState.Additive : BlendState.AlphaBlend;
                }

                WriteVertices(count * 4, item.V0, item.V1, item.V2, item.V3);
                count++;
            }

            if (count > 0)
            {
                _device.BlendState = batchAdditive ? BlendState.Additive : BlendState.AlphaBlend;
                DrawBatch(batchTexture, count);
            }
        }

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.None;
    }

    private void BuildQuad(ArenaCamera camera, Vector3 anchor, float width, float height,
        float pivotX, float pivotY, float rotation, Texture2D texture, Rectangle? source, Color color, bool flipX,
        out VertexPositionColorTexture v0, out VertexPositionColorTexture v1,
        out VertexPositionColorTexture v2, out VertexPositionColorTexture v3)
    {
        Vector3 right = camera.Right;
        Vector3 up = camera.Up;

        if (MathF.Abs(rotation) > 0.0001f)
        {
            float cos = MathF.Cos(rotation);
            float sin = MathF.Sin(rotation);
            Vector3 rotatedRight = right * cos + up * sin;
            up = -right * sin + up * cos;
            right = rotatedRight;
        }

        float x0 = -pivotX * width;
        float x1 = (1f - pivotX) * width;
        float yTop = pivotY * height;
        float yBottom = -(1f - pivotY) * height;

        GetUv(texture, source, out Vector2 uv0, out Vector2 uv1);
        if (flipX)
            (uv0.X, uv1.X) = (uv1.X, uv0.X);

        v0 = new VertexPositionColorTexture(anchor + right * x0 + up * yTop, color, uv0);
        v1 = new VertexPositionColorTexture(anchor + right * x1 + up * yTop, color, new Vector2(uv1.X, uv0.Y));
        v2 = new VertexPositionColorTexture(anchor + right * x1 + up * yBottom, color, uv1);
        v3 = new VertexPositionColorTexture(anchor + right * x0 + up * yBottom, color, new Vector2(uv0.X, uv1.Y));
    }

    private static void GetUv(Texture2D texture, Rectangle? source, out Vector2 uv0, out Vector2 uv1)
    {
        if (source is Rectangle rect)
        {
            uv0 = new Vector2(rect.Left / (float)texture.Width, rect.Top / (float)texture.Height);
            uv1 = new Vector2(rect.Right / (float)texture.Width, rect.Bottom / (float)texture.Height);
        }
        else
        {
            uv0 = Vector2.Zero;
            uv1 = Vector2.One;
        }
    }

    private void WriteVertices(int offset, VertexPositionColorTexture v0, VertexPositionColorTexture v1,
        VertexPositionColorTexture v2, VertexPositionColorTexture v3)
    {
        _vertices[offset] = v0;
        _vertices[offset + 1] = v1;
        _vertices[offset + 2] = v2;
        _vertices[offset + 3] = v3;
    }

    private void DrawBatch(Texture2D texture, int quadCount)
    {
        int vertexCount = quadCount * 4;
        _effect.Parameters["SceneTexture"]?.SetValue(texture);
        _vertexBuffer.SetData(_vertices, 0, vertexCount);
        _device.SetVertexBuffer(_vertexBuffer);
        _device.Indices = _indexBuffer;

        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, quadCount * 2);
        }
    }
}
