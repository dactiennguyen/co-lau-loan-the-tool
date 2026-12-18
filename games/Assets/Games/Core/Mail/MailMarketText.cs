using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Market;
using Games.Core.Text;

namespace Games.Core.Mail
{
    /// <summary>
    /// Chữ và kiểm tra trên máy của Hòm thư và Chợ trời (bước 6, docs/remake/client-server-plan.md). Câu hỏi lại theo game gốc
    /// khi đã đo (docs/app/events/14-npc.md: Hòm thư, Mua, Đăng bán, Thu hồi; docs/app/events/18-players-checkin.md: Gửi thư),
    /// còn lại là chữ của project (ghi ở từng hằng).
    /// </summary>
    public static class MailMarketText
    {
        const long MinuteMs = 60_000, HourMs = 60 * MinuteMs, DayMs = 24 * HourMs;

        /// <summary>Số tiền kiểu game: 1.000, 240.000.</summary>
        public static string Money(long v) => GameText.Grouped(v, ".");

        /// <summary>Giờ gửi thư so với bây giờ, như danh sách thư của game gốc ("7 phút trước"); "Hôm qua", "N ngày trước" như dữ liệu
        /// giả (chữ của project cho mốc trên 1 ngày).</summary>
        public static string Ago(ulong sentAtMs, long nowMs)
        {
            long d = nowMs - (long)sentAtMs;
            if (sentAtMs == 0) return "";
            if (d < MinuteMs) return JustNow;
            if (d < HourMs) return L.F("mail.time.minutes_ago", ("n", d / MinuteMs));
            if (d < DayMs) return L.F("mail.time.hours_ago", ("n", d / HourMs));
            if (d < 2 * DayMs) return L.T("mail.time.yesterday");
            return L.F("mail.time.days_ago", ("n", d / DayMs));
        }

        /// <summary>Thời gian còn bán ("23 giờ 10 phút"); "" khi đã hết hạn (cửa sổ hiện "Hết hạn, sẽ về hộp thư").</summary>
        public static string TimeLeft(ulong expiresAtMs, long nowMs)
        {
            long d = (long)expiresAtMs - nowMs;
            if (expiresAtMs == 0 || d <= 0) return "";
            long h = d / HourMs, m = d % HourMs / MinuteMs;
            if (h > 0) return m > 0 ? L.F("market.time.hours_minutes", ("h", h), ("m", m)) : L.F("market.time.hours", ("h", h));
            return m > 0 ? L.F("market.time.minutes", ("m", m)) : L.T("market.time.under_minute");
        }

        /// <summary>Giờ của thư vừa gửi, như <see cref="Ago"/> dưới một phút.</summary>
        public static string JustNow => L.T("mail.time.just_now");

        // Hòm thư: câu hỏi lại của game gốc (14-npc.md, c2s/1219, c2s/1221).
        public static string DeleteAsk => L.T("mail.ask.delete");
        /// <summary>Game gốc hỏi câu này trước <c>c2s/1221</c>; ở đây Xóa hết chỉ xoá thư không còn gì để nhận, nên câu đúng nghĩa.</summary>
        public static string DeleteAllAsk => L.T("mail.ask.delete_all");
        /// <summary>Lời server khi xoá thư còn quà (game-server/docs/rules/mail.md): client báo luôn, không gửi.</summary>
        public static string DeleteGift => L.T("mail.error.delete_gift");
        /// <summary>Ô nội dung khi chờ MailContent (game gốc: "Đang tải nội dung…").</summary>
        public static string Loading => L.T("mail.window.loading_body");
        /// <summary>Thư mới tới (game gốc: "Bạn có thư mới: …", phần sau dấu hai chấm chưa đo; ở đây là tiêu đề).</summary>
        public static string NewMail(string title) => L.F("mail.notice.new_mail", ("title", title));

        // Gửi thư (18-players-checkin.md, inventory.md: com.g.l.sqk, com.g.l.sqj).
        public static string NoItem => L.T("mail.error.no_item");
        public static string LockedItem => L.T("mail.error.locked_item");
        public static string NoRecipient => L.T("mail.error.no_recipient");
        public static string NoTitle => L.T("mail.error.no_title");
        public static string TooMany => L.T("mail.error.too_many");
        public const int SendItemsMax = 6;
        public const long SendFee = 1000;

        /// <summary>"Gửi thư cho X kèm N món, phí 1.000 Xu?" (N đếm số ô, không đếm số lượng) [Đo ML1].</summary>
        public static string SendAsk(string to, int slots, long fee = SendFee) =>
            L.F("mail.ask.send", ("to", to), ("slots", slots), ("fee", Money(fee)));

        /// <summary>Kiểm tra trên máy trước khi gửi (server kiểm lại hết); <see cref="MailError.None"/> khi được.</summary>
        public static MailError CheckSend(string to, string title, IReadOnlyList<(int slot, int quantity)> items)
        {
            if (string.IsNullOrWhiteSpace(to)) return MailError.NoRecipient;
            if (string.IsNullOrWhiteSpace(title)) return MailError.NoTitle;
            if (items == null || items.Count == 0) return MailError.NoItem;
            if (items.Count > SendItemsMax) return MailError.TooMany;
            return MailError.None;
        }

