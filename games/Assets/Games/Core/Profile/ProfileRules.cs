using Games.Core.Auth;
using Games.Core.Shop;
using Games.Core.Text;

namespace Games.Core.Profile
{
    /// <summary>Lý do cửa sổ Đổi tên / Ngoại hình không gửi lệnh. Server vẫn kiểm lại tất cả (tên trùng, đủ tiền, cấm từ).</summary>
    public enum ProfileError
    {
        None,
        NameEmpty,
        NameLength,
        NameChars,
        SameName,
        NotEnoughKim,
        NotEnoughXu,
        NotEnoughXuLock,
        Off,
    }

    public static class ProfileErrorText
    {
        /// <summary>Câu báo người chơi; <see cref="ProfileError.None"/> là "".</summary>
        public static string Of(ProfileError error) => error switch
        {
            ProfileError.NameEmpty => L.T("profile.error.name_empty"),
            ProfileError.NameLength => L.F("profile.error.name_length", ("min", AccountSpec.CharacterMin), ("max", AccountSpec.CharacterMax)),
            ProfileError.NameChars => L.T("profile.error.name_chars"),
            ProfileError.SameName => L.T("profile.error.same_name"),
            ProfileError.NotEnoughKim => L.T("common.error.not_enough_kim"),
            ProfileError.NotEnoughXu => L.T("common.error.not_enough_xu"),
            ProfileError.NotEnoughXuLock => L.T("profile.error.not_enough_xu_lock"),
            ProfileError.Off => L.T("profile.error.off"),
            _ => "",
        };
    }

    /// <summary>Kiểm trên máy trước khi hỏi xác nhận: cùng luật tên nhân vật lúc tạo (game-server/docs/rules/characters.md).</summary>
    public static class ProfileRules
    {
        /// <param name="current">tên đang dùng; tên mới phải khác (so đúng từng chữ: đổi hoa/thường vẫn là đổi).</param>
        public static ProfileError CheckName(string name, string current)
        {
            string n = (name ?? "").Trim();
            switch (AccountRules.CheckCharacterName(n))
            {
                case AccountError.CharacterNameEmpty: return ProfileError.NameEmpty;
                case AccountError.CharacterNameLength: return ProfileError.NameLength;
                case AccountError.CharacterNameChars: return ProfileError.NameChars;
            }
            return n == (current ?? "") ? ProfileError.SameName : ProfileError.None;
        }

        /// <summary>Được trả cho <paramref name="action"/> không: tính năng đang bật và đủ tiền loại quản trị chọn. Chưa có giá
        /// (<paramref name="info"/> null) là tắt.</summary>
        /// <param name="money">số đang có của từng loại tiền.</param>
        public static ProfileError CheckPay(ProfileInfo? info, ProfileAction action, ProfileWallet money)
        {
            if (info == null || !info.On(action)) return ProfileError.Off;
            ShopCurrency currency = info.Currency(action);
            if (money.Of(currency) >= info.Price(action)) return ProfileError.None;
            return currency switch
            {
                ShopCurrency.Xu => ProfileError.NotEnoughXu,
                ShopCurrency.XuLock => ProfileError.NotEnoughXuLock,
                _ => ProfileError.NotEnoughKim,
            };
        }

        /// <summary>Tên loại tiền người chơi thấy.</summary>
        public static string CurrencyName(ShopCurrency currency) => currency switch
        {
            ShopCurrency.Xu => L.T("common.currency.xu"),
            ShopCurrency.XuLock => L.T("common.currency.xu_locked"),
            _ => L.T("common.currency.kim"),
        };
    }

    /// <summary>Số tiền đang có của nhân vật theo từng loại.</summary>
    public readonly struct ProfileWallet
    {
        public readonly long Xu, XuLock, Kim;

        public ProfileWallet(long xu, long xuLock, long kim) => (Xu, XuLock, Kim) = (xu, xuLock, kim);

        /// <summary>Loại tiền lạ (server mới hơn) coi như Kim.</summary>
        public long Of(ShopCurrency currency) => currency switch
        {
            ShopCurrency.Xu => Xu,
            ShopCurrency.XuLock => XuLock,
            _ => Kim,
        };
    }
}
