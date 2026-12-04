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

        static void Cards(PacketReader r, List<LuckyCard> into)
        {
            int n = r.U8();
            for (int i = 0; i < n; i++) into.Add(new LuckyCard(r.U32(), r.Str(), r.U32(), r.U8() != 0));
        }

        static void Cards(PacketWriter w, List<LuckyCard> list)
        {
            w.U8(list.Count);
            foreach (LuckyCard c in list) w.U32(c.ItemId).Str(c.Name ?? "").U32(c.Quantity).U8(c.Locked ? 1 : 0);
        }
    }
}