        // Chợ trời (14-npc.md: Mua, Đăng bán, Thu hồi). Bán bằng Ken: khác game gốc, chủ game chọn 13/12
        // (game-server/docs/rules/market.md#bán-bằng-ken); mã tiền như MarketCurrency (0 Xu, 2 Ken).
        public static string BuyAsk(string name, long price, int currency = MarketCurrency.Xu) =>
            L.F("market.ask.buy", ("name", name), ("price", Money(price)), ("currency", CurrencyName(currency)));
        /// <summary>Phí đăng bán luôn bằng Xu, giá bằng <paramref name="currency"/>.</summary>
        public static string SellAsk(string name, long price, long fee, int currency = MarketCurrency.Xu) =>
            L.F("market.ask.sell", ("name", name), ("price", Money(price)), ("fee", Money(fee)), ("currency", CurrencyName(currency)));

        /// <summary>Tên tiền của giá trên chợ: "Xu" hay "Ken" (tiền Lượng, đổi tên 09/12).</summary>
        public static string CurrencyName(int currency) =>
            currency == MarketCurrency.Ken ? L.T("common.currency.ken") : L.T("common.currency.xu");

        /// <summary>Không đủ tiền để mua tin bán bằng <paramref name="currency"/> (câu như CommonError::NoMoney của server).</summary>
        public static string NotEnough(int currency) =>
            currency == MarketCurrency.Ken ? L.T("common.error.not_enough_ken") : L.T("common.error.not_enough_xu");

        /// <summary>Giá ngoài khoảng của tiền đang chọn (câu như MarketError::BadPrice của server).</summary>
        public static string BadPrice(long min, long max, int currency) =>
            L.F("market.error.bad_price", ("min", Money(min)), ("max", Money(max)), ("currency", CurrencyName(currency)));

        /// <summary>Server tắt bán bằng Ken (<c>market.luong_enabled</c>), câu như MarketError::LuongOff.</summary>
        public static string KenOff => L.T("market.error.ken_off");

        /// <summary>Dòng luật Ken ở hộp Đăng bán khi chọn Ken: "Bán bằng Ken: phí chợ 5%, giá 1 – 100.000 Ken".</summary>
        public static string KenFeeLine(int percent, long min, long max) =>
            L.F("market.sell.ken_fee", ("percent", percent), ("min", Money(min)), ("max", Money(max)));
        public static string CancelAsk(string name) => L.F("market.ask.cancel", ("name", name));
        /// <summary>Câu hỏi trước Gia hạn: game gốc chưa đo (chữ của project).</summary>
        public static string ExtendAsk(string name, long fee, int hours) =>
            L.F("market.ask.extend", ("name", name), ("hours", hours), ("fee", Money(fee)));
        public static string Extended => L.T("market.notice.extended");

        // Tìm theo tên, xếp theo giá: game gốc không có (yêu cầu người dùng 03/12), chữ của project; luật như server
        // (game-server/docs/rules/market.md#tìm-và-xếp).
        public static string SearchButton => L.T("common.button.find");
        public static string SearchHint => L.T("market.search.hint");
        /// <summary>Nhãn nút xếp theo thứ tự xoay vòng, chỉ số = mã xếp (0 Mới nhất, 1 Giá tăng, 2 Giá giảm).</summary>
        public static readonly IReadOnlyList<string> SortLabels = new TextList("market.sort.newest", "market.sort.price_up", "market.sort.price_down");
        /// <summary>Nhãn nút lọc tiền của tab Mua: "Xu + Ken" (không lọc), "Chỉ Xu", "Chỉ Ken" (khác game gốc, chủ game bảo 18/12).</summary>
        public static string CurrencyFilter(int currency) => currency == MarketCurrency.Xu ? L.T("market.filter.xu")
            : currency == MarketCurrency.Ken ? L.T("market.filter.ken") : L.T("market.filter.any");

        /// <summary>Bộ lọc tiền kế tiếp khi bấm nút: không lọc → chỉ Xu → chỉ Ken → không lọc.</summary>
        public static int NextCurrencyFilter(int currency) => currency == MarketCurrency.Xu ? MarketCurrency.Ken
            : currency == MarketCurrency.Ken ? MarketCurrency.Any : MarketCurrency.Xu;
        public static string NoMatch => L.T("market.search.no_match");

        /// <summary>Chữ đưa về dạng so sánh như server: chữ thường, bỏ dấu (NFD bỏ dấu kết hợp), đ thành d.</summary>
        public static string Fold(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new System.Text.StringBuilder(text.Length);
            foreach (char c in text.Normalize(System.Text.NormalizationForm.FormD))
            {
                System.Globalization.UnicodeCategory k = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
                if (k == System.Globalization.UnicodeCategory.NonSpacingMark || k == System.Globalization.UnicodeCategory.SpacingCombiningMark ||
                    k == System.Globalization.UnicodeCategory.EnclosingMark) continue;
                char l = char.ToLowerInvariant(c);
                sb.Append(l == 'đ' ? 'd' : l);
            }
            return sb.ToString();
        }

        /// <summary>Tên có chứa từ khoá (cắt dấu cách hai đầu, không phân biệt hoa thường, dấu); từ khoá rỗng thì khớp mọi tên.</summary>
        public static bool NameMatches(string name, string query)
        {
            string q = Fold((query ?? "").Trim());
            return q.Length == 0 || Fold(name).Contains(q);
        }

        /// <summary>Giá mỗi cái làm tròn xuống, như server (số lượng dưới 1 coi như 1).</summary>
        public static long UnitPrice(long price, int quantity) => price / System.Math.Max(1, quantity);
    }
}
