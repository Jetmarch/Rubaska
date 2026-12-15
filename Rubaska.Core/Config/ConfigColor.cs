using System;
using Microsoft.Xna.Framework;

namespace Rubaska.Core.Config;

static class ConfigColor
{
    public static Color Parse(string hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return fallback;

        try
        {
            string value = hex.TrimStart('#');
            if (value.Length == 6)
                value += "FF";

            return new Color(
                Convert.ToByte(value.Substring(0, 2), 16),
                Convert.ToByte(value.Substring(2, 2), 16),
                Convert.ToByte(value.Substring(4, 2), 16),
                Convert.ToByte(value.Substring(6, 2), 16));
        }
        catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException or ArgumentNullException)
        {
            Console.WriteLine($"Invalid color '{hex}', falling back to {fallback}.");
            return fallback;
        }
    }
}
