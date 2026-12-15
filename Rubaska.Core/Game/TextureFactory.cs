using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core;

static class TextureFactory
{
    /// <summary>
    /// Generates a white circle (filled or ring) with antialiased edges.
    /// Pixels are premultiplied so the texture tints cleanly with the default
    /// alpha-blended SpriteBatch.
    /// </summary>
    public static Texture2D CreateCircle(GraphicsDevice graphicsDevice, int size, bool ring)
    {
        Color[] data = new Color[size * size];

        float center = size / 2f;
        float outerRadius = center - 1f;
        float ringThickness = Math.Max(2f, size / 16f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float distance = MathF.Sqrt(dx * dx + dy * dy);

                float alpha;
                if (ring)
                {
                    float ringCenter = outerRadius - ringThickness / 2f;
                    alpha = MathHelper.Clamp(ringThickness / 2f + 0.5f - MathF.Abs(distance - ringCenter), 0f, 1f);
                }
                else
                {
                    alpha = MathHelper.Clamp(outerRadius + 0.5f - distance, 0f, 1f);
                }

                data[y * size + x] = Color.White * alpha;
            }
        }

        Texture2D texture = new Texture2D(graphicsDevice, size, size);
        texture.SetData(data);

        return texture;
    }

    public static Texture2D CreateFloorTexture(GraphicsDevice graphicsDevice, int size = 64, int gridPixels = 16)
    {
        Color[] data = new Color[size * size];
        var random = new Random(1337);
        Color baseColor = new Color(44, 42, 48);
        Color lineColor = new Color(30, 29, 34);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float noise = (float)random.NextDouble() * 0.12f - 0.06f;
                Color color = baseColor * (1f + noise);
                color.A = 255;

                if (x % gridPixels == 0 || y % gridPixels == 0)
                    color = lineColor * (0.9f + noise);
                color.A = 255;

                data[y * size + x] = color;
            }
        }

        Texture2D texture = new Texture2D(graphicsDevice, size, size);
        texture.SetData(data);
        return texture;
    }

    public static Texture2D CreateStoneTexture(GraphicsDevice graphicsDevice, int size = 64)
    {
        Color[] data = new Color[size * size];
        var random = new Random(7331);
        Color mortar = new Color(52, 48, 45);

        for (int y = 0; y < size; y++)
        {
            int row = y / 16;
            int offsetX = (row % 2) * 16;
            for (int x = 0; x < size; x++)
            {
                float noise = (float)random.NextDouble() * 0.16f - 0.08f;
                bool isMortar = y % 16 == 0 || (x + offsetX) % 32 == 0;
                Color color = isMortar ? mortar : new Color(140, 132, 122) * (1f + noise);
                color.A = 255;
                data[y * size + x] = color;
            }
        }

        Texture2D texture = new Texture2D(graphicsDevice, size, size);
        texture.SetData(data);
        return texture;
    }
}
