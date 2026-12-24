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
    // docs/app/hud-windows.md#tab-mốc-tiêu, #tab-mốc-nạp: mốc tiêu Kim và mốc nạp tiền, một trang cho cả hai (SpendState.Kind: chữ, gói,
    // phần chờ, tên node). Mỗi thẻ mốc có nút Nhận riêng, nút đầu trang nhận tất cả.
    sealed partial class WelfareWindow
    {
        /// <summary>Phần chân thêm dưới thẻ mốc: cao bao nhiêu, và vẽ gì từ đáy thân thẻ (thẻ, mốc, rộng, đỉnh chân).</summary>
        sealed class CardFoot
        {
            public float Height;
            public Action<RectTransform, WelfareState.Milestone, float, float> Draw;
        }

        /// <summary>Gửi SpendClaim hay TopupClaim theo loại và chờ trả lời; Offline thì chỉ báo.</summary>
        Func<int, uint, string> SpendSend(SpendState st) => (part, id) => Hud.MilestoneHandler(st.Kind) is Func<uint, string> send ? send(id) : Offline;

        Func<string> SpendClaimAll(HudState s, SpendState st) =>
            () => s.Welfare.Box.Claim(st.Kind.Part, st.Shown, SpendBoard.Rows(st.Info), SpendSend(st));

        CardFoot SpendFoot(HudState s, SpendState st) => new CardFoot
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
                    string text = s.Welfare.Box.ClaimOne(st.Kind.Part, (uint)m.Id, SpendSend(st));
                    if (!string.IsNullOrEmpty(text)) UiKit.Toast(CurrentRoot, text);
                });
            },
        };

        static int SpendCellRows(SpendState st)
        {
            int most = 0;
            foreach (WelfareState.Milestone m in st.Milestones) most = Mathf.Max(most, m.Rewards.Count);
            return WelfareSpec.Spend.CellRows(most);
        }

        static string SpendTime(SpendState st) => SpendBoard.TimeLine(st.Info, DateTimeOffset.UtcNow);

        /// <summary>Thanh tiến độ, ghi chú của server ở dưới, và cách cập nhật cả trang tại chỗ khi có gói mới (giữ chỗ cuộn của hàng thẻ).</summary>
        void SpendTail(RectTransform c, SpendState st, float x, float w, float barY, float noteY, float noteH, (Text text, HudRun button) total, Text time, Action cards)
        {
            string name = st.Kind.Name;
            var bar = new HudRun(c, () => (SpendBoard.BarLine(st.Kind, st.Info), SpendBoard.Progress(st.Info)), () =>
                PortraitBar(c, name + "Bar", x, barY, w, SpendBoard.Progress(st.Info), SpendBoard.BarLine(st.Kind, st.Info)));
            Text note = UiKit.Txt(c, name + "Note", st.Info.Note, TextStyle.Heading(WelfareSpec.Spend.TextSize, GiftMuted, TextAnchor.UpperCenter).Wrapped(), x, noteY, w,
                noteH);
            _bindPage = () =>
            {
                total.text.text = SpendBoard.TotalLine(st.Kind, st.Info);
                total.button.Refresh();
                time.text = SpendTime(st);
                cards();
                bar.Refresh();
                note.text = st.Info.Note;
            };
        }

        void WelfareSpend(RectTransform page, HudState s, SpendState st)
        {
            string name = st.Kind.Name;
            float cardH = WelfareSpec.Spend.CardH(SpendCellRows(st)), rowH = cardH + WelfareSpec.Spend.FootH + WelfareSpec.Spend.RowTrim;
            float barY = WelfareSpec.Spend.RowY + rowH + WelfareSpec.Spend.Gap, noteY = barY + WelfareSpec.Spend.BarH + WelfareSpec.Spend.NoteGap;
            const float x = WelfareSpec.Online.RowX, w = WelfareSpec.Online.RowW;
            RectTransform c = WelfareScroll(page, noteY + WelfareSpec.Spend.NoteH + WelfareSpec.Spend.Pad);
            (Text, HudRun) total = SectionHeader(c, name, SpendBoard.Header(st.Kind), false, SpendBoard.TotalLine(st.Kind, st.Info), WelfareSpec.Button.Red, () => st.Ready,
                WelfareSpec.Spend.HeaderY, SpendClaimAll(s, st), L.T("welfare.button.claim_all"));
            Text time = UiKit.Txt(c, name + "Time", SpendTime(st), TextStyle.Heading(WelfareSpec.Spend.TextSize, GiftBrown, TextAnchor.MiddleLeft),
                WelfareSpec.Header.PlateX, WelfareSpec.Spend.TimeY, w, WelfareSpec.Spend.TimeH);
            Action cards = CardRowRun(c, name + "Cards", WelfareSpec.Spend.RowY, st.Milestones, m => SpendBoard.CardLabel(st.Kind, m.Need), WelfareSpec.Online.LevelX,
                WelfareSpec.Online.LevelStep, WelfareSpec.Online.LevelY, WelfareSpec.Online.LevelW, cardH,
                m => WelfareSpec.Spend.CellTop(cardH, WelfareSpec.Spend.CellRows(m.Rewards.Count)), rowH, SpendFoot(s, st));
            SpendTail(c, st, x, w, barY, noteY, WelfareSpec.Spend.NoteH, total, time, cards);
        }

        void WelfareSpendPortrait(RectTransform page, HudState s, SpendState st)
        {
            string name = st.Kind.Name;
            float pw = _welfarePageW, cardH = PageSpend.CardH(SpendCellRows(st)), troughH = cardH + WelfareSpec.Spend.FootH + PageSpend.TroughPad;
            float barY = PageSpend.Trough + troughH + PageSpend.Gap, noteY = barY + PageC.BarH + PageSpend.NoteGap;
            RectTransform c = WelfarePortraitScroll(page, noteY + PageSpend.NoteH + PageSpend.Pad);
            (Text, HudRun) total = PortraitHeader(c, name, SpendBoard.Header(st.Kind), false, SpendBoard.TotalLine(st.Kind, st.Info), WelfareSpec.Button.Red, () => st.Ready, 0,
                SpendClaimAll(s, st), L.T("welfare.button.claim_all"));
            Text time = PortraitSay(c, name + "Time", SpendTime(st), WelfareSpec.Spend.TextSize, GiftBrown, true, TextAnchor.MiddleLeft, PageC.ProgressX, PageSpend.TimeMid);
            Panel(c, name + "Cards Bg", 0, PageSpend.Trough, pw, troughH);
            Action cards = PortraitRowRun(c, name + "Cards", PageSpend.Trough + PageSpend.RowDy, st.Milestones, m => SpendBoard.CardLabel(st.Kind, m.Need), PageOnline.LevelCardW, cardH,
                SpendFoot(s, st));
            SpendTail(c, st, 0, pw, barY, noteY, PageSpend.NoteH, total, time, cards);
        }
    }
}
