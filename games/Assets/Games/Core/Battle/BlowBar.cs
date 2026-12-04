using Games.Core.Specs;

namespace Games.Core.Battle
{
    // docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ
    public static class BlowBar
    {
        public static int Width(int elapsedMs, int periodMs)
        {
            int period = periodMs / BattleClockSpec.SecondMs;
            if (period <= 0) return BattleBarSpec.TimeFull;
            int w = elapsedMs / BattleClockSpec.SecondMs * BattleBarSpec.TimeFull / period;
            return w < BattleBarSpec.TimeMin ? BattleBarSpec.TimeMin : w > BattleBarSpec.TimeFull ? BattleBarSpec.TimeFull : w;
        }

        public static bool Full(int width) => width >= BattleBarSpec.TimeFull;
    }
}
