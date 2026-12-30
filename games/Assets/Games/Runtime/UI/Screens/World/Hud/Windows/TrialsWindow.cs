using System;
using System.Linq;
using Games.Core.Text;
using Games.Core.Trials;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudTrialsSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Thập Nhị Ải (docs/remake/thap-nhi-ai-plan.md): các ải với viên phải ăn để Đỡ, Phản; máu và thẻ của lượt leo; việc phải làm lúc này (Xuất trận,
    /// Vào ải, chọn thẻ, Nghỉ quân hay Liều). Server giữ lượt leo: mỗi lệnh gửi qua <see cref="ITrialsHandler"/>, vẽ lại khi có trả lời.
    /// </summary>
    sealed class TrialsWindow : HudWindowBase
    {
        public const string Name = "Trials";

        public TrialsWindow(HudWindows host) : base(host) { }

        /// <summary>Thẻ mới đã chọn khi tay đầy, chờ chọn thẻ bỏ; −1: không chờ.</summary>
        int _taking = -1;

        TrialInfo Info => Hud.State.Trials.Info;

        public bool IsOpen => Current == Name;

        public void Open()
        {
            Spec.Layout lay = Spec.Layout.Now;
            (int sw, int sh) = StageMode.Portrait ? StageSize.Current() : ((int)HudStageSpec.Width, (int)HudStageSpec.Height);
            Rect box = HudPortraitDialogSpec.Box(lay.W, lay.H, sw, sh);
            RectTransform f = Dialog(Name, Spec.Title, StageMode.Portrait ? FromStage(box) : box);
            TrialInfo i = Info;
            if (i == null)
            {
                Line(f, "Empty", Offline, Spec.BodySize, Ink, lay.Run, TextAnchor.MiddleCenter);
                return;
            }
            if (i.State != TrialState.Cards || _taking >= i.Offer.Count) _taking = -1;
            Gates(UiKit.Node(f, "Gates", lay.Gates), lay, i);
            Run(UiKit.Node(f, "Run", lay.Run), lay.Run.width, i);
        }

        public void ServerUpdated()
        {
            if (IsOpen) Host.KeepScroll(Open);
        }

        static Text Line(Transform parent, string name, string text, float size, Color ink, Rect r, TextAnchor align = TextAnchor.MiddleLeft) =>
            UiKit.Txt(parent, name, text, TextStyle.Heading(size, ink, align), r);

        void Gates(RectTransform root, Spec.Layout lay, TrialInfo i)
        {
            float w = lay.Gates.width;
            for (int g = 0; g < i.Gates.Count; g++)
            {
                TrialGate gate = i.Gates[g];
                bool passed = g < i.Cleared, next = g == i.Cleared && i.State != TrialState.None && i.State != TrialState.Lost;
                Image row = Card(root, "Gate " + g, passed ? HudCommonSpec.RowCardDim : next ? HudCommonSpec.RowCardSelected : HudCommonSpec.RowCard, 0, g * lay.RowStep, w, lay.RowH);
                Transform t = row.transform;
                float mid = lay.RowH / 2, textW = Spec.GuardX(w) - Spec.TextX;
                Line(t, "Number", Spec.Gate(g + 1), Spec.NameSize, next ? Ink : GroupInk, new Rect(0, 0, Spec.TextX, lay.RowH), TextAnchor.MiddleCenter);
                Line(t, "Name", gate.Name, Spec.NameSize, Ink, new Rect(Spec.TextX, mid - 20, textW, 20));
                Line(t, "Blow", passed ? Spec.Passed : Spec.Blow(gate.Blow, gate.Percent), Spec.SmallSize, passed ? Spec.DoneInk : Muted, new Rect(Spec.TextX, mid, textW, 18));
                Gems(t, "Guard", L.T("trials.guard"), Spec.GuardInk, Spec.GuardX(w), mid, gate.Guard, gate.SwapLeft > 0 ? gate.Guard2 : -1);
                Gems(t, "Counter", L.T("trials.counter"), Spec.CounterInk, Spec.CounterX(w), mid, gate.Counter, gate.SwapLeft > 0 ? gate.Counter2 : -1);
            }
        }

        /// <param name="then">loại viên sau khi sứ quân đổi thế; −1: không đổi.</param>
        static void Gems(Transform row, string name, string label, Color ink, float x, float mid, int kind, int then)
        {
            Line(row, name + " Label", label, Spec.SmallSize, ink, new Rect(x, mid - Spec.GemSize / 2, Spec.TagW, Spec.GemSize), TextAnchor.MiddleRight);
            PieceIcon.Put(row, name, BattleTrialView.Gem(kind), x + Spec.TagW + 2, mid - Spec.GemSize / 2, Spec.GemSize);
            if (then >= 0) PieceIcon.Put(row, name + " Then", BattleTrialView.Gem(then), x + Spec.TagW + 2 + Spec.GemStep, mid - Spec.GemSize / 2, Spec.GemSize);
        }

        void Run(RectTransform root, float w, TrialInfo i)
        {
            bool running = i.State != TrialState.None && i.State != TrialState.Lost && i.State != TrialState.Won;
            Line(root, "Status", Status(i), Spec.HeadSize, i.State == TrialState.Lost ? Spec.BadInk : i.State == TrialState.Won ? Spec.DoneInk : Ink, new Rect(0, 0, w, Spec.StatusH));
            if (running)
            {
                Bar(root, w, i.Hp);
            }
            float by = Spec.ButtonY;
            switch (i.State)
            {
                case TrialState.Ready:
                    Hand(root, w, i);
                    Btn(root, Spec.Enter(i.Cleared + 1), true, 0, by, Spec.ButtonW, Spec.ButtonH, () => Send(h => h.Enter()));
                    GiveUp(root, w, by);
                    break;
                case TrialState.Cards when _taking >= 0:
                    Head(root, w, L.F("trials.window.drop", ("name", TrialCardText.Name(i.Offer[_taking]))));
                    for (int c = 0; c < i.Hand.Count; c++)
                    {
                        int drop = c;
                        CardTile(root, w, c, i, i.Hand[c], () => Send(h => h.Pick(_taking, drop)));
                    }
                    Btn(root, L.T("trials.window.back"), false, 0, by, Spec.ButtonW, Spec.ButtonH, () =>
                    {
                        _taking = -1;
                        Open();
                    });
                    break;
                case TrialState.Cards:
                    Head(root, w, L.T("trials.window.choose"));
                    for (int c = 0; c < i.Offer.Count; c++)
                    {
                        int offer = c;
                        CardTile(root, w, c, i, i.Offer[c], () => Take(offer));
                    }
                    HandLine(root, w, i);
                    Btn(root, L.T("trials.window.skip"), false, 0, by, Spec.ButtonW, Spec.ButtonH, () => Send(h => h.Pick(-1, -1)));
                    GiveUp(root, w, by);
                    break;
                case TrialState.Camp:
                    Head(root, w, L.T("trials.window.camp"));
                    Tile(root, w, 0, L.T("trials.window.rest"), L.F("trials.window.rest_about", ("percent", i.CampHeal)), () => Send(h => h.Camp(false)));
                    Tile(root, w, 1, L.T("trials.window.risk"), L.F("trials.window.risk_about", ("percent", i.RiskPercent)), () => Send(h => h.Camp(true)));
                    HandLine(root, w, i);
                    GiveUp(root, w, by);
                    break;
                default:
                    Help(root, w, i);
                    Btn(root, L.T("trials.window.start"), true, 0, by, Spec.ButtonW, Spec.ButtonH, () => Send(h => h.Start()));
                    break;
            }
            CheckBox(root, L.T("trials.window.climb"), Hud.State.Trials.Climbing, 0, Spec.ClimbY, on => Hud.TrialsHandler?.Climb(on));
        }

        static string Status(TrialInfo i) => i.State switch
        {
            TrialState.None => L.T("trials.status.none"),
            TrialState.Lost => L.F("trials.status.lost", ("n", i.Cleared + 1)),
            TrialState.Won => L.T("trials.status.won"),
            _ => L.F(i.Risky ? "trials.status.risky" : "trials.status.running", ("n", i.Cleared), ("total", i.Gates.Count)),
        };

        static void Bar(Transform root, float w, int permille)
        {
            Image back = UiKit.Image("Hp Back", root, Spec.BarBack, UiKit.Rounded);
            back.type = Image.Type.Sliced;
            UiKit.Put(back.rectTransform, 0, Spec.BarY, w, Spec.BarH);
            float part = Mathf.Clamp01(permille / 1000f);
            if (part > 0)
            {
                Image fill = UiKit.Image("Hp", root, Spec.BarFill, UiKit.Rounded);
                fill.type = Image.Type.Sliced;
                UiKit.Put(fill.rectTransform, 0, Spec.BarY, Mathf.Max(w * part, Spec.BarH), Spec.BarH);
            }
            // Còn máu thì không ghi 0%.
            int percent = permille > 0 ? Mathf.Max(1, permille / 10) : 0;
            UiKit.Txt(root, "Hp Text", Spec.Health(percent), TextStyle.Heading(Spec.BodySize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                0, Spec.BarY, w, Spec.BarH);
        }

        static void Head(Transform root, float w, string text) => Line(root, "Head", text, Spec.BodySize, GroupInk, new Rect(0, Spec.HeadY, w, Spec.HeadH));

        /// <summary>Thẻ đang mang, mỗi thẻ một ô; chưa có thẻ thì nói lúc nào có.</summary>
        void Hand(Transform root, float w, TrialInfo i)
        {
            Head(root, w, L.F("trials.window.cards", ("n", i.Hand.Count), ("max", i.HandMax)));
            for (int c = 0; c < i.Hand.Count; c++) CardTile(root, w, c, i, i.Hand[c], null);
            if (i.Hand.Count == 0) Line(root, "No Cards", L.T("trials.window.no_cards"), Spec.BodySize, Muted, new Rect(0, Spec.TilesY, w, Spec.TileH));
        }

        static void HandLine(Transform root, float w, TrialInfo i) =>
            Line(root, "Hand", Spec.Hand(i.Hand.Count > 0 ? string.Join(", ", i.Hand.Select(TrialCardText.Name)) : L.T("trials.window.none")), Spec.SmallSize, Muted,
                new Rect(0, Spec.HandY, w, Spec.HandH));

        static void CardTile(Transform root, float w, int row, TrialInfo i, TrialCard c, Action click) =>
            Tile(root, w, row, TrialCardText.Name(c), TrialCardText.About(c, i.Rule(c.Id)), click);

        static void Tile(Transform root, float w, int row, string name, string about, Action click)
        {
            Image tile = Card(root, "Tile " + row, HudCommonSpec.RowCard, 0, Spec.TilesY + row * Spec.TileStep, w, Spec.TileH);
            Line(tile.transform, "Name", name, Spec.NameSize, Ink, new Rect(10, 4, w - 20, Spec.TileName));
            UiKit.Txt(tile.transform, "About", about, TextStyle.Body(Spec.SmallSize, TextInk, TextAnchor.UpperLeft).Wrapped(), 10, 4 + Spec.TileName, w - 20, Spec.TileH - Spec.TileName - 6);
            if (click != null) UiKit.Click(tile, click);
        }

        /// <summary>Chưa xuất trận: cách phá chiêu.</summary>
        static void Help(Transform root, float w, TrialInfo i)
        {
            Head(root, w, L.T("trials.help.title"));
            Tile(root, w, 0, L.T("trials.help.charge"), L.F("trials.help.charge_about", ("n", i.ChargeTurns)), null);
            Tile(root, w, 1, L.T("trials.help.guard"), L.F("trials.help.guard_about", ("n", i.GuardNeed)), null);
            Tile(root, w, 2, L.T("trials.help.counter"), L.F("trials.help.counter_about", ("n", i.CounterNeed)), null);
        }

        void Take(int offer)
        {
            TrialInfo i = Info;
            if (i.HandFull && !i.Holds(i.Offer[offer].Id))
            {
                _taking = offer;
                Open();
            }
            else Send(h => h.Pick(offer, -1));
        }

        void GiveUp(Transform root, float w, float y) =>
            Btn(root, L.T("trials.window.give_up"), false, w - Spec.ButtonW, y, Spec.ButtonW, Spec.ButtonH,
                () =>
                {
                    // Tự leo còn bật thì vào ải kế trong lúc đang hỏi.
                    Hud.TrialsHandler?.Climb(false);
                    UiKit.Ask(Host.HudRoot, L.T("trials.window.give_up_ask"), () => Send(h => h.GiveUp()));
                });

        void Send(Func<ITrialsHandler, string> send)
        {
            ITrialsHandler h = Hud.TrialsHandler;
            if (h == null)
            {
                HudToast(Offline);
                return;
            }
            string error = send(h);
            if (!string.IsNullOrEmpty(error)) HudToast(error);
            else if (h.Waiting)
                UiTimedWait.Show(Host.HudRoot, () => Hud.TrialsHandler == null || !Hud.TrialsHandler.Waiting, () => HudToast(TimedWaitSpec.TimeoutText));
        }
    }
}
