using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Net;

namespace Games.Core.Stash
{
    /// <summary>Một ô Kho đồ có món: món như Bag, độ bền (tối đa 0: món không có độ bền) và hạn dùng đi kèm.</summary>
    public sealed class StashRow
    {
        public readonly ItemRow Item;
        public readonly uint Durability, MaxDurability;
        public readonly CostumeTerm Term;

        public StashRow(ItemRow item, uint durability, uint maxDurability, CostumeTerm term)
        {
            Item = item;
            Durability = durability;
            MaxDurability = maxDurability;
            Term = term;
        }
    }

    /// <summary>Gói Stash đã đọc: toàn bộ Kho đồ.</summary>
    public sealed class StashInfo
    {
        /// <summary>Server bảo mở cửa sổ (dòng "Kho đồ" của NPC); không thì chỉ cập nhật.</summary>
        public readonly bool Open;
        public readonly int Capacity;
        public readonly IReadOnlyList<StashRow> Rows;

        public StashInfo(bool open, int capacity, IReadOnlyList<StashRow> rows)
        {
            Open = open;
            Capacity = capacity;
            Rows = rows;
        }
    }

    /// <summary>Gói Kho đồ (game-server/docs/rules/stash.md#gói). Vector byte: game-server/tests/vectors/protocol.txt.</summary>
    public static class StashMessages
    {
        const int DoDeposit = 1, DoWithdraw = 2, DoSort = 3;

        /// <summary>Stash (C2S 280), cất vào: <c>u8 1, u8 ô túi, u32 mã món (của server), u16 số lượng</c>.</summary>
        public static byte[] Deposit(int bagSlot, uint item, int quantity) => Move(DoDeposit, bagSlot, item, quantity);

        /// <summary>Stash (C2S 280), lấy ra: <c>u8 2, u8 ô kho, u32 mã món (của server), u16 số lượng</c>.</summary>
        public static byte[] Withdraw(int stashSlot, uint item, int quantity) => Move(DoWithdraw, stashSlot, item, quantity);

        /// <summary>Stash (C2S 280), sắp xếp: <c>u8 3</c>.</summary>
        public static byte[] Sort() => new PacketWriter().U8(DoSort).ToArray();

        static byte[] Move(int what, int slot, uint item, int quantity) => new PacketWriter().U8(what).U8(slot).U32(item).U16(quantity).ToArray();

        /// <summary>
        /// Stash (S2C 280): <c>u8 mở, u8 sức chứa, u8 n, n × {u8 ô, món như Bag, u32 độ bền, u32 độ bền tối đa, u8 trạng thái hạn, u64
        /// số}</c>; trạng thái hạn như gói Costume, 3 là vĩnh viễn.
        /// </summary>
        public static StashInfo Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            bool open = r.U8() == 1;
            int capacity = r.U8(), n = r.U8();
            var rows = new List<StashRow>(n);
            for (int i = 0; i < n; i++)
            {
                ItemRow item = CharacterMessages.ReadItem(r, r.U8());
                uint durability = r.U32(), max = r.U32();
                rows.Add(new StashRow(item, durability, max, CostumeTerm.FromWire(r.U8(), r.U64())));
            }
            r.End();
            return new StashInfo(open, capacity, rows);
        }
    }
}
