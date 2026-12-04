using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Net;

namespace Games.Core.Market
{
    /// <summary>Luật và các mục của Chợ trời (MarketInfo, như <c>s2c/116</c>).</summary>
    public sealed class MarketInfo
    {
        public List<(int id, string name, uint count)> Categories = new List<(int, string, uint)>();
        public string Rules = "";
        /// <summary>Phí đăng bán (Xu), số giờ bán, phí chợ %, giá thấp nhất, cao nhất, số món đang bán tối đa.</summary>
        public ulong Fee;
        public int Hours, FeePercent;
        public ulong MinPrice, MaxPrice;
        public int MaxListings;
    }

    /// <summary>Một món trên chợ (MarketPage).</summary>
    public sealed class MarketListing
    {
        public ulong Id;
        public uint ItemId;
        public string Name = "", Seller = "";
        public int Quantity = 1, Plus, Element;
        public Quality Quality;
        /// <summary>Độ bền tối đa 0: món không có độ bền.</summary>
        public uint Durability, MaxDurability;
        /// <summary>Giá cả lần đăng (Xu), hết hạn lúc (ms Unix).</summary>
        public ulong Price, ExpiresAt;
        /// <summary>Chỉ số món (<see cref="ItemStatLines"/>): (mã it0, tổng).</summary>
        public List<KeyValuePair<int, int>> Stats = new List<KeyValuePair<int, int>>();
    }

    /// <summary>Một trang của một mục (MarketPage); mục <see cref="MarketMessages.Mine"/> là Đang bán của mình.</summary>
    public sealed class MarketPageData
    {
        public int Category;
        public string Name = "";
        public int Pages = 1, Page = 1;
        public List<MarketListing> Rows = new List<MarketListing>();
    }

    /// <summary>
    /// Gói Chợ trời 90–96 (game-server/README.md, bảng Giao thức; game-server/docs/rules/market.md). Vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class MarketMessages
    {
        /// <summary>Mục Đang bán của mình (như mục -1 của game gốc).</summary>
        public const int Mine = 255;

        /// <summary>MarketPage 91 (C2S): <c>u8 mục, u16 trang (từ 1)</c>.</summary>
        public static byte[] Page(int category, int page) => new PacketWriter().U8(category).U16(page).ToArray();

        public static (int category, int page) PageRequest(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U8(), r.U16());
            r.End();
            return v;
        }

        /// <summary>Cách xếp của MarketSearch: mới đăng trước (như game gốc), giá mỗi cái tăng, giảm.</summary>
        public const int SortNewest = 0, SortPriceUp = 1, SortPriceDown = 2;

        /// <summary>Số ký tự tối đa của từ khoá tìm (server từ chối từ khoá dài hơn bằng Notice).</summary>
        public const int QueryMax = 32;
        /// <summary>Số món một trang chợ (PAGE_SIZE của server).</summary>
        public const int PageSize = 20;

        /// <summary>MarketSearch 96 (C2S, game gốc không có; yêu cầu người dùng 03/12): <c>u8 mục, u16 trang (từ 1), u8 xếp, str tên</c>.
        /// Server trả MarketPage 91 như gói xin trang.</summary>
        public static byte[] Search(int category, int page, int sort, string name) =>
            new PacketWriter().U8(category).U16(page).U8(sort).Str(name ?? "").ToArray();

