using Games.Core.Specs;

namespace Games.Core.Battle
{
    // docs/app/battle-screen.md#nhịp-bước-của-hình-sqjv
    public sealed class StepPacer
    {
        int _carry;

        public int Next()
        {
            int sum = _carry + BattleFlowSpec.Pace.Steps;
            _carry = sum % BattleFlowSpec.Pace.Ticks;
            return sum / BattleFlowSpec.Pace.Ticks;
        }
    }
}
