using Games.Core.Specs;

namespace Games.Core.World
{
    public static class DayNight
    {
        public const int Day = 1, Dusk = 2, Night = 3;

        public static int Period(int hour)
        {
            if (hour >= DayNightSpec.DayStart && hour <= DayNightSpec.DayEnd) return Day;
            if (hour >= DayNightSpec.DuskStart && hour <= DayNightSpec.DuskEnd) return Dusk;
            return Night;
        }

        public static int Light(int period) => period == Dusk ? DayNightSpec.DuskLight : period == Night ? DayNightSpec.NightLight : 0;

        public static int Tint(int light)
        {
            if (light >= 0) return -1;
            if (light == DayNightSpec.DuskLight) return (int)DayNightSpec.DuskTint;
            if (light == DayNightSpec.NightLight) return (int)DayNightSpec.NightTint;
            int v = 255 * light + 255 * DayNightSpec.LightRange;
            int g = v > -DayNightSpec.LightRange ? v / DayNightSpec.LightRange : 0;
            return g | g << 8 | g << 16;
        }

        public const int Auto = 0;

        public static int Period(int timeOfDay, int hour) => timeOfDay >= Day && timeOfDay <= Night ? timeOfDay : Period(hour);

        public static int Hour(long unixMillis)
        {
            long day = DayNightSpec.DayMillis, ms = unixMillis + DayNightSpec.UtcOffsetMillis;
            long inDay = ms - (ms / day) * day;
            return (int)(inDay / DayNightSpec.HourMillis);
        }

        public static bool Enabled(int assetTier) => assetTier >= 0 && assetTier <= DayNightSpec.MaxTier && ((1 << assetTier) & DayNightSpec.TintTiers) != 0;

        public static int BackdropTint(int hour) => Tint(Light(Period(hour)));

        public static int BackdropTint(long unixMillis, int timeOfDay, bool enabled) =>
            enabled ? Tint(Light(Period(timeOfDay, Hour(unixMillis)))) : -1;
    }
}
