using System;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Text;
using OpenFeeSpec = Games.Core.Items.ItemActionSpec.OpenFee;

namespace Games.Core.Open
{
    /// <summary>
    /// Mở nhiều món một lần (luật bản làm lại, không có ở game gốc; game-server/docs/rules/open.md#mở-nhiều): hộp chọn số món và
    /// nút "Mở hết". Server mở tới <see cref="MaxBatch"/> món một gói, kiểm đủ phí cho cả số đó trước, túi đầy giữa chừng thì dừng
    /// và báo số đã mở.
    /// </summary>
    public static class OpenBatch
    {
        /// <summary>Số món nhiều nhất một gói (<c>open::MAX_BATCH</c> của server).</summary>
        public const int MaxBatch = 100;

        /// <summary>
        /// Số món "Mở hết": min(số món cùng mã trong túi, số món đủ phí, <see cref="MaxBatch"/>). Phí và loại tiền theo mã của client
        /// như <see cref="ItemSlotRules.OpenCheck"/> (phí 0, Lượng hay chưa biết số dư: không giới hạn theo tiền, server kiểm lại).
        /// Chỗ trong túi không tính ở đây: quà chưa biết trước (nhiều quà vào chồng có sẵn hay là Xu khóa), server dừng khi túi đầy.
        /// </summary>
        public static int Max(int have, int fee, int currency, long xu, long xuLock)
        {
            long max = Math.Min(Math.Max(0, have), MaxBatch);
            if (fee >= 1 && currency <= OpenFeeSpec.CurrencyXu && xu >= 0)
            {
                long balance = currency == OpenFeeSpec.CurrencyXu ? xu : xuLock;
                max = Math.Min(max, Math.Max(0, balance) / fee);
            }
            return (int)max;
        }

        /// <summary>Số trong ô nhập: ngoài 1..<paramref name="max"/> thì kẹp lại; không phải số thì 1.</summary>
        public static int Parse(string text, int max)
        {
            int top = Math.Max(1, max);
            return long.TryParse((text ?? "").Trim(), out long v) ? (int)Math.Max(1, Math.Min(v, top)) : 1;
        }

        /// <summary>Câu hỏi của hộp: "Mở bao nhiêu Trứng Gà? (có 12)".</summary>
        public static string Ask(string item, int have) => L.F("item.open_many.ask", ("item", item), ("have", have));

        /// <summary>Dòng phí theo số đã chọn ("Tốn 2.500 Xu khóa"); phí 0 hay loại tiền client không hỏi thì rỗng.</summary>
        public static string FeeLine(int fee, int currency, int count)
        {
            if (fee < 1 || currency > OpenFeeSpec.CurrencyXu) return "";
            string money = currency == OpenFeeSpec.CurrencyXu ? OpenFeeSpec.Xu : OpenFeeSpec.XuLock;
            return L.F("item.open_many.fee", ("fee", GameText.Grouped((long)fee * count, ".")), ("currency", money));
        }

        public static string All => L.T("item.open_many.all");
    }
}
