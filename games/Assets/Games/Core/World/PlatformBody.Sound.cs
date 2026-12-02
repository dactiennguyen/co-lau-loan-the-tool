using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    // docs/app/events/06-map-mobs.md#âm-thanh-rơi-và-chạm-đất
    public sealed partial class PlatformBody
    {
        public Action<string> Sound;
        int _fallCount;

        public int FallCount => _fallCount;

        void CountFall()
        {
            if (State != MoveState.Fall) return;
            int before = _fallCount;
            _fallCount += SpawnSpec.Sound.FallCountPerTick;
            if (before < SpawnSpec.Sound.FallAt && _fallCount >= SpawnSpec.Sound.FallAt) Sound?.Invoke(SpawnSpec.Sound.Fall);
        }

        void LandSound() => Sound?.Invoke(_fallCount >= SpawnSpec.Sound.FallAt ? SpawnSpec.Sound.LandHeavy : SpawnSpec.Sound.Land);
    }
}
