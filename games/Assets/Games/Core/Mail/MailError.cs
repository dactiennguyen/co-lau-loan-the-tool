namespace Games.Core.Mail
{
    /// <summary>Lỗi kiểm trên máy trước khi gửi thư (<see cref="MailMarketText.CheckSend"/>); khoá i18n dự định <c>mail.error.&lt;tên&gt;</c>.</summary>
    public enum MailError
    {
        None,
        NoRecipient,
        NoTitle,
        NoItem,
        TooMany,
    }

    /// <summary>Chữ của <see cref="MailError"/>: chỗ duy nhất đổi lỗi thành câu (giai đoạn F thay bằng khoá i18n).</summary>
    public static class MailErrorText
    {
        /// <summary>Câu báo người chơi; <see cref="MailError.None"/> là null.</summary>
        public static string? Of(MailError error) => error switch
        {
            MailError.None => null,
            MailError.NoRecipient => MailMarketText.NoRecipient,
            MailError.NoTitle => MailMarketText.NoTitle,
            MailError.NoItem => MailMarketText.NoItem,
            MailError.TooMany => MailMarketText.TooMany,
            _ => "",
        };
    }
}
