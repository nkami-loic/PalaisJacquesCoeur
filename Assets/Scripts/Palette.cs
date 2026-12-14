using UnityEngine;

/// Source unique des couleurs (voir Docs/ART_BIBLE.md).
public static class Palette
{
    public static readonly Color Stone = Hex("#C9B28A");
    public static readonly Color StoneDark = Hex("#8C7A5E");
    public static readonly Color Slate = Hex("#2E3A52");
    public static readonly Color Sky = Hex("#0A1028");
    public static readonly Color Wood = Hex("#5A3A22");
    public static readonly Color Red = Hex("#8E1F1F");
    public static readonly Color Blue = Hex("#1C3478");
    public static readonly Color Gold = Hex("#E0B04A");
    public static readonly Color Linen = Hex("#D9CFBA");
    public static readonly Color Flame = Hex("#FF9A3C");
    public static readonly Color Moon = Hex("#9DB4E8");
    public static readonly Color WindowGlow = Hex("#FFB45A");

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }
}