        public static (int category, int page, int sort, string name) SearchRequest(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U8(), r.U16(), r.U8(), r.Str());
            r.End();
            return v;
        }

        /// <summary>MarketSell 92: <c>u8 ô túi, u16 số lượng, u64 giá (Xu, cả lần đăng)</c>.</summary>
        public static byte[] Sell(int slot, int quantity, ulong price) => new PacketWriter().U8(slot).U16(quantity).U64(price).ToArray();

        public static (int slot, int quantity, ulong price) Sell(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U8(), r.U16(), r.U64());
            r.End();
            return v;
        }

        /// <summary>MarketBuy 93, MarketCancel 94, MarketExtend 95 (C2S) và MarketBought 93, MarketCancelled 94 (S2C): <c>u64 mã tin</c>.</summary>
        public static byte[] ListingId(ulong id) => new PacketWriter().U64(id).ToArray();

        public static ulong ListingId(byte[] payload)
        {
            var r = new PacketReader(payload);
            ulong id = r.U64();
            r.End();
            return id;
        }

        /// <summary>MarketInfo 90: <c>u8 n, n × {u8 mục, str tên, u32 số món}, str luật, u64 phí, u16 giờ, u8 phí chợ %, u64 giá thấp nhất,
        /// u64 giá cao nhất, u8 số món đang bán tối đa</c>.</summary>
        public static MarketInfo Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            var info = new MarketInfo();
            for (int i = r.U8(); i > 0; i--) info.Categories.Add((r.U8(), r.Str(), r.U32()));
            info.Rules = r.Str();
            info.Fee = r.U64();
            info.Hours = r.U16();
            info.FeePercent = r.U8();
            info.MinPrice = r.U64();
            info.MaxPrice = r.U64();
            info.MaxListings = r.U8();
            r.End();
            return info;
        }

        public static byte[] Info(MarketInfo info)
        {
            var w = new PacketWriter().U8(info.Categories.Count);
            foreach ((int id, string name, uint count) in info.Categories) w.U8(id).Str(name).U32(count);
            return w.Str(info.Rules).U64(info.Fee).U16(info.Hours).U8(info.FeePercent).U64(info.MinPrice).U64(info.MaxPrice).U8(info.MaxListings)
                .ToArray();
        }

        /// <summary>MarketPage 91 (S2C): <c>u8 mục, str tên mục, u16 số trang, u16 trang, u8 n</c>, mỗi món <c>u64 mã tin, u32 mã vật phẩm,
        /// str tên, str người bán, u16 số lượng, u8 cấp cường hoá, u8 hệ, u8 phẩm chất, u32 độ bền, u32 độ bền tối đa, u64 giá, u64 hết hạn
        /// lúc</c> + chỉ số món (<see cref="ItemStatLines"/>).</summary>
        public static MarketPageData PageData(byte[] payload)
        {
            var r = new PacketReader(payload);
            var p = new MarketPageData { Category = r.U8(), Name = r.Str(), Pages = r.U16(), Page = r.U16() };
            for (int i = r.U8(); i > 0; i--)
                p.Rows.Add(new MarketListing
                {
                    Id = r.U64(), ItemId = r.U32(), Name = r.Str(), Seller = r.Str(), Quantity = r.U16(), Plus = r.U8(), Element = r.U8(),
                    Quality = (Quality)r.U8(), Durability = r.U32(), MaxDurability = r.U32(), Price = r.U64(), ExpiresAt = r.U64(),
                    Stats = ItemStatLines.Read(r),
                });
            r.End();
            return p;
        }

        public static byte[] PageData(MarketPageData p)
        {
            var w = new PacketWriter().U8(p.Category).Str(p.Name).U16(p.Pages).U16(p.Page).U8(p.Rows.Count);
            foreach (MarketListing l in p.Rows)
                ItemStatLines.Write(w.U64(l.Id).U32(l.ItemId).Str(l.Name).Str(l.Seller).U16(l.Quantity).U8(l.Plus).U8(l.Element).U8((int)l.Quality)
                    .U32(l.Durability).U32(l.MaxDurability).U64(l.Price).U64(l.ExpiresAt), l.Stats);
            return w.ToArray();
        }

        /// <summary>MarketListed 92: <c>u64 mã tin, u8 ô túi, u16 số lượng</c>.</summary>
        public static (ulong id, int slot, int quantity) Listed(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U64(), r.U8(), r.U16());
            r.End();
            return v;
        }

        public static byte[] Listed(ulong id, int slot, int quantity) => new PacketWriter().U64(id).U8(slot).U16(quantity).ToArray();
    }
}
