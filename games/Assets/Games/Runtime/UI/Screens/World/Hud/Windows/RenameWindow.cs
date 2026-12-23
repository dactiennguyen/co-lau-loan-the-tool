using Games.Core.Auth;
using Games.Core.Profile;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using Spec = Games.UI.Specs.HudProfileSpec;
using RenameSpec = Games.UI.Specs.HudProfileSpec.Rename;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Đổi tên (Menu › Nhân vật; game gốc 1.2.1 <c>com.g.r.sqm</c>; tiền do quản trị chọn: Xu, Xu khóa hay Kim): tên hiện tại, ô tên mới, luật tên, hai dòng tiền có icon (giá, đang có), nút Đổi tên
    /// và Hủy. Mở thì hỏi giá; kiểm tên trên máy, hỏi xác nhận một lần rồi gửi. Server từ chối (tên trùng…) bằng Notice: cửa sổ giữ nguyên để sửa
    /// tên; đổi được (ProfileDone) thì đóng.
    /// </summary>
    sealed class RenameWindow : HudWindowBase
    {
        public const string Name = "Rename";

        InputField _field;
        Text _current, _status;
        ProfileMoneyLine _price, _have;
        Button _send;
        /// <summary>Lỗi kiểm trên máy đang hiện; "" khi không có.</summary>
        string _message = "";

        public RenameWindow(HudWindows host) : base(host) { }

        bool IsOpen => Current == Name;

        internal InputField Field => _field;
        internal Button SendButton => _send;
        internal Text StatusText => _status;
        internal ProfileMoneyLine PriceLine => _price;
        internal ProfileMoneyLine HaveLine => _have;

        public void Open()
        {
            Rect box = Spec.Box(RenameSpec.W, RenameSpec.H, StageSize.Current(), StageMode.Portrait);
            RectTransform f = Dialog(Name, L.T("profile.rename.title"), StageMode.Portrait ? FromStage(box) : box);
            _message = "";
            _current = UiKit.Txt(f, "Current", "", TextStyle.Heading(Spec.LabelSize, ProfileParts.LabelInk, TextAnchor.MiddleLeft), RenameSpec.Current);
            _field = TextField(f, "NewName", L.T("profile.rename.hint"), AccountSpec.CharacterMax, RenameSpec.Field);
            // Như ô tên lúc tạo nhân vật: bàn phím ASCII, ký tự khác chữ không dấu và số bị bỏ khi gõ.
            _field.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            _field.onValidateInput = (_, _, c) => AccountRules.IsCharacterNameChar(c) ? c : '\0';
            _field.onValueChanged.AddListener(_ =>
            {
                if (_message.Length == 0) return;
                _message = "";
                Bind();
            });
            UiKit.Txt(f, "Rule", L.F("profile.rename.rule", ("min", AccountSpec.CharacterMin), ("max", AccountSpec.CharacterMax)),
                TextStyle.Body(Spec.NoteSize, ProfileParts.NoteInk, TextAnchor.UpperLeft).Wrapped(), RenameSpec.Rule);
            (_price, _have) = ProfileParts.Money(f, RenameSpec.MoneyBox);
            _status = UiKit.Txt(f, "Status", "", TextStyle.Body(Spec.NoteSize, ProfileParts.ErrorInk, TextAnchor.MiddleCenter).Wrapped(), RenameSpec.Status);
            _send = ColorBtn(f, L.T("profile.rename.button"), CommonSpec.Button.Yellow, Spec.LeftButton(RenameSpec.W, RenameSpec.ButtonY), Submit, Spec.ButtonSize);
            ColorBtn(f, L.T("common.button.cancel"), CommonSpec.Button.Gray, Spec.RightButton(RenameSpec.W, RenameSpec.ButtonY), Close, Spec.ButtonSize);
            Hud.Profile?.Ask();
            Bind();
        }

        /// <summary>Vẽ lại tên hiện tại, giá, tiền đang có và nút theo giá mới nhất.</summary>
        protected internal override void Bind()
        {
            if (!IsOpen) return;
            IProfileService service = Hud.Profile;
            ProfileInfo info = service?.Info;
            _current.text = L.F("profile.rename.current", ("name", Hud.Character != null ? Hud.Character.name : ""));
            ProfileParts.Price(_price, _have, info, ProfileAction.Rename, ProfileParts.Wallet(Hud.State));
            ProfileParts.Enable(_send, ProfileParts.Status(_status, service, ProfileAction.Rename, _message));
        }

        void Submit()
        {
            IProfileService service = Hud.Profile;
            if (!IsOpen || service == null || service.Waiting) return;
            string name = _field.text.Trim();
            ProfileError error = ProfileRules.CheckName(name, Hud.Character != null ? Hud.Character.name : "");
            if (error == ProfileError.None) error = ProfileRules.CheckPay(service.Info, ProfileAction.Rename, ProfileParts.Wallet(Hud.State));
            if (error != ProfileError.None)
            {
                Say(ProfileErrorText.Of(error));
                return;
            }
            (string price, string currency) = ProfileParts.PriceArgs(service.Info, ProfileAction.Rename);
            string ask = L.F("profile.rename.ask", ("name", name), ("price", price), ("currency", currency));
            UiKit.Ask(CurrentRoot, ask, () => Send(name));
        }

        void Send(string name)
        {
            IProfileService service = Hud.Profile;
            // Hai lần chạm "Có" trong một khung hình: chỉ gửi một gói.
            if (!IsOpen || service == null || service.Waiting) return;
            if (!service.Rename(name))
            {
                Say(RemoteWorldSource.Lost);
                return;
            }
            UiTimedWait.Show(Host.HudRoot, () => !service.Waiting, () => TimedOut(service));
        }

        /// <summary>Hết giờ chờ mà server không trả lời: thôi chờ để bấm lại được.</summary>
        void TimedOut(IProfileService service)
        {
            service.Cancel();
            HudToast(TimedWaitSpec.TimeoutText);
        }

        void Say(string text)
        {
            _message = text ?? "";
            Bind();
        }

        /// <summary>Server đã đổi tên: đóng nếu đang mở.</summary>
        public void Done()
        {
            if (IsOpen) Close();
        }
    }
}
