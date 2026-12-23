using Games.Core.Referral;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudReferralSpec;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    // docs/app/hud-windows.md#tab-giới-thiệu: mã của mình và ô nhập mã (máng trái khi ngang, máng trên khi dọc), bạn bè đã nhập mã.
    sealed partial class WelfareWindow
    {
        /// <summary>Chữ đang gõ: giữ qua lần vẽ lại khi server trả lời (mã sai thì sửa tiếp được).</summary>
        string _referralTyped = "";

        int _referralShown;
        /// <summary><see cref="ReferralState.Version"/> lúc gửi mã: chưa đổi là đang chờ trả lời, bấm nữa không gửi trùng.</summary>
        int _referralSent = -1;

        void AskReferral()
        {
            string text = Hud.ReferralHandler != null ? Hud.ReferralHandler(null) : Offline;
            if (text.Length > 0) HudToast(text);
        }

        void WelfareReferral(RectTransform page, HudState s)
        {
            _referralShown = s.Referral.Version;
            ReferralMine(Panel(page, "Left", WelfareSpec.Giftcode.Left).transform, s.Referral.Info, WelfareSpec.Giftcode.Left.width);
            ReferralFriends(Panel(page, "Right", WelfareSpec.Giftcode.Right).transform, s.Referral.Info, WelfareSpec.Giftcode.Right.width,
                WelfareSpec.Giftcode.Right.height);
        }

        void WelfareReferralPortrait(RectTransform page, HudState s)
        {
            _referralShown = s.Referral.Version;
            float w = _welfarePageW, listH = Mathf.Max(Spec.ListMinH, _welfareScroll.height - Spec.MineH - Spec.Gap);
            RectTransform c = WelfarePortraitScroll(page, Spec.MineH + Spec.Gap + listH);
            ReferralMine(Panel(c, "Left", 0, 0, w, Spec.MineH).transform, s.Referral.Info, w);
            ReferralFriends(Panel(c, "Right", 0, Spec.MineH + Spec.Gap, w, listH).transform, s.Referral.Info, w, listH);
        }

        static void ReferralPlate(Transform p, string name, string text, float w, float y) =>
            GiftHeader(p, name, text, true, WelfareSpec.Header.TextSize, (w - Spec.PlateW) / 2, y, Spec.PlateW, WelfareSpec.Header.PlateH);

        static Text ReferralSay(Transform p, string name, string text, float size, Color color, float w, float y, float h) =>
            UiKit.Txt(p, name, text, TextStyle.Heading(size, color, TextAnchor.UpperCenter).Wrapped(), Spec.PadX, y, w - 2 * Spec.PadX, h);

        void ReferralMine(Transform p, ReferralInfo info, float w)
        {
            ReferralPlate(p, "MineHeader", L.T("referral.mine"), w, Spec.MineY);
            if (info == null)
            {
                ReferralSay(p, "Loading", L.T("referral.loading"), Spec.NoteSize, GiftMuted, w, Spec.CodeY, Spec.NoteH);
                return;
            }
            float inner = w - 2 * Spec.PadX;
            string code = info.Code;
            Image box = GiftFrame(p, "CodeBg", WelfareSpec.Frames.CodeInput, Spec.PadX, Spec.CodeY, inner, Spec.BoxH);
            UiKit.Txt(box.transform, "Code", code, TextStyle.Heading(Spec.CodeSize, GiftInk, TextAnchor.MiddleCenter), 0, 0, inner - Spec.CopyW, Spec.BoxH);
            GiftBtn(box.transform, L.T("referral.copy"), true, inner - Spec.CopyW - Spec.CopyPad, (Spec.BoxH - Spec.ButtonH) / 2, Spec.CopyW, Spec.ButtonH, () =>
            {
                GUIUtility.systemCopyBuffer = code;
                HudToast(L.T("referral.copied"));
            });
            if (info.Percent > 0)
            {
                string gain = L.F(info.Days > 0 ? "referral.gain_days" : "referral.gain", ("percent", info.Percent), ("days", info.Days));
                ReferralSay(p, "Gain", gain, Spec.NoteSize, GiftBrown, w, Spec.GainY, Spec.NoteH);
            }

            ReferralPlate(p, "InviterHeader", L.T("referral.inviter"), w, Spec.InviterY);
            if (info.Inviter.Length > 0)
            {
                ReferralSay(p, "Inviter", info.Inviter, Spec.NameSize, GiftInk, w, Spec.EnterY, Spec.NoteH);
                if (info.InviteePercent > 0)
                    ReferralSay(p, "Bonus", BonusText(info), Spec.NoteSize, GiftBrown, w, Spec.BonusY, Spec.NoteH);
                return;
            }
            if (!info.CanEnter)
            {
                ReferralSay(p, "Refused", info.Refused, Spec.NoteSize, GiftMuted, w, Spec.EnterY, Spec.NoteH);
                return;
            }
            Image enter = GiftFrame(p, "InputBg", WelfareSpec.Frames.CodeInput, Spec.PadX, Spec.EnterY, inner, Spec.BoxH);
            InputField input = UiKit.Input("Code Input", enter.transform, L.T("referral.hint"), InputKind.Text, Spec.InputMax, GiftInputStyle());
            input.textComponent.alignment = TextAnchor.MiddleCenter;
            if (input.placeholder is Text ph) ph.alignment = TextAnchor.MiddleCenter;
            input.contentType = InputField.ContentType.Alphanumeric; // bàn phím chữ không dấu
            input.onValidateInput = (text, _, c) => text.Length < Spec.CodeLength ? CodeChar(c) : '\0';
            input.SetTextWithoutNotify(_referralTyped);
            input.onValueChanged.AddListener(v => _referralTyped = v);
            UiKit.Put((RectTransform)input.transform, 0, 0, inner, Spec.BoxH);
            ReferralSay(p, "Once", L.T("referral.once"), Spec.NoteSize, GiftBrown, w, Spec.OnceY, Spec.NoteH);
            Button confirm = GiftBtn(p, L.T("common.button.confirm"), true, (w - Spec.ConfirmW) / 2, Spec.ConfirmY, Spec.ConfirmW, Spec.ButtonH, () =>
            {
                int version = Hud.State.Referral.Version;
                if (_referralSent == version) return;
                string typed = input.text.Trim();
                string text = typed.Length == 0 ? L.T("referral.hint") : Hud.ReferralHandler != null ? Hud.ReferralHandler(typed) : Offline;
                if (text.Length > 0) HudToast(text);
                else _referralSent = version;
            });
            UiKit.EnterSubmits(input, confirm);
        }

        /// <summary>Mã chỉ có chữ in hoa: chữ thường đổi thành hoa, ký tự khác bỏ.</summary>
        static char CodeChar(char c) => c >= 'a' && c <= 'z' ? (char)(c - 'a' + 'A') : c >= 'A' && c <= 'Z' ? c : '\0';

        static string BonusText(ReferralInfo info) =>
            info.Days == 0 ? L.F("referral.bonus", ("percent", info.InviteePercent))
            : info.DaysLeft > 0 ? L.F("referral.bonus_days", ("percent", info.InviteePercent), ("days", info.DaysLeft))
            : L.T("referral.bonus_over");

        void ReferralFriends(Transform p, ReferralInfo info, float w, float h)
        {
            ReferralPlate(p, "FriendsHeader", L.T("referral.friends"), w, Spec.MineY);
            if (info == null) return;
            if (info.Friends.Count == 0)
            {
                UiKit.Txt(p, "Empty", L.T("referral.empty"), TextStyle.Body(WelfareSpec.Giftcode.EmptySize, GiftMuted, TextAnchor.MiddleCenter), 0, 0, w, h);
                return;
            }
            ReferralSay(p, "Total", L.F("referral.total", ("n", Dots(info.Invited)), ("kim", Dots((long)info.Kim))), Spec.NoteSize, GiftBrown, w, Spec.TotalY, Spec.RowsY - Spec.TotalY);
            float rowW = w - 2 * Spec.RowsX, viewH = h - Spec.RowsY - Spec.RowsX;
            RectTransform rows = Scroll(p, "Friends", new Rect(Spec.RowsX, Spec.RowsY, rowW, viewH), out _);
            ContentHeight(rows, Mathf.Max(viewH, info.Friends.Count * Spec.RowStep));
            for (int i = 0; i < info.Friends.Count; i++)
            {
                ReferralFriend f = info.Friends[i];
                Transform row = GiftFrame(rows, "Friend " + i, WelfareSpec.Frames.CodeRow, 0, i * Spec.RowStep, rowW, Spec.RowH).transform;
                float third = rowW - 2 * Spec.PadX;
                UiKit.Txt(row, "Name", f.Name, TextStyle.Heading(Spec.RowSize, GiftInk, TextAnchor.MiddleLeft), Spec.PadX, 0, third * Spec.NameShare, Spec.RowH);
                UiKit.Txt(row, "Level", L.F("referral.level", ("level", f.Level)), TextStyle.Heading(Spec.NoteSize, GiftMuted, TextAnchor.MiddleLeft),
                    Spec.PadX + third * Spec.NameShare, 0, third * Spec.LevelShare, Spec.RowH);
                UiKit.Txt(row, "Kim", L.F("referral.earned", ("kim", Dots((long)f.Kim))), TextStyle.Heading(Spec.RowSize, f.Kim > 0 ? GiftAccent : GiftMuted, TextAnchor.MiddleRight),
                    Spec.PadX, 0, third, Spec.RowH);
            }
        }
    }
}
