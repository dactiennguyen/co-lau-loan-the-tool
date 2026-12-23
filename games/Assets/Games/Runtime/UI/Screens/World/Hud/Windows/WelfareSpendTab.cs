using System;
using Games.Core.Spend;
using Games.Core.Text;
using Games.Core.Welfare;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using PageC = Games.UI.Specs.HudWelfarePageSpec.Common;
using PageOnline = Games.UI.Specs.HudWelfarePageSpec.Online;
using PageSpend = Games.UI.Specs.HudWelfarePageSpec.Spend;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    // docs/app/hud-windows.md#tab-quà-tri-ân: mốc tiêu Kim. Mỗi thẻ mốc có nút Nhận riêng, nút đầu trang nhận tất cả.
    sealed partial class WelfareWindow
    {
        /// <summary>Phần chân thêm dưới thẻ mốc: cao bao nhiêu, và vẽ gì từ đáy thân thẻ (thẻ, mốc, rộng, đỉnh chân).</summary>
        sealed class CardFoot
        {
            public float Height;
            public Action<RectTransform, WelfareState.Milestone, float, float> Draw;
        }

        /// <summary>Gửi SpendClaim và chờ trả lời; Offline thì chỉ báo.</summary>
        string SpendSend(int part, uint id) => Hud.SpendHandler != null ? Hud.SpendHandler(id) : Offline;

        Func<string> SpendClaimAll(HudState s) =>
            () => s.Welfare.Box.Claim(WelfareBox.SpendPart, s.Spend.Shown, SpendBoard.Rows(s.Spend.Info), SpendSend);

        CardFoot SpendFoot(HudState s) => new CardFoot
        {
            Height = WelfareSpec.Spend.FootH,
            Draw = (card, m, w, y) =>
            {
                const float bw = WelfareSpec.Spend.FootButtonW, bh = WelfareSpec.Spend.FootButtonH;
                if (m.State != WelfareMessages.Ready)
                {
                    bool claimed = m.State == WelfareMessages.Claimed;
                    UiKit.Txt(card, "Foot", L.T(claimed ? "spend.text.claimed" : "spend.text.not_yet"),
                        TextStyle.Heading(WelfareSpec.Spend.TextSize, claimed ? GiftGray : GiftMuted, TextAnchor.MiddleCenter), 0, y - WelfareSpec.Spend.FootRise, w, bh);
                    return;
                }
                GiftBtn(card, L.T("spend.text.claim"), true, (w - bw) / 2, y - WelfareSpec.Spend.FootRise, bw, bh, () =>
                {
                    string text = s.Welfare.Box.ClaimOne(WelfareBox.SpendPart, (uint)m.Id, SpendSend);
                    if (!string.IsNullOrEmpty(text)) UiKit.Toast(CurrentRoot, text);
                });
            },
        };

        static int SpendCellRows(HudState s)
        {
            int most = 0;
            foreach (WelfareState.Milestone m in s.Spend.Milestones) most = Mathf.Max(most, m.Rewards.Count);
            return WelfareSpec.Spend.CellRows(most);
        }

        static string SpendTime(HudState s) => SpendBoard.TimeLine(s.Spend.Info, DateTimeOffset.UtcNow);

        /// <summary>Thanh tiến độ, ghi chú của server ở dưới, và cách cập nhật cả trang tại chỗ khi có SpendInfo mới (giữ chỗ cuộn của hàng thẻ).</summary>
        void SpendTail(RectTransform c, HudState s, float x, float w, float barY, float noteY, float noteH, (Text text, HudRun button) total, Text time, Action cards)
        {
            var bar = new HudRun(c, () => (SpendBoard.BarLine(s.Spend.Info), SpendBoard.Progress(s.Spend.Info)), () =>
                PortraitBar(c, "SpendBar", x, barY, w, SpendBoard.Progress(s.Spend.Info), SpendBoard.BarLine(s.Spend.Info)));
            Text note = UiKit.Txt(c, "SpendNote", s.Spend.Info.Note, TextStyle.Heading(WelfareSpec.Spend.TextSize, GiftMuted, TextAnchor.UpperCenter).Wrapped(), x, noteY, w,
                noteH);
            _bindPage = () =>
            {
                total.text.text = SpendBoard.TotalLine(s.Spend.Info);
                total.button.Refresh();
                time.text = SpendTime(s);
                cards();
                bar.Refresh();
                note.text = s.Spend.Info.Note;
            };
        }

        void WelfareSpend(RectTransform page, HudState s)
        {
            float cardH = WelfareSpec.Spend.CardH(SpendCellRows(s)), rowH = cardH + WelfareSpec.Spend.FootH + WelfareSpec.Spend.RowTrim;
            float barY = WelfareSpec.Spend.RowY + rowH + WelfareSpec.Spend.Gap, noteY = barY + WelfareSpec.Spend.BarH + WelfareSpec.Spend.NoteGap;
            const float x = WelfareSpec.Online.RowX, w = WelfareSpec.Online.RowW;
            RectTransform c = WelfareScroll(page, noteY + WelfareSpec.Spend.NoteH + WelfareSpec.Spend.Pad);
            (Text, HudRun) total = SectionHeader(c, "Spend", L.T("spend.text.header"), false, SpendBoard.TotalLine(s.Spend.Info), WelfareSpec.Button.Red, () => s.Spend.Ready,
                WelfareSpec.Spend.HeaderY, SpendClaimAll(s), L.T("welfare.button.claim_all"));
            Text time = UiKit.Txt(c, "SpendTime", SpendTime(s), TextStyle.Heading(WelfareSpec.Spend.TextSize, GiftBrown, TextAnchor.MiddleLeft),
                WelfareSpec.Header.PlateX, WelfareSpec.Spend.TimeY, w, WelfareSpec.Spend.TimeH);
            Action cards = CardRowRun(c, "SpendCards", WelfareSpec.Spend.RowY, s.Spend.Milestones, m => SpendBoard.CardLabel(m.Need), WelfareSpec.Online.LevelX,
                WelfareSpec.Online.LevelStep, WelfareSpec.Online.LevelY, WelfareSpec.Online.LevelW, cardH,
                m => WelfareSpec.Spend.CellTop(cardH, WelfareSpec.Spend.CellRows(m.Rewards.Count)), rowH, SpendFoot(s));
            SpendTail(c, s, x, w, barY, noteY, WelfareSpec.Spend.NoteH, total, time, cards);
        }

        void WelfareSpendPortrait(RectTransform page, HudState s)
        {
            float pw = _welfarePageW, cardH = PageSpend.CardH(SpendCellRows(s)), troughH = cardH + WelfareSpec.Spend.FootH + PageSpend.TroughPad;
            float barY = PageSpend.Trough + troughH + PageSpend.Gap, noteY = barY + PageC.BarH + PageSpend.NoteGap;
            RectTransform c = WelfarePortraitScroll(page, noteY + PageSpend.NoteH + PageSpend.Pad);
            (Text, HudRun) total = PortraitHeader(c, "Spend", L.T("spend.text.header"), false, SpendBoard.TotalLine(s.Spend.Info), WelfareSpec.Button.Red, () => s.Spend.Ready, 0,
                SpendClaimAll(s), L.T("welfare.button.claim_all"));
            Text time = PortraitSay(c, "SpendTime", SpendTime(s), WelfareSpec.Spend.TextSize, GiftBrown, true, TextAnchor.MiddleLeft, PageC.ProgressX, PageSpend.TimeMid);
            Panel(c, "SpendCards Bg", 0, PageSpend.Trough, pw, troughH);
            Action cards = PortraitRowRun(c, "SpendCards", PageSpend.Trough + PageSpend.RowDy, s.Spend.Milestones, m => SpendBoard.CardLabel(m.Need), PageOnline.LevelCardW, cardH,
                SpendFoot(s));
            SpendTail(c, s, 0, pw, barY, noteY, PageSpend.NoteH, total, time, cards);
        }
    }
}
