using System.Collections.Generic;
using Games.Core.Lucky;
using Games.Core.Net;

namespace Games.Core.Spend
{
    /// <summary>Trạng thái đợt Mốc tiêu Kim (byte đầu của SpendInfo).</summary>
    public enum SpendEventState
    {
        /// <summary>Không có đợt: tab Quà tri ân ẩn.</summary>
        Off = 0,
        Upcoming = 1,
        Running = 2,
    }

    /// <summary>Một mốc: tiêu đủ <see cref="Need"/> Kim trong đợt thì bấm Nhận quà.</summary>
    public sealed class SpendMilestone
    {
        public readonly uint Id, Need;

        /// <summary>0 chưa đủ, 1 nhận được, 2 đã nhận.</summary>
        public readonly int Status;

        public readonly IReadOnlyList<LuckyCard> Items;

        public SpendMilestone(uint id, uint need, int status, IReadOnlyList<LuckyCard> items)
        {
            Id = id;
            Need = need;
            Status = status;
            Items = items;
        }
    }

    /// <summary>SpendInfo đã đọc: đợt, số Kim đã tiêu trong đợt, ghi chú của server, các mốc theo số Kim tăng dần.</summary>
    public sealed class SpendInfo
    {
        public static readonly SpendInfo Off = new SpendInfo(SpendEventState.Off, 0, 0, 0, "", new SpendMilestone[0]);

        public readonly SpendEventState State;

        /// <summary>ms Unix.</summary>
        public readonly ulong StartMs, EndMs;

        public readonly ulong Total;
        public readonly string Note;
        public readonly IReadOnlyList<SpendMilestone> Milestones;

        public SpendInfo(SpendEventState state, ulong startMs, ulong endMs, ulong total, string note, IReadOnlyList<SpendMilestone> milestones)
        {
            State = state;
            StartMs = startMs;
            EndMs = endMs;
            Total = total;
            Note = note;
            Milestones = milestones;
        }
    }

    /// <summary>Gói Mốc tiêu Kim (game-server/docs/rules/spend.md#gói). Vector byte: game-server/tests/vectors/protocol.txt.</summary>
    public static class SpendMessages
    {
        /// <summary>Mã mốc 0 của SpendClaim: mọi mốc đang nhận được.</summary>
        public const uint All = 0;

        /// <summary>SpendClaim (C2S 270): <c>u32 mã mốc</c>.</summary>
        public static byte[] Claim(uint id) => new PacketWriter().U32(id).ToArray();

        /// <summary>
        /// SpendInfo (S2C 270): <c>u8 trạng thái</c> (0: hết gói), <c>u64 bắt đầu, u64 kết thúc, u64 đã tiêu, str ghi chú, u8 n, n × mốc</c>;
        /// mốc <c>u32 mã, u32 số Kim cần, u8 trạng thái, u8 m, m × {u32 mã món, str tên, u32 số lượng, u8 khoá}</c>. Trạng thái lạ coi như
        /// không có đợt.
        /// </summary>
        public static SpendInfo Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            int state = r.U8();
            if (state != (int)SpendEventState.Upcoming && state != (int)SpendEventState.Running) return SpendInfo.Off;
            ulong start = r.U64(), end = r.U64(), total = r.U64();
            string note = r.Str();
            int n = r.U8();
            var list = new List<SpendMilestone>(n);
            for (int i = 0; i < n; i++)
            {
                uint id = r.U32(), need = r.U32();
                int status = r.U8(), m = r.U8();
                var items = new List<LuckyCard>(m);
                for (int k = 0; k < m; k++) items.Add(new LuckyCard(r.U32(), r.Str(), r.U32(), r.U8() != 0));
                list.Add(new SpendMilestone(id, need, status, items));
            }
            r.End();
            return new SpendInfo((SpendEventState)state, start, end, total, note, list);
        }
    }
}
