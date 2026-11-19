using UnityEngine;

namespace TteokBangatgan.Phone.Games
{
    /// <summary>
    /// TempleOS 공식 16색 표준 팔레트 (Adam/Gr/GrPalette.HC gr_palette_std).
    /// </summary>
    public static class TemplePalette
    {
        public const byte BLACK = 0;
        public const byte BLUE = 1;
        public const byte GREEN = 2;
        public const byte CYAN = 3;
        public const byte RED = 4;
        public const byte PURPLE = 5;
        public const byte BROWN = 6;
        public const byte LTGRAY = 7;
        public const byte DKGRAY = 8;
        public const byte LTBLUE = 9;
        public const byte LTGREEN = 10;
        public const byte LTCYAN = 11;
        public const byte LTRED = 12;
        public const byte LTPURPLE = 13;
        public const byte YELLOW = 14;
        public const byte WHITE = 15;
        public const byte TRANSPARENT = 0xFF;

        // Adam/Gr/GrPalette.HC: gr_palette_std[16] (CBGR48 -> 8-bit sRGB)
        public static readonly Color32[] Colors = new Color32[16]
        {
            new Color32(0x00, 0x00, 0x00, 0xFF), // 0  BLACK
            new Color32(0x00, 0x00, 0xAA, 0xFF), // 1  BLUE
            new Color32(0x00, 0xAA, 0x00, 0xFF), // 2  GREEN
            new Color32(0x00, 0xAA, 0xAA, 0xFF), // 3  CYAN
            new Color32(0xAA, 0x00, 0x00, 0xFF), // 4  RED
            new Color32(0xAA, 0x00, 0xAA, 0xFF), // 5  PURPLE
            new Color32(0xAA, 0x55, 0x00, 0xFF), // 6  BROWN
            new Color32(0xAA, 0xAA, 0xAA, 0xFF), // 7  LTGRAY
            new Color32(0x55, 0x55, 0x55, 0xFF), // 8  DKGRAY
            new Color32(0x55, 0x55, 0xFF, 0xFF), // 9  LTBLUE
            new Color32(0x55, 0xFF, 0x55, 0xFF), // 10 LTGREEN
            new Color32(0x55, 0xFF, 0xFF, 0xFF), // 11 LTCYAN
            new Color32(0xFF, 0x55, 0x55, 0xFF), // 12 LTRED
            new Color32(0xFF, 0x55, 0xFF, 0xFF), // 13 LTPURPLE
            new Color32(0xFF, 0xFF, 0x55, 0xFF), // 14 YELLOW
            new Color32(0xFF, 0xFF, 0xFF, 0xFF), // 15 WHITE
        };

        public static Color32 Get(byte index)
        {
            if (index == TRANSPARENT) return new Color32(0, 0, 0, 0);
            return Colors[index & 0x0F];
        }
    }
}
