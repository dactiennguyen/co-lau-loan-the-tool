using System;
using System.Collections.Generic;
using Games.Core.Arena;
using Games.Core.Mail;
using Games.Core.Market;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudDuelSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Phần thưởng của hộp Khiêu chiến (game-server/docs/rules/arena.md#phần-thưởng-khiêu-chiến) [project đặt, game gốc không có]: ô "Có phần
    /// thưởng" (mặc định tắt), chọn Xu (trước) hay Ken, số mỗi bên góp, nút "?" nói rõ phí và khi nào mất tiền. Chỉ hiện khi server gửi
    /// <see cref="DuelPrizeRules"/>.
    /// </summary>
    sealed partial class DuelInvite
    {
        /// <summary>Hộp gửi lời mời đang soạn: giữ qua lần dựng lại khi bật tắt phần thưởng hay đổi tiền.</summary>
        sealed class Draft
        {
            public string Name;
            public int Level;
            public DuelFlags Flags;
            public bool Prize;
            public int Currency;
            public ulong Stake;
        }

        GameObject _help;

        /// <summary>Hộp giải thích phần thưởng đang mở (test, mock).</summary>
        internal GameObject HelpDialog => _help;

        DuelPrizeRules PrizeRules => Hud.DuelService?.PrizeRules ?? DuelPrizeRules.Hidden;

        static float PrizeHeight(Draft d, DuelPrizeRules rules) =>
            !rules.Shown ? 0 : Spec.Prize.Top + Spec.Send.CheckBox + (d.Prize ? Spec.Prize.RowTop + Spec.Prize.RowH + Spec.Prize.NoteTop + Spec.Prize.NoteLine : 0);

        /// <summary>Vẽ mục phần thưởng từ (<paramref name="x"/>, <paramref name="y"/>); <paramref name="y"/> đã gồm khoảng cách trên.</summary>
        void PrizeRow(Transform block, Draft d, DuelPrizeRules rules, float x, float y)
        {
            float end = Check(block, Spec.Prize.Label, MarketWindow.CoinOf(d.Currency), d.Prize, x, y, on =>
            {
                d.Prize = on;
                Build(d);
            });
            PlaceButton(block, Spec.Prize.HelpMark, HudFrameSpec.Button.Blue, end, y + (Spec.Send.CheckBox - Spec.Prize.HelpSize) / 2, () => Help(d, rules),
                Spec.Prize.HelpSize, Spec.Prize.HelpSize);
            if (!d.Prize) return;

            float rowY = y + Spec.Send.CheckBox + Spec.Prize.RowTop, bx = x;
            foreach (int option in Options(rules))
            {
                PlaceButton(block, MailMarketText.CurrencyName(option), option == d.Currency ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Gray, bx, rowY, () =>
                {
                    if (option == d.Currency) return;
                    d.Currency = option;
                    d.Stake = rules.Range(option).min;
                    Build(d);
                }, Spec.Prize.CurrencyW, Spec.Prize.RowH);
                bx += Spec.Prize.CurrencyW + Spec.Prize.Gap;
            }
            (_, ulong max) = rules.Range(d.Currency);
            float fieldW = x + Spec.Send.LabelW - bx;
            InputField stake = Field(block, "Stake", Spec.Prize.Hint, MarketCurrency.Digits((long)Math.Min(max, long.MaxValue)), bx, rowY, fieldW, Spec.Prize.RowH);
            UiKit.Put((RectTransform)stake.transform, Edge.C, bx, rowY, fieldW, Spec.Prize.RowH);
            stake.contentType = InputField.ContentType.IntegerNumber;
            stake.text = d.Stake > 0 ? d.Stake.ToString() : "";
            Text note = UiKit.Txt(block, "PrizeNote", PrizeNote(d, rules), TextStyle.Body(Spec.Prize.NoteFont, UiColor.Of(Spec.Prize.NoteInk), TextAnchor.MiddleLeft), x,
                rowY + Spec.Prize.RowH + Spec.Prize.NoteTop, Spec.Send.LabelW, Spec.Prize.NoteLine, Edge.C);
            int noteSize = note.fontSize;
            Shrink(note, noteSize, Spec.Send.LabelW);
            stake.onValueChanged.AddListener(t =>
            {
                d.Stake = ulong.TryParse(t, out ulong v) ? v : 0;
                note.text = PrizeNote(d, rules);
                Shrink(note, noteSize, Spec.Send.LabelW);
            });
        }

        /// <summary>Tiền được chọn, Xu trước.</summary>
        static IEnumerable<int> Options(DuelPrizeRules rules)
        {
            if (rules.Xu) yield return MarketCurrency.Xu;
            if (rules.Ken) yield return MarketCurrency.Ken;
        }

        static string PrizeNote(Draft d, DuelPrizeRules rules)
        {
            string currency = MailMarketText.CurrencyName(d.Currency);
            if (rules.InRange(d.Currency, d.Stake))
                return L.F("arena.prize.win", ("stake", Number(d.Stake)), ("payout", Number(rules.Of(d.Currency, d.Stake).Payout)), ("currency", currency),
                    ("fee", rules.FeePercent));
            (ulong min, ulong max) = rules.Range(d.Currency);
            return L.F("arena.prize.range", ("min", Number(min)), ("max", Number(max)), ("currency", currency));
        }

        /// <summary>Lý do chưa gửi được phần thưởng đang soạn, null khi gửi được. Luật xét theo bản mới nhất: quản trị có thể vừa đổi.</summary>
        string PrizeRefusal(Draft d)
        {
            DuelPrizeRules rules = PrizeRules;
            if (!rules.Allows(d.Currency)) return L.T("arena.prize.off");
            if (!rules.InRange(d.Currency, d.Stake)) return PrizeNote(d, rules);
            HudState s = Hud.State;
            long have = s == null ? long.MaxValue : d.Currency == MarketCurrency.Ken ? s.Money.Luong : s.Money.Xu;
            return have < 0 || (ulong)have < d.Stake ? MailMarketText.NotEnough(d.Currency) : null;
        }

        /// <summary>Hộp của nút "?": phần góp, phí, khi nào mất, khi nào được hoàn; ví dụ theo số đang nhập.</summary>
        void Help(Draft d, DuelPrizeRules rules)
        {
            Close(ref _help);
            ulong stake = rules.InRange(d.Currency, d.Stake) ? d.Stake : rules.Range(d.Currency).min;
            string text = L.F("arena.prize.help", ("fee", rules.FeePercent), ("stake", Number(stake)), ("payout", Number(rules.Of(d.Currency, stake).Payout)),
                ("currency", MailMarketText.CurrencyName(d.Currency)));
            if (rules.PerDay > 0) text += "\n" + L.F("arena.prize.help_per_day", ("count", rules.PerDay));

            const float w = Spec.Send.Width;
            Transform block = Block("Duel Prize Help", out GameObject go);
            _help = go;
            Text body = UiKit.Txt(block, "Text", text, TextStyle.Body(Spec.Prize.HelpFont, Ink, TextAnchor.UpperLeft).Wrapped(), 0, 0, Spec.Send.LabelW, Spec.TextLine, Edge.C);
            body.lineSpacing = Spec.Prize.HelpSpacing;
            float textH = UiKit.TextHeight(body);
            float buttonY = Spec.Send.LabelTop + textH + Spec.ButtonTop;
            Rect pane = Frame(block, Spec.Prize.Title, w, buttonY + Spec.ButtonH + Spec.FrameSpacer, () => Close(ref _help));
            UiKit.Put(body.rectTransform, Edge.C, pane.x + (w - Spec.Send.LabelW) / 2, pane.y + Spec.Send.LabelTop, Spec.Send.LabelW, textH);
            body.transform.SetAsLastSibling();
            PlaceButton(block, Spec.Prize.HelpClose, HudFrameSpec.Button.Blue, pane.x + (w - Spec.ButtonW) / 2, pane.y + buttonY, () => Close(ref _help));
        }

        /// <summary>Phí và khi nào mất phần góp của lời mời tới; dựng trước để biết bề cao của thẻ.</summary>
        static Text PrizeTerms(Transform block, DuelPrize p) =>
            UiKit.Txt(block, "Prize Terms", L.F("arena.prize.incoming_terms", ("fee", p.FeePercent)), TextStyle.Body(Spec.Prize.TermsFont, Ink, TextAnchor.UpperLeft).Wrapped(),
                0, 0, Spec.Incoming.TextW - Spec.Prize.CardPad * 2, Spec.TextLine, Edge.C);

        static float PrizeCardHeight(Text terms) => Spec.Prize.CardPad * 2 + Spec.Prize.CardLine * 2 + Spec.Prize.TermsTop + UiKit.TextHeight(terms);

        /// <summary>Thẻ phần thưởng của lời mời tới tại (<paramref name="x"/>, <paramref name="y"/>): mỗi bên góp bao nhiêu, người thắng nhận bao
        /// nhiêu, rồi điều kiện.</summary>
        static void PrizeCard(Transform block, DuelPrize p, Text terms, float x, float y)
        {
            float pad = Spec.Prize.CardPad, line = Spec.Prize.CardLine, w = Spec.Incoming.TextW, h = PrizeCardHeight(terms);
            Image card = Card(block, "Prize Card", Spec.Prize.Card, x, y, w, h);
            UiKit.Put(card.rectTransform, Edge.C, x, y, w, h);
            PrizeLine(block, "Prize Stake", Spec.Prize.StakeLabel, p.Currency, p.Stake, Ink, x + pad, y + pad);
            PrizeLine(block, "Prize Payout", Spec.Prize.PayoutLabel, p.Currency, p.Payout, UiColor.Of(Spec.Prize.WinInk), x + pad, y + pad + line);
            float termsY = pad + line * 2 + Spec.Prize.TermsTop;
            UiKit.Put(terms.rectTransform, Edge.C, x + pad, y + termsY, w - pad * 2, h - pad - termsY);
            terms.transform.SetAsLastSibling();
        }

        /// <summary>Một hàng của thẻ: tên, đồng tiền, số tiền.</summary>
        static void PrizeLine(Transform block, string name, string label, int currency, ulong amount, Color ink, float x, float y)
        {
            float line = Spec.Prize.CardLine, coin = Spec.Prize.CoinSize, coinX = x + Spec.Prize.AmountLeft, amountX = coinX + coin + Spec.Prize.CoinGap;
            UiKit.Txt(block, name + " Label", label, TextStyle.Heading(Spec.Prize.LabelFont, ink, TextAnchor.MiddleLeft), x, y, Spec.Prize.AmountLeft, line, Edge.C);
            UiKit.Img(block, name + " Coin", MarketWindow.CoinOf(currency), coinX, y + (line - coin) / 2, coin, coin, Edge.C);
            float amountW = x + Spec.Incoming.TextW - Spec.Prize.CardPad * 2 - amountX;
            Text t = UiKit.Txt(block, name, Number(amount) + " " + MailMarketText.CurrencyName(currency),
                TextStyle.Heading(Spec.Prize.AmountFont, ink, TextAnchor.MiddleLeft), amountX, y, amountW, line, Edge.C);
            Shrink(t, t.fontSize, amountW);
        }

        /// <summary>Một dòng dài hơn <paramref name="w"/> (quản trị cho góp tới hàng tỷ) thì thu chữ từ cỡ <paramref name="size"/> cho vừa.</summary>
        static void Shrink(Text t, int size, float w)
        {
            t.fontSize = size;
            while (t.fontSize > 1 && TextWidth(t) > w) t.fontSize--;
        }

        static string Number(ulong v) => Dots((long)Math.Min(v, long.MaxValue));
    }
}
