namespace TteokBangatgan.Phone
{
    // Reference canvas units. Canvas Scaler applies the same scale to both axes.
    public static class UiCorners
    {
        // Selected Components.sketch: System/Home Screen, frame 402x874.
        // The current phone screen is 860 - 2*16 = 828 reference units wide.
        public const float HomeScale = 828f / 402f;
        public const float HomeDockWidth = 368f * HomeScale;
        public const float HomeDockHeight = 103f * HomeScale;
        public const float HomeDockRadius = 38f * HomeScale;
        public const float HomeDockBottom = 17f * HomeScale;
        public const float HomeIconSize = 64f * HomeScale;
        public const int Control = 14;
        public const int Row = 20;
        public const int Card = 26;
        public const int Dialogue = 22;
        public const int Dock = 36;
        public const int Island = 26;
    }
}
