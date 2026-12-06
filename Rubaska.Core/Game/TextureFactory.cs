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
}
