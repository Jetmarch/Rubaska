namespace Rubaska.Core.Config;

/// <summary>
/// Balance data for a single mission, loaded from Config/missions/&lt;id&gt;.json.
/// Currently a placeholder: missions carry only display text, gameplay
/// parameters will be added as the mission system grows.
/// </summary>
class MissionConfig
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    public void CopyFrom(MissionConfig other)
    {
        Name = other.Name;
        Description = other.Description;
    }
}
