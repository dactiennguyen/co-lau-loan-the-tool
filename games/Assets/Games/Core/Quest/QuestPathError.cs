namespace Games.Core.Quest
{
    /// <summary>
    /// Vì sao "Ấn để tìm đường" (<see cref="QuestPath"/>) không bắt đầu hay dừng giữa đường. Chữ ở <see cref="QuestPathErrorText.Of"/>
    /// (khoá i18n dự định <c>quest.error.&lt;tên&gt;</c>).
    /// </summary>
    public enum QuestPathError
    {
        /// <summary>Bắt đầu được / dừng im.</summary>
        None,
        NotRoutable,
        NoRoute,
        Stuck,
    }

    /// <summary>Chữ của <see cref="QuestPathError"/>: chỗ duy nhất đổi lỗi thành câu (giai đoạn F thay bằng khoá i18n).</summary>
    public static class QuestPathErrorText
    {
        /// <summary>Câu toast; <see cref="QuestPathError.None"/> là null.</summary>
        public static string? Of(QuestPathError error) => error switch
        {
            QuestPathError.None => null,
            QuestPathError.NotRoutable => QuestPathSpec.NotRoutable,
            QuestPathError.NoRoute => QuestPathSpec.NoRoute,
            QuestPathError.Stuck => QuestPathSpec.Stuck,
            _ => "",
        };
    }
}
