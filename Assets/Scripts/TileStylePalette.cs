using System;
using UnityEngine;

namespace Puzzle2048
{
    /// <summary>
    /// Visual style entry for a specific tile power-of-two value.
    /// </summary>
    [Serializable]
    public struct TileStyle
    {
        public Color BackgroundColor;
        public Color TextColor;
        public float FontSize;

        public TileStyle(Color backgroundColor, Color textColor, float fontSize)
        {
            BackgroundColor = backgroundColor;
            TextColor = textColor;
            FontSize = fontSize;
        }
    }

    /// <summary>
    /// Color palette and font sizing for 2048 tiles and board surfaces.
    /// </summary>
    public static class TileStylePalette
    {
        public static readonly Color ScreenBackground = Hex("#FAF8EF");
        public static readonly Color BoardBackground = Hex("#BBADA0");
        public static readonly Color EmptyCellBackground = Hex("#CDC1B4");
        public static readonly Color PrimaryText = Hex("#776E65");
        public static readonly Color LightText = Hex("#F9F6F2");

        public static TileStyle GetStyle(int value)
        {
            return value switch
            {
                2 => new TileStyle(Hex("#EEE4DA"), PrimaryText, 64f),
                4 => new TileStyle(Hex("#EDE0C8"), PrimaryText, 64f),
                8 => new TileStyle(Hex("#F2B179"), LightText, 64f),
                16 => new TileStyle(Hex("#F59563"), LightText, 58f),
                32 => new TileStyle(Hex("#F67C5F"), LightText, 58f),
                64 => new TileStyle(Hex("#F65E3B"), LightText, 58f),
                128 => new TileStyle(Hex("#EDCF72"), LightText, 48f),
                256 => new TileStyle(Hex("#EDCC61"), LightText, 48f),
                512 => new TileStyle(Hex("#EDC850"), LightText, 48f),
                1024 => new TileStyle(Hex("#EDC53F"), LightText, 38f),
                2048 => new TileStyle(Hex("#EDC22E"), LightText, 38f),
                _ => new TileStyle(Hex("#3C3A32"), LightText, value >= 10000 ? 30f : 36f)
            };
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color parsed) ? parsed : Color.white;
        }
    }
}
