using System;
using System.Globalization;
using System.Text;

namespace Games.Core.Donate
{
    /// <summary>
    /// Nội dung mã VietQR chuyển khoản nhanh (chuẩn EMVCo của NAPAS): người dùng quét bằng app ngân hàng thì có sẵn ngân hàng, số tài
    /// khoản, số tiền và nội dung. Dựng ngay trên máy, không gọi dịch vụ ngoài.
    /// </summary>
    public static class VietQr
    {
        const string Napas = "A000000727", ToAccount = "QRIBFTTA", Vnd = "704", Country = "VN";

        /// <summary>Chuỗi của mã QR; null khi dữ liệu không đóng gói được (trường dài quá 99 ký tự).</summary>
        public static string? Payload(string bin, string accountNumber, long amount, string memo)
        {
            try
            {
                string target = Field("00", bin) + Field("01", accountNumber);
                string body = Field("00", "01")
                    + Field("01", "12") // mã dùng cho đúng một số tiền
                    + Field("38", Field("00", Napas) + Field("01", target) + Field("02", ToAccount))
                    + Field("53", Vnd)
                    + Field("54", amount.ToString(CultureInfo.InvariantCulture))
                    + Field("58", Country)
                    + Field("62", Field("08", Plain(memo)))
                    + "6304";
                return body + Crc(body).ToString("X4", CultureInfo.InvariantCulture);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        static string Field(string id, string value)
        {
            if (value.Length > 99) throw new ArgumentOutOfRangeException(nameof(value));
            return id + value.Length.ToString("00", CultureInfo.InvariantCulture) + value;
        }

        /// <summary>Nội dung chuyển khoản chỉ còn ASCII: bỏ dấu tiếng Việt, ký tự lạ thành khoảng trắng (server so cũng bỏ dấu).</summary>
        public static string Plain(string text)
        {
            var sb = new StringBuilder();
            foreach (char c in (text ?? "").Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(c == 'đ' ? 'd' : c == 'Đ' ? 'D' : c >= ' ' && c <= '~' ? c : ' ');
            }
            return sb.ToString().Trim();
        }

        /// <summary>CRC-16/CCITT-FALSE (đa thức 0x1021, khởi đầu 0xFFFF) của chuỗi ASCII.</summary>
        public static ushort Crc(string ascii)
        {
            int crc = 0xFFFF;
            foreach (char c in ascii)
            {
                crc ^= (byte)c << 8;
                for (int i = 0; i < 8; i++) crc = (crc & 0x8000) != 0 ? (crc << 1) ^ 0x1021 : crc << 1;
            }
            return (ushort)crc;
        }
    }
}
