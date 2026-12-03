namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#ngôi-sao-x2-exp
    public static class HudEffectSpec
    {
        public const float X = 88, Y = 78, Step = 32;
        public const float StarW = 65 / Tier, StarH = 58 / Tier;
        public const int Tier = 2;
        public const float TextSize = 14, TextW = 80;
        public const int TextAt = 6, TextReset = 1;
        public const int MsPerSecond = 1000, SecondsPerMinute = 60, MinutesPerHour = 60, HoursPerDay = 24;
        public const string Seconds = "s", Minutes = "m", Hours = "h", Days = "d";
        public const int X2ExpKind = 1;
        public const string X2ExpArt = "unclassified/200000";
    }
}
