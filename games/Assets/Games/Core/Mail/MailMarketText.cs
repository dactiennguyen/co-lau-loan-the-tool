using System.Collections.Generic;
using Games.Core.Common;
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
            if (d < MinuteMs) return "Vừa xong";
            if (d < HourMs) return d / MinuteMs + " phút trước";
            if (d < DayMs) return d / HourMs + " giờ trước";
            if (d < 2 * DayMs) return "Hôm qua";
            return d / DayMs + " ngày trước";
        }

        /// <summary>Thời gian còn bán ("23 giờ 10 phút"); "" khi đã hết hạn (cửa sổ hiện "Hết hạn, sẽ về hộp thư").</summary>
        public static string TimeLeft(ulong expiresAtMs, long nowMs)
        {
            long d = (long)expiresAtMs - nowMs;
            if (expiresAtMs == 0 || d <= 0) return "";
            long h = d / HourMs, m = d % HourMs / MinuteMs;
            if (h > 0) return m > 0 ? $"{h} giờ {m} phút" : $"{h} giờ";
            return m > 0 ? $"{m} phút" : "Dưới 1 phút";
        }

        // Hòm thư: câu hỏi lại của game gốc (14-npc.md, c2s/1219, c2s/1221).
        public const string DeleteAsk = "Bạn có muốn xóa thư này không?";
        /// <summary>Game gốc hỏi câu này trước <c>c2s/1221</c>; ở đây Xóa hết chỉ xoá thư không còn gì để nhận, nên câu đúng nghĩa.</summary>
        public const string DeleteAllAsk = "Bạn có muốn xóa tất cả thư đã nhận không?";
        /// <summary>Lời server khi xoá thư còn quà (game-server/docs/rules/mail.md): client báo luôn, không gửi.</summary>
        public const string DeleteGift = "Thư còn quà chưa nhận, hãy nhận quà trước khi xoá";
        /// <summary>Ô nội dung khi chờ MailContent (game gốc: "Đang tải nội dung…").</summary>
        public const string Loading = "Đang tải nội dung…";
        /// <summary>Thư mới tới (game gốc: "Bạn có thư mới: …", phần sau dấu hai chấm chưa đo; ở đây là tiêu đề).</summary>
        public static string NewMail(string title) => "Bạn có thư mới: " + title;

        // Gửi thư (18-players-checkin.md, inventory.md: com.g.l.sqk, com.g.l.sqj).
        public static string NoItem => L.T("mail.error.no_item");
        public const string LockedItem = "Vật phẩm không thể gửi!";
        public static string NoRecipient => L.T("mail.error.no_recipient");
        public static string NoTitle => L.T("mail.error.no_title");
        public static string TooMany => L.T("mail.error.too_many");
        public const int SendItemsMax = 6;
        public const long SendFee = 1000;

        /// <summary>"Gửi thư cho X kèm N món, phí 1.000 Xu?" (N đếm số ô, không đếm số lượng) [Đo ML1].</summary>
        public static string SendAsk(string to, int slots, long fee = SendFee) => $"Gửi thư cho {to} kèm {slots} món, phí {Money(fee)} Xu?";

        /// <summary>Kiểm tra trên máy trước khi gửi (server kiểm lại hết); <see cref="MailError.None"/> khi được.</summary>
        public static MailError CheckSend(string to, string title, IReadOnlyList<(int slot, int quantity)> items)
        {
            if (string.IsNullOrWhiteSpace(to)) return MailError.NoRecipient;
            if (string.IsNullOrWhiteSpace(title)) return MailError.NoTitle;
            if (items == null || items.Count == 0) return MailError.NoItem;
            if (items.Count > SendItemsMax) return MailError.TooMany;
            return MailError.None;
        }

        // Chợ trời (14-npc.md: Mua, Đăng bán, Thu hồi).
        public static string BuyAsk(string name, long price) => $"Mua {name} với giá {Money(price)} Xu?";
        public static string SellAsk(string name, long price, long fee) => $"Đăng bán {name} với giá {Money(price)} Xu? Phí đăng bán {Money(fee)} Xu.";
        public static string CancelAsk(string name) => $"Thu hồi {name} về hành trang?";
        /// <summary>Câu hỏi trước Gia hạn: game gốc chưa đo (chữ của project).</summary>
        public static string ExtendAsk(string name, long fee, int hours) => $"Gia hạn {name} thêm {hours} giờ, phí {Money(fee)} Xu?";
        public const string Extended = "Gia hạn vật phẩm thành công";

        // Tìm theo tên, xếp theo giá: game gốc không có (yêu cầu người dùng 03/12), chữ của project; luật như server
        // (game-server/docs/rules/market.md#tìm-và-xếp).
        public const string SearchButton = "Tìm", SearchHint = "Tên vật phẩm";
        /// <summary>Nhãn nút xếp theo thứ tự xoay vòng, chỉ số = mã xếp (0 Mới nhất, 1 Giá tăng, 2 Giá giảm).</summary>
        public static readonly IReadOnlyList<string> SortLabels = new string[] { "Mới nhất", "Giá tăng", "Giá giảm" };
        public const string NoMatch = "Không có vật phẩm nào khớp.";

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
