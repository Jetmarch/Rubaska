using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rubaska.Core.Config;

/// <summary>
/// A weapon's "effect" field: either a string id referencing
/// Config/effects/status/&lt;id&gt;.json, or an inline <see cref="StatusEffectConfig"/>
/// object defined directly on the weapon.
/// </summary>
[JsonConverter(typeof(WeaponEffectReferenceConverter))]
class WeaponEffectReference
{
    public string ConfigId { get; }
    public StatusEffectConfig Inline { get; }

    public WeaponEffectReference(string configId)
    {
        ConfigId = configId;
    }

    public WeaponEffectReference(StatusEffectConfig inline)
    {
        Inline = inline;
    }
}

class WeaponEffectReferenceConverter : JsonConverter<WeaponEffectReference>
{
    public override WeaponEffectReference Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
            return new WeaponEffectReference(reader.GetString());

        if (reader.TokenType == JsonTokenType.StartObject)
            return new WeaponEffectReference(JsonSerializer.Deserialize<StatusEffectConfig>(ref reader, options));

        throw new JsonException("Weapon 'effect' must be a status effect id string or an inline object.");
    }

    public override void Write(Utf8JsonWriter writer, WeaponEffectReference value, JsonSerializerOptions options)
    {
        if (value.ConfigId != null)
            writer.WriteStringValue(value.ConfigId);
        else
            JsonSerializer.Serialize(writer, value.Inline, options);
    }
}
