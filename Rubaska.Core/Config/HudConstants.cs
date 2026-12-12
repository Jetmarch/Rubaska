using Microsoft.Xna.Framework;

namespace Rubaska.Core.Config;

static class HudConstants
{
    public const int Margin = 12;

    public const int HealthBarWidth = 160;
    public const int HealthBarHeight = 18;
    public const int HealthBarBorder = 2;
    public const int HealthTextOffset = 8;

    public const int XpBarHeight = 10;
    public const int XpBarSpacing = 4;

    public const int AbilitySlotCount = 3;
    public const int AbilitySlotSize = 40;
    public const int AbilitySlotSpacing = 8;
    public const int AbilitySlotBorder = 2;

    public static readonly Color HealthBarFrameColor = new Color(255, 255, 255, 160);
    public static readonly Color HealthBarBackgroundColor = new Color(0, 0, 0, 128);
    public static readonly Color HealthFullColor = new Color(80, 200, 80);
    public static readonly Color HealthEmptyColor = new Color(200, 50, 50);
    public static readonly Color XpBarFillColor = new Color(90, 170, 240);

    public static readonly Color AbilitySlotFrameColor = new Color(255, 255, 255, 96);
    public static readonly Color AbilitySlotBackgroundColor = new Color(0, 0, 0, 96);
    public static readonly Color ActiveSlotFrameColor = new Color(255, 255, 255, 210);
    public static readonly Color ActiveSlotOverlayColor = new Color(0, 0, 0, 185);

    public static readonly Color DashSlotReadyFrameColor = new Color(120, 220, 230, 220);
    public static readonly Color DashIconColor = new Color(110, 210, 230);
}
