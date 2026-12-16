using Games.Core.Text;

namespace Games.Core.Items
{
    public enum CostumeTermKind
    {
        Forever,
        Ended,
        /// <summary>Chưa mặc lần nào: <see cref="CostumeTerm.Value"/> là số ngày.</summary>
        Days,
        /// <summary>Đang đếm: <see cref="CostumeTerm.Value"/> là ms Unix lúc hết hạn.</summary>
        Until,
    }

    /// <summary>Hạn dùng của một cải trang (game-server/docs/rules/items.md#hạn-cải-trang). Mặc định là vĩnh viễn.</summary>
    public readonly struct CostumeTerm
    {
        const int WireEnded = 0, WireDays = 1, WireUntil = 2;

        public readonly CostumeTermKind Kind;
        public readonly long Value;

        public CostumeTerm(CostumeTermKind kind, long value = 0)
        {
            Kind = kind;
            Value = value;
        }

        /// <summary>Trạng thái trong gói Costume; trạng thái lạ của server mới hơn coi như vĩnh viễn.</summary>
        public static CostumeTerm FromWire(int state, ulong value) => state switch
        {
            WireEnded => new CostumeTerm(CostumeTermKind.Ended),
            WireDays => new CostumeTerm(CostumeTermKind.Days, (long)value),
            WireUntil => new CostumeTerm(CostumeTermKind.Until, (long)value),
            _ => default,
        };

        public int WireState => Kind switch
        {
            CostumeTermKind.Days => WireDays,
            CostumeTermKind.Until => WireUntil,
            _ => WireEnded,
        };

        public bool Limited => Kind != CostumeTermKind.Forever;

        /// <summary>Server đã báo hết hạn. Đồng hồ máy có thể sai nên hạn đang đếm không tự thành hết hạn ở client.</summary>
        public bool Ended => Kind == CostumeTermKind.Ended;

        /// <summary>Dòng hạn dùng của bảng chi tiết món, hạn đang đếm thì đếm ngược tới giây; "" với món vĩnh viễn.</summary>
        public string Line(long nowMs)
        {
            const long dayS = 86_400;
            switch (Kind)
            {
                case CostumeTermKind.Ended:
                    return L.T("item.info.term_ended");
                case CostumeTermKind.Days:
                    return L.F("item.info.term_days", ("days", Value));
                case CostumeTermKind.Until:
                    long left = (Value - nowMs) / 1000;
                    if (left <= 0) return L.T("item.info.term_soon");
                    string clock = $"{left % dayS / 3600:00}:{left % 3600 / 60:00}:{left % 60:00}";
                    return left >= dayS ? L.F("item.info.term_left_days", ("d", left / dayS), ("clock", clock)) : L.F("item.info.term_left", ("left", clock));
                default:
                    return "";
            }
        }
    }
}
