using Games.Core.Specs;

namespace Games.Core.Battle
{
    // docs/app/battle-fighters.md#rung-màn-khi-đòn-nặng
    public sealed class ScreenShake
    {
        int _ticksLeft;

        public int X { get; private set; }
        public int Y { get; private set; }

        public void Start() => _ticksLeft = BattleFighterSpec.Shake.Ticks;

        public void Step()
        {
            if (_ticksLeft > 0) _ticksLeft--;
            X = _ticksLeft > 0 ? BattleFighterSpec.Shake.X[_ticksLeft % BattleFighterSpec.Shake.X.Length] : 0;
            Y = _ticksLeft > 0 ? BattleFighterSpec.Shake.Y[_ticksLeft % BattleFighterSpec.Shake.Y.Length] : 0;
        }
    }
}
