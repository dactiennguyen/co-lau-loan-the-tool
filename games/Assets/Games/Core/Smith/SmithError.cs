using Games.Core.Text;

namespace Games.Core.Smith
{
    /// <summary>
    /// Lý do <see cref="SmithBench.Put"/> không đặt được món, hay <see cref="SmithBench.StartCheck"/> không gửi Bắt đầu. Chữ ở
    /// <see cref="SmithErrorText.Of"/> (khoá i18n <c>smith.error.&lt;tên&gt;</c>, tên viết thường, gạch dưới).
    /// </summary>
    public enum SmithError
    {
        /// <summary>Đã đặt / gửi được.</summary>
        None,
        /// <summary>Bắt đầu khi chưa có món: không làm gì, không báo.</summary>
        NothingPlaced,
        ItemChanged,
        /// <summary>Cửa sổ 2 ô: món của ô túi này đã đặt.</summary>
        AlreadyPicked,
        NotSuitable,
        /// <summary>Chuyển hoá: món không phải trang bị, vật phẩm Chuyển hoá.</summary>
        TransmuteNeed,
        /// <summary>Lưới Nâng cấp hết chỗ: "Tối đa {max} viên đá".</summary>
        GridFull,
        /// <summary>Lưới Luyện đá hết chỗ: lời nhắc của cửa sổ.</summary>
        FuseGridFull,
        /// <summary>Ghép bùa: quá số bùa nhiều nhất của loại đang đặt.</summary>
        CharmGridFull,
        /// <summary>Ghép bùa: khác loại hay khác cấp với bùa đã đặt.</summary>
        CharmSameKind,
        /// <summary>Tách đá: trang bị +0.</summary>
        NotUpgraded,
        /// <summary>Ghép Nhẫn: đã đủ 2 nhẫn.</summary>
        Enough,
        /// <summary>Bắt đầu khi server chưa báo sẵn sàng.</summary>
        NotEnough,
    }

    /// <summary>Chữ của <see cref="SmithError"/>: chỗ duy nhất đổi lỗi thành câu (khoá trong <c>Resources/i18n/vi.json</c>).</summary>
    public static class SmithErrorText
    {
        /// <summary>Câu báo người chơi; <see cref="SmithError.None"/> là null, <see cref="SmithError.NothingPlaced"/> là "".
        /// <paramref name="gridSize"/>: số món đặt được của cửa sổ (<see cref="SmithBench.Capacity"/>) cho <see cref="SmithError.GridFull"/>,
        /// <see cref="SmithError.CharmGridFull"/>.</summary>
        public static string? Of(SmithError error, int gridSize = 0) => error switch
        {
            SmithError.None => null,
            SmithError.ItemChanged => L.T("smith.error.item_changed"),
            SmithError.AlreadyPicked => L.T("smith.error.already_picked"),
            SmithError.NotSuitable => L.T("smith.error.not_suitable"),
            SmithError.TransmuteNeed => L.T("smith.error.transmute_need"),
            SmithError.GridFull => L.F("smith.error.grid_full", ("max", gridSize)),
            SmithError.FuseGridFull => L.T("smith.error.fuse_grid_full"),
            SmithError.CharmGridFull => L.F("smith.error.charm_grid_full", ("max", gridSize)),
            SmithError.CharmSameKind => L.T("smith.error.charm_same_kind"),
            SmithError.NotUpgraded => L.T("smith.error.not_upgraded"),
            SmithError.Enough => L.T("smith.error.enough"),
            SmithError.NotEnough => L.T("smith.error.not_enough"),
            _ => "",
        };
    }
}
