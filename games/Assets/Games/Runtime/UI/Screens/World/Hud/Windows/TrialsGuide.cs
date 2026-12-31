using System;
using System.Linq;
using Games.Core.Text;
using Games.Core.Trials;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudTrialsSpec;
using GuideSpec = Games.UI.Specs.HudTrialsSpec.Guide;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hai bảng chỉ để đọc, đè lên cửa sổ Vượt Tháp: nút "?" của một tầng (sứ quân, quà, cách đánh từng chiêu) và Hướng dẫn cả chế độ.
    /// Số lấy từ gói TrialInfo nên theo đúng cấu hình đang chạy.
    /// </summary>
    static class TrialsGuide
    {
        /// <summary>Danh sách cuộn đang dựng: gốc, bề ngang, chỗ đặt mục kế.</summary>
        sealed class Page
        {
            public RectTransform List;
            public ScrollRect Scroll;
            public float W, ViewH, Y;

            public void Fit()
            {
                float h = Y - GuideSpec.Gap;
                List.sizeDelta = new Vector2(0, Mathf.Max(ViewH, h) * HudStageSpec.Scale);
                if (h > ViewH) VBar(Scroll, W + GuideSpec.BarW, ViewH);
            }
        }

        static Page Open(Transform root, string name, string title, Action closed)
        {
            Vector2 size = StageMode.Portrait ? GuideSpec.Portrait : GuideSpec.Landscape;
            Image block = UiKit.Image(name, root, GuideSpec.Shade);
            UiKit.Stretch(block.rectTransform);
            GameObject popup = block.gameObject;
            void Close()
            {
                closed();
                if (Application.isPlaying) UnityEngine.Object.Destroy(popup);
                else UnityEngine.Object.DestroyImmediate(popup); // test EditMode
            }
            UiKit.Click(block, Close).transition = Selectable.Transition.None;
            (int sw, int sh) = StageMode.Portrait ? StageSize.Current() : ((int)HudStageSpec.Width, (int)HudStageSpec.Height);
            Rect box = HudPortraitDialogSpec.Box(size.x, size.y, sw, sh);
            RectTransform holder = UiKit.Node(block.transform, "Box", StageMode.Portrait ? FromStage(box) : box, Edge.C);
            RectTransform frame = DialogFrame(holder, new Rect(0, 0, size.x, size.y), title, Close).Frame.rectTransform;
            var view = new Rect(HudPortraitDialogSpec.PadX, HudPortraitDialogSpec.PadTop + 6, size.x - 2 * HudPortraitDialogSpec.PadX, size.y - HudPortraitDialogSpec.PadTop - 6 - HudPortraitDialogSpec.PadBottom);
            var page = new Page { W = view.width - GuideSpec.BarW, ViewH = view.height };
            page.List = Scroll(frame, "Guide List", view, out page.Scroll);
            return page;
        }

        static Text Line(Transform parent, string name, string text, float size, Color ink, Rect r, TextAnchor align = TextAnchor.MiddleLeft) =>
            UiKit.Txt(parent, name, text, TextStyle.Heading(size, ink, align), r);

        /// <summary>Đoạn chữ nhiều dòng; trả bề cao thật.</summary>
        static float Body(Transform parent, string name, string text, Color ink, float x, float y, float w, float middle = 0)
        {
            if (text.Length == 0) return 0;
            Text t = UiKit.Txt(parent, name, text, TextStyle.Body(GuideSpec.TextSize, ink, TextAnchor.UpperLeft).Wrapped(), x, y, w, GuideSpec.LineH);
            t.lineSpacing = GuideSpec.Spacing;
            float h = UiKit.TextHeight(t);
            UiKit.Put(t.rectTransform, x, y + Mathf.Max(0, (middle - h) / 2), w, h);
            return h;
        }

        static void Head(Page p, string name, string text)
        {
            Line(p.List, name, text, Spec.NameSize, GroupInk, new Rect(2, p.Y, p.W - 4, GuideSpec.HeadH));
            p.Y += GuideSpec.HeadH;
        }

        /// <param name="gift">vẽ hàng quà của tầng (cha, bề ngang, y), trả bề cao; 0: cấp này chưa có quà ở tầng đó.</param>
        public static void Floor(Transform root, TrialInfo i, int floor, Func<Transform, float, float, float> gift, Action closed)
        {
            TrialGate gate = i.Gates[floor - 1];
            Page p = Open(root, "Floor Guide", Spec.Gate(floor), closed);
            bool passed = i.State != TrialState.None && floor <= i.Cleared;
            Boss(p, i, gate, floor, passed);
            Head(p, "Gifts Head", passed ? L.F("trials.window.gift_got", ("n", floor)) : L.F("trials.window.gift", ("n", floor)));
            float h = gift(p.List, p.W, p.Y);
            if (h <= 0) h = Body(p.List, "Gifts Later", L.T("trials.window.gift_none"), Muted, 2, p.Y, p.W);
            p.Y += h + GuideSpec.Gap;
            Head(p, "Blows Head", L.F("trials.floor.how", ("name", gate.Name)));
            for (int b = 0; b < gate.Blows.Count; b++) Blow(p, gate, b);
            Part(p, L.T("trials.help.title"), GuardText, CounterText(i));
            p.Fit();
        }

        static void Boss(Page p, TrialInfo i, TrialGate gate, int floor, bool passed)
        {
            bool next = !i.Done && floor == i.Cleared + 1;
            RectTransform card = Card(p.List, "Boss Card", HudCommonSpec.RowCard, 0, p.Y, p.W, GuideSpec.BossH).rectTransform;
            Rect pic = GuideSpec.BossPic;
            MobImage(card, gate.Sprite, gate.Element, pic.x, pic.y, pic.width, pic.height, true);
            float x = pic.xMax + 12, w = p.W - x - 10, y = GuideSpec.Pad;
            Line(card, "Boss", gate.Name, Spec.HeadSize, Ink, new Rect(x, y, w, GuideSpec.HeadH));
            Line(card, "State", passed ? Spec.Passed : next ? L.T("trials.floor.next") : L.T("trials.floor.ahead"), Spec.BodySize, passed ? Spec.DoneInk : next ? Spec.CounterInk : Muted,
                new Rect(x, y, w, GuideSpec.HeadH), TextAnchor.MiddleRight);
            y += GuideSpec.HeadH;
            Fact("Kim", gate.Kim > 0 ? L.F("trials.floor.kim", ("kim", Dots(gate.Kim))) : L.T("trials.floor.no_kim"), TextInk);
            if (gate.Fury > 0) Fact("Fury", L.F("trials.window.fury", ("percent", gate.Fury)), Spec.BadInk);
            p.Y += GuideSpec.BossH + GuideSpec.Gap;

            void Fact(string name, string text, Color ink)
            {
                UiKit.Txt(card, name, text, TextStyle.Body(GuideSpec.TextSize, ink), x, y, w, GuideSpec.FactH);
                y += GuideSpec.FactH;
            }
        }

        static void Blow(Page p, TrialGate gate, int at)
        {
            TrialBlow blow = gate.Blows[at];
            Image card = Card(p.List, "Blow " + at, HudCommonSpec.RowCard, 0, p.Y, p.W, GuideSpec.BossH);
            Transform c = card.transform;
            const float pad = GuideSpec.Pad;
            float w = p.W - 2 * pad, y = pad;
            Line(c, "Blow Name", gate.Blows.Count > 1 ? Spec.BlowName(at + 1, blow.Name) : blow.Name, Spec.NameSize, Ink, new Rect(pad, y, w, GuideSpec.HeadH));
            y += GuideSpec.HeadH;
            y += Body(c, "Harm", Spec.Harm(gate.Turns, blow.Percent), TextInk, pad, y, w) + GuideSpec.TextGap;
            Need("Need Guard", L.T("trials.guard"), Spec.GuardInk, blow.Guard, blow.Guard2, Spec.NeedGuard(blow));
            Need("Need Counter", L.T("trials.counter"), Spec.CounterInk, blow.Counter, blow.Counter2, Spec.NeedCounter(blow));
            y += Body(c, "Trick", TrialTrickText.About(blow), Spec.CounterInk, pad, y + GuideSpec.TextGap, w) + GuideSpec.TextGap;
            y += Body(c, "Tip", L.F("trials.floor.tip", ("tip", TrialTrickText.Tip(blow))), Spec.DoneInk, pad, y + GuideSpec.TextGap, w) + GuideSpec.TextGap + pad;
            UiKit.Put(card.rectTransform, 0, p.Y, p.W, y);
            p.Y += y + GuideSpec.Gap;

            void Need(string name, string label, Color ink, int gem, int then, string about)
            {
                TrialsTower.Gems(c, name, label, ink, Spec.GemsLabelW, y, gem, blow.SwapLeft > 0 ? then : -1);
                Line(c, name + " About", about, Spec.BodySize, TextInk, new Rect(Spec.GemsLabelW, y, p.W - Spec.GemsLabelW - pad, Spec.GemSize));
                y += Spec.GemSize + 2;
            }
        }

        static string GuardText => Spec.Named(L.T("trials.guard"), L.T("trials.help.guard_about"));

        static string CounterText(TrialInfo i) => Spec.Named(L.T("trials.counter"), L.F("trials.help.counter_about", ("percent", i.OpenPercent)));

        public static void Rules(Transform root, TrialInfo i, Action closed)
        {
            Page p = Open(root, "Tower Guide", L.T("trials.guide.title"), closed);
            Part(L.T("trials.guide.climb"), L.F("trials.guide.climb_about", ("total", i.Gates.Count)));
            Part(L.T("trials.guide.blow"), L.F("trials.guide.blow_about", ("n", Spec.Turns(i.Gates))),
                GuardText, CounterText(i), L.T("trials.guide.blow_more"));
            CardsPart(p, i);
            if (i.Camps.Count > 0)
                Part(L.T("trials.guide.camp"), L.F("trials.guide.camp_about", ("floors", string.Join(", ", i.Camps))),
                    Spec.Named(L.T("trials.window.rest"), L.F("trials.window.rest_about", ("percent", i.CampHeal))), Spec.Named(L.T("trials.window.risk"), L.F("trials.window.risk_about", ("percent", i.RiskPercent))));
            Part(L.T("trials.guide.gifts"), L.T("trials.guide.gifts_about"));
            Part(L.T("trials.guide.lose"), L.T("trials.guide.lose_about"), i.Replays > 0 ? L.F("trials.guide.replays", ("n", i.Replays)) : L.T("trials.guide.no_replay"));
            Part(L.T("trials.guide.auto"), L.T("trials.guide.auto_about"));
            p.Fit();

            void Part(string head, params string[] lines) => TrialsGuide.Part(p, head, lines);
        }

        /// <summary>Ô thẻ Quân Lệnh: lời chung, rồi mỗi thẻ một dòng có hình.</summary>
        static void CardsPart(Page p, TrialInfo i)
        {
            Image card = Card(p.List, "Part", HudCommonSpec.RowCard, 0, p.Y, p.W, GuideSpec.HeadH);
            const float pad = GuideSpec.Pad, size = GuideSpec.CardIcon, left = pad + size + pad;
            float y = pad;
            Line(card.transform, "Part Name", L.T("trials.guide.cards"), Spec.NameSize, GroupInk, new Rect(pad, y, p.W - 2 * pad, GuideSpec.HeadH));
            y += GuideSpec.HeadH;
            y += Body(card.transform, "Part Text", L.F("trials.guide.cards_about", ("max", i.HandMax), ("floors", string.Join(", ", i.CardFloors()))) + (i.SpinPercent > 0 ? "\n" + L.F("trials.guide.spin", ("percent", i.SpinPercent)) : ""), TextInk, pad, y, p.W - 2 * pad) + GuideSpec.TextGap;
            foreach (TrialCardRule rule in i.Cards)
            {
                var c = new TrialCard(rule.Id, 1);
                UiKit.Img(card.transform, "Icon " + c.Id, Spec.CardArt.Icon(c.Id), pad, y, size, size);
                float h = Body(card.transform, "Part Text", Spec.Named(TrialCardText.Name(c), TrialCardText.About(c, rule) + " " + L.F("trials.guide.levels", ("two", rule.Value2), ("three", rule.Value3))), TextInk, left, y, p.W - left - pad, size);
                y += Mathf.Max(h, size) + GuideSpec.TextGap;
            }
            UiKit.Put(card.rectTransform, 0, p.Y, p.W, y + pad);
            p.Y += y + pad + GuideSpec.Gap;
        }

        /// <summary>Một ô chữ: tiêu đề rồi các đoạn.</summary>
        static void Part(Page p, string head, params string[] lines)
        {
            Image card = Card(p.List, "Part", HudCommonSpec.RowCard, 0, p.Y, p.W, GuideSpec.HeadH);
            const float pad = GuideSpec.Pad;
            float y = pad;
            Line(card.transform, "Part Name", head, Spec.NameSize, GroupInk, new Rect(pad, y, p.W - 2 * pad, GuideSpec.HeadH));
            y += GuideSpec.HeadH;
            foreach (string line in lines) y += Body(card.transform, "Part Text", line, TextInk, pad, y, p.W - 2 * pad) + GuideSpec.TextGap;
            UiKit.Put(card.rectTransform, 0, p.Y, p.W, y + pad);
            p.Y += y + pad + GuideSpec.Gap;
        }
    }
}
