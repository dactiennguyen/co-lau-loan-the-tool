using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Welfare
{
    /// <summary>Một món quà của Phúc lợi: Xu khóa (trường riêng, u64) và các vật phẩm (mã server, tên, số lượng).</summary>
    public sealed class WelfareGift
    {
        public ulong XuLock;
        public List<WelfareGiftItem> Items = new List<WelfareGiftItem>();
    }

    public readonly struct WelfareGiftItem
    {
        public readonly uint ItemId;
        public readonly string Name;
        public readonly int Quantity;

        public WelfareGiftItem(uint item, string name, int quantity)
        {
            ItemId = item;
            Name = name ?? "";
            Quantity = quantity;
        }
    }

    /// <summary>Một mốc: mã, điều kiện (ngày, cấp, phút), trạng thái (<see cref="WelfareMessages.NotYet"/>, <see cref="WelfareMessages.Ready"/>,
    /// <see cref="WelfareMessages.Claimed"/>), quà.</summary>
    public sealed class WelfareRow
    {
        public uint Id, Need;
        public int Status;
        public WelfareGift Gift = new WelfareGift();
    }

    /// <summary>Một phần (1 mốc tháng, 2 thăng cấp, 3 online): tên, kỳ ("2026-11", "-", "2026-11-20"), tiến độ, các mốc.</summary>
    public sealed class WelfarePart
    {
        public int Part;
        public string Name = "", Period = "";
        public uint Progress;
        public List<WelfareRow> Rows = new List<WelfareRow>();
    }

    /// <summary>WelfareInfo đã đọc: điểm danh tháng (tháng, cờ hôm nay, ngày, số ngày, mặt nạ, giờ reset, quà ngày) và ba phần.</summary>
    public sealed class WelfareInfo
    {
        public string Month = "";
        public bool CheckedToday;
        public int Day, MonthDays;
        /// <summary>Bit <c>ngày − 1</c> của ngày đã điểm danh trong tháng.</summary>
        public uint Days;
        public ulong ResetAt;
        public List<WelfareGift> Gifts = new List<WelfareGift>();
        public List<WelfarePart> Parts = new List<WelfarePart>();

        public WelfarePart Part(int part) => Parts.Find(p => p.Part == part);
    }

    /// <summary>WelfareResult đã đọc: việc (0 điểm danh, 1–3 phần), được, lời, chỉ số quà ngày (<see cref="WelfareMessages.NoPick"/>), mốc đã nhận.</summary>
    public sealed class WelfareResult
    {
        public int What;
        public bool Ok;
        public string Text = "";
        public int Pick = WelfareMessages.NoPick;
        public List<uint> Claimed = new List<uint>();
    }

    /// <summary>
    /// Gói Phúc lợi (game-server/docs/rules/welfare.md, encoder ở game-server/crates/server/src/packets/welfare): WelfareOpen (C2S 120),
    /// WelfareCheckIn (C2S 121), WelfareClaim (C2S 122), WelfareInfo (S2C 120), WelfareResult (S2C 121), WelfareDots (S2C 122).
    /// Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class WelfareMessages
    {
        /// <summary>Việc của WelfareResult; 1–3 cũng là phần của WelfareClaim.</summary>
        public const int CheckIn = 0, Month = 1, Level = 2, Online = 3;

        /// <summary>Mã mốc 0 trong WelfareClaim: mọi mốc đang nhận được của phần đó.</summary>
        public const uint All = 0;

        /// <summary>Trạng thái mốc như game gốc.</summary>
        public const int NotYet = 0, Ready = 1, Claimed = 2;

        /// <summary>Chỉ số quà ngày khi không phải điểm danh hay không được.</summary>
        public const int NoPick = 255;

        /// <summary>Bit của WelfareDots (bit 0, 3 như <c>s2c/1279</c> của game gốc).</summary>
        public const int DotOnline = 1, DotLevel = 2, DotMonth = 4, DotCheckIn = 8;

        /// <summary>WelfareOpen, WelfareCheckIn: rỗng.</summary>
        public static byte[] Empty() => new byte[0];

        /// <summary>WelfareClaim (C2S 122): <c>u8 phần, u32 mã mốc</c> (0 = mọi mốc nhận được).</summary>
        public static byte[] Claim(int part, uint id) => new PacketWriter().U8(part).U32(id).ToArray();

        public static (int part, uint id) Claim(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U8(), r.U32());
            r.End();
            return v;
        }

        /// <summary>
        /// WelfareInfo (S2C 120): <c>str tháng, u8 hôm nay đã điểm danh, u8 ngày, u8 số ngày của tháng, u32 mặt nạ, u64 giờ reset,
        /// u8 n, n × quà, u8 m, m × {u8 phần, str tên, str kỳ, u32 tiến độ, u8 k, k × {u32 mã, u32 điều kiện, u8 trạng thái, quà}}</c>;
        /// quà <c>u64 Xu khóa, u8 j, j × {u32 mã, str tên, u16 số lượng}</c>.
        /// </summary>
        public static WelfareInfo Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new WelfareInfo
            {
                Month = r.Str(), CheckedToday = r.U8() == 1, Day = r.U8(), MonthDays = r.U8(), Days = r.U32(), ResetAt = r.U64(),
            };
            int n = r.U8();
            for (int i = 0; i < n; i++) v.Gifts.Add(Gift(r));
            int m = r.U8();
            for (int i = 0; i < m; i++)
            {
                var p = new WelfarePart { Part = r.U8(), Name = r.Str(), Period = r.Str(), Progress = r.U32() };
                int k = r.U8();
                for (int j = 0; j < k; j++)
                    p.Rows.Add(new WelfareRow { Id = r.U32(), Need = r.U32(), Status = r.U8(), Gift = Gift(r) });
                v.Parts.Add(p);
            }
            r.End();
            return v;
        }

        public static byte[] Info(WelfareInfo v)
        {
            var w = new PacketWriter().Str(v.Month ?? "").U8(v.CheckedToday ? 1 : 0).U8(v.Day).U8(v.MonthDays).U32(v.Days).U64(v.ResetAt)
                .U8(v.Gifts.Count);
            foreach (WelfareGift g in v.Gifts) Gift(w, g);
            w.U8(v.Parts.Count);
            foreach (WelfarePart p in v.Parts)
            {
                w.U8(p.Part).Str(p.Name ?? "").Str(p.Period ?? "").U32(p.Progress).U8(p.Rows.Count);
                foreach (WelfareRow row in p.Rows)
                {
                    w.U32(row.Id).U32(row.Need).U8(row.Status);
                    Gift(w, row.Gift);
                }
            }
            return w.ToArray();
        }

        /// <summary>WelfareResult (S2C 121): <c>u8 việc, u8 được, str lời, u8 chỉ số quà ngày, u8 n, n × u32 mốc đã nhận</c>.</summary>
        public static WelfareResult Result(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new WelfareResult { What = r.U8(), Ok = r.U8() == 1, Text = r.Str(), Pick = r.U8() };
            int n = r.U8();
            for (int i = 0; i < n; i++) v.Claimed.Add(r.U32());
            r.End();
            return v;
        }

        public static byte[] Result(WelfareResult v)
        {
            var w = new PacketWriter().U8(v.What).U8(v.Ok ? 1 : 0).Str(v.Text ?? "").U8(v.Pick).U8(v.Claimed.Count);
            foreach (uint id in v.Claimed) w.U32(id);
            return w.ToArray();
        }

        /// <summary>WelfareDots (S2C 122): <c>u8 mặt nạ</c>; khác 0 là nút Phúc lợi có chấm đỏ.</summary>
        public static int Dots(byte[] payload)
        {
            var r = new PacketReader(payload);
            int m = r.U8();
            r.End();
            return m;
        }

        public static byte[] Dots(int mask) => new PacketWriter().U8(mask).ToArray();

        static WelfareGift Gift(PacketReader r)
        {
            var g = new WelfareGift { XuLock = r.U64() };
            int n = r.U8();
            for (int i = 0; i < n; i++) g.Items.Add(new WelfareGiftItem(r.U32(), r.Str(), r.U16()));
            return g;
        }

        static void Gift(PacketWriter w, WelfareGift g)
        {
            w.U64(g.XuLock).U8(g.Items.Count);
            foreach (WelfareGiftItem it in g.Items) w.U32(it.ItemId).Str(it.Name ?? "").U16(it.Quantity);
        }
    }
}
