using Games.Core.Text;

namespace Games.Core.Auth
{
    /// <summary>
    /// Lỗi của ô đăng ký và tên nhân vật (<see cref="AccountRules"/>). Chữ ở <see cref="AccountErrorText.Of"/> (khoá i18n
    /// <c>account.error.&lt;tên&gt;</c>).
    /// </summary>
    public enum AccountError
    {
        None,
        UsernameLength,
        UsernameChars,
        PasswordLength,
        ConfirmMismatch,
        FullNameEmpty,
        FullNameLength,
        BirthDateEmpty,
        BirthDateFuture,
        BirthDateInvalid,
        EmailEmpty,
        EmailNotGmail,
        EmailInvalid,
        CharacterNameEmpty,
        CharacterNameLength,
        CharacterNameChars,
    }

    /// <summary>Chữ của <see cref="AccountError"/>: chỗ duy nhất đổi lỗi thành câu (khoá trong <c>Resources/i18n/vi.json</c>).</summary>
    public static class AccountErrorText
    {
        /// <summary>Câu báo người chơi; <see cref="AccountError.None"/> là null.</summary>
        public static string? Of(AccountError error) => error switch
        {
            AccountError.None => null,
            AccountError.UsernameLength => L.F("account.error.username_length", ("min", AccountSpec.UsernameMin), ("max", AccountSpec.UsernameMax)),
            AccountError.UsernameChars => L.T("account.error.username_chars"),
            AccountError.PasswordLength => L.F("account.error.password_length", ("min", AccountSpec.PasswordMin), ("max", AccountSpec.PasswordMax)),
            AccountError.ConfirmMismatch => L.T("account.error.confirm_mismatch"),
            AccountError.FullNameEmpty => L.T("account.error.full_name_empty"),
            AccountError.FullNameLength => L.F("account.error.full_name_length", ("min", AccountSpec.FullNameMin), ("max", AccountSpec.FullNameMax)),
            AccountError.BirthDateEmpty => L.T("account.error.birth_date_empty"),
            AccountError.BirthDateFuture => L.T("account.error.birth_date_future"),
            AccountError.BirthDateInvalid => L.T("account.error.birth_date_invalid"),
            AccountError.EmailEmpty => L.T("account.error.email_empty"),
            AccountError.EmailNotGmail => L.T("account.error.email_not_gmail"),
            AccountError.EmailInvalid => L.T("account.error.email_invalid"),
            AccountError.CharacterNameEmpty => L.T("account.error.character_name_empty"),
            AccountError.CharacterNameLength => L.F("account.error.character_name_length", ("min", AccountSpec.CharacterMin), ("max", AccountSpec.CharacterMax)),
            AccountError.CharacterNameChars => L.T("account.error.character_name_chars"),
            _ => "",
        };
    }
}
