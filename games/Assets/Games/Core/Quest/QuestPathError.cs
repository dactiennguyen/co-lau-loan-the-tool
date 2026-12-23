using Games.Core.Text;

namespace Games.Core.Quest
{
    /// <summary>
    /// Vì sao "Ấn để tìm đường" (<see cref="QuestPath"/>) không bắt đầu hay dừng giữa đường. Chữ ở <see cref="QuestPathErrorText.Of"/>
    /// (khoá i18n <c>quest.error.&lt;tên&gt;</c>, riêng <see cref="NoBoss"/> là <c>quest.path.no_boss</c>).
    /// </summary>
    public enum QuestPathError
    {
        /// <summary>Bắt đầu được / dừng im.</summary>
        None,
        NotRoutable,
        NoRoute,
        Stuck,
        /// <summary>Chưa có đồ thị cổng (<c>sqn.f()</c> tắt hay <c>sqf.b()</c> rỗng): "Chức năng đang được cập nhật."</summary>
        NotReady,
        /// <summary>Chỉ bỏ luật cấp mới có đường (<c>sqj.a == null &amp;&amp; b</c>): "Chưa đủ cấp để tới bản đồ này".</summary>
        LevelTooLow,
        /// <summary>Loại 3 không còn con boss nào trên bản đồ (0x1a47d80): "Không thấy boss trên bản đồ".</summary>
        NoBoss,
    }

    /// <summary>Chữ của <see cref="QuestPathError"/>: chỗ duy nhất đổi lỗi thành câu (khoá trong <c>Resources/i18n/vi.json</c>).</summary>
    public static class QuestPathErrorText
    {
        /// <summary>Câu toast; <see cref="QuestPathError.None"/> là null.</summary>
        public static string? Of(QuestPathError error) => error switch
        {
            QuestPathError.None => null,
            QuestPathError.NotRoutable => L.T("quest.error.not_routable"),
            QuestPathError.NoRoute => L.T("quest.error.no_route"),
            QuestPathError.Stuck => L.T("quest.error.stuck"),
            QuestPathError.NotReady => L.T("quest.error.not_ready"),
            QuestPathError.LevelTooLow => L.T("quest.error.level_too_low"),
            QuestPathError.NoBoss => L.T("quest.path.no_boss"),
            _ => "",
        };
    }
}
