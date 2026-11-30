namespace Games.Core.Specs
{
    // docs/app/code-sources.md#coreauthaccountrulescs
    public static class AccountSpec
    {
        public const int UsernameMin = 6, UsernameMax = 50;
        public const int PasswordMin = 6, PasswordMax = 50;
        public const int FullNameMin = 3, FullNameMax = 100;
        public const int EmailMax = 40;
        public const int GmailLocalMin = 6, GmailLocalMax = 30;
        public const string GmailDomain = "@gmail.com";
        public const string GmailLocalPattern = @"^[a-z0-9](?:\.?[a-z0-9])*\z"; // \z, không phải $: $ của .NET khớp cả trước \n cuối
        public const int BirthYears = 100;
        public const int CharacterMin = 5, CharacterMax = 15;
        public const string DateFormat = "yyyy-MM-dd";
        public const string UsernamePattern = "^[a-z0-9_]+$";
    }
}
