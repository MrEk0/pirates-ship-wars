using UnityEngine;

namespace PSW.Unity
{
    internal static class BattleUi
    {
        internal static readonly Color Ink = Rgb(0x0B2131);
        internal static readonly Color Panel = Rgb(0x143348);
        internal static readonly Color Slate = Rgb(0x225069);
        internal static readonly Color White = Rgb(0xF5FBF6);
        internal static readonly Color Muted = Rgb(0xB0CED9);
        internal static readonly Color Gold = Rgb(0xFFCA61);
        internal static readonly Color Blue = Rgb(0x84D7FF);
        internal static readonly Color Red = Rgb(0xFF9582);
        internal static readonly Color Mint = Rgb(0x7BE5BB);

        internal static Color Rgb(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }
    }
}
