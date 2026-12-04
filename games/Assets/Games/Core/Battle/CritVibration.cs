using System;
using Games.Core.Specs;

namespace Games.Core.Battle
{
    // docs/app/battle-fighters.md#chuỗi-xung-rung-máy
    public sealed class CritVibration
    {
        int _tick = -1;

        public event Action<int, int> Pulse;

        public bool Running => _tick >= 0;

        public void Start()
        {
            _tick = 0;
            Fire(0);
        }

        public void Step()
        {
            if (_tick < 0) return;
            _tick++;
            if (_tick % BattleFighterSpec.Shake.VibrateGap != 0) return;
            int i = _tick / BattleFighterSpec.Shake.VibrateGap;
            Fire(i);
            if (i >= BattleFighterSpec.Shake.VibrateMs.Length - 1) _tick = -1;
        }

        void Fire(int i) => Pulse?.Invoke(BattleFighterSpec.Shake.VibrateMs[i], BattleFighterSpec.Shake.VibrateStrength[i]);
    }
}
