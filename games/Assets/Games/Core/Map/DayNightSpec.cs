namespace Games.Core.Map
{
    // docs/app/events/06-map-mobs.md#toạ-độ-và-di-chuyển
    public static class DayNightSpec
    {
        public const int DayStart = 6, DayEnd = 18;
        public const int DuskStart = 19, DuskEnd = 21;
        public const int DuskLight = -25, NightLight = -40;
        public const uint DuskTint = 0xFFD4B4, NightTint = 0x4D619E;
        public const int LightRange = 100;
        public const long DayMillis = 86400000L, HourMillis = 3600000L, MinuteMillis = 60000L;
        public const long UtcOffsetMillis = 25200000L;
        public const int MaxTier = 4, TintTiers = 0x16;
    }
}
