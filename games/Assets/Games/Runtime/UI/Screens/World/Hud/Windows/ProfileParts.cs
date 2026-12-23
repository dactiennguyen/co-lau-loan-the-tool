using Games.Core.Common;
using Games.Core.Profile;
using Games.Core.Shop;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using MoneySpec = Games.UI.Specs.HudProfileSpec.Money;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Một dòng tiền của Đổi tên, Ngoại hình (game gốc 1.2.1 <c>com.g.r.sqj</c>): nhãn bên trái, số căn phải, icon loại tiền ở mép phải.
    /// Chưa biết loại tiền thì không có icon và số sát mép phải.
    /// </summary>
    sealed class ProfileMoneyLine
    {
        readonly Text _value;
        readonly Image _icon;
        readonly float _w, _h;

        internal ProfileMoneyLine(Transform parent, string name, string label, Rect r)
        {
            (_w, _h) = (r.width, r.height);
            RectTransform node = UiKit.Node(parent, name + " Line", r);
            UiKit.Txt(node, "Label", label, TextStyle.Body(MoneySpec.TextSize, ProfileParts.LabelInk, TextAnchor.MiddleLeft), 0, 0, _w, _h);
            _value = UiKit.Txt(node, name, "", TextStyle.Body(MoneySpec.TextSize, ProfileParts.LabelInk, TextAnchor.MiddleRight), 0, 0, _w, _h);
            _icon = UiKit.Img(node, name + " Icon", CommonSpec.Xu, 0, 0, 0, 0);
            _icon.enabled = false;
        }

        internal Text Value => _value;
        internal Image Icon => _icon;
        /// <summary>Loại tiền của icon đang hiện; null khi chưa có giá.</summary>
        internal ShopCurrency? Currency { get; private set; }

        internal void Set(string text, ShopCurrency? currency, Color ink)
        {
            Currency = currency;
            Vector2 size = currency.HasValue ? ProfileParts.CoinSize(currency.Value) : Vector2.zero;
            _icon.enabled = currency.HasValue;
            if (currency.HasValue)
            {
                UiKit.SetSprite(_icon, ProfileParts.CoinKey(currency.Value));
                UiKit.Put(_icon.rectTransform, _w - size.x, (_h - size.y) / 2, size.x, size.y);
            }
            float right = currency.HasValue ? size.x + MoneySpec.IconGap : 0;
            UiKit.Put(_value.rectTransform, 0, 0, _w - right, _h);
            _value.text = text;
            _value.color = ink;
        }
    }

    /// <summary>Phần chung của Đổi tên và Ngoại hình: hai dòng tiền, câu trạng thái, nút bật/tắt.</summary>
    static class ProfileParts
    {
        internal static readonly Color ErrorInk = UiColor.Of(AuthArtSpec.ErrorRed);
        /// <summary>Nhãn và số tiền đang có (<c>Color.DARK_GRAY</c>), giá (<c>sqb.s</c>), ghi chú (<c>sqb.a</c>).</summary>
        internal static readonly Color LabelInk = UiColor.Of(Palette.Gdx.DarkGray), PriceInk = UiColor.Of(Palette.Orange),
            NoteInk = UiColor.Of(Palette.Gray);

        /// <summary>Số tiền đang có của nhân vật theo <see cref="HudState.Money"/> (Kim là <c>Kim</c> trong code).</summary>
        internal static ProfileWallet Wallet(HudState s) => new ProfileWallet(s.Money.Xu, s.Money.XuLock, s.Money.Kim);

        internal static string CoinKey(ShopCurrency currency) => currency switch
        {
            ShopCurrency.XuLock => CommonSpec.XuLock,
            ShopCurrency.Kim => CommonSpec.Gold,
            _ => CommonSpec.Xu,
        };

        internal static Vector2 CoinSize(ShopCurrency currency) => currency switch
        {
            ShopCurrency.XuLock => HudShopSpec.XuLockIcon,
            ShopCurrency.Kim => HudShopSpec.GoldIcon,
            _ => HudShopSpec.XuIcon,
        };

        /// <summary>Tấm nền và hai dòng tiền "Giá", "Đang có" trong <paramref name="box"/>.</summary>
        internal static (ProfileMoneyLine price, ProfileMoneyLine have) Money(Transform parent, Rect box)
        {
            Transform panel = Panel(parent, "MoneyBox", box).transform;
            return (new ProfileMoneyLine(panel, "Price", L.T("profile.price_label"), MoneySpec.Line(box.width, 0)),
                new ProfileMoneyLine(panel, "Have", L.T("profile.have_label"), MoneySpec.Line(box.width, 1)));
        }

        /// <summary>Đổ giá và tiền đang có theo loại tiền quản trị chọn; thiếu tiền thì số đang có đỏ. Chưa có giá: chưa biết loại tiền nên
        /// không có icon và dòng tiền đang có để trống.</summary>
        internal static void Price(ProfileMoneyLine price, ProfileMoneyLine have, ProfileInfo info, ProfileAction action, ProfileWallet money)
        {
            if (info == null)
            {
                price.Set(L.T("profile.price_unknown"), null, PriceInk);
                have.Set("", null, LabelInk);
                return;
            }
            ShopCurrency currency = info.Currency(action);
            long balance = money.Of(currency);
            price.Set(Dots(info.Price(action)), currency, PriceInk);
            have.Set(Dots(balance), currency, info.On(action) && balance < info.Price(action) ? ErrorInk : LabelInk);
        }

        /// <summary>Câu hỏi xác nhận của <paramref name="action"/>: giá và tên loại tiền.</summary>
        internal static (string price, string currency) PriceArgs(ProfileInfo info, ProfileAction action) =>
            (Dots(info.Price(action)), ProfileRules.CurrencyName(info.Currency(action)));

        /// <summary>
        /// Câu trạng thái theo thứ tự: Offline, đang hỏi giá, chưa có giá vì không hỏi được hay vừa mất kết nối (báo mất kết nối, đóng mở lại
        /// cửa sổ là hỏi lại), tính năng tắt, rồi <paramref name="message"/> (lỗi kiểm trên máy). Trả true khi nút làm việc bấm được (đã có giá
        /// và đang bật).
        /// </summary>
        internal static bool Status(Text status, IProfileService service, ProfileAction action, string message)
        {
            bool ready = false;
            string text;
            if (service == null) text = Offline;
            else if (service.Info == null) text = service.Asking ? L.T("common.text.loading") : RemoteWorldSource.Lost;
            else if (!service.Info.On(action)) text = ProfileErrorText.Of(ProfileError.Off);
            else
            {
                text = message ?? "";
                ready = true;
            }
            status.text = text;
            status.color = service != null && service.Info == null && service.Asking ? Ink : ErrorInk;
            return ready;
        }

        /// <summary>Nút vàng bấm được (<c>btn-yellow-bd-16</c> của gốc), hay vàng mờ và không bấm được.</summary>
        internal static void Enable(Button button, bool on)
        {
            if (button == null) return;
            button.interactable = on;
            Vector4 slice = HudFrameSpec.Button.Slice;
            Sprite s = UiArt.Hud?.Sliced(CommonSpec.Button.Prefix + (on ? CommonSpec.Button.Yellow : CommonSpec.Button.YellowDisabled), slice.x, slice.y, slice.z, slice.w);
            if (s != null && button.targetGraphic is Image image) image.sprite = s;
        }
    }
}
