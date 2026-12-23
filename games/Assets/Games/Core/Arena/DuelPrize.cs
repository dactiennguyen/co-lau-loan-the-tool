using System;
using Games.Core.Market;
using Games.Core.Net;

namespace Games.Core.Arena
{
    /// <summary>Phần thưởng của một lời mời khiêu chiến: hai bên góp bằng nhau, người thắng nhận cả phần trừ phí.</summary>
    public struct DuelPrize
    {
        /// <summary>Mã tiền như <see cref="MarketCurrency"/> (0 Xu, 2 Kim).</summary>
        public int Currency;
        /// <summary>Số mỗi bên góp.</summary>
        public ulong Stake;
        /// <summary>Số người thắng nhận, đã trừ phí.</summary>
        public ulong Payout;
        public int FeePercent;
    }

    /// <summary>
    /// Luật phần thưởng khiêu chiến server đang cho (DuelPrizeRules, S2C 226; game-server/docs/rules/arena.md#phần-thưởng-khiêu-chiến).
    /// <see cref="Hidden"/>: server cũ hay quản trị đang tắt, hộp gửi lời mời không có mục Phần thưởng.
    /// </summary>
    public sealed class DuelPrizeRules
    {
        public static readonly DuelPrizeRules Hidden = new DuelPrizeRules();

        public bool Xu, Kim;
        public int FeePercent;
        public ulong XuMin, XuMax, KimMin, KimMax;
        /// <summary>Số trận có phần thưởng mỗi ngày; 0 là không giới hạn.</summary>
        public int PerDay;

        public bool Shown => Xu || Kim;

        /// <summary>Tiền chọn sẵn: Xu trước, Xu tắt thì Kim.</summary>
        public int Preferred => Xu ? MarketCurrency.Xu : MarketCurrency.Kim;

        public bool Allows(int currency) => currency == MarketCurrency.Xu ? Xu : currency == MarketCurrency.Kim && Kim;

        /// <summary>Khoảng số mỗi bên góp, gồm hai đầu.</summary>
        public (ulong min, ulong max) Range(int currency) => currency == MarketCurrency.Kim ? (KimMin, KimMax) : (XuMin, XuMax);

        public bool InRange(int currency, ulong stake)
        {
            (ulong min, ulong max) = Range(currency);
            return stake >= min && stake <= max;
        }

        /// <summary>Phần thưởng khi mỗi bên góp <paramref name="stake"/>; phí tính trên tổng hai bên, làm tròn xuống (như
        /// <c>Prize::payout</c> của server).</summary>
        public DuelPrize Of(int currency, ulong stake)
        {
            ulong total = checked(stake * 2);
            ulong fee = (ulong)((decimal)total * FeePercent / 100m);
            return new DuelPrize { Currency = currency, Stake = stake, Payout = total - fee, FeePercent = FeePercent };
        }

        /// <summary>DuelPrizeRules (S2C 226): <c>u8 loại tiền (bit 0 Xu, 1 Kim), u8 phí %, u64 Xu ít nhất, nhiều nhất, u64 Kim ít nhất,
        /// nhiều nhất, u16 số trận mỗi ngày</c>; byte thêm phía sau (server mới hơn) bỏ qua.</summary>
        public static DuelPrizeRules Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            int bits = r.U8();
            return new DuelPrizeRules
            {
                Xu = (bits & 1) != 0,
                Kim = (bits & 2) != 0,
                FeePercent = Math.Min(r.U8(), 100),
                XuMin = r.U64(),
                XuMax = r.U64(),
                KimMin = r.U64(),
                KimMax = r.U64(),
                PerDay = r.U16(),
            };
        }
    }
}
