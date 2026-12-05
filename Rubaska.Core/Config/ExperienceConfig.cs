namespace Rubaska.Core.Config;

class ExperienceConfig
{
    public float BaseXpToLevel { get; set; } = 5f;
    public float XpPerLevel { get; set; } = 3f;
    public float PickupRadius { get; set; } = 90f;
    public float PickupSpeed { get; set; } = 420f;
    public int CardCount { get; set; } = 3;

    public void CopyFrom(ExperienceConfig other)
    {
        BaseXpToLevel = other.BaseXpToLevel;
        XpPerLevel = other.XpPerLevel;
        PickupRadius = other.PickupRadius;
        PickupSpeed = other.PickupSpeed;
        CardCount = other.CardCount;
    }
}