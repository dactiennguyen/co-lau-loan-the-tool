using F = Games.Core.Specs.BattleFighterSpec;

namespace Games.Core.Battle
{
    // docs/app/battle-fighters.md#rung-màn-khi-đòn-nặng
    public sealed class ScreenShake
    {
        int _q;

        public int X { get; private set; }
        public int Y { get; private set; }

        public void Start() => _q = F.Shake.Ticks;

        public void Step()
        {
            if (_q > 0) _q--;
            X = _q > 0 ? F.Shake.X[_q % F.Shake.X.Length] : 0;
            Y = _q > 0 ? F.Shake.Y[_q % F.Shake.Y.Length] : 0;
        }
    }
}
