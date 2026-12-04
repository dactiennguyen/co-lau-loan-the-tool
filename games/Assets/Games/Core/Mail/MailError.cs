using Games.Core.Text;

namespace Games.Core.Mail
{
    /// <summary>Lỗi kiểm trên máy trước khi gửi thư (<see cref="MailMarketText.CheckSend"/>); khoá i18n <c>mail.error.&lt;tên&gt;</c>.</summary>
    public enum MailError
    {
        None,
        NoRecipient,
        NoTitle,
        NoItem,
        TooMany,
    }

    /// <summary>Chữ của <see cref="MailError"/>: chỗ duy nhất đổi lỗi thành câu (khoá trong <c>Resources/i18n/vi.json</c>).</summary>
    public static class MailErrorText
    {
        /// <summary>Câu báo người chơi; <see cref="MailError.None"/> là null.</summary>
        public static string? Of(MailError error) => error switch
        {
            MailError.None => null,
            MailError.NoRecipient => L.T("mail.error.no_recipient"),
            MailError.NoTitle => L.T("mail.error.no_title"),
            MailError.NoItem => L.T("mail.error.no_item"),
            MailError.TooMany => L.T("mail.error.too_many"),
            _ => "",
        };
    }
}
