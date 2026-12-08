using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Match3;

namespace Games.Core.Battle.Rules
{
    /// <summary>
    /// Nhịp hoạt cảnh của <see cref="BattleFlow"/>: số tick chờ của viên rơi, kỹ năng, biển báo lượt; luật âm thanh và biển báo lượt.
    /// Hàm thuần, số lấy từ <see cref="BattleFlowSpec"/> và <see cref="BattleBoardSpec"/>.
    /// </summary>
    public static class BattlePacing
    {
        public static int DropTicks(int distance)
        {
            int s = 0, n = 0, v = BattleBoardSpec.FallStep;
            while (s < distance)
            {
                s += v;
                n++;
                v += BattleBoardSpec.FallStep;
            }
            return n;
        }

        /// <summary>Số tick chờ sau khi đợt <paramref name="w"/> rơi xong (trạng thái Drop).</summary>
        public static int DropWait(Wave w, int size) => DropTicks(BattleBoardSpec.Cell * DropRows(w, size)) + BattleFlowSpec.DropExtra;

        // docs/app/battle-skills.md#chờ-sau-kỹ-năng-sqnca46
        /// <param name="skillWait">Wait returned by the skill script (<c>a74</c>).</param>
        public static int CastWait(int code, int skillWait) =>
            StepPacer.Ticks(Math.Max(skillWait, code == BattleFlowSpec.Cast.Phoenix ? BattleFlowSpec.Cast.PhoenixFloor : 0) + BattleFlowSpec.Cast.Add);

        public static int DropRows(Wave w, int size)
        {
            int rows = 0;
            foreach (Fall f in w.Falls) rows = Math.Max(rows, f.To / size - f.From / size);
            foreach ((int cell, int start) in SpawnStarts(w, size)) rows = Math.Max(rows, cell / size - start);
            return rows;
        }

        public static List<(int cell, int startRow)> SpawnStarts(Wave w, int size)
        {
            var list = new List<(int, int)>();
            var perColumn = new int[size];
            foreach (Spawn s in w.Spawns)
            {
                int c = s.Cell % size;
                list.Add((s.Cell, BattleBoardSpec.RefillStartRow - perColumn[c]));
                perColumn[c]++;
            }
            return list;
        }

        // docs/app/battle-screen.md#máy-trạng-thái-sqnc
        public static int TurnWait(int side, bool changed) =>
            side == 1 ? BattleFlowSpec.TurnWaitMob : changed ? BattleFlowSpec.TurnWaitPlayer : 0;

        // docs/app/battle-screen.md#biển-báo-lượt-commhosqd
        public static bool TurnBanner(bool changed, int kind) => changed && BattleFlowSpec.NoBannerKinds.IndexOf(kind) < 0;

        // docs/app/battle-screen.md#lượt-của-đối-thủ
        public static bool TurnSound(bool changed, int kind) => changed && kind != BattleFlowSpec.NoTurnSoundKind;

        /// <summary>
        /// Trạng thái kế của các trạng thái chỉ chờ hết nhịp rồi đi tiếp (không xét gì thêm); null với trạng thái cần xét
        /// (<c>Fill</c>, <c>Swap</c>, <c>Input</c>, <c>Idle</c>, <c>Skill</c>, <c>End</c>, <c>Leave</c>).
        /// </summary>
        // docs/app/battle-screen.md#máy-trạng-thái-sqnc
        public static BattleState? Follows(BattleState s)
        {
            switch (s)
            {
                case BattleState.SwapBack: return BattleState.Idle;
                case BattleState.Clear: return BattleState.Drop;
                case BattleState.Drop: return BattleState.Scan;
                case BattleState.Scan: return BattleState.Clear;
                case BattleState.Turn: return BattleState.Input;
                case BattleState.NewBoard: return BattleState.Fill;
                case BattleState.NoMove: return BattleState.NewBoard;
                case BattleState.Item: return BattleState.Idle;
                default: return null;
            }
        }

        /// <summary>Trạng thái có đồng hồ lượt chạy (đổi chỗ, đổi lại, biển báo lượt, chờ nước).</summary>
        public static bool ClockRuns(BattleState s) =>
            s == BattleState.Swap || s == BattleState.SwapBack || s == BattleState.Turn || s == BattleState.Input;
    }
}
