using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudEventsSpec;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class EventsWindow : HudWindowBase
    {
        public EventsWindow(HudWindows host) : base(host) { }

        /// <summary>Nút Sự kiện: cửa sổ "Lật hình may mắn" (<c>com.g.e.sqcp</c>). Mở cửa sổ thì đặt lại như <c>sqcp.show</c> → <c>d()</c>.</summary>
        public void Open()
        {
            LuckyBoard board = Hud.State.Lucky;
            if (!board.Waiting) board.Reset();
            // Thưởng mốc: Online xin LuckyMilestones (cửa sổ vẽ lại khi gói về), Offline lấy đợt giả.
            if (Hud.LuckyOpened != null) Hud.LuckyOpened();
            else if (Hud.LuckyHandler == null) Hud.Mocks?.LuckyEvent?.Invoke(Hud.State);
            Build();
        }

        /// <summary>Vẽ lại cửa sổ Sự kiện đang mở theo <see cref="HudState.Lucky"/> (không đặt lại).</summary>
        public void Refresh()
        {
            if (Current == "Events") Build();
        }

        /// <summary>Số lượt còn lại: Online là số Vé may mắn trong túi (<c>sqin.a(39)</c>), Offline là số của nguồn giả.</summary>
        int LuckyTickets() => Hud.LuckyHandler != null ? LuckyBoard.Tickets(Hud.State.Items.Bag) : Hud.State.Welfare.LuckyFlips;

        void Build()
        {
            HudState s = Hud.State;
            LuckyBoard board = s.Lucky;
            RectTransform f = Dialog("Events", L.T("events.lucky.title"), Spec.Box, Spec.Grow);
            Panel(f, "Cards", Spec.Cards);
            Panel(f, "Info", Spec.Info);
            LuckyInfo(f, board);
            if (board.Event.Shown) Milestones(f, board);
            for (int r = 0; r < Spec.Rows; r++)
                for (int c = 0; c < Spec.Columns; c++)
                {
                    int cell = r * Spec.Columns + c;
                    float x = Spec.CardX + Spec.CardStepX * c, y = Spec.CardY + Spec.CardStepY * r;
                    Graphic hit = LuckyCell(f, $"Card {r}{c}", board.Cards[cell], x, y);
                    UiKit.Click(hit, () =>
                    {
                        board.Select(cell);
                        Refresh();
                    });
                }
            if (board.Selected >= 0)
            {
                int sr = board.Selected / Spec.Columns, sc = board.Selected % Spec.Columns;
                LuckyFocus.Make(f).At(new Rect(Spec.CardX + Spec.CardStepX * sc, Spec.CardY + Spec.CardStepY * sr, Spec.CardSize, Spec.CardSize));
            }

            // Phần dưới hàng trên theo thứ tự của sqcp.b(): hai hàng quà, chữ kết quả, số lượt, hàng nút; cửa sổ lớn thêm ở giữa màn.
            float y0 = Spec.BodyBottom, extra = 0;
            int rows = Math.Min(Spec.RewardRows, (board.Rewards.Count + Spec.RewardPerRow - 1) / Spec.RewardPerRow);
            if (rows > 0)
            {
                extra += Spec.RewardPad;
                for (int row = 0; row < rows; row++)
                {
                    extra += Spec.RewardRowPad;
                    int from = row * Spec.RewardPerRow, n = Math.Min(Spec.RewardPerRow, board.Rewards.Count - from);
                    float x0 = (Spec.Box.width - (n * Spec.RewardStep - (Spec.RewardStep - Spec.RewardCell))) / 2;
                    for (int i = 0; i < n; i++)
                    {
                        LuckyBoard.Card it = board.Rewards[from + i];
                        ItemDef d = Items.Get(it.ItemId);
                        ItemCell(f, $"Reward {from + i}", d?.icon ?? -1, it.Name, it.Quantity, d?.Stackable ?? true, it.Locked,
                            x0 + Spec.RewardStep * i, y0 + extra, Spec.RewardCell);
                    }
                    extra += Spec.RewardRowH;
                }
            }
            if (board.Text.Length > 0)
            {
                extra += Spec.ResultPad;
                float rx = (Spec.Box.width - Spec.ResultW) / 2;
                Text result = UiKit.Txt(f, "Result", board.Text, TextStyle.Body(Spec.ResultSize, UiColor.Of(Spec.ResultInk), TextAnchor.UpperCenter).Wrapped(),
                    rx, y0 + extra, Spec.ResultW, Spec.Flips.height);
                float h = Math.Max(Spec.Flips.height, result.preferredHeight / HudStageSpec.Scale);
                UiKit.Put(result.rectTransform, rx, y0 + extra, Spec.ResultW, h);
                extra += h;
            }
            Rect flips = Spec.Flips, choose = Spec.Choose, flip10 = Spec.Flip10;
            flips.y += extra;
            choose.y += extra;
            flip10.y += extra;
            UiKit.Txt(f, "Flips", LuckyBoard.FlipsLabel + LuckyTickets(), TextStyle.Body(Spec.TextSize, Color.black, TextAnchor.MiddleCenter), flips);
            Btn(f, board.ChooseLabel, true, choose, () => LuckyPress(LuckyMessages.Single));
            Btn(f, LuckyBoard.Flip10, true, flip10, () => LuckyPress(LuckyMessages.Batch));
            GrowDialog(f, Host.DialogCorners, extra);

            LuckyView view = f.gameObject.AddComponent<LuckyView>();
            (view.board, view.tickets, view.rebuild) = (board, LuckyTickets, Refresh);
            view.Sync();
        }

        /// <summary>Ô của lưới: chưa lật là thẻ úp (ảnh đo trên máy), có món là <c>slot_empty</c> 48 rồi icon (<c>sqfs</c>). Trả
        /// vùng chạm.</summary>
        Graphic LuckyCell(RectTransform f, string name, LuckyBoard.Card card, float x, float y)
        {
            if (card.Empty)
            {
                Image back = Card(f, name, HudCommonSpec.RowCard, x, y, Spec.CardSize, Spec.CardSize);
                back.color = UiColor.Of(HudColorSpec.LuckyCard);
                UiKit.Img(back.transform, "Mark", Spec.Mark, Spec.MarkRect);
                return back;
            }
            RectTransform node = UiKit.Node(f, name, x, y, Spec.CardSize, Spec.CardSize);
            ItemDef d = Items.Get(card.ItemId);
            ItemCell(node, "Item", d?.icon ?? -1, card.Name, card.Quantity, d?.Stackable ?? true, card.Locked, 0, 0, Spec.CardSize);
            Image hit = UiKit.Image("Hit", node, new Color(0, 0, 0, 0));
            UiKit.Stretch(hit.rectTransform);
            return hit;
        }

        /// <summary>Khung chi tiết (<c>sqcn</c>): ô đang chọn có món thì tên và mô tả, không thì lời nhắc. Có đợt thưởng mốc thì chỉ
        /// dùng nửa trên; rương đang chọn thay thẻ của ô bằng quà của mốc, và khi ô chưa có món thì quà của mốc kế thay lời nhắc
        /// (<see cref="LuckyBoard.ShownMilestone"/>).</summary>
        void LuckyInfo(RectTransform f, LuckyBoard board)
        {
            bool events = board.Event.Shown;
            LuckyBoard.Milestone gift = board.ShownMilestone;
            if (gift != null)
            {
                MilestoneGift(f, gift, board.Event.Milestones.Count);
                return;
            }
            // Dòng mốc vừa gửi thư (chữ xanh, ngay trên phần mốc); mô tả thẻ co lại tới đỉnh các dòng đó.
            float top = events ? ReachedLines(f, board) : float.MaxValue;
            LuckyBoard.Card card = board.Selected >= 0 ? board.Cards[board.Selected] : LuckyBoard.Card.None;
            if (card.Empty)
            {
                UiKit.Txt(f, "Text", L.T("shop.window.placeholder"), TextStyle.Body(Spec.TextSize, Color.black, TextAnchor.MiddleCenter).Wrapped(), Spec.Text);
                return;
            }
            ItemDef d = Items.Get(card.ItemId);
            string name = (d != null && d.name.Length > 0 ? d.name : card.Name) + (card.Quantity > 1 ? " x" + LuckyBoard.Amount(card.Quantity) : "");
            UiKit.Txt(f, "Name", name, TextStyle.Heading(Spec.TextSize, Color.black, TextAnchor.MiddleCenter).Wrapped(), Spec.InfoName);
            Rect desc = events ? Above(Spec.InfoDescShort(board.Event.Milestones.Count), top) : Spec.InfoDesc;
            if (desc.height > 0)
                UiKit.Txt(f, "Text", d?.description ?? "", TextStyle.Body(Spec.TextSize, Color.black, TextAnchor.UpperCenter).Wrapped(), desc);
        }

        /// <summary>Phần của <paramref name="r"/> nằm trên <paramref name="top"/> (chiều cao 0 khi không còn gì).</summary>
        static Rect Above(Rect r, float top) => new Rect(r.x, r.y, r.width, Mathf.Clamp(top - r.y, 0, r.height));

        /// <summary>Các dòng "Đạt mốc N lượt: …" của lần lật vừa rồi, đáy ở đỉnh phần mốc, cao theo chữ (tối đa tới đáy tên thẻ).
        /// Trả đỉnh của khối chữ (đáy khi không có dòng nào).</summary>
        static float ReachedLines(RectTransform f, LuckyBoard board)
        {
            float bottom = Spec.EventTop(board.Event.Milestones.Count) - 2;
            if (board.MilestoneLines.Count == 0) return bottom;
            float most = bottom - Spec.InfoName.yMax;
            Text t = UiKit.Txt(f, "Reached", string.Join("\n", board.MilestoneLines),
                TextStyle.Body(Spec.ReachedSize, UiColor.Of(Spec.ReachedInk), TextAnchor.LowerCenter).Wrapped(), Spec.ReachedX, bottom - most, Spec.ReachedW, most);
            float h = Mathf.Min(most, t.preferredHeight / HudStageSpec.Scale);
            UiKit.Put(t.rectTransform, Spec.ReachedX, bottom - h, Spec.ReachedW, h);
            return bottom - h;
        }

        /// <summary>Quà của một mốc: đầu khung ("Quà mốc 20 lượt", số mốc màu nhấn; đã gửi thì thêm "đã gửi vào Hòm thư"), các ô món
        /// giữa khung (chạm ô: bảng chi tiết món), rồi tên các món ngay dưới ô. Cả khối nằm giữa theo chiều dọc phần trên cụm mốc
        /// (<paramref name="n"/> mốc).</summary>
        void MilestoneGift(RectTransform f, LuckyBoard.Milestone m, int n)
        {
            RectTransform block = UiKit.Node(f, "GiftBlock", 0, 0, Spec.Box.width, Spec.EventTop(n));
            string need = $"<color=#{Spec.AccentHex}>{LuckyBoard.Amount(m.Need)}</color>";
            UiKit.Txt(block, "GiftTitle", LuckyBoard.GiftTitle(m, need), TextStyle.Heading(Spec.EventTextSize, Color.black, TextAnchor.MiddleCenter), Spec.GiftTitle);
            int total = Math.Min(m.Items.Count, Spec.GiftPerRow * 2);
            (float cell, float step, float rowStep, int rows) = Spec.GiftGrid(total);
            for (int k = 0; k < total; k++)
            {
                int row = k / Spec.GiftPerRow, inRow = Math.Min(Spec.GiftPerRow, total - row * Spec.GiftPerRow), col = k % Spec.GiftPerRow;
                float x0 = Spec.GiftLeft + (Spec.GiftWidth - (inRow * step - (step - cell))) / 2;
                LuckyBoard.Card it = m.Items[k];
                ItemDef d = Items.Get(it.ItemId);
                RectTransform node = UiKit.Node(block, "Gift " + k, x0 + step * col, Spec.GiftY + rowStep * row, cell, cell);
                ItemCell(node, "Item", d?.icon ?? -1, it.Name, it.Quantity, d?.Stackable ?? true, it.Locked, 0, 0, cell);
                Image hit = UiKit.Image("Hit", node, new Color(0, 0, 0, 0));
                UiKit.Stretch(hit.rectTransform);
                var shown = new ItemStack { ItemId = it.ItemId, Quantity = it.Quantity, Locked = it.Locked };
                UiKit.Click(hit, () => Host.ItemInfo(shown, -1, -1)).transition = Selectable.Transition.None;
            }
            float bottom = GiftNames(block, m.Items, total, n);
            if (bottom <= 0) bottom = Spec.GiftY + (rows > 0 ? (rows - 1) * rowStep + cell : 0);
            // Lề trên (từ đỉnh khung) bằng lề dưới (tới đỉnh cụm mốc).
            float margin = (Spec.EventTop(n) - Spec.Info.y - (bottom - Spec.GiftTitle.y)) / 2;
            block.anchoredPosition -= new Vector2(0, Mathf.Max(0, Spec.Info.y + margin - Spec.GiftTitle.y) * HudStageSpec.Scale);
        }

        /// <summary>Tên các món dưới hàng ô, trong <see cref="HudEventsSpec.GiftNames"/>: chữ nhỏ dần tới cỡ tối thiểu, vẫn không vừa
        /// thì bớt món ở cuối và thêm "…"; ô chữ thu lại vừa chữ. Trả đáy của chữ (0 khi không có).</summary>
        static float GiftNames(RectTransform parent, IReadOnlyList<LuckyBoard.Card> items, int total, int n)
        {
            Rect r = Spec.GiftNames(total, n);
            if (total == 0 || r.height <= 0) return 0;
            // Đo ở ô hẹp hơn (FitWidth), vẽ ở ô đủ rộng: canvas thật chia dòng không nhiều hơn lúc đo.
            Text t = UiKit.Txt(parent, "GiftNames", "", TextStyle.Body(Spec.GiftNamesSize, UiColor.Of(Spec.GiftNamesInk), TextAnchor.UpperCenter).Wrapped(),
                r.x + r.width * (1 - Spec.FitWidth) / 2, r.y, r.width * Spec.FitWidth, r.height);
            t.verticalOverflow = VerticalWrapMode.Truncate;
            bool fits = false;
            float h = r.height;
            for (int keep = total; keep >= 1 && !fits; keep--)
            {
                string text = LuckyBoard.ItemList(items.Take(keep)) + (keep < items.Count ? ", …" : "");
                for (float size = Spec.GiftNamesSize; size >= Spec.GiftNamesMinSize && !fits; size--)
                {
                    t.text = text;
                    t.fontSize = Mathf.RoundToInt(size * HudStageSpec.Scale);
                    h = t.preferredHeight / HudStageSpec.Scale;
                    fits = h + Spec.FitRoomH <= r.height;
                }
            }
            h = Mathf.Min(h + Spec.FitRoomH, r.height);
            UiKit.Put(t.rectTransform, r.x, r.y, r.width, h);
            return r.y + h;
        }

        /// <summary>
        /// Cụm mốc ở phần dưới khung chi tiết, từ trên xuống: hàng rương ngồi trên thanh ở đúng điểm mốc (đã đạt: mở, sáng, không dấu
        /// tích; chưa đạt: đóng, xám; đang chọn: lớn hơn, viền vàng), thanh tiến độ dài (ảnh thanh Điểm danh) có vạch mỗi mốc,
        /// hàng pill số mốc (không chồng nhau), rồi dòng "Đã lật 23/50 lượt · Kết thúc …". Chạm rương: khung hiện quà.
        /// </summary>
        void Milestones(RectTransform f, LuckyBoard board)
        {
            LuckyBoard.MilestoneEvent e = board.Event;
            Rect bar = Spec.EventBar;
            Bar(f, "EventBar", Spec.BarTrack, bar);
            float fill = bar.width * Mathf.Clamp01(e.Progress());
            if (fill > 0)
                Bar(f, "EventBar Fill", Spec.BarFill, new Rect(bar.x, bar.y, Mathf.Min(bar.width, Mathf.Max(fill, bar.height)), bar.height));
            int n = e.Milestones.Count;
            for (int i = 0; i < n; i++)
            {
                (float cx, _) = Spec.ChestAt(i, n);
                UiKit.Img(f, "Tick " + i, Spec.Tick, cx - Spec.TickW / 2, bar.center.y - Spec.TickH / 2, Spec.TickW, Spec.TickH);
            }
            for (int i = 0; i < n; i++)
            {
                LuckyBoard.Milestone m = e.Milestones[i];
                (float cx, float slot) = Spec.ChestAt(i, n);
                bool reached = e.Reached(m), picked = board.Chest == i;
                Rect r = Spec.ChestRect(i, n, picked);
                Image chest = UiKit.Img(f, "Chest " + i, reached ? Spec.ChestOpen : Spec.Chest, r);
                if (!reached && chest.sprite != null) chest.color = picked ? Spec.ChestDimPicked : Spec.ChestDim;
                if (picked && chest.sprite != null)
                {
                    Outline rim = chest.gameObject.AddComponent<Outline>();
                    rim.effectColor = UiKit.FromArgb(Spec.PickRimInk);
                    rim.effectDistance = new Vector2(Spec.PickRim, -Spec.PickRim) * HudStageSpec.Scale;
                }
                // Vùng chạm: cả chỗ của rương, từ đỉnh rương lớn nhất tới đáy pill.
                Rect big = Spec.ChestRect(i, n, true);
                float hw = Math.Min(slot, Spec.ChestHitW);
                RectTransform hitNode = UiKit.Node(f, "Chest Hit " + i, cx - hw / 2, big.y, hw, Spec.PillY + Spec.PillH - big.y);
                Image hit = UiKit.Image("Hit", hitNode, new Color(0, 0, 0, 0));
                UiKit.Stretch(hit.rectTransform);
                int index = i;
                UiKit.Click(hit, () =>
                {
                    board.SelectChest(index);
                    Refresh();
                }).transition = Selectable.Transition.None;
            }
            Pills(f, board);
            StatusText(f, board);
        }

        /// <summary>Ảnh thanh 9 mảnh ngang: cắt hai đầu tròn (nửa chiều cao ảnh) rồi thu theo chiều cao <paramref name="r"/>, nên
        /// đầu thanh giữ tỉ lệ của ảnh.</summary>
        static void Bar(RectTransform f, string name, string key, Rect r)
        {
            float natural = UiArt.Hud != null ? UiArt.Hud.Size(key).y : 0;
            if (natural <= 0) natural = r.height;
            Image img = UiKit.Nine(f, name, key, new Vector4(natural / 2, natural / 2, 0, 0), r);
            img.pixelsPerUnitMultiplier *= natural / r.height;
        }

        /// <summary>"Đã lật 23/50 lượt · Kết thúc: …" (số lượt màu nhấn) ở đáy khung, chữ nhỏ dần cho vừa một dòng; không vừa thì hai
        /// dòng.</summary>
        static void StatusText(RectTransform f, LuckyBoard board)
        {
            Rect r = Spec.Status;
            string count = $"<color=#{Spec.AccentHex}>{board.FlipCount}</color>";
            Text t = UiKit.Txt(f, "EventStatus", board.StatusLine(false, count), TextStyle.Body(Spec.StatusSize, UiColor.Of(Spec.StatusInk), TextAnchor.MiddleCenter), r);
            foreach (bool wrap in new[] { false, true })
                for (float size = Spec.StatusSize; size >= Spec.StatusMinSize; size--)
                {
                    t.text = board.StatusLine(wrap, count);
                    t.fontSize = Mathf.RoundToInt(size * HudStageSpec.Scale);
                    if (t.preferredWidth / HudStageSpec.Scale <= r.width * Spec.FitWidth && t.preferredHeight / HudStageSpec.Scale <= r.height - Spec.FitSlackH) return;
                }
        }

        /// <summary>Pill số lượt dưới thanh, theo thứ tự ưu tiên (rương đang chọn, mốc kế, mốc cuối, rồi từ trái sang); pill chồng lên
        /// pill đã đặt thì ẩn.</summary>
        static void Pills(RectTransform f, LuckyBoard board)
        {
            LuckyBoard.MilestoneEvent e = board.Event;
            int n = e.Milestones.Count, next = -1;
            for (int i = 0; i < n && next < 0; i++)
                if (!e.Reached(e.Milestones[i])) next = i;
            var order = new List<int>();
            foreach (int i in new[] { board.Chest, next, n - 1 })
                if (i >= 0 && i < n && !order.Contains(i)) order.Add(i);
            for (int i = 0; i < n; i++)
                if (!order.Contains(i)) order.Add(i);
            var placed = new List<Rect>();
            foreach (int i in order)
            {
                LuckyBoard.Milestone m = e.Milestones[i];
                (float cx, _) = Spec.ChestAt(i, n);
                Image pill = UiKit.Nine(f, "Pill " + i, Spec.Pill, Spec.PillSlice, 0, Spec.PillY, Spec.PillMinW, Spec.PillH);
                Text t = UiKit.Txt(pill.transform, "Need", LuckyBoard.Amount(m.Need),
                    TextStyle.Heading(Spec.PillSize, UiColor.Of(board.Chest == i ? Spec.PillInkPicked : e.Reached(m) ? Spec.PillInk : Spec.PillInkDim), TextAnchor.MiddleCenter), 0, 0, Spec.PillMinW, Spec.PillH);
                t.raycastTarget = false; // chạm pill là chạm rương
                float w = Mathf.Max(Spec.PillMinW, t.preferredWidth / HudStageSpec.Scale + 2 * Spec.PillPad);
                Rect r = Spec.PillRect(cx, w);
                bool clash = false;
                foreach (Rect p in placed)
                    if (r.xMin < p.xMax + Spec.PillGap && p.xMin < r.xMax + Spec.PillGap) clash = true;
                if (clash)
                {
                    pill.gameObject.SetActive(false);
                    continue;
                }
                placed.Add(r);
                UiKit.Put(pill.rectTransform, r.x, r.y, r.width, r.height);
                UiKit.Put(t.rectTransform, 0, 0, r.width, r.height);
            }
        }

        /// <summary>Chọn (<c>sqcp.h</c>) / Lật x10 (<c>sqcp.i</c>).</summary>
        void LuckyPress(int mode)
        {
            HudState s = Hud.State;
            LuckyBoard board = s.Lucky;
            LuckyOutcome offline = null;
            Func<int, int, string> send = Hud.LuckyHandler;
            WorldHud.OfflineLuckyFlip flip = Hud.Mocks?.Lucky;
            if (send == null && flip != null)
                send = (m, c) =>
                {
                    offline = flip(s, m, c, out string error);
                    return offline != null ? "" : string.IsNullOrEmpty(error) ? LuckyBoard.NotConnected : error;
                };
            string say = board.Press(mode, send);
            if (offline != null) board.Result(true, offline.Cell, offline.Board, offline.Rewards, offline.Text);
            else if (board.Waiting) UiWait.Show(Host.HudRoot); // màn chờ com.f.sqa.q().z(), tắt khi có trả lời
            HudToast(say);
            Refresh();
        }

        /// <summary>Cửa sổ lớn thêm <paramref name="extra"/> theo chiều dọc, giữ tâm (bảng fill-parent canh giữa re-pack,
        /// <c>sqcp</c> 0x2a5c070): khung, nội dung, hai góc dưới. Cao tới mức bảng tên lố mép trên màn thì dời cả khung xuống
        /// (không quá mép dưới).</summary>
        static void GrowDialog(RectTransform content, FrameCorners corners, float extra)
        {
            if (extra <= 0) return;
            float top = Spec.Box.y - Spec.Grow.y - extra / 2 + HudFrameSpec.Dialog.PlateTop;
            float bottom = Spec.Box.yMax + Spec.Grow.w + extra / 2;
            float down = Mathf.Clamp(-top, 0, Mathf.Max(0, HudStageSpec.Height - bottom));
            float k = extra * HudStageSpec.Scale;
            var frame = (RectTransform)content.parent;
            frame.sizeDelta += new Vector2(0, k);
            frame.anchoredPosition += new Vector2(0, k / 2 - down * HudStageSpec.Scale);
            content.sizeDelta += new Vector2(0, k);
            corners.BottomLeft.rectTransform.anchoredPosition -= new Vector2(0, k);
            corners.BottomRight.rectTransform.anchoredPosition -= new Vector2(0, k);
        }
    }

    /// <summary>Cửa sổ Sự kiện đang mở: vẽ lại khi <see cref="LuckyBoard"/> đổi (kết quả, đặt lại) hay số vé đổi; tắt màn chờ khi
    /// server trả lời.</summary>
    sealed class LuckyView : MonoBehaviour
    {
        public LuckyBoard board;
        public Func<int> tickets;
        public Action rebuild;
        int _version = -1, _tickets = -1;
        bool _waiting;

        public void Sync()
        {
            if (board == null) return;
            _version = board.Version;
            _tickets = tickets != null ? tickets() : 0;
            _waiting = board.Waiting;
        }

        void Update()
        {
            if (board == null) return;
            if (_waiting && !board.Waiting) UiWait.Hide();
            int t = tickets != null ? tickets() : 0;
            if (board.Version != _version || t != _tickets)
            {
                Sync();
                rebuild?.Invoke();
            }
            _waiting = board.Waiting;
        }
    }

    /// <summary>Dấu chọn ô <c>com.g.t.sqbv</c> trên ô 48 của lưới: 4 góc <c>slot-focus</c>, nảy vào trong mỗi 5 nhịp.</summary>
    sealed class LuckyFocus : MonoBehaviour
    {
        readonly Image[] _corners = new Image[4];
        Rect _box;

        public static LuckyFocus Make(Transform parent, string name = "Focus")
        {
            RectTransform root = UiKit.Node(parent, name, 0, 0, Spec.CardSize, Spec.CardSize);
            LuckyFocus f = root.gameObject.AddComponent<LuckyFocus>();
            Vector2 size = BattleArt.Load() != null ? BattleArt.Load().Size(Spec.Focus) : Vector2.zero;
            float src = Spec.FocusSrc * size.x / Spec.FocusImage;
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? 0 : size.x - src, sy = i < 2 ? 0 : size.y - src;
                f._corners[i] = UiKit.Img(root, "Corner " + i, "", 0, 0, Spec.FocusSize, Spec.FocusSize);
                f._corners[i].sprite = BattleArt.Load() != null ? BattleArt.Load().Region(Spec.Focus, new Rect(sx, sy, src, src)) : null;
                f._corners[i].color = f._corners[i].sprite != null ? Color.white : HudColorSpec.MissingSprite;
                f._corners[i].raycastTarget = false;
            }
            return f;
        }

        public static float Offset(long tick) => (Math.Max(0, tick) / Spec.FocusTicks) % 2 == 1 ? -Spec.FocusBounce : 0;

        public void At(Rect box)
        {
            _box = box;
            transform.SetAsLastSibling();
            Place();
        }

        void Update() => Place();

        void Place()
        {
            float off = Offset(GameTicker.LogicTick);
            float near = off, far = _box.width - (Spec.FocusSize + off);
            UiKit.Put((RectTransform)transform, _box.x, _box.y, _box.width, _box.height);
            for (int i = 0; i < 4; i++)
                UiKit.Put(_corners[i].rectTransform, i % 2 == 0 ? near : far, i < 2 ? near : far, Spec.FocusSize, Spec.FocusSize);
        }
    }
}
