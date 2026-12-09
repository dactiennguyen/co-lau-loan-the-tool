using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Lucky;
using Games.Dev;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Lật hình may mắn phía Unity: nguồn giả Offline, số của cửa sổ theo binary 1.1.2 (captures/evidence-luckyflip-0212).</summary>
    public class LuckyWindowTests
    {
        [Test]
        public void Offline_mock_spends_flips_and_pays_the_picked_cell()
        {
            var s = new HudState { Welfare = { LuckyFlips = 3 }, Money = { XuLock = 0 } };
            MockLuckyFlip.Seed(7);
            LuckyOutcome one = MockLuckyFlip.Flip(s, LuckyMessages.Single, 4, out string error);
            Assert.IsNotNull(one, error);
            Assert.AreEqual((4, LuckyBoard.Cells, 1), (one.Cell, one.Board.Length, one.Rewards.Length));
            Assert.AreEqual(one.Board[4].ItemId, one.Rewards[0].ItemId, "quà là thẻ của ô đã chọn");
            Assert.AreEqual(LuckyBoard.ReceivedText(one.Rewards), one.Text);
            int bonus = one.Rewards[0].ItemId == LuckyBoard.Ticket ? one.Rewards[0].Quantity : 0;
            Assert.AreEqual(2 + bonus, s.Welfare.LuckyFlips, "một lượt");

            s.Welfare.LuckyFlips = 9;
            Assert.IsNull(MockLuckyFlip.Flip(s, LuckyMessages.Batch, 0, out error));
            Assert.AreEqual("Cần ít nhất 10 Vé may mắn để lật x10", error);
            Assert.AreEqual(9, s.Welfare.LuckyFlips, "từ chối không mất lượt");
            s.Welfare.LuckyFlips = 0;
            Assert.IsNull(MockLuckyFlip.Flip(s, LuckyMessages.Single, 0, out error));
            Assert.AreEqual("Bạn không có Vé may mắn", error);

            s.Welfare.LuckyFlips = 10;
            MockLuckyFlip.Seed(7);
            LuckyOutcome ten = MockLuckyFlip.Flip(s, LuckyMessages.Batch, 8, out error);
            Assert.AreEqual(10, ten.Rewards.Length);
            Assert.AreEqual(ten.Board[8].ItemId, ten.Rewards[9].ItemId, "lưới của lượt cuối");
            Assert.IsTrue(ten.Rewards.All(r => r.Quantity >= 1 && r.Locked));
            MockLuckyFlip.Seed(7);
            s.Welfare.LuckyFlips = 10;
            LuckyOutcome again = MockLuckyFlip.Flip(s, LuckyMessages.Batch, 8, out error);
            Assert.AreEqual(ten.Text, again.Text, "cùng hạt cùng kết quả (mock UI)");
        }

        [Test]
        public void Offline_mock_counts_flips_into_the_milestones()
        {
            var s = new HudState { Welfare = { LuckyFlips = 30 } };
            MockLuckyFlip.Seed(7);
            LuckyOutcome before = MockLuckyFlip.Flip(s, LuckyMessages.Single, 0, out string error);
            Assert.IsNotNull(before, error);
            Assert.IsFalse(s.Lucky.Event.Shown, "chưa mở cửa sổ: không có đợt, không đếm");
            Assert.IsFalse(before.Text.Contains("\n"));

            MockLuckyFlip.OpenEvent(s);
            Assert.AreEqual((LuckyEventState.Running, 0, 3), (s.Lucky.Event.State, s.Lucky.Event.Flips, s.Lucky.Event.Milestones.Count));
            MockLuckyFlip.OpenEvent(s);
            Assert.AreEqual(0, s.Lucky.Event.Flips, "mở lại không đặt lại đợt đang có");
            s.Lucky.SetEvent(MockLuckyFlip.Event(0, long.MaxValue, 15, new bool[3]));
            s.Welfare.LuckyFlips = 30;
            LuckyOutcome ten = MockLuckyFlip.Flip(s, LuckyMessages.Batch, 0, out error);
            Assert.IsNotNull(ten, error);
            Assert.AreEqual(25, s.Lucky.Event.Flips);
            CollectionAssert.AreEqual(new[] { true, false, false }, s.Lucky.Event.Milestones.Select(m => m.Sent).ToArray());
            StringAssert.EndsWith("\n" + LuckyBoard.MailedLine(20), ten.Text, "vượt mốc 20: dòng thư như server");
            LuckyOutcome one = MockLuckyFlip.Flip(s, LuckyMessages.Single, 0, out error);
            Assert.IsFalse(one.Text.Contains(LuckyBoard.MailedLine(20)), "mốc đã gửi không gửi lại");
        }

        [Test]
        public void Milestones_fit_the_lower_half_of_the_detail_panel()
        {
            Rect info = HudEventsSpec.Info, bar = HudEventsSpec.EventBar, status = HudEventsSpec.Status;
            float edge = HudEventsSpec.ChestEdge;
            Assert.LessOrEqual(status.yMax, HudEventsSpec.BodyBottom, "dòng cuối trong khung");
            Assert.IsTrue(status.x >= info.x + edge && status.xMax <= info.xMax - edge, "dòng cuối trong mép khung");
            Assert.LessOrEqual(HudEventsSpec.PillY + HudEventsSpec.PillH, status.y, "pill trên dòng cuối");
            Assert.GreaterOrEqual(HudEventsSpec.PillY, bar.center.y + HudEventsSpec.TickH / 2, "pill dưới vạch mốc");
            Assert.GreaterOrEqual(bar.x, info.x + edge, "thanh trong mép trái");
            Assert.Greater(bar.width, (info.width - 2 * edge) * 0.85f, "thanh gần hết bề rộng khung");
            foreach (int n in new[] { 1, 2, 3, 5, 6, 7, 10, 20 })
            {
                float top = HudEventsSpec.EventTop(n);
                Assert.LessOrEqual(HudEventsSpec.InfoDescShort(n).yMax, top, $"{n} mốc: mô tả thẻ ở trên cụm mốc");
                Assert.LessOrEqual(HudEventsSpec.GiftNames(10, n).yMax, top + 1e-3, $"{n} mốc: tên quà ở trên cụm mốc");
                Assert.Greater(HudEventsSpec.GiftNames(10, n).height, 24, $"{n} mốc: đủ hai dòng tên quà khi hai hàng ô");
                for (int i = 0; i < n; i++)
                {
                    (float cx, float slot) = HudEventsSpec.ChestAt(i, n);
                    // Tâm rương ở điểm (i + 1) / n của thanh: thanh đầy tới đúng tâm rương khi vừa đạt mốc.
                    Assert.AreEqual(bar.x + bar.width * (i + 1) / n, cx, 1e-3, $"{n} rương: rương {i} khớp thanh");
                    foreach (bool picked in new[] { false, true })
                    {
                        Rect r = HudEventsSpec.ChestRect(i, n, picked), g = picked ? HudEventsSpec.PickRect(r) : r;
                        Assert.AreEqual(cx, r.center.x, 1e-3);
                        Assert.LessOrEqual(r.width, slot, $"{n} rương: rương {i} trong chỗ của nó");
                        Assert.GreaterOrEqual(g.x, info.x + edge, $"{n} rương: rương {i} (cả viền) trong mép trái khung");
                        Assert.LessOrEqual(g.xMax, info.xMax - edge + 1e-3, $"{n} rương: rương {i} (cả viền) trong mép phải khung");
                        Assert.Greater(g.y, top, "rương dưới đỉnh cụm mốc");
                        Assert.Greater(r.yMax, bar.y, "rương ngồi trên thanh (đáy lấn xuống thanh)");
                    }
                }
            }
            Assert.GreaterOrEqual(HudEventsSpec.ChestRect(0, 3, false).width, 30, "ít mốc thì rương to");
            Assert.Less(HudEventsSpec.EventTop(3), HudEventsSpec.EventTop(20), "nhiều mốc thì rương nhỏ, phần trên rộng ra");
            Assert.AreEqual(bar.xMax, HudEventsSpec.ChestAt(0, 1).center, 1e-3, "rương cuối ở chỗ thanh đầy hết");
        }

        /// <summary>
        /// Phần mốc dựng thật trong cửa sổ, kể cả mốc dày (20 mốc), mốc sát nhau (1, 2, 3…), số lượt lớn (1.000.000) và 10 món tên dài
        /// mỗi mốc (khung hiện quà mốc kế khi chưa chọn ô): rương, vạch, pill, chữ tiến độ, dòng giờ, ô quà, tên quà đều trong khung chi
        /// tiết (cách viền <see cref="HudEventsSpec.ChestEdge"/>), rương không chồng nhau, pill không chồng nhau và không chồng rương,
        /// tên quà vừa chỗ của nó và ở trên rương.
        /// </summary>
        [Test]
        public void Milestone_parts_stay_inside_the_panel_and_never_overlap()
        {
            var cases = new (int[] needs, int flips, int chest, int items)[]
            {
                (new[] { 1_000_000 }, 999_999, -1, 10),
                (new[] { 20, 50, 100 }, 23, 1, 10),
                (new[] { 20, 50, 100 }, 23, 1, 2),
                (new[] { 20, 50, 100 }, 120, -1, 2),
                (Enumerable.Range(1, 10).Select(i => i * 10).ToArray(), 55, 9, 10),
                (Enumerable.Range(1, 20).ToArray(), 7, 19, 10),
                (Enumerable.Range(1, 20).Select(i => i * 50_000).ToArray(), 123_456, 0, 10),
                (Enumerable.Range(1, 20).Select(i => 999_980 + i).ToArray(), 999_990, -1, 3),
            };
            WithEventsWindow((hud, window) =>
            {
                LuckyBoard board = hud.State.Lucky;
                foreach ((int[] needs, int flips, int chest, int items) in cases)
                {
                    string at = $"{needs.Length} mốc tới {needs[needs.Length - 1]}, lật {flips}, {items} món";
                    board.Reset();
                    board.SetEvent(LongNamedEvent(needs, flips, items));
                    if (chest >= 0) board.SelectChest(chest);
                    hud.RefreshLucky();
                    RectTransform w = window();
                    RectTransform[] live = w.GetComponentsInChildren<RectTransform>(false);
                    var content = (RectTransform)live.First(t => t.name == "EventStatus").parent;
                    Rect Box(RectTransform t) => StageBox(content, t);
                    List<Rect> Named(string prefix) => live.Where(t => t.parent == content && t.name.StartsWith(prefix)).Select(Box).ToList();
                    RectTransform block = live.First(t => t.name == "GiftBlock");
                    List<Rect> gift = live.Where(t => t.parent == block).Select(Box).ToList();
                    Rect info = HudEventsSpec.Info;
                    float edge = HudEventsSpec.ChestEdge, eps = 0.05f, top = HudEventsSpec.EventTop(needs.Length);
                    List<Rect> chests = live.Where(t => t.parent == content && t.name.StartsWith("Chest ") && !t.name.StartsWith("Chest Hit")).Select(Box).ToList();
                    List<Rect> pills = Named("Pill ");
                    List<RectTransform> rimmed = live.Where(t => t.parent == content && t.GetComponent<Outline>() != null).ToList();
                    List<Rect> rim = rimmed.Select(t => HudEventsSpec.PickRect(Box(t))).ToList();
                    Rect status = Named("EventStatus")[0], bar = Named("EventBar")[0];
                    Assert.AreEqual(needs.Length, chests.Count, at);
                    Assert.GreaterOrEqual(pills.Count, 1, at);
                    Assert.AreEqual(chest >= 0 ? 1 : 0, rim.Count, $"{at}: viền chỉ ở rương đang chọn");
                    if (chest >= 0)
                    {
                        Assert.AreEqual("Chest " + chest, rimmed[0].name, $"{at}: viền ở rương đang chọn");
                        Assert.AreEqual(1, rimmed[0].GetComponent<Image>().color.a, 1e-3, $"{at}: rương đang chọn đặc, viền không lộ qua thân");
                    }
                    Assert.IsFalse(live.Any(t => t.name == "ChestGlow"), $"{at}: không có vầng sáng vuông sau rương");
                    IEnumerable<Rect> parts = chests.Concat(pills).Concat(rim).Concat(Named("Tick ")).Concat(Named("EventBar")).Append(status)
                        .Concat(gift);
                    foreach (Rect r in parts)
                    {
                        Assert.GreaterOrEqual(r.xMin, info.xMin + edge - eps, $"{at}: {r} lố mép trái khung");
                        Assert.LessOrEqual(r.xMax, info.xMax - edge + eps, $"{at}: {r} lố mép phải khung");
                        Assert.GreaterOrEqual(r.yMin, info.yMin - eps, $"{at}: {r} lố mép trên khung");
                        Assert.LessOrEqual(r.yMax, info.yMax + eps, $"{at}: {r} lố mép dưới khung");
                    }
                    bool Overlap(Rect p, Rect q) => p.xMin < q.xMax - eps && q.xMin < p.xMax - eps && p.yMin < q.yMax - eps && q.yMin < p.yMax - eps;
                    for (int i = 0; i < chests.Count; i++)
                        for (int j = i + 1; j < chests.Count; j++)
                            Assert.IsFalse(Overlap(chests[i], chests[j]), $"{at}: rương {i} chồng rương {j}");
                    for (int i = 0; i < pills.Count; i++)
                    {
                        for (int j = i + 1; j < pills.Count; j++)
                            Assert.IsFalse(Overlap(pills[i], pills[j]), $"{at}: pill chồng pill");
                        foreach (Rect c in chests.Concat(rim)) Assert.IsFalse(Overlap(pills[i], c), $"{at}: pill chồng rương");
                        Assert.IsFalse(Overlap(pills[i], status), $"{at}: pill chồng dòng cuối");
                    }
                    foreach (Rect c in chests.Concat(rim)) Assert.IsFalse(Overlap(status, c), $"{at}: dòng cuối chồng rương");
                    Assert.IsFalse(Overlap(status, bar), $"{at}: dòng cuối chồng thanh");
                    Text statusText = live.Select(t => t.GetComponent<Text>()).Last(t => t != null && t.name == "EventStatus");
                    Assert.LessOrEqual(statusText.preferredWidth / HudStageSpec.Scale, status.width + 0.5f, $"{at}: dòng cuối vừa ô ({statusText.text})");
                    Assert.LessOrEqual(statusText.preferredHeight / HudStageSpec.Scale, status.height + 0.5f, $"{at}: dòng cuối vừa ô ({statusText.text})");
                    StringAssert.Contains("Kết thúc", statusText.text, at);
                    if (chest >= 0)
                        Assert.IsTrue(live.Any(t => t.name == "Pill " + chest), $"{at}: rương đang chọn có pill");

                    // Khối quà (mốc kế hay rương đang chọn): ô quà, tên quà vừa chỗ, cả khối ở trên cụm mốc.
                    Text names = live.Select(t => t.GetComponent<Text>()).Last(t => t != null && t.name == "GiftNames");
                    Rect nameBox = Box(names.rectTransform), title = Box(live.First(t => t.name == "GiftTitle"));
                    Assert.LessOrEqual(names.preferredHeight / HudStageSpec.Scale, nameBox.height + 0.5f, $"{at}: tên quà vừa chỗ");
                    StringAssert.StartsWith("Xu khóa x20.000", names.text, at);
                    foreach (Rect g in gift)
                    {
                        Assert.LessOrEqual(g.yMax, top + eps, $"{at}: khối quà ở trên cụm mốc");
                        foreach (Rect c in chests.Concat(rim)) Assert.IsFalse(Overlap(g, c), $"{at}: khối quà chồng rương");
                    }
                    Assert.AreEqual(items, live.Count(t => t.parent == block && t.name.StartsWith("Gift ")), at);
                    float above = title.yMin - info.yMin, below = top - nameBox.yMax;
                    if (items <= HudEventsSpec.GiftPerRow)
                        Assert.AreEqual(above, below, 2.5f, $"{at}: ít món thì khối quà nằm giữa (trên {above}, dưới {below})");
                }
            });
        }

        /// <summary>Khung của <paramref name="t"/> theo đơn vị sân khấu, gốc ở góc trên trái của <paramref name="content"/>, trục y xuống.</summary>
        static Rect StageBox(RectTransform content, RectTransform t)
        {
            var corners = new Vector3[4];
            t.GetWorldCorners(corners);
            Vector2 a = content.InverseTransformPoint(corners[0]), b = content.InverseTransformPoint(corners[2]);
            Rect c = content.rect;
            float k = HudStageSpec.Scale;
            return Rect.MinMaxRect((a.x - c.xMin) / k, (c.yMax - b.y) / k, (b.x - c.xMin) / k, (c.yMax - a.y) / k);
        }

        /// <summary>Đợt đang chạy với các mốc <paramref name="needs"/> (mốc đã đủ lượt là đã gửi), mỗi mốc <paramref name="count"/> món
        /// tên dài.</summary>
        static LuckyBoard.MilestoneEvent LongNamedEvent(int[] needs, int flips, int count = 10)
        {
            var items = new List<LuckyBoard.Card> { new LuckyBoard.Card(41, "Xu khóa", 20000, false) };
            for (int k = 1; k < count; k++)
                items.Add(new LuckyBoard.Card(415, "Đá Cường Hoá Thượng Phẩm cấp " + k, 1000 + k, true));
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), day = 86_400_000L;
            var list = needs.Select((need, i) => new LuckyBoard.Milestone(i + 1, need, flips >= need, items)).ToList();
            return new LuckyBoard.MilestoneEvent(LuckyEventState.Running, now - day, now + 6 * day, flips, list);
        }

        /// <summary>WorldHud thật dưới một Canvas, cửa sổ Sự kiện đang mở; <c>window()</c> trả gốc cửa sổ mới nhất (vẽ lại tạo gốc mới).</summary>
        static void WithEventsWindow(Action<WorldHud, Func<RectTransform>> body)
        {
            var canvas = new GameObject("Canvas", typeof(Canvas));
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // vẽ lại bằng Object.Destroy báo lỗi trong EditMode
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                hud.Windows.Events();
                body(hud, () => root.GetComponentsInChildren<RectTransform>(true).Last(t => t.name == "Events"));
            }
            finally
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void Result_text_keeps_one_line_and_milestones_go_to_the_detail_panel()
        {
            var board = new LuckyBoard();
            board.Result(true, 0, null, null, "Bạn nhận được: Xu khóa x1\n" + LuckyBoard.MailedLine(20) + "\n\n" + LuckyBoard.MailedLine(50));
            Assert.AreEqual("Bạn nhận được: Xu khóa x1", board.Text);
            CollectionAssert.AreEqual(new[] { LuckyBoard.MailedLine(20), LuckyBoard.MailedLine(50) }, board.MilestoneLines.ToArray());
            board.Result(true, 0, null, null, "Bạn nhận được: Xu khóa x1");
            Assert.AreEqual(0, board.MilestoneLines.Count, "lần lật sau không còn dòng mốc cũ");
            board.Result(true, 0, null, null, "a\n" + LuckyBoard.MailedLine(20));
            board.Reset();
            Assert.AreEqual((0, ""), (board.MilestoneLines.Count, board.Text));
        }

        /// <summary>
        /// Trường hợp cao nhất của cửa sổ: có đợt, sau Lật x10 (hai hàng quà), chữ "Bạn nhận được" hai dòng, hai dòng mốc. Mọi phần của
        /// cửa sổ (khung, bảng tên, nút đóng, bốn góc, chữ, nút) nằm trong canvas 600 đơn vị (sân khấu 500 × <see cref="HudStageSpec.Scale"/>).
        /// </summary>
        [Test]
        public void Worst_case_window_fits_inside_the_canvas()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas));
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // vẽ lại bằng Object.Destroy báo lỗi trong EditMode
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                hud.Windows.Events();
                LuckyBoard board = hud.State.Lucky;
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), day = 86_400_000L;
                board.SetEvent(MockLuckyFlip.Event(now - day, now + 6 * day, 25, new[] { true, true, false }));
                Assert.DoesNotThrow(() => LuckyBoard.VnTime(long.MaxValue));
                Assert.DoesNotThrow(() => LuckyBoard.VnTime(long.MinValue));
                var cards = Enumerable.Range(0, LuckyBoard.Cells).Select(i => new LuckyBoard.Card(415, "Đá cấp 5", 2, true)).ToArray();
                var rewards = Enumerable.Range(0, 10).Select(i => new LuckyBoard.Card(41, "Xu khóa", 1796, true)).ToArray();
                const string received = "Bạn nhận được: Xu khóa x9.152, Đá cấp 5 x4, Vé may mắn x1, Hoàn Linh Dược x3, Búa Sửa Chữa x2";
                board.Result(true, 4, cards, rewards, received + "\n" + LuckyBoard.MailedLine(20) + "\n" + LuckyBoard.MailedLine(50));
                hud.RefreshLucky();

                RectTransform window = root.GetComponentsInChildren<RectTransform>(true).Last(t => t.name == "Events");
                Text result = window.GetComponentsInChildren<Text>(true).Last(t => t.name == "Result");
                Assert.AreEqual(received, result.text, "chữ kết quả chỉ còn phần Bạn nhận được");
                Assert.Greater(result.rectTransform.sizeDelta.y, HudEventsSpec.Flips.height * HudStageSpec.Scale * 1.5f, "chữ kết quả thật sự hai dòng");
                Text reached = window.GetComponentsInChildren<Text>(true).Last(t => t.name == "Reached");
                StringAssert.Contains(LuckyBoard.MailedLine(50), reached.text, "dòng mốc trong khung chi tiết");

                float halfH = HudStageSpec.CanvasHeight / 2, halfW = HudStageSpec.Width * HudStageSpec.Scale / 2;
                Vector2 center = window.rect.center;
                var corners = new Vector3[4];
                foreach (RectTransform t in window.GetComponentsInChildren<RectTransform>(true))
                {
                    if (t == window) continue;
                    t.GetWorldCorners(corners);
                    foreach (Vector3 c in corners)
                    {
                        Vector2 p = (Vector2)window.InverseTransformPoint(c) - center;
                        Assert.LessOrEqual(Mathf.Abs(p.y), halfH + 0.5f, $"{t.name} ra ngoài canvas theo chiều dọc ({p.y})");
                        Assert.LessOrEqual(Mathf.Abs(p.x), halfW + 0.5f, $"{t.name} ra ngoài canvas theo chiều ngang ({p.x})");
                    }
                }
            }
            finally
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void Window_numbers_follow_the_binary()
        {
            Assert.AreEqual(HudListSpec.SlotEmpty, HudEventsSpec.Cell, "sqfs: slot_empty rồi icon");
            Assert.AreEqual((48f, 50f, 5, 2), (HudEventsSpec.RewardCell, HudEventsSpec.RewardStep, HudEventsSpec.RewardPerRow, HudEventsSpec.RewardRows),
                "sqej: ô 48 cách 50, 5 món mỗi hàng, 2 hàng");
            Assert.AreEqual((8f, 4f, 48f), (HudEventsSpec.RewardPad, HudEventsSpec.RewardRowPad, HudEventsSpec.RewardRowH), "sqcp.f: padTop 8, hàng 48 padTop 4");
            Assert.AreEqual((6f, 455f, 0x165526u), (HudEventsSpec.ResultPad, HudEventsSpec.ResultW, HudEventsSpec.ResultInk), "sqcp.o");
            Assert.AreEqual(HudEventsSpec.Cards.y + HudEventsSpec.Cards.height, HudEventsSpec.BodyBottom);
            Assert.AreEqual(0, LuckyFocus.Offset(4));
            Assert.AreEqual(-HudEventsSpec.FocusBounce, LuckyFocus.Offset(5), "nảy 3 mỗi 5 nhịp như sqbv");
            Assert.AreEqual(0, LuckyFocus.Offset(10));
        }
    }
}
