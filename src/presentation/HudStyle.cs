using Godot;

namespace TankArena.Presentation;

internal static class HudStyle
{
    internal static readonly Color Surface = new(0.035f, 0.065f, 0.105f, 0.94f);
    internal static readonly Color Edge = new(0.27f, 0.40f, 0.53f);
    internal static readonly Color Muted = new(0.68f, 0.77f, 0.86f);
    internal static readonly Color Mint = new(0.36f, 0.95f, 0.80f);
    internal static readonly Color Coral = new(1f, 0.49f, 0.54f);
    internal static readonly Color Violet = new(0.76f, 0.66f, 1f);

    internal static StyleBoxFlat Box(Color color, int radius, int horizontal = 0, int vertical = 0)
    {
        var style = new StyleBoxFlat
        {
            BgColor = color,
            ContentMarginLeft = horizontal,
            ContentMarginRight = horizontal,
            ContentMarginTop = vertical,
            ContentMarginBottom = vertical
        };
        style.SetCornerRadiusAll(radius);
        return style;
    }

    internal static StyleBoxFlat Card(Color accent, int horizontal = 14, int vertical = 8)
    {
        var style = Box(Surface, 10, horizontal, vertical);
        style.BorderColor = accent;
        style.SetBorderWidthAll(1);
        return style;
    }

    internal static void StyleLabel(Label label, int fontSize, Color color)
    {
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
    }
}
