using Games.Core.Battle.Rules;

namespace Games.Core.Battle.Presentation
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

        // docs/app/battle-skills.md#chờ-sau-kỹ-năng-sqnca46
        public static int Ticks(int steps) =>
            steps < 1 ? steps : (BattleFlowSpec.Pace.Ticks * steps + BattleFlowSpec.Pace.Ticks) / BattleFlowSpec.Pace.Steps;
    }
}
