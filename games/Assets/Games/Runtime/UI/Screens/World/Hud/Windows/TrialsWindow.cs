using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Arena;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Text;
using Games.Core.Trials;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudTrialsSpec;
using NextSpec = Games.UI.Specs.HudTrialsSpec.NextFloor;
using HandSpec = Games.UI.Specs.HudTrialsSpec.HandRow;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Thập Nhị Ải (game-server/docs/rules/trials.md): tháp các ải (<see cref="TrialsTower"/>); máu và thẻ của lượt leo; việc phải làm lúc này (Xuất trận,
    /// Vào ải, quay nâng thẻ (<see cref="TrialsSpin"/>), chọn thẻ, Nghỉ quân hay Liều, nhận hết quà hay tiếp tục, trả Kim đánh tiếp); cách đánh từng ải nằm ở nút "?" (<see cref="TrialsGuide"/>). Server giữ lượt leo: mỗi lệnh gửi qua <see cref="ITrialsHandler"/>, vẽ lại khi có trả lời.
    /// </summary>
    sealed class TrialsWindow : HudWindowBase
    {
        public const string Name = "Trials";

        public TrialsWindow(HudWindows host) : base(host) { }

        /// <summary>Thẻ mới đã chọn khi tay đầy, chờ chọn thẻ bỏ; −1: không chờ.</summary>
        int _taking = -1;

        /// <summary>Lá vừa chọn đang diễn (<see cref="TrialsTake"/>): thẻ thứ mấy, bỏ thẻ nào trên tay (−1: không bỏ), từ giây nào, đã gửi lệnh chưa.</summary>
        sealed class Picking
        {
            public int Offer, Drop;
            public float At;
            public bool Sent;
        }

        Picking _picking;

        /// <summary>Lúc bắt đầu chia ba lá của ải này; âm: chưa chia.</summary>
        float _dealt = -1;

        const int Rules = -1;

        /// <summary>Bảng đang mở đè lên cửa sổ: chỉ dẫn của tầng thứ mấy, <see cref="Rules"/>: Hướng dẫn, 0: không.</summary>
        int _page;

        /// <summary>Đang xem to các thẻ đang mang, mở từ hàng thẻ (<see cref="HandRow"/>).</summary>
        bool _seeing;

        /// <summary>Bước của lượt leo ở lần vẽ trước: đổi bước thì đóng bảng đang đè, để việc phải làm không bị che. null: cửa sổ chưa vẽ lần nào
        /// (mới mở app), không biết ải nào vừa qua.</summary>
        (TrialState, int)? _step;

        /// <summary>Vừa qua một ải, chưa bấm Tiếp tục: còn phải hỏi dừng hay leo.</summary>
        bool _asking;

        /// <summary>Lần quay của ải vừa qua: chờ diễn, đang hiện kết quả, hay đã xem xong.</summary>
        enum SpinStep { Closed, Running, Shown }

        SpinStep _spin;

        /// <summary>Lúc bắt đầu bước quay này; âm: chưa vẽ lần nào.</summary>
        float _spinAt = -1;

        /// <summary>Việc đang hiện ở phần bên phải, và lúc bắt đầu nhận chạm (<see cref="TouchLater"/>).</summary>
        (TrialState, int, SpinStep, bool, bool, bool, bool) _shown;
        float _touchAt;

        /// <summary>Lịch hỏi lại server lúc 0:00, giữ trên cửa sổ: mỗi lần vẽ lại dựng <see cref="DayClock"/> mới.</summary>
        readonly DayAsk _ask = new DayAsk();

        TrialInfo Info => Hud.State.Trials.Info;

        public bool IsOpen => Current == Name;

        public void Open()
        {
            bool wasOpen = IsOpen;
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
            if (_step != (i.State, i.Cleared) || !wasOpen) (_picking, _dealt) = (null, -1);
            if (_step != (i.State, i.Cleared)) _page = 0;
            if (_step != (i.State, i.Cleared) || !wasOpen) _seeing = false;
            if (!wasOpen || _page > i.Gates.Count) _page = 0;
            Asks(i, wasOpen);
            _step = (i.State, i.Cleared);
            TrialsTower.Draw(f, lay.Gates, i, (parent, item, x, y, size) => GiftItem(parent, "Won", item, x, y, size, item.Quantity > 1 ? null : "", true), Show, () => Show(Rules));
            RectTransform run = UiKit.Node(f, "Run", lay.Run);
            Run(run, lay.Run.width, i);
            Guard(run, i, wasOpen);
            Show(_page);
        }

        /// <summary>Vừa qua thêm một ải thì diễn lần quay, rồi hỏi dừng hay leo. Đang đánh dở ải kế (trả Kim, rớt mạng) thì đã trả lời rồi.
        /// Cửa sổ chưa thấy bước trước (mới mở app) thì không coi là vừa qua ải: mở lại ở Chờ vào ải không diễn lại lần quay, không hỏi lại.</summary>
        void Asks(TrialInfo i, bool wasOpen)
        {
            bool passed = i.Cleared > 0 && (i.State == TrialState.Cards || i.State == TrialState.Camp || i.State == TrialState.Ready);
            bool more = _step is (_, int last) && i.Cleared != last;
            if (!passed) (_asking, _spin) = (false, SpinStep.Closed);
            else if (more || !wasOpen && i.State == TrialState.Cards)
            {
                _asking = !i.BrokenOff && i.MobHp >= FullHealth;
                if (more) (_spin, _spinAt) = (_asking && i.Spin != null ? SpinStep.Running : SpinStep.Closed, -1);
            }
        }

        /// <summary>Nút của việc mới nằm đúng chỗ ngón tay vừa bấm (Tiếp tục rồi Không lấy, thẻ mới rồi thẻ sẽ bỏ, lá đã chọn rồi Liều): đổi việc thì
        /// chờ một nhịp mới nhận chạm, đang chia bài thì chờ chia xong.</summary>
        void Guard(RectTransform run, TrialInfo i, bool wasOpen)
        {
            var now = (i.State, i.Cleared, _spin, _asking, _taking >= 0, _picking != null, _seeing);
            if (!wasOpen || !now.Equals(_shown))
            {
                bool dealing = i.State == TrialState.Cards && _spin == SpinStep.Closed && !_asking && _taking < 0 && _picking == null;
                _touchAt = GameClock.UnscaledTime + (dealing ? Spec.CardMove.DealLength(i.Offer.Count) : Spec.TouchWait);
            }
            _shown = now;
            TouchLater.Set(run, _touchAt);
        }

        const int FullHealth = HudInfoSpec.PerMille;

        public void ServerUpdated()
        {
            if (!IsOpen) return;
            // Lệnh chọn thẻ vừa đi cũng báo đổi: còn chờ server thì giữ lá đã chọn, bị từ chối mới trả ba lá về.
            if (_picking != null && _picking.Sent && Hud.TrialsHandler?.Waiting != true) _picking = null;
            // Vừa nối lại: lượt leo phải hỏi lại ở NPC, để cửa sổ trống thì trông như còn mất mạng.
            if (Info == null) Host.Close();
            else Host.KeepScroll(Open);
        }

        static Text Line(Transform parent, string name, string text, float size, Color ink, Rect r, TextAnchor align = TextAnchor.MiddleLeft) =>
            UiKit.Txt(parent, name, text, TextStyle.Heading(size, ink, align), r);

        /// <summary>Mở bảng của nút "?" (số tầng) hay bảng Hướng dẫn (<see cref="Rules"/>).</summary>
        void Show(int page)
        {
            _page = page;
            if (page == 0 || Info == null) return;
            if (page == Rules) TrialsGuide.Rules(CurrentRoot, Info, () => _page = 0);
            else TrialsGuide.Floor(CurrentRoot, Info, page, (list, w, y) => GiftRow(list, w, Info, page, y, false), () => _page = 0);
        }

        void Run(RectTransform root, float w, TrialInfo i)
        {
            bool running = i.State != TrialState.None && !i.Done, fallen = i.State == TrialState.Fallen;
            Line(root, "Status", Status(i), Spec.HeadSize, fallen ? Spec.BadInk : i.State == TrialState.Won ? Spec.DoneInk : Ink,
                new Rect(0, 0, w - Spec.TimeW - 4, Spec.StatusH));
            Text time = Line(root, "Time", "", Spec.BodySize, i.Claimable ? Spec.BadInk : Muted, new Rect(w - Spec.TimeW, 0, Spec.TimeW, Spec.StatusH), TextAnchor.MiddleRight);
            time.gameObject.AddComponent<DayClock>().Set(time, i, _ask, () => Hud.TrialsHandler?.Refresh());
            if (fallen) Bar(root, w, i.MobHp, Spec.MobHealth);
            else if (running) Bar(root, w, i.Hp, Spec.Health);
            float by = Spec.ButtonY;
            if (_spin != SpinStep.Closed && i.Spin is TrialSpin spin)
            {
                if (_spinAt < 0) _spinAt = GameClock.UnscaledTime;
                SpinStep step = _spin;
                TrialsSpin.Draw(root, w, i, spin, step == SpinStep.Shown, _spinAt, () =>
                {
                    // Bấm đúng khung vòng quay tự dừng thì bản vẽ cũ còn gọi thêm lần nữa.
                    if (!IsOpen || _spin != step) return;
                    // Đang xem món quà hay bảng chỉ dẫn: vẽ lại là đóng mất, chờ xem xong.
                    if (_page != 0 || Host.PopupOpen(ItemInfoWindow.PopupName)) return;
                    (_spin, _spinAt) = (_spin == SpinStep.Running ? SpinStep.Shown : SpinStep.Closed, -1);
                    Open();
                });
                return;
            }
            if (_asking)
            {
                Onward(root, w, i);
                return;
            }
            switch (i.State)
            {
                case TrialState.Cards when _picking != null:
                    Taken(root, w, i, _picking);
                    break;
                case TrialState.Ready when _seeing:
                case TrialState.Camp when _seeing:
                    Hand(root, w, i);
                    Btn(root, L.T("trials.window.back"), false, 0, by, Spec.ButtonW, Spec.ButtonH, () => See(false));
                    break;
                case TrialState.Ready:
                    Next(root, w, i);
                    Btn(root, Spec.Enter(i.Cleared + 1), true, 0, by, Spec.ButtonW, Spec.ButtonH, () => Send(h => h.Enter()));
                    Stop(root, w, by, i);
                    break;
                case TrialState.Fallen:
                    Fallen(root, w, i);
                    break;
                case TrialState.Cards when _taking >= 0:
                    Head(root, w, L.F("trials.window.drop", ("name", TrialCardText.Name(i.Offer[_taking]))));
                    for (int c = 0; c < i.Hand.Count; c++)
                    {
                        int drop = c;
                        TrialsCard.Draw(root, w, c, i.Hand.Count, i, i.Hand[c], 0, () => Pick(_taking, drop));
                    }
                    Btn(root, L.T("trials.window.back"), false, 0, by, Spec.ButtonW, Spec.ButtonH, () =>
                    {
                        _taking = -1;
                        Open();
                    });
                    break;
                case TrialState.Cards:
                    Head(root, w, L.T("trials.window.choose"));
                    if (_dealt < 0) _dealt = GameClock.UnscaledTime;
                    RectTransform row = UiKit.Node(root, "Offer", 0, 0, w, 0);
                    TrialsDeal.Run(row, Offers(row, w, i, true), _dealt);
                    HandLine(root, w, i);
                    Btn(root, L.T("trials.window.skip"), false, 0, by, Spec.ButtonW, Spec.ButtonH, () => Send(h => h.Pick(-1, -1)));
                    Stop(root, w, by, i);
                    break;
                case TrialState.Camp:
                    Head(root, w, L.T("trials.window.camp"));
                    Camp(root, w, 0, TrialCards.Nourish, L.T("trials.window.rest"), L.F("trials.window.rest_about", ("percent", i.CampHeal)), () => Send(h => h.Camp(false)));
                    Camp(root, w, 1, TrialCards.LastStand, L.T("trials.window.risk"), L.F("trials.window.risk_about", ("percent", i.RiskPercent)), () => Send(h => h.Camp(true)));
                    HandRow(root, w, Spec.CampHandY, i);
                    Stop(root, w, by, i);
                    break;
                default:
                    Gifts(root, w, i);
                    if (i.Claimable)
                    {
                        Line(root, "Claim Hint", L.T("trials.window.claim_hint"), Spec.SmallSize, Spec.BadInk, new Rect(0, by + Spec.ButtonH + 6, w, Spec.HandH), TextAnchor.MiddleCenter);
                        Btn(root, L.T("trials.window.claim"), true, (w - Spec.PayW) / 2, by, Spec.PayW, Spec.ButtonH, () => Send(h => h.Claim()));
                        return;
                    }
                    if (i.Done)
                    {
                        Line(root, "Done", L.T("trials.window.done"), Spec.NameSize, GroupInk, new Rect(0, by, w, Spec.ButtonH), TextAnchor.MiddleCenter);
                        return;
                    }
                    Line(root, "Tap", L.T("trials.window.tap"), Spec.SmallSize, Muted, new Rect(0, Spec.HandY, w, Spec.HandH));
                    Btn(root, L.T("trials.window.start"), true, (w - Spec.PayW) / 2, by, Spec.PayW, Spec.ButtonH, () => Send(h => h.Start()));
                    Line(root, "Daily", i.Replays > 0 ? L.F("trials.window.daily_replays", ("n", i.Replays)) : L.T("trials.window.daily"), Spec.SmallSize, Muted,
                        new Rect(0, by + Spec.ButtonH + 6, w, Spec.HandH), TextAnchor.MiddleCenter);
                    break;
            }
        }

        static string Status(TrialInfo i) => i.State switch
        {
            TrialState.None => L.T("trials.status.none"),
            TrialState.Ready => L.F(i.Risky ? "trials.status.risky" : "trials.status.at", ("n", i.Cleared + 1), ("total", i.Gates.Count)),
            TrialState.Fallen => L.F("trials.status.fallen", ("n", i.Cleared + 1)),
            TrialState.Won => L.T("trials.status.won"),
            _ => L.F("trials.status.passed", ("n", i.Cleared), ("total", i.Gates.Count)),
        };

        /// <summary>Đếm ngược tới 0:00: còn bao lâu để leo và nhận quà, hay bao lâu nữa có lượt mới. Sang ngày mới thì hỏi lại server.</summary>
        sealed class DayClock : MonoBehaviour
        {
            Text _label;
            TrialInfo _info;
            DayAsk _ask;
            Action _ended;
            long _shown = -1;

            public void Set(Text label, TrialInfo info, DayAsk ask, Action ended)
            {
                (_label, _info, _ask, _ended) = (label, info, ask, ended);
                Update();
            }

            void Update()
            {
                long left = _info.SecondsLeft(GameClock.UtcNowMs);
                if (left > 0) _ask.At = float.MaxValue;
                // Vừa chạm 0:00, hay tới lịch hỏi lại: hỏi server. Gửi xong cửa sổ vẽ lại ngay (đồng hồ này bị thay) nên lịch nằm trên cửa sổ,
                // đồng hồ mới vẫn hỏi lại khi tới giờ. Mở cửa sổ với gói đã hết giờ sẵn (chưa có lịch) thì không hỏi.
                else if (_shown > 0 || Time.unscaledTime >= _ask.At)
                {
                    _ask.At = Time.unscaledTime + Spec.AskAgain;
                    _ended();
                }
                if (left == _shown) return;
                _shown = left;
                _label.text = L.F(_info.Done && !_info.Claimable ? "trials.window.time_next" : "trials.window.time_left", ("time", ArenaTab.Clock(left)));
            }
        }

        /// <summary>Lúc hỏi lại server lần nữa (giây <see cref="Time.unscaledTime"/>): lần trước có thể trúng lúc đang chờ việc khác, hay không
        /// có trả lời. <see cref="float.MaxValue"/>: chưa tới 0:00.</summary>
        sealed class DayAsk
        {
            public float At = float.MaxValue;
        }

        /// <summary>Thanh máu như ở góc màn hình (<see cref="HudInfoSpec"/>), kèm trái tim.</summary>
        static void Bar(Transform root, float w, int permille, Func<int, string> text)
        {
            UiKit.Img(root, "Hp Icon", HudSelfSpec.Bar.HpIcon, Spec.HeartBox);
            float x = Spec.BarX, full = w - x - 2 * Spec.BarInset;
            UiKit.Nine(root, "Hp Back", HudInfoSpec.Trough, HudInfoSpec.ExpTroughSlice, x, Spec.BarY, w - x, Spec.BarH);
            int fill = HudInfo.BarWidth(permille, HudInfoSpec.PerMille, (int)full, HudInfoSpec.HpBarMin);
            if (fill > 0) UiKit.Nine(root, "Hp", HudInfoSpec.HpFill, HudInfoSpec.HpSlice, x + Spec.BarInset, Spec.BarY + Spec.BarInset, fill, Spec.BarH - 2 * Spec.BarInset);
            // Còn máu thì không ghi 0%.
            int percent = permille > 0 ? Mathf.Max(1, permille / 10) : 0;
            UiKit.Txt(root, "Hp Text", text(percent), TextStyle.Heading(HudInfoSpec.BarTextSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudInfoSpec.BarTextOutline),
                x, Spec.BarY, w - x, Spec.BarH);
        }

        static void Head(Transform root, float w, string text) => Line(root, "Head", text, Spec.BodySize, GroupInk, new Rect(0, Spec.HeadY, w, Spec.HeadH));

        /// <summary>Thẻ đang mang, mỗi thẻ một ô; chưa có thẻ thì nói lúc nào có.</summary>
        void Hand(Transform root, float w, TrialInfo i)
        {
            Head(root, w, L.F("trials.window.cards", ("n", i.Hand.Count), ("max", i.HandMax)));
            for (int c = 0; c < i.Hand.Count; c++) TrialsCard.Draw(root, w, c, i.Hand.Count, i, i.Hand[c], 0, null);
            if (i.Hand.Count == 0) Line(root, "No Cards", NoCards(i), Spec.BodySize, Muted, new Rect(0, Spec.TilesY, w, Spec.TileH));
        }

        void See(bool cards)
        {
            _seeing = cards;
            Open();
        }

        /// <summary>Sắp vào tầng kế: sứ quân nào, chiêu gì, được gì, đang mang thẻ gì.</summary>
        void Next(RectTransform root, float w, TrialInfo i)
        {
            if (i.Next is not TrialGate gate) return;
            int floor = i.Cleared + 1;
            RectTransform card = Card(root, "Next Boss", HudCommonSpec.RowCardSelected, 0, NextSpec.BossY, w, NextSpec.BossH).rectTransform;
            Rect pic = NextSpec.Pic;
            MobImage(card, gate.Sprite, gate.Element, pic.x, pic.y, pic.width, pic.height, true);
            float x = NextSpec.TextX, tw = w - x - 8, y = NextSpec.TextTop;
            Line(card, "Next Name", gate.Name, Spec.HeadSize, Ink, new Rect(x, y, tw, NextSpec.NameH));
            y += NextSpec.NameH;
            Line(card, "Next Blow", string.Join(", ", gate.Blows.Select(b => b.Name)), Spec.BodySize, Spec.CounterInk, new Rect(x, y, tw, NextSpec.BlowH));
            y += NextSpec.BlowH;
            UiKit.Txt(card, "Next Harm", Spec.NextHarm(gate), TextStyle.Body(Spec.SmallSize, TextInk), x, y, tw, NextSpec.HarmH);
            y += NextSpec.HarmH;
            string about = gate.Blows.Count == 1 ? TrialTrickText.About(gate.Blows[0]) : gate.Fury > 0 ? L.F("trials.window.fury", ("percent", gate.Fury)) : "";
            UiKit.Txt(card, "Next About", about, TextStyle.Body(Spec.SmallSize, Spec.DoneInk, TextAnchor.UpperLeft).Wrapped(), x, y + 1, tw, NextSpec.BossH - y - 4);

            Line(root, "Next Gift", L.F("trials.window.gift", ("n", floor)), Spec.BodySize, GroupInk, new Rect(0, NextSpec.GiftHeadY, w, NextSpec.GiftHeadH));
            if (GiftRow(root, w, i, floor, NextSpec.GiftY, false, 1) <= 0)
                Line(root, "Next No Gift", L.T("trials.window.gift_none"), Spec.BodySize, Muted, new Rect(0, NextSpec.GiftY, w, Spec.GiftCell));
            HandRow(root, w, NextSpec.HandY, i);
        }

        /// <summary>Thẻ đang mang trong một hàng, chạm thì xem to; chưa có thẻ thì nói lúc nào có.</summary>
        void HandRow(Transform root, float w, float y, TrialInfo i)
        {
            Image row = Card(root, "Hand Row", HudCommonSpec.RowCard, 0, y, w, HandSpec.H);
            if (i.Hand.Count == 0)
            {
                Line(row.transform, "No Cards", NoCards(i), Spec.BodySize, Muted, new Rect(10, 0, w - 20, HandSpec.H));
                return;
            }
            float cell = (w - 2 * HandSpec.Pad) / i.HandMax;
            for (int c = 0; c < i.Hand.Count; c++)
            {
                TrialCard held = i.Hand[c];
                float x = HandSpec.Pad + c * cell, tx = x + HandSpec.Icon + 5, top = (HandSpec.H - HandSpec.NameH - HandSpec.StarSize) / 2;
                UiKit.Img(row.transform, "Held " + c, Spec.CardArt.Icon(held.Id), x, (HandSpec.H - HandSpec.Icon) / 2, HandSpec.Icon, HandSpec.Icon);
                Line(row.transform, "Held Name " + c, TrialCardText.Plain(held.Id), Spec.BodySize, Ink, new Rect(tx, top, cell - HandSpec.Icon - 6, HandSpec.NameH));
                for (int s = 0; s < TrialCards.LevelMax; s++)
                    UiKit.Img(row.transform, "Held Star", s < held.Level ? HudGemSpec.StarOn : HudGemSpec.StarOff, tx + s * HandSpec.StarStep, top + HandSpec.NameH, HandSpec.StarSize, HandSpec.StarSize);
            }
            UiKit.Click(row, () => See(true));
        }

        static string NoCards(TrialInfo i)
        {
            // Thắng ải đã Liều thì tầng nào cũng ra thẻ.
            if (i.Risky && i.Cleared + 1 < i.Gates.Count) return L.F("trials.window.no_cards", ("n", i.Cleared + 1));
            foreach (int n in i.CardFloors())
                if (n > i.Cleared) return L.F("trials.window.no_cards", ("n", n));
            return L.T("trials.window.none_ahead");
        }

        static void HandLine(Transform root, float w, TrialInfo i) =>
            Line(root, "Hand", Spec.Hand(i.Hand.Count > 0 ? string.Join(", ", i.Hand.Select(TrialCardText.Name)) : L.T("trials.window.none")), Spec.SmallSize, Muted,
                new Rect(0, Spec.HandY, w, Spec.HandH));

        /// <summary>Ô một việc: hình bên trái (<paramref name="picture"/>: gốc và ô của hình), tên, lời.</summary>
        static Image Tile(Transform root, float w, int row, string name, string about, Action<RectTransform, Rect> picture) =>
            Tile(root, w, row, Spec.TilesY + row * Spec.TileStep, Spec.TileH, Spec.TilePic, name, about, picture);

        static Image Tile(Transform root, float w, int row, float y, float h, float size, string name, string about, Action<RectTransform, Rect> picture)
        {
            Image tile = Card(root, "Tile " + row, HudCommonSpec.RowCard, 0, y, w, h);
            picture(tile.rectTransform, new Rect(Spec.TilePicPad, (h - size) / 2, size, size));
            float x = Spec.TilePicPad + size + 8, tw = w - x - 8;
            Line(tile.transform, "Name", name, Spec.NameSize, Ink, new Rect(x, 5, tw, Spec.TileName));
            UiKit.Txt(tile.transform, "About", about, TextStyle.Body(Spec.SmallSize, TextInk, TextAnchor.UpperLeft).Wrapped(), x, 5 + Spec.TileName, tw, h - Spec.TileName - 7);
            return tile;
        }

        static void Camp(Transform root, float w, int row, int art, string name, string about, Action click) =>
            UiKit.Click(Tile(root, w, row, Spec.TilesY + row * Spec.CampStep, Spec.CampH, Spec.CampPic, name, about, (tile, r) => UiKit.Img(tile, "Picture", Spec.CardArt.Icon(art), r)), click);

        static Action<RectTransform, Rect> Boss(TrialGate gate) => (tile, r) =>
        {
            if (gate != null) MobImage(tile, gate.Sprite, gate.Element, r.x, r.y, r.width, r.height, true);
        };

        static void Chest(RectTransform tile, Rect r) => UiKit.Img(tile, "Picture", Spec.ChestPic, r);

        /// <summary>Quà từng ải: ải đã qua thì món đã được, ải chưa qua thì các món có thể ra, không ghi tỉ lệ.</summary>
        void Gifts(Transform root, float w, TrialInfo i)
        {
            Head(root, w, i.Gifts.Count == 0 ? L.T("trials.window.no_gifts") : !i.Done ? L.T("trials.window.gifts_title")
                : i.Got.Count == 0 ? L.T("trials.window.got_none") : i.Claimed ? L.T("trials.window.claimed") : L.T("trials.window.waiting"));
            GiftRows(root, w, i, Spec.TilesY, i.Done ? Spec.GiftsH : Spec.GiftsStartH);
        }

        void GiftRows(Transform root, float w, TrialInfo i, float top, float viewH)
        {
            RectTransform list = Scroll(root, "Gifts", 0, top, w, viewH, out ScrollRect scroll);
            float y = 0;
            // Hết lượt thì chỉ còn quà của các ải đã qua.
            foreach (TrialGift gift in i.Gifts)
                if (!i.Done || gift.Gate <= i.Cleared) y += GiftRow(list, w, i, gift.Gate, y, true) + Spec.GiftGap;
            list.sizeDelta = new Vector2(0, Mathf.Max(viewH, y - Spec.GiftGap) * HudStageSpec.Scale);
            if (y - Spec.GiftGap > viewH) VBar(scroll, w, viewH);
        }

        /// <summary>Hàng quà của một ải; trả bề cao, 0 khi cấp này chưa có quà ở đó.</summary>
        /// <param name="named">ghi số tầng ở đầu hàng.</param>
        float GiftRow(Transform list, float w, TrialInfo i, int gate, float y, bool named, int most = int.MaxValue)
        {
            int g = i.Gifts.ToList().FindIndex(x => x.Gate == gate);
            if (g < 0) return 0;
            TrialGift gift = i.Gifts[g];
            float x0 = named ? Spec.GiftX : Spec.GiftPad + 3, line = Spec.GiftStep;
            int perRow = Mathf.Max(1, Mathf.FloorToInt((w - x0 - Spec.GiftBarW) / Spec.GiftStep));
            LuckyCard? won = i.GotAt(gate);
            bool passed = i.State != TrialState.None && i.Cleared >= gate, lost = i.GiftLost(gate);
            int rows = passed ? 1 : Mathf.Clamp((gift.Picks.Count + perRow - 1) / perRow, 1, most);
            float h = 2 * Spec.GiftPad + (passed ? Spec.GiftCell : rows * line - (Spec.GiftStep - Spec.GiftCell));
            RectTransform row = Card(list, "Gift " + g, won != null ? HudCommonSpec.RowCardSelected : passed ? HudCommonSpec.RowCardDim : HudCommonSpec.RowCard, 0, y, w, h).rectTransform;
            if (named) Line(row, "Gate", Spec.Gate(gate), Spec.NameSize, Ink, new Rect(10, 0, Spec.GiftX - 14, h));
            if (won is LuckyCard item)
            {
                GiftItem(row, "Got", item, x0, Spec.GiftPad, Spec.GiftCell);
                float x = x0 + Spec.GiftStep + 6;
                Line(row, "Got Name", Spec.Item(item.Name, item.Quantity), Spec.NameSize, Ink, new Rect(x, 0, w - x - 10, h));
                return h;
            }
            if (passed)
            {
                Line(row, "Lost", lost ? L.T("trials.window.gift_lost") : L.T("trials.window.gift_none"), Spec.BodySize, lost ? Spec.BadInk : Muted, new Rect(x0, 0, w - x0 - 10, h));
                return h;
            }
            // Món hiếm đứng trước: quà ngon của tầng thấy ngay, không phải cuộn.
            TrialPick[] picks = gift.Picks.OrderBy(p => p.Share).ToArray();
            // Không đủ hàng thì ô cuối ghi còn mấy món; bảng "?" của tầng có đủ.
            int shown = picks.Length <= rows * perRow ? picks.Length : rows * perRow - 1;
            if (shown < picks.Length)
                Line(row, "More", "+" + (picks.Length - shown), Spec.NameSize, Muted, new Rect(x0 + shown % perRow * Spec.GiftStep, Spec.GiftPad + shown / perRow * line, Spec.GiftCell, Spec.GiftCell), TextAnchor.MiddleCenter);
            for (int k = 0; k < shown; k++)
            {
                TrialPick pick = picks[k];
                float x = x0 + k % perRow * Spec.GiftStep, top = Spec.GiftPad + k / perRow * line;
                GiftItem(row, "Item " + k, pick.Item, x, top, Spec.GiftCell, pick.Min < pick.Item.Quantity ? Spec.Range(pick.Min, pick.Item.Quantity) : null);
            }
            return h;
        }

        /// <summary>Ô món: chạm thì mở Chi tiết món.</summary>
        /// <param name="qty">chữ số lượng thay cho số của món (khoảng từ–đến).</param>
        void GiftItem(RectTransform parent, string name, LuckyCard c, float x, float y, float size, string qty = null, bool small = false)
        {
            WelfareState.Reward r = SpendState.Reward(c), drawn = SpendState.Reward(c);
            // Ô nhỏ trên tháp: ổ khoá che gần hết món, chạm vào vẫn thấy món khoá.
            if (small) drawn.Locked = false;
            GiftCell(parent, name, drawn, false, x, y, size, qty);
            Image tap = UiKit.Image(name + " Hit", parent, new Color(0, 0, 0, 0));
            UiKit.Put(tap.rectTransform, x, y, size, size);
            var shown = new ItemStack { ItemId = r.ItemId, Quantity = r.Quantity, Locked = r.Locked };
            UiKit.Click(tap, () => Host.ItemInfo(shown, -1, -1)).transition = Selectable.Transition.None;
        }

        /// <summary>Vừa qua một ải: quà vừa được, nhận hết quà rồi nghỉ hay tiếp tục, tiếp tục mà thua thì mất gì.</summary>
        void Onward(Transform root, float w, TrialInfo i)
        {
            int n = i.Cleared;
            Head(root, w, L.F("trials.window.onward_head", ("n", n)));
            if (i.GotAt(n) is LuckyCard won)
                Tile(root, w, 0, L.F("trials.window.gift_got", ("n", n)), Spec.Item(won.Name, won.Quantity), (tile, r) => GiftItem(tile, "Won", won, r.x, r.y, r.width));
            else Tile(root, w, 0, L.F("trials.window.gift_got", ("n", n)), L.T("trials.window.gift_none"), Chest);
            Tile(root, w, 1, L.T("trials.window.claim"), n > 1 ? L.F("trials.window.stop_about", ("n", n)) : L.T("trials.window.stop_about_one"), Chest);
            Tile(root, w, 2, i.Next != null ? L.F("trials.window.onward_to", ("name", i.Next.Name)) : L.T("trials.window.onward"), n > 1 ? L.F("trials.window.onward_about", ("next", n + 1), ("n", n)) : L.T("trials.window.onward_safe"), Boss(i.Next));
            Btn(root, L.T("trials.window.onward"), true, 0, Spec.ButtonY, Spec.ButtonW, Spec.ButtonH, () =>
            {
                _asking = false;
                Open();
            });
            Stop(root, w, Spec.ButtonY, i);
        }

        /// <summary>Thua sau khi đã qua <paramref name="n"/> tầng thì còn quà gì.</summary>
        static string LoseText(int n) => n > 1 ? L.F("trials.window.end_lose", ("n", n)) : n == 1 ? L.T("trials.window.end_safe") : L.T("trials.window.end_none");

        /// <summary>Vừa thua: trả Kim đánh tiếp hay kết thúc lượt.</summary>
        void Fallen(Transform root, float w, TrialInfo i)
        {
            int n = i.Cleared;
            int price = i.Next?.Kim ?? 0;
            string kim = Dots(price);
            Head(root, w, L.F("trials.window.pay_head", ("n", i.Continues)));
            Tile(root, w, 0, L.T("trials.window.pay_title"), L.F("trials.window.pay_about", ("kim", kim)), Boss(i.Next));
            string end = LoseText(n);
            Tile(root, w, 1, L.T("trials.window.end_title"), end, Chest);
            Line(root, "Money", L.F("trials.window.money", ("kim", Dots(Hud.State.Money.Kim))), Spec.BodySize, Ink, new Rect(0, Spec.TilesY + 2 * Spec.TileStep, w, Spec.HeadH));
            Line(root, "Later", L.T("trials.window.later"), Spec.SmallSize, Muted, new Rect(0, Spec.TilesY + 2 * Spec.TileStep + Spec.HeadH, w, Spec.HandH));
            Btn(root, L.F("trials.window.pay", ("kim", kim)), true, 0, Spec.ButtonY, Spec.PayW, Spec.ButtonH,
                () =>
                {
                    string ask = L.F("trials.window.pay_ask", ("kim", kim), ("n", n + 1));
                    if (i.SecondsLeft(GameClock.UtcNowMs) < Spec.LateSeconds) ask += "\n" + L.T("trials.window.pay_late");
                    UiKit.Ask(Host.HudRoot, ask, () => Send(h => h.Continue(price)));
                });
            Btn(root, L.T("trials.window.end"), false, w - Spec.EndW, Spec.ButtonY, Spec.EndW, Spec.ButtonH,
                () => UiKit.Ask(Host.HudRoot, L.F("trials.window.end_ask", ("about", end)), () => Send(h => h.GiveUp())));
        }

        void Take(int offer)
        {
            TrialInfo i = Info;
            if (i.HandFull && !i.Holds(i.Offer[offer].Id))
            {
                _taking = offer;
                Open();
            }
            else Pick(offer, -1);
        }

        /// <summary>Diễn lá vừa chọn rồi mới gửi lệnh.</summary>
        void Pick(int offer, int drop)
        {
            (_picking, _taking) = (new Picking { Offer = offer, Drop = drop, At = GameClock.UnscaledTime }, -1);
            Open();
        }

        /// <summary>Các lá được đưa ra, có nhãn thẻ mới hay nâng cấp.</summary>
        List<TrialsCard> Offers(RectTransform row, float w, TrialInfo i, bool dealing)
        {
            var cards = new List<TrialsCard>();
            for (int c = 0; c < i.Offer.Count; c++)
            {
                int offer = c, held = i.Held(i.Offer[c].Id);
                bool taken = !dealing && offer == _picking.Offer;
                TrialsCard card = TrialsCard.Draw(row, w, c, i.Offer.Count, i, i.Offer[c], held, dealing ? () => Take(offer) : taken ? (Action)SendPick : null);
                cards.Add(dealing ? card.Tagged(held > 0).Backed() : taken && held > 0 ? card.Rising(i, new TrialCard(i.Offer[c].Id, held)) : card);
            }
            return cards;
        }

        void Taken(RectTransform root, float w, TrialInfo i, Picking p)
        {
            TrialCard got = i.Offer[p.Offer];
            bool upgrade = i.Holds(got.Id);
            string name = TrialCardText.Name(got);
            string words = upgrade ? L.F("trials.window.taken_up", ("name", name)) : p.Drop >= 0 ? L.F("trials.window.taken_swap", ("old", TrialCardText.Name(i.Hand[p.Drop])), ("name", name)) : L.F("trials.window.taken", ("name", name));
            RectTransform row = UiKit.Node(root, "Offer", 0, 0, w, 0);
            row.SetAsFirstSibling();
            TrialsTake.Run(row, w, Offers(row, w, i, false), p.Offer, upgrade, words, p.At, SendPick);
        }

        void SendPick()
        {
            Picking p = _picking;
            if (p == null || p.Sent) return;
            p.Sent = true;
            // Không gửi được thì trả ba lá về để chọn lại.
            Send(h => h.Pick(p.Offer, p.Drop), () =>
            {
                if (_picking != p) return;
                _picking = null;
                if (IsOpen) Open();
            });
        }

        void Stop(Transform root, float w, float y, TrialInfo i) =>
            Btn(root, i.Got.Count > 0 ? L.T("trials.window.claim") : L.T("trials.window.stop_empty"), false, w - Spec.ButtonW, y, Spec.ButtonW, Spec.ButtonH,
                () =>
                {
                    string ask = i.BrokenOff ? L.F("trials.window.stop_ask_broken", ("about", LoseText(i.Cleared)))
                        : i.Got.Count > 0 ? L.T("trials.window.stop_ask") : L.T("trials.window.stop_ask_empty");
                    UiKit.Ask(Host.HudRoot, ask, () => Send(h => h.GiveUp()));
                });

        /// <param name="failed">lệnh không đi được hay chờ quá lâu.</param>
        void Send(Func<ITrialsHandler, string> send, Action failed = null)
        {
            ITrialsHandler h = Hud.TrialsHandler;
            if (h == null)
            {
                HudToast(Offline);
                failed?.Invoke();
                return;
            }
            string error = send(h);
            if (!string.IsNullOrEmpty(error))
            {
                HudToast(error);
                failed?.Invoke();
            }
            else if (h.Waiting)
                UiTimedWait.Show(Host.HudRoot, () => Hud.TrialsHandler == null || !Hud.TrialsHandler.Waiting, () =>
                {
                    HudToast(TimedWaitSpec.TimeoutText);
                    failed?.Invoke();
                });
        }
    }

    /// <summary>Phần này chưa nhận chạm cho tới giây đã định.</summary>
    sealed class TouchLater : MonoBehaviour
    {
        CanvasGroup _group;
        float _at;

        public static void Set(RectTransform root, float at)
        {
            if (GameClock.UnscaledTime >= at) return;
            TouchLater t = root.gameObject.AddComponent<TouchLater>();
            (t._group, t._at) = (root.gameObject.AddComponent<CanvasGroup>(), at);
            t._group.blocksRaycasts = false;
        }

        void Update()
        {
            if (GameClock.UnscaledTime < _at) return;
            _group.blocksRaycasts = true;
            enabled = false;
        }
    }
}
