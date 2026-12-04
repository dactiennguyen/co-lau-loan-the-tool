using Games.Core.Text;

namespace Games.Core.Quest
{
    /// <summary>
    /// Vì sao "Ấn để tìm đường" (<see cref="QuestPath"/>) không bắt đầu hay dừng giữa đường. Chữ ở <see cref="QuestPathErrorText.Of"/>
    /// (khoá i18n <c>quest.error.&lt;tên&gt;</c>).
    /// </summary>
    public enum QuestPathError
    {
        /// <summary>Bắt đầu được / dừng im.</summary>
        None,
        NotRoutable,
        NoRoute,
        Stuck,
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
            _ => "",
        };
    }
}
