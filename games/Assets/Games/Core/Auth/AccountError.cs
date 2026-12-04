namespace Games.Core.Auth
{
    /// <summary>
    /// Lỗi của ô đăng ký và tên nhân vật (<see cref="AccountRules"/>). Chữ ở <see cref="AccountErrorText.Of"/> (khoá i18n dự định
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

    /// <summary>Chữ của <see cref="AccountError"/>: chỗ duy nhất đổi lỗi thành câu (giai đoạn F thay bằng khoá i18n).</summary>
    public static class AccountErrorText
    {
        /// <summary>Câu báo người chơi; <see cref="AccountError.None"/> là null.</summary>
        public static string? Of(AccountError error) => error switch
        {
            AccountError.None => null,
            AccountError.UsernameLength => $"Tên tài khoản từ {AccountSpec.UsernameMin} đến {AccountSpec.UsernameMax} ký tự!",
            AccountError.UsernameChars => "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!",
            AccountError.PasswordLength => $"Mật khẩu từ {AccountSpec.PasswordMin} đến {AccountSpec.PasswordMax} ký tự!",
            AccountError.ConfirmMismatch => "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!",
            AccountError.FullNameEmpty => "Vui lòng nhập họ và tên!",
            AccountError.FullNameLength => $"Họ và tên từ {AccountSpec.FullNameMin} đến {AccountSpec.FullNameMax} ký tự!",
            AccountError.BirthDateEmpty => "Vui lòng chọn ngày sinh!",
            AccountError.BirthDateFuture => "Ngày sinh không được sau hôm nay!",
            AccountError.BirthDateInvalid => "Ngày sinh không hợp lệ!",
            AccountError.EmailEmpty => "Vui lòng nhập email!",
            AccountError.EmailNotGmail => "Chỉ nhận email Gmail (đuôi @gmail.com)!",
            AccountError.EmailInvalid => "Địa chỉ Gmail không hợp lệ!",
            AccountError.CharacterNameEmpty => "Chưa nhập tên nhân vật",
            AccountError.CharacterNameLength => $"Tên nhân vật từ {AccountSpec.CharacterMin} đến {AccountSpec.CharacterMax} ký tự!",
            AccountError.CharacterNameChars => "Tên nhân vật chỉ gồm chữ, số và dấu cách!",
            _ => "",
        };
    }
}
