using System;
using Games.Core.Specs;

namespace Games.Core.Battle
{
    // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
    public static class MapAutoFarm
    {
        public static int TargetMob = BattleFlowSpec.AutoStop.NoTarget;
        public static string Q;
        public static int Phase = BattleFlowSpec.AutoStop.Idle;
        public static long I;
        public static bool HoldingKey;
        public static Action<int> KeyUp;
        public static Func<bool> PathWalking;
        public static Action StopPathWalk;

        public static void Stop(long nowMs)
        {
            ReleaseKey();
            if (PathWalking != null && PathWalking()) StopPathWalk?.Invoke();
            TargetMob = BattleFlowSpec.AutoStop.NoTarget;
            Q = null;
            Phase = BattleFlowSpec.AutoStop.Idle;
            I = nowMs;
        }

        static void ReleaseKey()
        {
            if (!HoldingKey) return;
            KeyUp?.Invoke(BattleFlowSpec.AutoStop.HeldKey);
            HoldingKey = false;
        }

        // docs/app/checklist/05-skill-select-logic.md#sửa-sau-xác-minh-lần-4
        public static void Reset(long nowMs)
        {
            Stop(nowMs);
            AutoPlay.Clear();
        }
    }
}
