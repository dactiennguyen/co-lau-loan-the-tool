using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Profile;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using Spec = Games.UI.Specs.HudProfileSpec;
using LookSpec = Games.UI.Specs.HudProfileSpec.Look;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Ngoại hình (Menu › Nhân vật; game gốc 1.2.1 <c>com.g.r.sqa</c>; tiền do quản trị chọn): hình nhân vật đang chơi đứng trên bệ đá, hàng
    /// Kiểu tóc và Khuôn mặt chọn bằng mũi tên, hàng Màu tóc và Màu da là dãy ô màu tròn bấm để chọn (<c>squ</c>), hai dòng tiền có icon,
    /// nút Mặc định và Lưu. Hình đổi ngay khi chọn; Lưu chỉ bấm được khi đã đổi, hỏi xác nhận một lần rồi gửi.
    /// </summary>
    sealed class LookWindow : HudWindowBase
    {
        public const string Name = "Look";

        static readonly IReadOnlyDictionary<int, string> RowTitles = new Dictionary<int, string>
        {
            { CharacterOptionSet.Hair, "profile.look.row.hair" }, { CharacterOptionSet.HairColor, "profile.look.row.hair_color" },
            { CharacterOptionSet.Face, "profile.look.row.face" }, { CharacterOptionSet.Skin, "profile.look.row.skin" },
        };

        readonly Dictionary<int, LookRows.ArrowRow> _arrows = new Dictionary<int, LookRows.ArrowRow>();
        readonly Dictionary<int, LookRows.SwatchRow> _swatches = new Dictionary<int, LookRows.SwatchRow>();
        LookDraft _draft;
        CharacterRig _rig;
        ProfileMoneyLine _price, _have;
        Text _status;
        Button _save, _reset;
        string _message = "";

        public LookWindow(HudWindows host) : base(host) { }

        bool IsOpen => Current == Name;

        internal LookDraft Draft => _draft;
        internal Button SaveButton => _save;
        internal Button ResetButton => _reset;
        internal Text StatusText => _status;
        internal ProfileMoneyLine PriceLine => _price;
        internal ProfileMoneyLine HaveLine => _have;

        public void Open()
        {
            CharacterRecord c = Hud.Character;
            _draft = new LookDraft(c?.appearance ?? new Appearance(), Hud.Options);
            _message = "";
            var plan = new LookSpec.Plan(StageMode.Portrait, _draft.Count(CharacterOptionSet.HairColor), _draft.Count(CharacterOptionSet.Skin));
            Rect box = Spec.Box(plan.W, plan.H, StageSize.Current(), StageMode.Portrait);
            RectTransform f = Dialog(Name, L.T("profile.look.title"), StageMode.Portrait ? FromStage(box) : box);

            Panel(f, "Preview", plan.Preview);
            // Cánh rộng hơn ô hình: cắt ở mép ô.
            const float inset = LookSpec.ClipInset;
            RectTransform clip = UiKit.Node(f, "PreviewClip",
                new Rect(plan.Preview.x + inset, plan.Preview.y + inset, plan.Preview.width - 2 * inset, plan.Preview.height - 2 * inset));
            clip.gameObject.AddComponent<RectMask2D>();
            var inside = new Rect(-inset, -inset, plan.Preview.width, plan.Preview.height);
            UiKit.Img(clip, "Pedestal", LookSpec.Pedestal, LookSpec.PedestalIn(inside));
            Vector2 feet = LookSpec.FeetIn(inside);
            RectTransform stand = UiKit.Node(clip, "Character", new Rect(feet.x, feet.y, 0, 0));
            _rig = null;
            if (c != null && CharacterSheets.Load() != null)
            {
                _rig = new CharacterRig(stand, CharacterSheets.Load(), LookSpec.CharacterScale * HudStageSpec.Scale) { FacingRight = true, WingPoseEnabled = false };
                _rig.AddFootShadow();
            }

            _arrows.Clear();
            _swatches.Clear();
            _arrows[CharacterOptionSet.Hair] = Row(f, CharacterOptionSet.Hair, plan.HairRow);
            _swatches[CharacterOptionSet.HairColor] = Swatches(f, CharacterOptionSet.HairColor, plan.HairColors);
            _arrows[CharacterOptionSet.Face] = Row(f, CharacterOptionSet.Face, plan.FaceRow);
            _swatches[CharacterOptionSet.Skin] = Swatches(f, CharacterOptionSet.Skin, plan.SkinColors);

            (_price, _have) = ProfileParts.Money(f, plan.MoneyBox);
            _status = UiKit.Txt(f, "Status", "", TextStyle.Body(Spec.NoteSize, ProfileParts.ErrorInk, TextAnchor.MiddleCenter), plan.Status);
            _reset = ColorBtn(f, L.T("profile.look.default"), CommonSpec.Button.Gray, Spec.LeftButton(plan.W, plan.ButtonY), ResetLook, Spec.ButtonSize);
            _save = ColorBtn(f, L.T("profile.look.save"), CommonSpec.Button.Yellow, Spec.RightButton(plan.W, plan.ButtonY), Save, Spec.ButtonSize);
            Hud.Profile?.Ask();
            Bind();
        }

        LookRows.ArrowRow Row(RectTransform f, int row, Rect r) =>
            LookRows.Arrows(f, "Row " + row, L.T(RowTitles[row]), r, delta => Step(row, delta));

        /// <summary>Hàng màu xếp lưới: ô thứ i tên "Swatch i", tô màu của lựa chọn thứ i.</summary>
        LookRows.SwatchRow Swatches(RectTransform f, int row, Rect r)
        {
            bool hair = row == CharacterOptionSet.HairColor;
            var fills = new List<Color>();
            for (int i = 0; i < _draft.Count(row); i++) fills.Add(UiColor.Of(LookSwatch.Fill(_draft.Choice(row, i).palette, hair)));
            return LookRows.Swatches(f, "Row " + row, L.T(RowTitles[row]), r, fills, index => Pick(row, index));
        }

        void Step(int row, int delta)
        {
            if (_draft == null || !_draft.Step(row, delta)) return;
            _message = "";
            Bind();
        }

        void Pick(int row, int index)
        {
            if (_draft == null || !_draft.Pick(row, index)) return;
            _message = "";
            Bind();
        }

        void ResetLook()
        {
            if (_draft == null) return;
            _draft.Reset();
            _message = "";
            Bind();
        }

        /// <summary>Vẽ lại hàng, ô màu đang chọn, hình, hai dòng tiền và hai nút.</summary>
        protected internal override void Bind()
        {
            if (!IsOpen || _draft == null) return;
            foreach (KeyValuePair<int, LookRows.ArrowRow> pair in _arrows)
                pair.Value.Bind(_draft.Value(pair.Key), _draft.CanStep(pair.Key, -1), _draft.CanStep(pair.Key, 1));
            foreach (KeyValuePair<int, LookRows.SwatchRow> pair in _swatches) pair.Value.Bind(_draft.Value(pair.Key), _draft.Index(pair.Key));
            _rig?.Show(Preview(), Hud.Options);
            IProfileService service = Hud.Profile;
            ProfileParts.Price(_price, _have, service?.Info, ProfileAction.Look, ProfileParts.Wallet(Hud.State));
            bool ready = ProfileParts.Status(_status, service, ProfileAction.Look, _message);
            ProfileParts.Enable(_save, ready && _draft.Changed);
            if (_reset != null) _reset.interactable = _draft.Changed;
        }

        /// <summary>Nhân vật đang chơi (áo, vũ khí, cánh đang mặc) với ngoại hình đang chọn; ẩn nón như gốc (<c>sqa.a</c> 0x365d564 đặt cờ ẩn nón)
        /// và bỏ cải trang, vì hai thứ này che tóc, mặt, da.</summary>
        CharacterRecord Preview()
        {
            CharacterRecord c = Hud.Character != null ? Hud.Character.Clone() : new CharacterRecord();
            c.appearance = _draft.Current.Clone();
            c.hideHat = true;
            c.costume = 0;
            return c;
        }

        void Save()
        {
            IProfileService service = Hud.Profile;
            if (!IsOpen || service == null || service.Waiting || _draft == null || !_draft.Changed) return;
            ProfileError error = ProfileRules.CheckPay(service.Info, ProfileAction.Look, ProfileParts.Wallet(Hud.State));
            if (error != ProfileError.None)
            {
                _message = ProfileErrorText.Of(error);
                Bind();
                return;
            }
            Appearance look = _draft.Current.Clone();
            (string price, string currency) = ProfileParts.PriceArgs(service.Info, ProfileAction.Look);
            UiKit.Ask(CurrentRoot, L.F("profile.look.ask", ("price", price), ("currency", currency)), () => Send(look));
        }

        void Send(Appearance look)
        {
            IProfileService service = Hud.Profile;
            // Hai lần chạm "Có" trong một khung hình: chỉ gửi một gói.
            if (!IsOpen || service == null || service.Waiting) return;
            if (!service.Look(look))
            {
                _message = RemoteWorldSource.Lost;
                Bind();
                return;
            }
            UiTimedWait.Show(Host.HudRoot, () => !service.Waiting, () =>
            {
                // Hết giờ chờ mà server không trả lời: thôi chờ để bấm lại được.
                service.Cancel();
                HudToast(TimedWaitSpec.TimeoutText);
            });
        }

        /// <summary>Server đã đổi ngoại hình: đóng nếu đang mở.</summary>
        public void Done()
        {
            if (IsOpen) Close();
        }
    }
}
