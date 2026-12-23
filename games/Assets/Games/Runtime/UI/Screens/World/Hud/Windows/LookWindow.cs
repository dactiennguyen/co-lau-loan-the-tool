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
using SwatchSpec = Games.UI.Specs.HudProfileSpec.Look.Swatch;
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

        sealed class RowView
        {
            /// <summary>Tên lựa chọn đang chọn: giữa hai mũi tên, hay dưới nhãn của hàng màu.</summary>
            public Text Value;
            public Image Prev, Next;
            /// <summary>Vành vàng của từng ô màu (hàng màu); bật ở ô đang chọn.</summary>
            public readonly List<Image> Picked = new List<Image>();
        }

        static readonly IReadOnlyDictionary<int, string> RowTitles = new Dictionary<int, string>
        {
            { CharacterOptionSet.Hair, "profile.look.row.hair" }, { CharacterOptionSet.HairColor, "profile.look.row.hair_color" },
            { CharacterOptionSet.Face, "profile.look.row.face" }, { CharacterOptionSet.Skin, "profile.look.row.skin" },
        };

        static readonly Color RingInk = UiColor.Of(SwatchSpec.RingInk), PickedInk = UiColor.Of(SwatchSpec.SelectedInk);

        readonly Dictionary<int, RowView> _rows = new Dictionary<int, RowView>();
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

            _rows.Clear();
            _rows[CharacterOptionSet.Hair] = Row(f, CharacterOptionSet.Hair, plan.HairRow);
            _rows[CharacterOptionSet.HairColor] = Swatches(f, CharacterOptionSet.HairColor, plan.HairColors);
            _rows[CharacterOptionSet.Face] = Row(f, CharacterOptionSet.Face, plan.FaceRow);
            _rows[CharacterOptionSet.Skin] = Swatches(f, CharacterOptionSet.Skin, plan.SkinColors);

            (_price, _have) = ProfileParts.Money(f, plan.MoneyBox);
            _status = UiKit.Txt(f, "Status", "", TextStyle.Body(Spec.NoteSize, ProfileParts.ErrorInk, TextAnchor.MiddleCenter), plan.Status);
            _reset = ColorBtn(f, L.T("profile.look.default"), CommonSpec.Button.Gray, Spec.LeftButton(plan.W, plan.ButtonY), ResetLook, Spec.ButtonSize);
            _save = ColorBtn(f, L.T("profile.look.save"), CommonSpec.Button.Yellow, Spec.RightButton(plan.W, plan.ButtonY), Save, Spec.ButtonSize);
            Hud.Profile?.Ask();
            Bind();
        }

        static Text Label(RectTransform node, int row, float y, float h) =>
            UiKit.Txt(node, "Label", L.T(RowTitles[row]), TextStyle.Heading(Spec.LabelSize, ProfileParts.LabelInk, TextAnchor.MiddleLeft), 0, y, LookSpec.LabelW, h);

        RowView Row(RectTransform f, int row, Rect r)
        {
            RectTransform node = UiKit.Node(f, "Row " + row, r);
            Label(node, row, 0, r.height);
            float boxW = r.width - LookSpec.LabelW;
            UiKit.Nine(node, "Box", CommonSpec.Field.Background, Vector4.one * CommonSpec.Field.Slice, LookSpec.LabelW, 0, boxW, r.height);
            float arrowSpace = LookSpec.ArrowInset + LookSpec.Arrow.x / 2;
            var view = new RowView
            {
                Value = UiKit.Txt(node, "Value", "", TextStyle.Body(Spec.NoteSize + 1, Ink, TextAnchor.MiddleCenter), LookSpec.LabelW + arrowSpace, 0,
                    boxW - 2 * arrowSpace, r.height),
                Prev = Arrow(node, "Prev", LookSpec.LabelW + LookSpec.ArrowInset, r.height, true, () => Step(row, -1)),
                Next = Arrow(node, "Next", r.width - LookSpec.ArrowInset, r.height, false, () => Step(row, 1)),
            };
            return view;
        }

        /// <summary>Hàng màu: nhãn, tên màu đang chọn bên dưới, và dãy ô tròn; ô thứ i tên "Swatch i".</summary>
        RowView Swatches(RectTransform f, int row, Rect r)
        {
            RectTransform node = UiKit.Node(f, "Row " + row, r);
            float labelY = LookSpec.SwatchLabelGap - LookSpec.SwatchGap;
            Label(node, row, labelY, LookSpec.NameY);
            var view = new RowView
            {
                Value = UiKit.Txt(node, "Value", "", TextStyle.Body(LookSpec.NameSize, ProfileParts.NoteInk, TextAnchor.MiddleLeft), 0, labelY + LookSpec.NameY,
                    LookSpec.LabelW, LookSpec.NameH),
            };
            bool hair = row == CharacterOptionSet.HairColor;
            int columns = SwatchSpec.Columns(r.width - LookSpec.LabelW);
            for (int i = 0; i < _draft.Count(row); i++)
            {
                int index = i;
                Vector2 at = SwatchSpec.Center(i, columns);
                // Vùng chạm rộng cả bước ô (44) cho dễ bấm; hình tròn nằm giữa.
                Image hit = UiKit.SpriteImg(node, "Swatch " + i, null, 0, 0, 0, 0);
                hit.color = Color.clear;
                UiKit.CenterAt(hit.rectTransform, LookSpec.LabelW + at.x, at.y, SwatchSpec.Pitch, SwatchSpec.Pitch);
                view.Picked.Add(Disc(hit.transform, "Picked", SwatchSpec.Selected, PickedInk));
                Disc(hit.transform, "Ring", SwatchSpec.Ring, RingInk);
                Disc(hit.transform, "Fill", SwatchSpec.Fill, UiColor.Of(LookSwatch.Fill(_draft.Choice(row, i).palette, hair)));
                UiKit.Click(hit, () => Pick(row, index));
            }
            return view;
        }

        /// <summary>Đĩa tròn đường kính <paramref name="d"/> giữa ô cha.</summary>
        static Image Disc(Transform parent, string name, float d, Color color)
        {
            Image disc = UiKit.SpriteImg(parent, name, UiKit.Circle, 0, 0, d, d);
            disc.color = color;
            UiKit.CenterAt(disc.rectTransform, SwatchSpec.Pitch / 2, SwatchSpec.Pitch / 2, d, d);
            return disc;
        }

        /// <summary>Mũi tên <c>pointer_arrow</c> động như màn tạo nhân vật; mũi trái là mũi phải lật ngang.</summary>
        static Image Arrow(RectTransform node, string name, float centerX, float rowH, bool mirrored, System.Action click)
        {
            Vector2 size = LookSpec.Arrow;
            Image arrow = UiKit.Img(node, name, LookSpec.ArrowSheet, centerX - size.x / 2, (rowH - size.y) / 2, size.x, size.y);
            if (arrow.sprite != null)
            {
                Sprite[] frames = UiKit.Strip(arrow.sprite);
                arrow.sprite = frames[0];
                UiFrames anim = arrow.gameObject.AddComponent<UiFrames>();
                anim.frames = frames;
                anim.seconds = LookSpec.ArrowSeconds;
            }
            // Lật quanh tâm (pivot giữa), không thì mũi trái nhảy sang trái một bề rộng.
            UiKit.CenterAt(arrow.rectTransform, centerX, rowH / 2, size.x, size.y);
            if (mirrored) arrow.rectTransform.localScale = new Vector3(-1, 1, 1);
            UiKit.Click(arrow, () => click());
            return arrow;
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
            foreach (KeyValuePair<int, RowView> pair in _rows)
            {
                RowView view = pair.Value;
                view.Value.text = _draft.Value(pair.Key);
                Show(view.Prev, _draft.CanStep(pair.Key, -1));
                Show(view.Next, _draft.CanStep(pair.Key, 1));
                for (int i = 0; i < view.Picked.Count; i++) view.Picked[i].enabled = i == _draft.Index(pair.Key);
            }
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

        static void Show(Image arrow, bool on)
        {
            if (arrow == null) return;
            arrow.enabled = on;
            arrow.raycastTarget = on;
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
