using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Lucky
{
    /// <summary>Một thẻ của Lật hình may mắn: ô của lưới hay một món đã nhận (mã của server, tiền 40–42).</summary>
    public readonly struct LuckyCard
    {
        public readonly uint ItemId;
        public readonly string Name;
        public readonly uint Quantity;
        public readonly bool Locked;

        public LuckyCard(uint item, string name, uint quantity, bool locked)
        {
            ItemId = item;
            Name = name ?? "";
            Quantity = quantity;
            Locked = locked;
        }
    }

    /// <summary>LuckyResult đã đọc: lưới 9 thẻ của lượt cuối, các món đã nhận và chữ "Bạn nhận được: …" (hay lời từ chối).</summary>
    public sealed class LuckyResult
    {
        public bool Ok;
        public int Mode, Cell;
        public List<LuckyCard> Board = new List<LuckyCard>();
        public List<LuckyCard> Rewards = new List<LuckyCard>();
        public string Text = "";
    }

    /// <summary>Trạng thái đợt thưởng mốc (byte đầu của LuckyMilestones).</summary>
    public enum LuckyEventState
    {
        /// <summary>Không có đợt (hay không có mốc): cửa sổ không hiện gì về mốc.</summary>
        Off = 0,
        Upcoming = 1,
        Running = 2,
        Ended = 3,
    }

    /// <summary>Một mốc của đợt: lật đủ <see cref="Need"/> lượt trong đợt thì server gửi các món vào Hòm thư.</summary>
    public sealed class LuckyMilestone
    {
        public readonly uint Id, Need;
        public readonly bool Sent;
        public readonly IReadOnlyList<LuckyCard> Items;

        public LuckyMilestone(uint id, uint need, bool sent, IReadOnlyList<LuckyCard>? items)
        {
            Id = id;
            Need = need;
            Sent = sent;
            Items = items ?? new LuckyCard[0];
        }
    }

    /// <summary>LuckyMilestones đã đọc: đợt, số lượt đã lật trong đợt, các mốc theo số lượt tăng dần.</summary>
    public sealed class LuckyEventInfo
    {
        public readonly LuckyEventState State;

        /// <summary>ms Unix; 0 khi tắt.</summary>
        public readonly ulong StartMs, EndMs;

        public readonly uint Flips;
        public readonly IReadOnlyList<LuckyMilestone> Milestones;

        public LuckyEventInfo(LuckyEventState state, ulong startMs, ulong endMs, uint flips, IReadOnlyList<LuckyMilestone>? milestones)
        {
            State = state;
            StartMs = startMs;
            EndMs = endMs;
            Flips = flips;
            Milestones = milestones ?? new LuckyMilestone[0];
        }

        /// <summary>Chưa có gói nào: tắt.</summary>
        public static readonly LuckyEventInfo Off = new LuckyEventInfo(LuckyEventState.Off, 0, 0, 0, null);
    }

    /// <summary>
    /// Gói Lật hình may mắn (game-server/docs/rules/lucky.md; như <c>c2s/1189</c>, <c>s2c/1189</c> của game gốc, bằng chứng
    /// captures/evidence-luckyflip-0212). Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class LuckyMessages
    {
        /// <summary>Chọn: một lượt.</summary>
        public const int Single = 0;

        /// <summary>Lật x10.</summary>
        public const int Batch = 1;

        /// <summary>LuckyFlip (C2S 200): <c>u8 chế độ (0 Chọn, 1 Lật x10), u8 ô (0–8)</c>.</summary>
        public static byte[] Flip(int mode, int cell) => new PacketWriter().U8(mode).U8(cell).ToArray();

        public static (int mode, int cell) Flip(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U8(), r.U8());
            r.End();
            return v;
        }

        /// <summary>
        /// LuckyResult (S2C 200): <c>u8 được, u8 chế độ, u8 ô, u8 n, n × thẻ, u8 m, m × thẻ, str chữ</c>; thẻ
        /// <c>u32 mã, str tên, u32 số lượng, u8 khoá</c>. Không được thì n = m = 0 và chữ là lời từ chối (server gửi thêm Notice).
        /// </summary>
        public static LuckyResult Result(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new LuckyResult { Ok = r.U8() == 1, Mode = r.U8(), Cell = r.U8() };
            Cards(r, v.Board);
            Cards(r, v.Rewards);
            v.Text = r.Str();
            r.End();
            return v;
        }

        public static byte[] Result(LuckyResult v)
        {
            var w = new PacketWriter().U8(v.Ok ? 1 : 0).U8(v.Mode).U8(v.Cell);
            Cards(w, v.Board);
            Cards(w, v.Rewards);
            return w.Str(v.Text ?? "").ToArray();
        }

        /// <summary>LuckyMilestones (C2S 201, giao thức 16): rỗng, gửi khi mở cửa sổ.</summary>
        public static byte[] MilestonesRequest() => new byte[0];

        /// <summary>
        /// LuckyMilestones (S2C 201, giao thức 16): <c>u8 trạng thái, u64 bắt đầu, u64 kết thúc, u32 đã lật trong đợt, u8 n, n × mốc</c>;
        /// mốc <c>u32 mã, u32 số lượt cần, u8 đã gửi, u8 m, m × thẻ</c> (thẻ như LuckyResult). Trạng thái lạ coi như tắt.
        /// </summary>
        public static LuckyEventInfo Milestones(byte[] payload)
        {
            var r = new PacketReader(payload);
            int state = r.U8();
            ulong start = r.U64(), end = r.U64();
            uint flips = r.U32();
            int n = r.U8();
            var list = new List<LuckyMilestone>(n);
            for (int i = 0; i < n; i++)
            {
                uint id = r.U32(), need = r.U32();
                bool sent = r.U8() != 0;
                var items = new List<LuckyCard>();
                Cards(r, items);
                list.Add(new LuckyMilestone(id, need, sent, items));
            }
            r.End();
            var s = state >= (int)LuckyEventState.Off && state <= (int)LuckyEventState.Ended ? (LuckyEventState)state : LuckyEventState.Off;
            return new LuckyEventInfo(s, start, end, flips, list);
        }

        public static byte[] Milestones(LuckyEventInfo v)
        {
            var w = new PacketWriter().U8((int)v.State).U64(v.StartMs).U64(v.EndMs).U32(v.Flips).U8(v.Milestones.Count);
            foreach (LuckyMilestone m in v.Milestones)
            {
                w.U32(m.Id).U32(m.Need).U8(m.Sent ? 1 : 0);
                Cards(w, m.Items);
            }
            return w.ToArray();
        }

        static void Cards(PacketReader r, List<LuckyCard> into)
        {
            int n = r.U8();
            for (int i = 0; i < n; i++) into.Add(new LuckyCard(r.U32(), r.Str(), r.U32(), r.U8() != 0));
        }

        static void Cards(PacketWriter w, IReadOnlyList<LuckyCard> list)
        {
            w.U8(list.Count);
            foreach (LuckyCard c in list) w.U32(c.ItemId).Str(c.Name ?? "").U32(c.Quantity).U8(c.Locked ? 1 : 0);
        }
    }
}
