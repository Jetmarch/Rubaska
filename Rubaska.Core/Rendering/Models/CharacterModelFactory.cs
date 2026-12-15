using System;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core.Rendering.Models;

static class CharacterModelFactory
{
    public static ICharacterModel Create(GraphicsDevice device, ContentManager content, string modelKey)
    {
        if (!string.IsNullOrWhiteSpace(modelKey) && !modelKey.Equals("procedural", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                Model model = content.Load<Model>(modelKey);
                return new AssetCharacterModel(model);
            }
            catch (ContentLoadException ex)
            {
                Console.WriteLine($"Character model '{modelKey}' could not be loaded ({ex.Message}); using procedural model.");
            }
        }

        return new ProceduralCharacterModel(device);
    }
}
