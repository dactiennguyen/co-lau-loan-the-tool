using Games.Core.Craft;

namespace Games.Core.Smith
{
    /// <summary>
    /// Lý do <see cref="SmithBench.Put"/> không đặt được món, hay <see cref="SmithBench.StartCheck"/> không gửi Bắt đầu. Chữ ở
    /// <see cref="SmithErrorText.Of"/> (khoá i18n dự định <c>smith.error.&lt;tên&gt;</c>, tên viết thường, gạch dưới).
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
        /// <summary>Tách đá: trang bị +0.</summary>
        NotUpgraded,
        /// <summary>Ghép Nhẫn: đã đủ 2 nhẫn.</summary>
        Enough,
        /// <summary>Bắt đầu khi server chưa báo sẵn sàng.</summary>
        NotEnough,
    }

    /// <summary>Chữ của <see cref="SmithError"/>: chỗ duy nhất đổi lỗi thành câu (giai đoạn F thay bằng khoá i18n).</summary>
    public static class SmithErrorText
    {
        /// <summary>Câu báo người chơi; <see cref="SmithError.None"/> là null, <see cref="SmithError.NothingPlaced"/> là "".
        /// <paramref name="gridSize"/>: số ô lưới của cửa sổ (<see cref="SmithBench.GridSize"/>) cho <see cref="SmithError.GridFull"/>.</summary>
        public static string? Of(SmithError error, int gridSize = 0) => error switch
        {
            SmithError.None => null,
            SmithError.ItemChanged => SmithSpec.ItemChanged,
            SmithError.AlreadyPicked => CraftSpec.AlreadyPicked,
            SmithError.NotSuitable => SmithSpec.NotSuitable,
            SmithError.TransmuteNeed => SmithSpec.TransmuteNeed,
            SmithError.GridFull => SmithSpec.GridFull(gridSize),
            SmithError.FuseGridFull => SmithSpec.Window.FusePrompt,
            SmithError.NotUpgraded => SmithSpec.Window.SplitPrompt,
            SmithError.Enough => CraftSpec.Enough,
            SmithError.NotEnough => SmithSpec.NotEnough,
            _ => "",
        };
    }
}
