using System;
using F = Games.Core.Specs.BattleFighterSpec;

namespace Games.Core.Battle
{
    // docs/app/battle-fighters.md#chuỗi-xung-rung-máy
    public sealed class CritVibration
    {
        int _d = -1;

        public event Action<int, int> Pulse;

        public bool Running => _d >= 0;

        public void Start()
        {
            _d = 0;
            Fire(0);
        }

        public void Step()
        {
            if (_d < 0) return;
            _d++;
            if (_d % F.Shake.VibrateGap != 0) return;
            int i = _d / F.Shake.VibrateGap;
            Fire(i);
            if (i >= F.Shake.VibrateMs.Length - 1) _d = -1;
        }

        void Fire(int i) => Pulse?.Invoke(F.Shake.VibrateMs[i], F.Shake.VibrateStrength[i]);
    }
}
