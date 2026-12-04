using Games.Core.Smith;
using Games.Core.Text;

namespace Games.Core.Craft
{
    /// <summary>
    /// Lý do <see cref="CraftBench.Put"/> không đặt được chồng nguyên liệu, hay <see cref="CraftBench.StartCheck"/> không gửi Kết hợp. Chữ ở
    /// <see cref="CraftErrorText.Of"/> (khoá i18n <c>craft.error.&lt;tên&gt;</c>).
    /// </summary>
    public enum CraftError
    {
        /// <summary>Đã đặt / gửi được.</summary>
        None,
        /// <summary>Kết hợp khi lưới trống: không làm gì, không báo.</summary>
        NothingPlaced,
        ItemChanged,
        AlreadyPicked,
        NotSuitable,
        /// <summary>Chồng cùng loại khi các chồng đã đặt đủ số: lời + chữ cửa sổ.</summary>
        Enough,
        /// <summary>Băng Tâm cả túi chưa đủ: "Cần {need} {name} (đang có {have})".</summary>
        IceLack,
        /// <summary>Kết hợp khi chưa sẵn sàng.</summary>
        NotEnough,
    }

    /// <summary>Kết quả của <see cref="CraftBench.Put"/>: lỗi và số của lời (chỉ <see cref="CraftError.IceLack"/> dùng).</summary>
    public readonly struct CraftRefusal
    {
        public CraftRefusal(CraftError error, int need = 0, string? item = null, long have = 0)
        {
            Error = error;
            Need = need;
            Item = item;
            Have = have;
        }

        public CraftError Error { get; }
        public int Need { get; }
        public string? Item { get; }
        public long Have { get; }

        public static implicit operator CraftRefusal(CraftError error) => new CraftRefusal(error);
    }

    /// <summary>Chữ của <see cref="CraftError"/>: chỗ duy nhất đổi lỗi thành câu (khoá trong <c>Resources/i18n/vi.json</c>).</summary>
    public static class CraftErrorText
    {
        /// <summary>Câu báo người chơi; <see cref="CraftError.None"/> là null, <see cref="CraftError.NothingPlaced"/> là "".</summary>
        public static string? Of(CraftError error) => Of(new CraftRefusal(error), "");

        /// <summary>Như <see cref="Of(CraftError)"/>; <paramref name="windowText"/> là chữ cửa sổ (<see cref="CraftBench.Text"/>) nối sau
        /// lời <see cref="CraftError.Enough"/>.</summary>
        public static string? Of(CraftRefusal r, string windowText) => r.Error switch
        {
            CraftError.None => null,
            CraftError.ItemChanged => L.T("craft.error.item_changed"),
            CraftError.AlreadyPicked => L.T("craft.error.already_picked"),
            CraftError.NotSuitable => L.T("craft.error.not_suitable"),
            CraftError.Enough => L.T("craft.error.enough") + "\n" + windowText,
            CraftError.IceLack => L.F("craft.error.ice_lack", ("need", r.Need), ("name", r.Item), ("have", r.Have)),
            CraftError.NotEnough => L.T("craft.error.not_enough"),
            _ => "",
        };
    }
}
