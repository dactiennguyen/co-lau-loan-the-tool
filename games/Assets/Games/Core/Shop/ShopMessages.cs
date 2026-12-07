using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Shop
{
    /// <summary>Loại tiền của một dòng hàng (byte loại tiền của gói Shop, game-server/docs/rules/shops.md).</summary>
    public enum ShopCurrency : byte
    {
        Xu = 0,
        XuLock = 1,
        Luong = 2,
        /// <summary>Trả bằng vật phẩm của cửa hàng (<see cref="ShopTab.PayItem"/>, ví dụ Lệnh bài Lôi Đài 716).</summary>
        Item = 3,
    }

    /// <summary>Một dòng hàng (gói Shop): ô cửa hàng (số gửi lại trong Buy, không phải mã vật phẩm), món, giá một món.</summary>
    public sealed class ShopRow
    {
        public uint Slot;
        public uint ItemId;
        public string Name = "";
        public ShopCurrency Currency;
        public ulong Price;
        /// <summary>Giá NPC mua lại một món (Sell); 0 là không mua.</summary>
        public ulong SellPrice;
        /// <summary>
        /// Giới hạn tuần (đuôi gói Shop, như <c>com.mh.t.sqt</c> <c>z</c>/<c>A</c> của 1.2.0): số còn mua được tuần này và giới hạn;
        /// <see cref="Limit"/> 0 là dòng không giới hạn.
        /// </summary>
        public int Left, Limit;
    }

    /// <summary>Một cửa hàng của NPC (mã cửa hàng của game gốc 0–14, 65535 là cửa hàng của bộ mẫu).</summary>
    public sealed class ShopTab
    {
        public int Id;
        public string Name = "";
        /// <summary>Mã vật phẩm dùng để trả ở dòng <see cref="ShopCurrency.Item"/>; 0 là cửa hàng không trả bằng vật phẩm.</summary>
        public uint PayItem;
        /// <summary>Gói có đuôi giới hạn tuần (<c>k = n</c>); đọc và ghi lại đúng byte.</summary>
        public bool Weekly;
        public List<ShopRow> Rows = new List<ShopRow>();
    }

    /// <summary>Gói Shop (S2C 22): mọi cửa hàng của một NPC.</summary>
    public sealed class ShopList
    {
        public uint Npc;
        public string NpcName = "";
        public List<ShopTab> Shops = new List<ShopTab>();

        public ShopTab Find(int id) => Shops.Find(s => s.Id == id);
    }

    /// <summary>
    /// Gói cửa hàng NPC (bước 3 của docs/remake/client-server-plan.md; luật game-server/docs/rules/shops.md). Bố cục:
    /// game-server/README.md; vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class ShopMessages
    {
        /// <summary>OpenShop (C2S 18): <c>u32 mã NPC</c>. Server trả Shop (mọi cửa hàng của NPC) hay Notice.</summary>
        public static byte[] OpenShop(uint npc) => new PacketWriter().U32(npc).ToArray();

        public static uint OpenShop(byte[] payload)
        {
            var r = new PacketReader(payload);
            uint npc = r.U32();
            r.End();
            return npc;
        }

        /// <summary>Buy (C2S 19): <c>u32 mã NPC, u16 mã cửa hàng, u32 ô cửa hàng, u16 số lượng</c> (1–999; trang bị chỉ 1).</summary>
        public static byte[] Buy(uint npc, int shop, uint slot, int quantity) =>
            new PacketWriter().U32(npc).U16(shop).U32(slot).U16(quantity).ToArray();

        public static (uint npc, int shop, uint slot, int quantity) Buy(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U32(), r.U16(), r.U32(), r.U16());
            r.End();
            return v;
        }

        /// <summary>Sell (C2S 20): <c>u32 mã NPC, u8 ô túi, u16 số lượng</c>. Của bản làm lại; game gốc không bán cho NPC.</summary>
        public static byte[] Sell(uint npc, int bagSlot, int quantity) => new PacketWriter().U32(npc).U8(bagSlot).U16(quantity).ToArray();

        public static (uint npc, int bagSlot, int quantity) Sell(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U32(), r.U8(), r.U16());
            r.End();
            return v;
        }

        /// <summary>
        /// Shop (S2C 22): <c>u32 mã NPC, str tên NPC, u8 số cửa hàng</c>; mỗi cửa hàng <c>u16 mã, str tên, u32 vật phẩm trả (0 là
        /// không), u16 n</c>; mỗi dòng <c>u32 ô, u32 mã vật phẩm, str tên, u8 loại tiền (<see cref="ShopCurrency"/>), u64 giá, u64 giá
        /// NPC mua lại</c>; rồi <c>u16 k</c> (0, hay n khi cửa hàng có giới hạn tuần) và k lần <c>u16 còn lại, u16 giới hạn</c> theo
        /// thứ tự dòng.
        /// </summary>
        public static ShopList Shop(byte[] payload)
        {
            var r = new PacketReader(payload);
            var list = new ShopList { Npc = r.U32(), NpcName = r.Str() };
            int n = r.U8();
            for (int i = 0; i < n; i++)
            {
                var tab = new ShopTab { Id = r.U16(), Name = r.Str(), PayItem = r.U32() };
                int rows = r.U16();
                for (int k = 0; k < rows; k++)
                    tab.Rows.Add(new ShopRow
                    {
                        Slot = r.U32(), ItemId = r.U32(), Name = r.Str(), Currency = (ShopCurrency)r.U8(), Price = r.U64(), SellPrice = r.U64(),
                    });
                int weekly = r.U16();
                if (weekly != 0 && weekly != rows) throw new FormatException("Shop: weekly tail " + weekly + " != rows " + rows);
                tab.Weekly = weekly > 0;
                for (int k = 0; k < weekly; k++)
                {
                    tab.Rows[k].Left = r.U16();
                    tab.Rows[k].Limit = r.U16();
                }
                list.Shops.Add(tab);
            }
            r.End();
            return list;
        }

        public static byte[] Shop(ShopList list)
        {
            PacketWriter w = new PacketWriter().U32(list.Npc).Str(list.NpcName).U8(list.Shops.Count);
            foreach (ShopTab tab in list.Shops)
            {
                w.U16(tab.Id).Str(tab.Name).U32(tab.PayItem).U16(tab.Rows.Count);
                foreach (ShopRow row in tab.Rows) w.U32(row.Slot).U32(row.ItemId).Str(row.Name).U8((int)row.Currency).U64(row.Price).U64(row.SellPrice);
                bool weekly = tab.Weekly || tab.Rows.Exists(x => x.Limit > 0);
                w.U16(weekly ? tab.Rows.Count : 0);
                if (weekly)
                    foreach (ShopRow row in tab.Rows) w.U16(row.Left).U16(row.Limit);
            }
            return w.ToArray();
        }
    }
}
