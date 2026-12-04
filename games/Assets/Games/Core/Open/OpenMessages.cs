using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Open
{
    /// <summary>Một dòng bảng phí đập (OpenFees, S2C 140). Loại tiền theo mã của server: 0 Xu, 1 Xu khóa, 2 Lượng.</summary>
    public readonly struct OpenFeeRow
    {
        public const int Xu = 0, XuLock = 1, Luong = 2;

        public readonly uint Item;
        public readonly ulong Fee;
        public readonly int Currency;

        public OpenFeeRow(uint item, ulong fee, int currency)
        {
            Item = item;
            Fee = fee;
            Currency = currency;
        }
    }

    /// <summary>Kết quả một lần đập (OpenResult, S2C 141): món đã đập, quà (mã món hay tiền 40–42), số lượng, phí đã trả.</summary>
    public readonly struct OpenResultRow
    {
        public readonly uint Item, Gift, Quantity;
        public readonly ulong Fee;
        public readonly int Currency;

        public OpenResultRow(uint item, uint gift, uint quantity, ulong fee, int currency)
        {
            Item = item;
            Gift = gift;
            Quantity = quantity;
            Fee = fee;
            Currency = currency;
        }
    }

    /// <summary>
    /// Gói đập trứng, mở rương (game-server/docs/rules/open.md; như <c>c2s/51</c>, <c>s2c/1272</c> của game gốc). Vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class OpenMessages
    {
        /// <summary>OpenItem (C2S 140): <c>u8 ô túi</c>.</summary>
        public static byte[] OpenItem(int slot) => new PacketWriter().U8(slot).ToArray();

        public static int OpenItem(byte[] payload)
        {
            var r = new PacketReader(payload);
            int slot = r.U8();
            r.End();
            return slot;
        }

        /// <summary>OpenFees (S2C 140): <c>u16 n, n × {u32 mã món, u64 phí, u8 loại tiền}</c>. Hỏi bằng OpenFees (C2S 141) rỗng.</summary>
        public static List<OpenFeeRow> OpenFees(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var rows = new List<OpenFeeRow>(n);
            for (int i = 0; i < n; i++) rows.Add(new OpenFeeRow(r.U32(), r.U64(), r.U8()));
            r.End();
            return rows;
        }

        public static byte[] OpenFees(IReadOnlyList<OpenFeeRow> rows)
        {
            var w = new PacketWriter().U16(rows.Count);
            foreach (OpenFeeRow f in rows) w.U32(f.Item).U64(f.Fee).U8(f.Currency);
            return w.ToArray();
        }

        /// <summary>OpenResult (S2C 141): <c>u32 món đã đập, u32 quà, u32 số lượng, u64 phí, u8 loại tiền</c>.</summary>
        public static OpenResultRow OpenResult(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new OpenResultRow(r.U32(), r.U32(), r.U32(), r.U64(), r.U8());
            r.End();
            return v;
        }

        public static byte[] OpenResult(OpenResultRow v) =>
            new PacketWriter().U32(v.Item).U32(v.Gift).U32(v.Quantity).U64(v.Fee).U8(v.Currency).ToArray();
    }
}
