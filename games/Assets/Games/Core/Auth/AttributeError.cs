namespace Games.Core.Auth
{
    /// <summary>Lỗi của hộp cộng nhiều điểm tiềm năng (<see cref="AttributeRules.ManyError"/>); khoá i18n dự định <c>attribute.error.&lt;tên&gt;</c>.</summary>
    public enum AttributeError
    {
        None,
        /// <summary>Trống, không phải số, dưới 1 hay quá số điểm còn.</summary>
        BadAmount,
    }

    /// <summary>Chữ của <see cref="AttributeError"/>: chỗ duy nhất đổi lỗi thành câu (giai đoạn F thay bằng khoá i18n).</summary>
    public static class AttributeErrorText
    {
        /// <summary>Câu báo người chơi; <see cref="AttributeError.None"/> là null.</summary>
        public static string? Of(AttributeError error) => error switch
        {
            AttributeError.None => null,
            AttributeError.BadAmount => AttributeSpec.BadAmount,
            _ => "",
        };
    }
}
