using System;
using Games.Core.Arena;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudDuelSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hai hộp Khiêu chiến ở Đấu Trường (game-server/docs/rules/arena.md; docs/app/events/20-dau-truong.md): hộp gửi lời mời
    /// (<c>com.g.m.sqj</c>, <see cref="Open"/>) và hộp lời mời tới (<c>com.g.m.sqf</c>, <see cref="Incoming"/>, đếm ngược 20 giây rồi tự
    /// từ chối). Không đóng cửa sổ HUD đang mở: nằm trên lớp phủ của HUD. Gửi và trả lời qua <see cref="WorldHud.DuelService"/>; lỗi
    /// của server tới bằng Notice.
    /// </summary>
    sealed partial class DuelInvite : HudWindowBase
    {
        GameObject _send, _incoming;
        DuelCountdown _countdown;

        public DuelInvite(HudWindows host) : base(host) { }

        /// <summary>Hộp gửi lời mời đang mở (test, mock).</summary>
        internal GameObject SendDialog => _send;
        /// <summary>Hộp lời mời tới đang mở (test, mock).</summary>
        internal GameObject IncomingDialog => _incoming;
        internal DuelCountdown Countdown => _countdown;

        /// <summary>
        /// Mời <paramref name="name"/> khiêu chiến (lối vào cho menu người chơi). Client gốc kiểm trước: chính mình, cấp mình, cấp người kia
        /// (<paramref name="level"/> &lt; 0 khi không biết; server kiểm lại); lỗi thì toast, không mở hộp.
        /// </summary>
        public void Open(string name, int level = -1)
        {
            name ??= "";
            var me = Hud.Character;
            DuelInviteError error = DuelInviteRules.Check(me?.name ?? "", me?.level ?? 0, name, level);
            if (error != DuelInviteError.None)
            {
                UiKit.Toast(Host.HudRoot, DuelInviteErrorText.Of(error));
                return;
            }
            Build(new Draft
            {
                Name = name, Level = level, Flags = new DuelFlags(ArenaSpec.WatchDefault, ArenaSpec.NoSkillsDefault), Currency = PrizeRules.Preferred,
                Stake = PrizeRules.Range(PrizeRules.Preferred).min,
            });
        }

        void Build(Draft d)
        {
            Close(ref _send);
            DuelPrizeRules rules = PrizeRules;
            string ask = d.Level >= 0 ? L.F(Spec.Send.AskKey, ("name", d.Name), ("level", d.Level)) : L.F(Spec.Send.AskNoLevelKey, ("name", d.Name));

            const float w = Spec.Send.Width;
            Transform block = Block("Duel Invite", out GameObject go);
            _send = go;
            Text label = UiKit.Txt(block, "Ask", ask, TextStyle.Heading(Spec.TextFont, Ink, TextAnchor.UpperLeft).Wrapped(), 0, 0, Spec.Send.LabelW, Spec.TextLine, Edge.C);
            float labelH = Mathf.Max(Spec.TextLine, UiKit.TextHeight(label));
            float watchY = Spec.Send.LabelTop + labelH + Spec.Send.WatchTop;
            float skillsY = watchY + Spec.Send.CheckBox + Spec.Send.NoSkillsTop;
            float prizeY = skillsY + Spec.Send.CheckBox;
            float buttonsY = prizeY + PrizeHeight(d, rules) + Spec.ButtonTop;
            float h = buttonsY + Spec.ButtonH + Spec.FrameSpacer;
            Rect pane = Frame(block, Spec.Title, w, h, () => Close(ref _send));
            UiKit.Put(label.rectTransform, Edge.C, pane.x + (w - Spec.Send.LabelW) / 2, pane.y + Spec.Send.LabelTop, Spec.Send.LabelW, labelH);
            label.transform.SetAsLastSibling();
            Check(block, Spec.Send.Watch, Spec.MarkWatch, d.Flags.Watch, pane.x + Spec.Send.CheckLeft, pane.y + watchY, on => d.Flags.Watch = on);
            Check(block, Spec.Send.NoSkills, Spec.MarkNoSkills, d.Flags.NoSkills, pane.x + Spec.Send.CheckLeft, pane.y + skillsY, on => d.Flags.NoSkills = on);
            if (rules.Shown) PrizeRow(block, d, rules, pane.x + Spec.Send.CheckLeft, pane.y + prizeY + Spec.Prize.Top);
            Buttons(block, pane, w, buttonsY, Spec.Send.Ok, Spec.Send.Cancel, () => Send(d), () => Close(ref _send));
        }

        void Send(Draft d)
        {
            DuelPrize? prize = null;
            if (d.Prize)
            {
                string refusal = PrizeRefusal(d);
                if (refusal != null)
                {
                    UiKit.Toast(Host.HudRoot, refusal);
                    return;
                }
                prize = PrizeRules.Of(d.Currency, d.Stake);
            }
            IDuelService service = Hud.DuelService;
            Close(ref _send);
            if (service == null || !service.Invite(d.Name, d.Flags, prize))
            {
                UiKit.Toast(Host.HudRoot, WorldHud.NotConnected);
                return;
            }
            UiKit.Toast(Host.HudRoot, L.F("arena.invite.sent", ("name", d.Name)));
        }

        /// <summary>Có người mời mình (DuelInvited): hộp có Đồng ý / Từ chối, tự từ chối khi hết giờ. Lời mời mới thay hộp cũ (lời mời
        /// cũ để server tự hết hạn) [Chưa đo].</summary>
        internal void Incoming(DuelInvitation inv)
        {
            if (inv == null) return;
            Close(ref _incoming);
            const float w = Spec.Incoming.Width;
            Transform block = Block("Duel Incoming", out GameObject go);
            _incoming = go;
            float textX = Spec.Incoming.IconSize + Spec.Incoming.IconGap;
            Text text = UiKit.Txt(block, "Text", L.F("arena.incoming.text", ("name", inv.Name), ("level", inv.Level)),
                TextStyle.Heading(Spec.TextFont, Ink, TextAnchor.UpperLeft).Wrapped(), 0, 0, Spec.Incoming.TextW, Spec.TextLine, Edge.C);
            float textH = Mathf.Max(Spec.TextLine, UiKit.TextHeight(text));
            bool marks = inv.Flags.Watch || inv.Flags.NoSkills;
            float recordY = textH + Spec.Incoming.RecordTop;
            float recordEnd = recordY + Spec.TextLine;
            float prizeY = recordEnd + Spec.Prize.IncomingTop;
            Text terms = null;
            if (inv.Prize is DuelPrize p)
            {
                terms = PrizeTerms(block, p);
                recordEnd = prizeY + PrizeCardHeight(terms) + Spec.Prize.IncomingBottom;
            }
            float marksY = recordEnd + Spec.Incoming.MarksTop;
            float countY = (marks ? marksY + Spec.MarkSize : recordEnd) + Spec.Incoming.CountdownTop;
            float rowH = Mathf.Max(Spec.Incoming.IconSize, countY + Spec.Incoming.CountdownLine);
            float buttonsY = Spec.Incoming.RowTop + rowH + Spec.ButtonTop;
            float h = buttonsY + Spec.ButtonH + Spec.FrameSpacer;
            Rect pane = Frame(block, Spec.Title, w, h, () => Answer(inv, false));
            // Bảng rộng 400 căn giữa hộp 440; trong bảng, biểu tượng + chữ (44 + 14 + 326) căn giữa.
            float x0 = pane.x + (w - Spec.Incoming.RowW) / 2 + (Spec.Incoming.RowW - textX - Spec.Incoming.TextW) / 2, y0 = pane.y + Spec.Incoming.RowTop;
            float iconInset = (Spec.Incoming.IconSize - Spec.Incoming.IconArt) / 2;
            UiKit.Img(block, "Icon", Spec.Incoming.Icon, x0 + iconInset, y0 + iconInset, Spec.Incoming.IconArt, Spec.Incoming.IconArt, Edge.C);
            UiKit.Put(text.rectTransform, Edge.C, x0 + textX, y0, Spec.Incoming.TextW, textH);
            text.transform.SetAsLastSibling();
            UiKit.Txt(block, "Record", L.F("arena.incoming.record", ("wins", inv.Wins), ("losses", inv.Losses)), TextStyle.Heading(Spec.TextFont, Ink, TextAnchor.UpperLeft),
                x0 + textX, y0 + recordY, Spec.Incoming.TextW, Spec.TextLine, Edge.C);
            if (inv.Prize is DuelPrize shown) PrizeCard(block, shown, terms, x0 + textX, y0 + prizeY);
            if (marks)
            {
                float mx = x0 + textX;
                if (inv.Flags.Watch) mx = Mark(block, Spec.MarkWatch, Spec.Send.Watch, mx, y0 + marksY);
                if (inv.Flags.NoSkills) Mark(block, Spec.MarkNoSkills, Spec.Send.NoSkills, mx, y0 + marksY);
            }
            Text count = UiKit.Txt(block, "Countdown", "", TextStyle.Body(Spec.Incoming.CountdownFont, Ink, TextAnchor.UpperLeft),
                x0 + textX, y0 + countY, Spec.Incoming.TextW, Spec.Incoming.CountdownLine, Edge.C);
            Buttons(block, pane, w, buttonsY, Spec.Incoming.Agree, Spec.Incoming.Refuse, () => Answer(inv, true), () => Answer(inv, false));
            _countdown = go.AddComponent<DuelCountdown>();
            _countdown.Begin(count, Math.Min(inv.Seconds > 0 ? inv.Seconds : ArenaSpec.InviteSeconds, ArenaSpec.InviteSeconds), () => Answer(inv, false));
        }

        /// <summary>Người mình mời từ chối (DuelRefused).</summary>
        internal void Refused(string name) => UiKit.Toast(Host.HudRoot, L.F("arena.refused", ("name", name ?? "")));

        /// <summary>Trận khiêu chiến bắt đầu: đóng mọi hộp.</summary>
        internal void CloseAll()
        {
            Close(ref _help);
            Close(ref _send);
            Close(ref _incoming);
        }

        void Answer(DuelInvitation inv, bool accept)
        {
            Close(ref _incoming);
            Hud.DuelService?.Answer(inv.Id, accept);
        }

        void Close(ref GameObject go)
        {
            if (go == _incoming) _countdown = null;
            if (go != null) UnityEngine.Object.Destroy(go);
            go = null;
        }

        Transform Block(string name, out GameObject go)
        {
            Image block = UiKit.Image(name, UiKit.Overlay(Host.HudRoot), new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            go = block.gameObject;
            go.AddComponent<UiModal>();
            return block.transform;
        }

        /// <summary>Khung <c>sqbb</c> quanh nội dung rộng <paramref name="w"/>, cao <paramref name="h"/> (đã gồm hàng trống 12); trả ô nội dung.</summary>
        static Rect Frame(Transform block, string title, float w, float h, Action close)
        {
            BattleDialogLayout.Boxed box = BattleDialogLayout.Box(w, h);
            BagDialog.Shell(block, title, box, close);
            return box.Pane;
        }

        static void Buttons(Transform block, Rect pane, float w, float y, string ok, string cancel, Action okClick, Action cancelClick)
        {
            float x = pane.x + (w - Spec.ButtonW * 2 - Spec.ButtonGap) / 2;
            PlaceButton(block, ok, HudFrameSpec.Button.Blue, x, pane.y + y, okClick);
            PlaceButton(block, cancel, HudFrameSpec.Button.Gray, x + Spec.ButtonW + Spec.ButtonGap, pane.y + y, cancelClick);
        }

        static void PlaceButton(Transform block, string label, string key, float x, float y, Action click, float w = Spec.ButtonW, float h = Spec.ButtonH)
        {
            Button b = SkinBtn(block, label, key, x, y, w, h, click, Spec.ButtonFont);
            UiKit.Put((RectTransform)b.transform, Edge.C, x, y, w, h);
            b.transform.SetAsLastSibling();
        }

        /// <summary>Ô tích + dấu (biểu tượng 20 × 20) + chữ, như CheckBox có ảnh của <c>sqj</c>; bấm vào ô hay chữ đều đổi. Trả x sau chữ.</summary>
        static float Check(Transform block, string label, string mark, bool on, float x, float y, Action<bool> changed)
        {
            float box = Spec.Send.CheckBox;
            float inset = (box - Spec.Send.CheckArt) / 2;
            Image check = UiKit.Img(block, "Check " + label, on ? Spec.Send.CheckOn : Spec.Send.CheckOff, x + inset, y + inset, Spec.Send.CheckArt, Spec.Send.CheckArt,
                Edge.C);
            void Toggle()
            {
                on = !on;
                UiKit.SetSprite(check, on ? Spec.Send.CheckOn : Spec.Send.CheckOff);
                changed?.Invoke(on);
            }
            UiKit.Click(check, Toggle);
            return Mark(block, mark, label, x + box + Spec.MarkGap, y + (box - Spec.MarkSize) / 2, Toggle);
        }

        /// <summary>Dấu + chữ trên một hàng; trả x sau chữ (cho dấu kế).</summary>
        static float Mark(Transform block, string mark, string label, float x, float y, Action click = null)
        {
            UiKit.Img(block, "Mark " + label, mark, x, y, Spec.MarkSize, Spec.MarkSize, Edge.C);
            Text t = UiKit.Txt(block, "MarkLabel " + label, label, TextStyle.Heading(Spec.TextFont, Ink, TextAnchor.MiddleLeft), x + Spec.MarkSize + Spec.MarkGap, y,
                Spec.Send.LabelW, Spec.MarkSize, Edge.C);
            float textW = Mathf.Ceil(TextWidth(t));
            UiKit.Put(t.rectTransform, Edge.C, x + Spec.MarkSize + Spec.MarkGap, y, textW, Spec.MarkSize);
            if (click != null) UiKit.Click(t, click).transition = Selectable.Transition.None;
            return x + Spec.MarkSize + Spec.MarkGap + textW + Spec.MarkGap * 2;
        }
    }

    /// <summary>Đếm ngược của hộp lời mời tới ("tự đóng sau N giây", như <c>sqf</c>; hộp Lời mời sứ quân <c>sqbs</c> dùng chung với chữ
    /// riêng): hết giờ thì gọi <c>expired</c> một lần.</summary>
    sealed class DuelCountdown : MonoBehaviour
    {
        Text _label;
        Action _expired;
        Func<int, string> _format;
        float _left;
        int _shown = -1;

        /// <summary>Giây còn lại (làm tròn lên) đang hiện.</summary>
        internal int Shown => _shown;

        /// <param name="format">chữ theo số giây còn lại; null là chữ của hộp Khiêu chiến.</param>
        internal void Begin(Text label, int seconds, Action expired, Func<int, string> format = null)
        {
            _format = format;
            _label = label;
            _left = seconds;
            _expired = expired;
            Show();
        }

        void Update() => Step(Time.unscaledDeltaTime);

        /// <summary>Trôi <paramref name="seconds"/> giây (Update, test).</summary>
        internal void Step(float seconds)
        {
            if (_expired == null) return;
            _left -= seconds;
            if (_left <= 0)
            {
                Action done = _expired;
                _expired = null;
                done();
                return;
            }
            Show();
        }

        void Show()
        {
            int secs = Mathf.CeilToInt(Mathf.Max(0, _left));
            if (secs == _shown || _label == null) return;
            _shown = secs;
            _label.text = _format != null ? _format(secs) : L.F("arena.incoming.closes", ("secs", secs));
        }
    }
}
