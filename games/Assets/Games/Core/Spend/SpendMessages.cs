using System.Collections.Generic;
using Games.Core.Lucky;
using Games.Core.Net;
using Games.Core.Welfare;

namespace Games.Core.Spend
{
    /// <summary>
    /// Loại mốc của Phúc lợi: Mốc tiêu (Kim đã tiêu, gói 270) hay Mốc nạp (tiền đã nạp tính bằng đồng, gói 271). Hai loại cùng bố cục gói
    /// (<see cref="SpendMessages"/>), cùng trang, cùng chữ chung <c>spend.text.*</c>; khác mã gói, chữ riêng (nhãn, tổng, thẻ, thanh) và
    /// phần chờ trả lời của <see cref="WelfareBox"/>.
    /// </summary>
    public sealed class SpendKind
    {
        public static readonly SpendKind Spend = new SpendKind("Spend", Opcodes.S2C.SpendInfo, Opcodes.C2S.SpendClaim, WelfareBox.SpendPart,
            "spend.text.header", "spend.text.total", "spend.text.need", "spend.text.next");

        public static readonly SpendKind Topup = new SpendKind("Topup", Opcodes.S2C.TopupInfo, Opcodes.C2S.TopupClaim, WelfareBox.TopupPart,
            "spend.topup.header", "spend.topup.total", "spend.topup.need", "spend.topup.next");

        /// <summary>Đầu tên node của trang ("SpendCards", "TopupNote"…).</summary>
        public readonly string Name;

        public readonly int InfoOpcode, ClaimOpcode;

        /// <summary>Phần của <see cref="WelfareBox"/>: bấm nhận thì chờ trả lời ở đây.</summary>
        public readonly int Part;

        /// <summary>Khoá chữ riêng của loại: nhãn đầu trang, tổng đã tiêu (đã nạp), nhãn thẻ mốc, thanh tiến độ.</summary>
        public readonly string HeaderKey, TotalKey, NeedKey, NextKey;

        SpendKind(string name, int infoOpcode, int claimOpcode, int part, string headerKey, string totalKey, string needKey, string nextKey)
        {
            Name = name;
            InfoOpcode = infoOpcode;
            ClaimOpcode = claimOpcode;
            Part = part;
            HeaderKey = headerKey;
            TotalKey = totalKey;
            NeedKey = needKey;
            NextKey = nextKey;
        }
    }

    /// <summary>Trạng thái đợt Mốc tiêu Kim hay Mốc nạp (byte đầu của SpendInfo, TopupInfo).</summary>
    public enum SpendEventState
    {
        /// <summary>Không có đợt: tab ẩn.</summary>
        Off = 0,
        Upcoming = 1,
        Running = 2,
    }

    /// <summary>Một mốc: tiêu đủ <see cref="Need"/> Kim (Mốc nạp: nạp đủ <see cref="Need"/> đồng) trong đợt thì bấm Nhận quà.</summary>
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

    /// <summary>SpendInfo (TopupInfo) đã đọc: đợt, số Kim đã tiêu (số đồng đã nạp) trong đợt, ghi chú của server, các mốc theo số cần tăng dần.</summary>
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

    /// <summary>Gói Mốc tiêu Kim (game-server/docs/rules/spend.md#gói) và Mốc nạp (cùng bố cục, mã gói 271, số tiền tính bằng đồng). Vector
    /// byte: game-server/tests/vectors/protocol.txt.</summary>
    public static class SpendMessages
    {
        /// <summary>Mã mốc 0 của SpendClaim: mọi mốc đang nhận được.</summary>
        public const uint All = 0;

        /// <summary>SpendClaim (C2S 270), TopupClaim (C2S 271): <c>u32 mã mốc</c>.</summary>
        public static byte[] Claim(uint id) => new PacketWriter().U32(id).ToArray();

        /// <summary>
        /// SpendInfo (S2C 270), TopupInfo (S2C 271): <c>u8 trạng thái</c> (0: hết gói), <c>u64 bắt đầu, u64 kết thúc, u64 đã tiêu (đã nạp),
        /// str ghi chú, u8 n, n × mốc</c>; mốc <c>u32 mã, u32 số cần, u8 trạng thái, u8 m, m × {u32 mã món, str tên, u32 số lượng, u8 khoá}</c>.
        /// Trạng thái lạ coi như không có đợt.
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
