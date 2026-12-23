using System;
using System.Collections.Generic;
using Games.Core.Clan;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using Spec = Games.UI.Specs.HudClanSpec.Dialog;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Các hộp nhập / chọn của bảng Sứ quân (chữ nguyên văn ở docs/app/events/22-su-quan.md#hộp-thoại-chữ-nguyên-văn): khung <c>sqbb</c>
    /// chung như hộp Khiêu chiến (<see cref="DuelInvite"/>), nằm trên lớp phủ của HUD, một hộp một lúc. Hộp xác nhận một câu dùng
    /// <see cref="UiKit.Ask"/>. Bố cục bên trong chưa REA (<see cref="HudClanSpec.Dialog"/>).
    /// </summary>
    sealed partial class ClanDialogs
    {
        readonly Func<Transform> _hudRoot;
        readonly Action<string> _toast;
        GameObject _open;
        DuelCountdown _countdown;

        public ClanDialogs(Func<Transform> hudRoot, Action<string> toast)
        {
            _hudRoot = hudRoot;
            _toast = toast;
        }

        /// <summary>Hộp đang mở (test, mock); null khi không có.</summary>
        internal GameObject Current => _open != null ? _open : null;

        internal DuelCountdown Countdown => _countdown;

        public void Close()
        {
            if (_open != null) UnityEngine.Object.Destroy(_open);
            _open = null;
            _countdown = null;
        }

        /// <summary>Hộp một ô nhập: <paramref name="submit"/> trả câu lỗi (giữ hộp, toast) hay null (đóng hộp).</summary>
        public void Input(string title, string body, string hint, string initial, int max, string ok, Func<string, string> submit)
        {
            var b = new Builder(this, title);
            b.Text(body);
            InputField field = b.Field(hint, initial, max);
            b.Buttons(ok, () => Submit(submit(field.text)));
            b.Done();
            UiKit.EnterSubmits(field, b.OkButton);
        }

        /// <summary>Hộp chọn một trong <paramref name="options"/> (Đổi chức D44): bấm OK gửi chỉ số đã chọn.</summary>
        public void Choice(string title, string body, IReadOnlyList<string> options, int selected, string ok, Func<int, string> pick)
        {
            var b = new Builder(this, title);
            b.Text(body);
            Func<int> chosen = b.Radio(options, selected);
            b.Buttons(ok, () => Submit(pick(chosen())));
            b.Done();
        }

        /// <summary>Hộp Cách nhận người (<c>sqbv</c>): ba cách, lời giải thích, ô cấp tối thiểu, Lưu / Huỷ.</summary>
        public void Admission(ClanAdmission current, int minLevel, ClanConfig config, Func<ClanAdmission, string, string> save)
        {
            var b = new Builder(this, L.T("clan.applications.admission"));
            var names = new List<string>();
            foreach (ClanAdmission a in new[] { ClanAdmission.Auto, ClanAdmission.Review, ClanAdmission.Closed }) names.Add(ClanText.Admission(a));
            Func<int> chosen = b.Radio(names, (int)current);
            b.Text(L.T("clan.admission.help"));
            InputField level = b.LabeledField(L.T("clan.admission.min_level"), minLevel.ToString(), Spec.MinLevelMax);
            b.Text(L.F("clan.admission.range", ("low", config.MinLevelLow), ("high", config.MinLevelHigh)));
            b.Buttons(L.T("clan.admission.save"), () => Submit(save((ClanAdmission)chosen(), level.text)));
            b.Done();
        }

        /// <summary>Hộp Lập sứ quân (<c>sqay</c>): ô tên, chọn cờ (<see cref="ClanConfig.Flags"/> cờ), dòng phí, Lập / Huỷ.</summary>
        public void Create(ClanConfig config, Func<string, int, string> submit)
        {
            var b = new Builder(this, L.T("clan.create.title"));
            InputField name = b.Field(L.T("clan.create.name_hint"), "", Spec.NameMax);
            Func<int> flag = b.Flags(Mathf.Clamp(config.Flags, 1, HudClanSpec.MaxFlag + 1));
            b.Text(L.F("clan.create.fee", ("cost", ClanText.Money(config.CreateCost)), ("level", config.CreateLevel)));
            b.Buttons(L.T("clan.create.ok"), () => Submit(submit(name.text, flag())));
            b.Done();
        }

        /// <summary>Hộp Lời mời (<c>sqbs</c>): người mời, cờ + tên, cấp và quân số, đếm ngược rồi tự đóng; Đồng ý / Từ chối.</summary>
        public void Invite(ClanInvite inv, Action<bool> answer)
        {
            var b = new Builder(this, L.T("clan.invite.title"));
            b.Text(L.F("clan.invite.from", ("name", inv.Inviter)));
            b.Banner(inv.Flag, inv.Name);
            b.Text(L.F("clan.invite.info", ("level", inv.Level), ("members", inv.Members), ("capacity", inv.Capacity)));
            Text count = b.Text("");
            b.Buttons(L.T("common.button.agree"), () =>
            {
                Close();
                answer(true);
            }, L.T("clan.invite.refuse"), () =>
            {
                Close();
                answer(false);
            });
            b.Done();
            _countdown = _open.AddComponent<DuelCountdown>();
            _countdown.Begin(count, Math.Max(1, inv.Seconds), Close, secs => L.F("clan.invite.closes", ("secs", secs)));
        }

        void Submit(string error)
        {
            if (string.IsNullOrEmpty(error))
            {
                Close();
                return;
            }
            _toast(error);
        }

        /// <summary>Xếp các hàng của một hộp từ trên xuống, rồi dựng khung quanh (khung cần biết chiều cao nên dựng sau cùng).</summary>
        sealed class Builder
        {
            readonly ClanDialogs _owner;
            readonly string _title;
            readonly Transform _block;
            readonly RectTransform _pane;
            float _y = Spec.Top;

            public Button OkButton { get; private set; }

            public Builder(ClanDialogs owner, string title)
            {
                owner.Close();
                _owner = owner;
                _title = title;
                Image block = UiKit.Image("Clan Dialog", UiKit.Overlay(owner._hudRoot()), new Color(0, 0, 0, 0));
                UiKit.Stretch(block.rectTransform);
                owner._open = block.gameObject;
                owner._open.AddComponent<UiModal>();
                _block = block.transform;
                _pane = UiKit.Node(_block, "Pane", 0, 0, Spec.Width, 0, Edge.C);
            }

            float Left => (Spec.Width - Spec.BodyW) / 2;

            void Next(float h) => _y += h + Spec.Gap;

            public Text Text(string text)
            {
                Text t = UiKit.Txt(_pane, "Text", text, TextStyle.Body(Spec.TextFont, Ink, TextAnchor.UpperCenter).Wrapped(), Left, _y, Spec.BodyW, Spec.TextLine);
                float h = Mathf.Max(Spec.TextLine, Mathf.Ceil(t.preferredHeight / HudStageSpec.Scale));
                UiKit.Put(t.rectTransform, Left, _y, Spec.BodyW, h);
                Next(h);
                return t;
            }

            public InputField Field(string hint, string initial, int max)
            {
                InputField f = HudChrome.Field(_pane, "Field", hint, max, Left, _y, Spec.BodyW, Spec.FieldH);
                f.text = initial ?? "";
                Next(Spec.FieldH);
                return f;
            }

            public InputField LabeledField(string label, string initial, int max)
            {
                float x = (Spec.Width - Spec.LevelLabelW - Spec.LevelFieldW) / 2;
                UiKit.Txt(_pane, "Label " + label, label, TextStyle.Body(Spec.TextFont, Ink, TextAnchor.MiddleLeft), x, _y, Spec.LevelLabelW, Spec.FieldH);
                InputField f = HudChrome.Field(_pane, label, "", max, x + Spec.LevelLabelW, _y, Spec.LevelFieldW, Spec.FieldH);
                f.text = initial ?? "";
                Next(Spec.FieldH);
                return f;
            }

            /// <summary>Hàng ô tích chọn một (như CheckBox của cửa sổ Tự động, ô đang chọn là ô bật).</summary>
            public Func<int> Radio(IReadOnlyList<string> options, int selected)
            {
                int chosen = Mathf.Clamp(selected, 0, Math.Max(0, options.Count - 1));
                var boxes = new List<Image>();
                float x = Left + Spec.BodyW / 4;
                for (int i = 0; i < options.Count; i++)
                {
                    int k = i;
                    float inset = (Spec.ChoiceH - Spec.CheckArt) / 2;
                    Image box = UiKit.Img(_pane, "Choice " + options[i], i == chosen ? CommonSpec.Check.On : CommonSpec.Check.Off, x + inset, _y + inset, Spec.CheckArt, Spec.CheckArt);
                    boxes.Add(box);
                    Text label = UiKit.Txt(_pane, "ChoiceLabel " + options[i], options[i], TextStyle.Body(Spec.TextFont, Ink, TextAnchor.MiddleLeft),
                        x + Spec.ChoiceH + CommonSpec.Check.LabelGap, _y, Spec.BodyW / 2, Spec.ChoiceH);
                    void Pick()
                    {
                        chosen = k;
                        for (int j = 0; j < boxes.Count; j++) UiKit.SetSprite(boxes[j], j == k ? CommonSpec.Check.On : CommonSpec.Check.Off);
                    }
                    UiKit.Click(box, Pick);
                    UiKit.Click(label, Pick).transition = Selectable.Transition.None;
                    _y += Spec.ChoiceH;
                }
                _y += Spec.Gap;
                return () => chosen;
            }

            /// <summary>Hàng cờ của hộp Lập sứ quân; ô đầu chọn sẵn.</summary>
            public Func<int> Flags(int count)
            {
                int chosen = 0;
                float x0 = (Spec.Width - count * Spec.FlagCell) / 2;
                var cells = new List<Image>();
                for (int i = 0; i < count; i++)
                {
                    int k = i;
                    Image cell = UiKit.Nine(_pane, "Flag " + i, i == 0 ? CommonSpec.RowCardSelected : CommonSpec.RowCard, CommonSpec.RowCardSlice, x0 + i * Spec.FlagCell, _y,
                        Spec.FlagCell, Spec.FlagCellH);
                    cells.Add(cell);
                    UiKit.Img(cell.transform, "Art", HudClanSpec.TagPrefix + i, (Spec.FlagCell - Spec.FlagW) / 2, (Spec.FlagCellH - Spec.FlagH) / 2, Spec.FlagW, Spec.FlagH)
                        .raycastTarget = false;
                    UiKit.Click(cell, () =>
                    {
                        chosen = k;
                        for (int j = 0; j < cells.Count; j++) cells[j].sprite = UiKit.Sliced(j == k ? CommonSpec.RowCardSelected : CommonSpec.RowCard, CommonSpec.RowCardSlice);
                    }).transition = Selectable.Transition.None;
                }
                Next(Spec.FlagCellH);
                return () => chosen;
            }

            /// <summary>Cờ + tên sứ quân trên một hàng, căn giữa.</summary>
            public void Banner(int flag, string name)
            {
                Text t = UiKit.Txt(_pane, "Name", name, TextStyle.Heading(Spec.TextFont + 2, Ink, TextAnchor.MiddleLeft), 0, _y, Spec.BodyW, Spec.FlagH);
                float textW = Mathf.Min(Spec.BodyW - Spec.FlagW - CommonSpec.Check.LabelGap, Mathf.Ceil(TextWidth(t)));
                float x = (Spec.Width - Spec.FlagW - CommonSpec.Check.LabelGap - textW) / 2;
                UiKit.Img(_pane, "Flag", HudClanSpec.TagPrefix + Mathf.Clamp(flag, 0, HudClanSpec.MaxFlag), x, _y, Spec.FlagW, Spec.FlagH);
                UiKit.Put(t.rectTransform, x + Spec.FlagW + CommonSpec.Check.LabelGap, _y, textW, Spec.FlagH);
                Next(Spec.FlagH);
            }

            public void Buttons(string ok, Action okClick, string cancel = null, Action cancelClick = null)
            {
                _y += Spec.ButtonTop - Spec.Gap;
                float x = (Spec.Width - Spec.ButtonW * 2 - Spec.ButtonGap) / 2;
                OkButton = SkinBtn(_pane, ok, HudFrameSpec.Button.Blue, x, _y, Spec.ButtonW, Spec.ButtonH, okClick, Spec.ButtonFont);
                SkinBtn(_pane, cancel ?? L.T("common.button.cancel"), HudFrameSpec.Button.Gray, x + Spec.ButtonW + Spec.ButtonGap, _y, Spec.ButtonW, Spec.ButtonH,
                    cancelClick ?? _owner.Close, Spec.ButtonFont);
                _y += Spec.ButtonH;
            }

            /// <summary>Dựng khung quanh các hàng đã xếp và đặt chúng vào ô nội dung.</summary>
            public void Done()
            {
                float h = _y + Spec.Spacer;
                BattleDialogLayout.Boxed box = BattleDialogLayout.Box(Spec.Width, h);
                BagDialog.Shell(_block, _title, box, _owner.Close);
                UiKit.Put(_pane, Edge.C, box.Pane.x, box.Pane.y, Spec.Width, h);
                _pane.SetAsLastSibling();
            }
        }
    }
}
