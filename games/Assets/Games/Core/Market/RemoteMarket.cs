using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Net;
using Games.Core.Text;

namespace Games.Core.Market
{
    /// <summary>
    /// Chợ trời của chế độ Online (bước 6 của docs/remake/client-server-plan.md; game-server/docs/rules/market.md): giữ luật
    /// (MarketInfo), trang đang xem của tab Mua và trang Đang bán; gửi gói 90–96. Tiền và túi về bằng CharacterInfo, BagSlots
    /// của <see cref="RemoteCharacter"/>; lỗi bằng Notice. Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteMarket
    {
        /// <summary>Câu client tự hiện khi mua được (game gốc không có Notice, docs/app/events/14-npc.md#mua).</summary>
        public static string BoughtText => L.T("market.notice.bought");

        readonly Func<int, byte[], bool> _send;
        readonly List<string> _said = new List<string>();
        // Trả khi không có câu nào chờ (màn gọi TakeSaid mỗi khung hình): không cấp danh sách mới. Người gọi chỉ đọc, không sửa.
        readonly List<string> _noSaid = new List<string>();

        public RemoteMarket(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteMarket(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.MarketInfo, f =>
            {
                Info = MarketMessages.Info(f.Payload);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MarketPage, f =>
            {
                MarketPageData p = MarketMessages.PageData(f.Payload);
                if (p.Category == MarketMessages.Mine) Mine = p;
                else Browse = p;
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MarketListed, f =>
            {
                MarketMessages.Listed(f.Payload);
                // Tin mới chỉ có mã: xin lại Đang bán để có đủ dòng (giá, hạn) cho tab đó.
                RequestPage(MarketMessages.Mine, 1);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MarketBought, f =>
            {
                ulong id = MarketMessages.ListingId(f.Payload);
                Browse?.Rows.RemoveAll(l => l.Id == id);
                _said.Add(BoughtText);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MarketCancelled, f =>
            {
                ulong id = MarketMessages.ListingId(f.Payload);
                Mine?.Rows.RemoveAll(l => l.Id == id);
                Changed?.Invoke();
            });
        }

        /// <summary>Luật và các mục (MarketInfo gần nhất); null khi chưa mở chợ.</summary>
        public MarketInfo? Info { get; private set; }

        /// <summary>Trang gần nhất của một mục (tab Mua); null khi chưa xin.</summary>
        public MarketPageData? Browse { get; private set; }

        /// <summary>Trang gần nhất của Đang bán; null khi chưa xin.</summary>
        public MarketPageData? Mine { get; private set; }

        /// <summary>Có gói chợ vừa tới.</summary>
        public event Action? Changed;

        /// <summary>Lấy và xoá các câu client tự báo (mua được) chưa hiện. Không có thì trả một danh sách rỗng dùng chung (chỉ đọc).</summary>
        public List<string> TakeSaid()
        {
            if (_said.Count == 0) return _noSaid;
            var v = new List<string>(_said);
            _said.Clear();
            return v;
        }

        public bool Open() => _send(Opcodes.C2S.MarketOpen, Array.Empty<byte>());

        /// <summary>Trang <paramref name="page"/> (từ 1) của mục 0–8, hay <see cref="MarketMessages.Mine"/>.</summary>
        public bool RequestPage(int category, int page) =>
            _send(Opcodes.C2S.MarketPage, MarketMessages.Page(category, Math.Max(1, Math.Min(page, ushort.MaxValue))));

        /// <summary>Trang của mục, lọc theo tên <paramref name="name"/> và xếp theo <paramref name="sort"/>
        /// (<see cref="MarketMessages.SortNewest"/>…), chỉ tin bán bằng <paramref name="currency"/> (<see cref="MarketCurrency.Any"/>: mọi
        /// loại tiền): MarketSearch 96 khi có từ khoá, lọc tiền hay xếp khác mới nhất, còn lại MarketPage 91 như
        /// cũ. Game gốc không có tìm, xếp (yêu cầu người dùng 03/12, game-server/docs/rules/market.md#tìm-và-xếp).</summary>
        public bool Search(int category, int page, int sort, string name, int currency = MarketCurrency.Any)
        {
            string q = (name ?? "").Trim();
            if (q.Length == 0 && sort == MarketMessages.SortNewest && !MarketCurrency.Valid(currency)) return RequestPage(category, page);
            if (q.Length > MarketMessages.QueryMax)
            {
                int cut = MarketMessages.QueryMax;
                if (char.IsHighSurrogate(q[cut - 1])) cut--; // không cắt đôi một ký tự ngoài BMP
                q = q.Substring(0, cut);
            }
            return _send(Opcodes.C2S.MarketSearch,
                MarketMessages.Search(category, Math.Max(1, Math.Min(page, ushort.MaxValue)), Math.Max(0, Math.Min(sort, MarketMessages.SortPriceDown)), q, currency));
        }

        /// <summary>Đăng bán với giá <paramref name="price"/> bằng <paramref name="currency"/> (<see cref="MarketCurrency.Xu"/> hay
        /// <see cref="MarketCurrency.Ken"/>); server kiểm khoảng giá, phí đăng (luôn Xu).</summary>
        public bool Sell(int slot, int quantity, ulong price, int currency = MarketCurrency.Xu) =>
            _send(Opcodes.C2S.MarketSell, MarketMessages.Sell(slot, quantity, price, currency));
        public bool Buy(ulong id) => _send(Opcodes.C2S.MarketBuy, MarketMessages.ListingId(id));
        public bool Cancel(ulong id) => _send(Opcodes.C2S.MarketCancel, MarketMessages.ListingId(id));
        public bool Extend(ulong id) => _send(Opcodes.C2S.MarketExtend, MarketMessages.ListingId(id));

        /// <summary>Đăng xuất, mất kết nối: quên chợ của phiên cũ.</summary>
        public void Reset()
        {
            Info = null;
            Browse = null;
            Mine = null;
            _said.Clear();
        }
    }
}
