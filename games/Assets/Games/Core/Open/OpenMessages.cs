using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Open
{
    /// <summary>Một dòng bảng phí đập (OpenFees, S2C 140). Loại tiền theo mã của server: 0 Xu, 2 Kim.</summary>
    public readonly struct OpenFeeRow
    {
        public const int Xu = 0, Kim = 2;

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

    /// <summary>Kết quả một lần đập (OpenResult, S2C 141): món đã đập, quà (mã món hay tiền 40, 42), số lượng, phí đã trả.</summary>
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

    /// <summary>Một dòng quà đã gộp của OpenBatch: quà (mã món hay tiền 40, 42), tổng số lượng, cường hoá.</summary>
    public readonly struct OpenBatchGift
    {
        public readonly uint Gift, Quantity;
        public readonly int Plus;

        public OpenBatchGift(uint gift, uint quantity, int plus)
        {
            Gift = gift;
            Quantity = quantity;
            Plus = plus;
        }
    }

    /// <summary>Kết quả mở nhiều (OpenBatch, S2C 142): món đã mở, số xin mở, số đã mở (ít hơn khi túi đầy giữa chừng), tổng phí, quà gộp.</summary>
    public sealed class OpenBatchRow
    {
        public uint Item;
        public int Asked, Opened;
        public ulong Fee;
        public int Currency;
        public List<OpenBatchGift> Gifts = new List<OpenBatchGift>();
    }

    /// <summary>Hộp người chơi chọn loại đồ: mã của server, các loại có trong hộp (ô trang bị của server: 0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền).</summary>
    public sealed class OpenChooserRow
    {
        public uint Box;
        public List<int> Kinds = new List<int>();
    }

    /// <summary>Một món chọn được trong hộp chọn món: mã của server, số lượng ít nhất, nhiều nhất, số ngày dùng (0 vĩnh viễn).</summary>
    public sealed class OpenPickGift
    {
        public uint Item;
        public int Min = 1, Max = 1, Days;
    }

    /// <summary>Hộp người chơi chọn đúng một món (thú cưng, cánh…): mã của server, các món chọn được theo thứ tự admin xếp.</summary>
    public sealed class OpenPickerRow
    {
        public uint Box;
        public List<OpenPickGift> Gifts = new List<OpenPickGift>();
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

        /// <summary>OpenItem mở nhiều (C2S 140): <c>u8 ô túi, u16 số món</c> (server trả OpenBatch thay cho OpenResult).</summary>
        public static byte[] OpenItem(int slot, int count) => new PacketWriter().U8(slot).U16(count).ToArray();

        public static (int slot, int count) OpenItemMany(byte[] payload)
        {
            var r = new PacketReader(payload);
            int slot = r.U8(), count = r.U16();
            r.End();
            return (slot, count);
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

        /// <summary>
        /// OpenBatch (S2C 142): <c>u32 món đã mở, u16 số xin mở, u16 số đã mở, u64 tổng phí, u8 loại tiền, u16 n, n × {u32 quà,
        /// u32 số lượng, u8 cường hoá}</c>.
        /// </summary>
        public static OpenBatchRow OpenBatch(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new OpenBatchRow { Item = r.U32(), Asked = r.U16(), Opened = r.U16(), Fee = r.U64(), Currency = r.U8() };
            int n = r.U16();
            for (int i = 0; i < n; i++) v.Gifts.Add(new OpenBatchGift(r.U32(), r.U32(), r.U8()));
            r.End();
            return v;
        }

        public static byte[] OpenBatch(OpenBatchRow v)
        {
            var w = new PacketWriter().U32(v.Item).U16(v.Asked).U16(v.Opened).U64(v.Fee).U8(v.Currency).U16(v.Gifts.Count);
            foreach (OpenBatchGift g in v.Gifts) w.U32(g.Gift).U32(g.Quantity).U8(g.Plus);
            return w.ToArray();
        }

        /// <summary>OpenChoosers (S2C 143): <c>u16 n, n × {u32 mã hộp, u8 m, m × u8 loại}</c>; tới sau OpenFees và khi server đổi bảng.</summary>
        public static List<OpenChooserRow> OpenChoosers(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var boxes = new List<OpenChooserRow>(n);
            for (int i = 0; i < n; i++)
            {
                var box = new OpenChooserRow { Box = r.U32() };
                int kinds = r.U8();
                for (int j = 0; j < kinds; j++) box.Kinds.Add(r.U8());
                boxes.Add(box);
            }
            r.End();
            return boxes;
        }

        public static byte[] OpenChoosers(IReadOnlyList<OpenChooserRow> boxes)
        {
            var w = new PacketWriter().U16(boxes.Count);
            foreach (OpenChooserRow box in boxes)
            {
                w.U32(box.Box).U8(box.Kinds.Count);
                foreach (int kind in box.Kinds) w.U8(kind);
            }
            return w.ToArray();
        }

        /// <summary>OpenChoose (C2S 142): <c>u8 ô túi, u32 mã hộp, u8 loại</c>; mã hộp để server không mở nhầm khi ô đã đổi.</summary>
        public static byte[] Choose(int slot, uint box, int kind) => new PacketWriter().U8(slot).U32(box).U8(kind).ToArray();

        /// <summary>OpenPickers (S2C 144): <c>u16 n, n × {u32 mã hộp, u8 m, m × {u32 món, u16 ít nhất, u16 nhiều nhất, u16 số ngày}}</c>; tới sau
        /// OpenChoosers và khi server đổi bảng.</summary>
        public static List<OpenPickerRow> OpenPickers(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var boxes = new List<OpenPickerRow>(n);
            for (int i = 0; i < n; i++)
            {
                var box = new OpenPickerRow { Box = r.U32() };
                int gifts = r.U8();
                for (int j = 0; j < gifts; j++) box.Gifts.Add(new OpenPickGift { Item = r.U32(), Min = r.U16(), Max = r.U16(), Days = r.U16() });
                boxes.Add(box);
            }
            r.End();
            return boxes;
        }

        public static byte[] OpenPickers(IReadOnlyList<OpenPickerRow> boxes)
        {
            var w = new PacketWriter().U16(boxes.Count);
            foreach (OpenPickerRow box in boxes)
            {
                w.U32(box.Box).U8(box.Gifts.Count);
                foreach (OpenPickGift g in box.Gifts) w.U32(g.Item).U16(g.Min).U16(g.Max).U16(g.Days);
            }
            return w.ToArray();
        }

        /// <summary>OpenPick (C2S 143): <c>u8 ô túi, u32 mã hộp, u32 mã món</c>; mã hộp để server không mở nhầm khi ô đã đổi.</summary>
        public static byte[] Pick(int slot, uint box, uint item) => new PacketWriter().U8(slot).U32(box).U32(item).ToArray();
    }
}
