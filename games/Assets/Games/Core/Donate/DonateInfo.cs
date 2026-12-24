using System;
using Games.Core.Net;

namespace Games.Core.Donate
{
    /// <summary>Thông tin chuyển khoản và tỉ lệ Kim của tài khoản đang chơi (S2C 262 DonateInfo), số tiền là đồng.</summary>
    public sealed class DonateInfo
    {
        /// <summary>Kim tối đa một lần nạp (KIM_MAIL_MAX của server).</summary>
        public const long KimMax = 1_000_000_000;

        public string Bank = "", Bin = "", AccountNumber = "", AccountName = "", Memo = "";
        public long Min, Step, Max;
        public long[] Presets = Array.Empty<long>();

        /// <summary>Có đuôi Kim (server cũ không gửi: cửa sổ không ghi số Kim).</summary>
        public bool HasKim;
        public long KimPerThousand;
        /// <summary>Bậc thưởng: từ số tiền (đồng) thì thêm % Kim gốc.</summary>
        public (long Min, int Percent)[] Bonus = Array.Empty<(long, int)>();
        /// <summary>Đợt khuyến mại tài khoản đang được; % 0 là không có.</summary>
        public int PromoPercent;
        public string PromoName = "";

        /// <summary>Đọc DonateInfo; null khi donate đang đóng (<c>u8 0</c>). Byte thêm phía sau (server mới hơn) bỏ qua.</summary>
        public static DonateInfo? Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            if (r.U8() == 0) return null;
            var info = new DonateInfo
            {
                Bank = r.Str(), Bin = r.Str(), AccountNumber = r.Str(), AccountName = r.Str(), Memo = r.Str(),
                Min = (long)r.U64(), Step = (long)r.U64(), Max = (long)r.U64(),
            };
            info.Presets = new long[r.U8()];
            for (int i = 0; i < info.Presets.Length; i++) info.Presets[i] = (long)r.U64();
            if (r.Done) return info;
            info.HasKim = true;
            info.KimPerThousand = r.U32();
            info.Bonus = new (long, int)[r.U8()];
            for (int i = 0; i < info.Bonus.Length; i++) info.Bonus[i] = ((long)r.U64(), r.U16());
            info.PromoPercent = r.U16();
            info.PromoName = r.Str();
            return info;
        }

        /// <summary>% của bậc thưởng cao nhất mà <paramref name="amount"/> đồng đạt được (0 khi chưa tới bậc nào).</summary>
        public int TierPercent(long amount)
        {
            long best = -1;
            int tier = 0;
            foreach ((long min, int percent) in Bonus)
                if (amount >= min && min > best) (best, tier) = (min, percent);
            return tier;
        }

        /// <summary>Đợt khuyến mại thắng bậc thưởng ở <paramref name="amount"/> đồng (% của đợt lớn hơn; bằng nhau tính là bậc).</summary>
        public bool PromoWins(long amount) => PromoPercent > TierPercent(amount);

        /// <summary>% thêm của <paramref name="amount"/> đồng: mức cao hơn giữa bậc thưởng và đợt khuyến mại, không cộng dồn, như
        /// <c>donate::quote</c> của server.</summary>
        public int BonusPercent(long amount) => PromoWins(amount) ? PromoPercent : TierPercent(amount);

        /// <summary>Kim nhận được khi nạp <paramref name="amount"/> đồng: Kim gốc (làm tròn xuống) cộng % thêm của Kim gốc (làm tròn
        /// xuống), tối đa <see cref="KimMax"/>. Số thật server tính lúc tiền tới.</summary>
        public long Kim(long amount)
        {
            if (amount <= 0) return 0;
            decimal b = Math.Floor((decimal)amount * KimPerThousand / 1000);
            decimal total = b + Math.Floor(b * BonusPercent(amount) / 100);
            return (long)Math.Min(total, KimMax);
        }

        /// <summary>Mức chọn sẵn khi mở cửa sổ: mức gợi ý đầu, không có thì mức tối thiểu.</summary>
        public long First => Presets.Length > 0 ? Presets[0] : Min;

        /// <summary>Số tiền tự nhập dùng được: trong khoảng tối thiểu và tối đa, đúng bước (như ô nhập trên web).</summary>
        public bool Accepts(long amount) => amount >= Min && amount <= Max && (Step <= 0 || amount % Step == 0);

        /// <summary>Đọc ô tự nhập: bỏ qua dấu chấm, phẩy, khoảng trắng ("50.000"); −1 khi không có số hay quá lớn.</summary>
        public static long Parse(string? text)
        {
            long v = -1;
            foreach (char c in text ?? "")
            {
                if (c < '0' || c > '9') continue;
                v = Math.Max(v, 0) * 10 + (c - '0');
                if (v > 999_999_999_999) return -1;
            }
            return v;
        }
    }
}
