using Games.Core.Specs;

namespace Games.Core.Battle
{
    // docs/app/battle-screen.md#nộ-đầy-thanh-nộ-chớp
    public sealed class PowerBlink
    {
        public int Count { get; private set; }

        public static bool Full(int power, int max) => power >= max;

        public void Step(bool full)
        {
            if (Count >= 1) Count--;
            else if (full) Count = BattleBarSpec.BlinkSet;
        }

        public bool Hidden => Count >= 1;
    }
}
