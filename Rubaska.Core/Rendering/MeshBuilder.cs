using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core.Rendering;

/// <summary>
/// Builds simple lit meshes (boxes, planes, cylinders, spheres) with normals
/// and UVs for the arena floor, obstacles and the procedural character model.
/// </summary>
class MeshBuilder
{
    private readonly List<VertexPositionNormalTexture> _vertices = new List<VertexPositionNormalTexture>();
    private readonly List<short> _indices = new List<short>();

    public int VertexCount => _vertices.Count;

    public void AddBox(Vector3 center, Vector3 size, Vector3? uvScale = null)
    {
        Vector3 half = size * 0.5f;
        Vector3 min = center - half;
        Vector3 max = center + half;

        AddQuad(new Vector3(min.X, max.Y, min.Z), new Vector3(max.X, max.Y, min.Z), new Vector3(max.X, max.Y, max.Z), new Vector3(min.X, max.Y, max.Z), Vector3.Up, size.X, size.Z);
        AddQuad(new Vector3(min.X, min.Y, max.Z), new Vector3(max.X, min.Y, max.Z), new Vector3(max.X, min.Y, min.Z), new Vector3(min.X, min.Y, min.Z), -Vector3.Up, size.X, size.Z);
        AddQuad(new Vector3(min.X, min.Y, min.Z), new Vector3(max.X, min.Y, min.Z), new Vector3(max.X, max.Y, min.Z), new Vector3(min.X, max.Y, min.Z), -Vector3.UnitZ, size.X, size.Y);
        AddQuad(new Vector3(max.X, min.Y, max.Z), new Vector3(min.X, min.Y, max.Z), new Vector3(min.X, max.Y, max.Z), new Vector3(max.X, max.Y, max.Z), Vector3.UnitZ, size.X, size.Y);
        AddQuad(new Vector3(max.X, min.Y, min.Z), new Vector3(max.X, min.Y, max.Z), new Vector3(max.X, max.Y, max.Z), new Vector3(max.X, max.Y, min.Z), Vector3.UnitX, size.Z, size.Y);
        AddQuad(new Vector3(min.X, min.Y, max.Z), new Vector3(min.X, min.Y, min.Z), new Vector3(min.X, max.Y, min.Z), new Vector3(min.X, max.Y, max.Z), -Vector3.UnitX, size.Z, size.Y);
    }

    public void AddGroundPlane(float width, float depth, float uvTilesX, float uvTilesZ)
    {
        AddQuad(Vector3.Zero, new Vector3(width, 0f, 0f), new Vector3(width, 0f, depth), new Vector3(0f, 0f, depth), Vector3.Up, uvTilesX, uvTilesZ);
    }

    public void AddSphere(Vector3 center, float radius, int segments = 12, int rings = 8)
    {
        int startVertex = _vertices.Count;
        for (int ring = 0; ring <= rings; ring++)
        {
            float v = ring / (float)rings;
            float phi = v * MathHelper.Pi;
            float y = MathF.Cos(phi);
            float r = MathF.Sin(phi);

            for (int seg = 0; seg <= segments; seg++)
            {
                float u = seg / (float)segments;
                float theta = u * MathHelper.TwoPi;
                Vector3 normal = new Vector3(r * MathF.Cos(theta), y, r * MathF.Sin(theta));
                _vertices.Add(new VertexPositionNormalTexture(center + normal * radius, normal, new Vector2(u, v)));
            }
        }

        int stride = segments + 1;
        for (int ring = 0; ring < rings; ring++)
        {
            for (int seg = 0; seg < segments; seg++)
            {
                short a = (short)(startVertex + ring * stride + seg);
                short b = (short)(a + stride);
                _indices.Add(a); _indices.Add(b); _indices.Add((short)(a + 1));
                _indices.Add((short)(a + 1)); _indices.Add(b); _indices.Add((short)(b + 1));
            }
        }
    }

    public void AddCylinder(Vector3 bottomCenter, float radius, float height, int segments = 12)
    {
        int startVertex = _vertices.Count;
        Vector3 topCenter = bottomCenter + new Vector3(0f, height, 0f);

        for (int i = 0; i <= segments; i++)
        {
            float u = i / (float)segments;
            float theta = u * MathHelper.TwoPi;
            Vector3 normal = new Vector3(MathF.Cos(theta), 0f, MathF.Sin(theta));
            _vertices.Add(new VertexPositionNormalTexture(bottomCenter + normal * radius, normal, new Vector2(u, 1f)));
            _vertices.Add(new VertexPositionNormalTexture(topCenter + normal * radius, normal, new Vector2(u, 0f)));
        }

        for (int i = 0; i < segments; i++)
        {
            short a = (short)(startVertex + i * 2);
            _indices.Add(a); _indices.Add((short)(a + 1)); _indices.Add((short)(a + 2));
            _indices.Add((short)(a + 2)); _indices.Add((short)(a + 1)); _indices.Add((short)(a + 3));
        }

        AddFan(topCenter, Vector3.Up, radius, segments, true);
        AddFan(bottomCenter, -Vector3.Up, radius, segments, false);
    }

    private void AddFan(Vector3 center, Vector3 normal, float radius, int segments, bool clockwise)
    {
        short centerIndex = (short)_vertices.Count;
        _vertices.Add(new VertexPositionNormalTexture(center, normal, new Vector2(0.5f, 0.5f)));

        for (int i = 0; i <= segments; i++)
        {
            float theta = i / (float)segments * MathHelper.TwoPi;
            Vector3 offset = new Vector3(MathF.Cos(theta), 0f, MathF.Sin(theta)) * radius;
            _vertices.Add(new VertexPositionNormalTexture(center + offset, normal, new Vector2(0.5f + offset.X / (radius * 2f), 0.5f + offset.Z / (radius * 2f))));
        }

        for (int i = 0; i < segments; i++)
        {
            short next = (short)(centerIndex + 1 + i);
            if (clockwise)
            {
                _indices.Add(centerIndex); _indices.Add(next); _indices.Add((short)(next + 1));
            }
            else
            {
                _indices.Add(centerIndex); _indices.Add((short)(next + 1)); _indices.Add(next);
            }
        }
    }

    private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float uLength, float vLength)
    {
        short start = (short)_vertices.Count;
        _vertices.Add(new VertexPositionNormalTexture(a, normal, new Vector2(0f, 0f)));
        _vertices.Add(new VertexPositionNormalTexture(b, normal, new Vector2(uLength, 0f)));
        _vertices.Add(new VertexPositionNormalTexture(c, normal, new Vector2(uLength, vLength)));
        _vertices.Add(new VertexPositionNormalTexture(d, normal, new Vector2(0f, vLength)));

        _indices.Add(start); _indices.Add((short)(start + 1)); _indices.Add((short)(start + 2));
        _indices.Add(start); _indices.Add((short)(start + 2)); _indices.Add((short)(start + 3));
    }

    public void Upload(GraphicsDevice device, out VertexBuffer vertexBuffer, out IndexBuffer indexBuffer)
    {
        vertexBuffer = new VertexBuffer(device, typeof(VertexPositionNormalTexture), _vertices.Count, BufferUsage.WriteOnly);
        vertexBuffer.SetData(_vertices.ToArray());
        indexBuffer = new IndexBuffer(device, IndexElementSize.SixteenBits, _indices.Count, BufferUsage.WriteOnly);
        indexBuffer.SetData(_indices.ToArray());
    }
}
