using System.Collections.Generic;
using Games.Core.Boss;
using Games.Core.Net;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Bảng Bạch Hổ của server đổ vào cửa sổ (chữ như hộp "Kết quả Bạch Hổ" game gốc, docs/app/events/17-bach-ho.md).</summary>
    public partial class NetVectorTests
    {
        [Test]
        public void Bach_ho_board_fills_the_window_like_the_original()
        {
            var s = new BachHoState();
            BossBoard open = BossMessages.Board(V("s2c BossBoard", Opcodes.S2C.BossBoard).Bytes);
            HudBachHo.Apply(s, open, pickTier: true);
            Assert.AreEqual("Đang diễn ra - HP 75%", s.Status);
            Assert.AreEqual("Phiên 23/11/2026 20:33", s.Session, "giờ Việt Nam");
            Assert.AreEqual("", s.Killer);
            Assert.AreEqual(1, s.Tier, "mở cửa sổ: về bậc của mình");
            Assert.AreEqual("Cấp 51 - 100   Ngưỡng 12.000   2 người", s.TierInfo[1]);
            Assert.AreEqual("Cấp 151+   Ngưỡng 30.000   0 người", s.TierInfo[3]);
            Assert.AreEqual(2, s.Tiers[1].Count);
            Assert.AreEqual((CharName, 68, 15_261L), (s.Tiers[1][0].Name, s.Tiers[1][0].Level, s.Tiers[1][0].Damage));
            Assert.AreEqual(("Bạn: Bậc 2, hạng 1", "15.261"), (s.Mine, s.MineValue));

            s.Tier = 3;
            BossBoard killed = BossMessages.Board(V("s2c BossBoard(killed)", Opcodes.S2C.BossBoard).Bytes);
            HudBachHo.Apply(s, killed, pickTier: false);
            Assert.AreEqual("Boss đã bị tiêu diệt", s.Status);
            Assert.AreEqual("Kết liễu: Hà (Bậc 2)  9.800", s.Killer);
            Assert.AreEqual(3, s.Tier, "Làm mới giữ bậc đang xem");
            Assert.AreEqual(("Bạn chưa đánh phiên này", ""), (s.Mine, s.MineValue));

            killed.State = BossState.Escaped;
            killed.Hp = 540_000;
            killed.MyTier = 2;
            killed.MyRank = 0;
            killed.MyReached = false;
            HudBachHo.Apply(s, killed, pickTier: false);
            Assert.AreEqual("Boss đã tẩu thoát - HP 10%", s.Status);
            Assert.AreEqual("Bạn: Bậc 2 (chưa đạt ngưỡng)", s.Mine);

            HudBachHo.Apply(s, BossMessages.Board(V("s2c BossBoard(none)", Opcodes.S2C.BossBoard).Bytes), pickTier: true);
            Assert.AreEqual(("Chưa có phiên nào", ""), (s.Status, s.Session));
            Assert.AreEqual(0, s.Tiers[1].Count, "bậc server không gửi: trống");
        }

        /// <summary>Lịch sử Bạch Hổ (khác game gốc, chủ game chọn 08/12): một trang và bảng phiên cũ đổ vào HudState.BachHoHistory.</summary>
        [Test]
        public void Bach_ho_history_fills_the_list_and_the_past_board()
        {
            var h = new BachHoHistoryState();
            HudBachHo.LoadingHistory(h, 1);
            Assert.AreEqual("Đang tải...", h.Status);

            HudBachHo.ApplyHistory(h, BossMessages.History(V("s2c BossHistory", Opcodes.S2C.BossHistory).Bytes));
            Assert.AreEqual(("Đã kết thúc 41 phiên", 1, 3), (h.Status, h.Page, h.Pages));
            Assert.AreEqual(2, h.Sessions.Count);
            BachHoHistoryState.Entry killed = h.Sessions[0], escaped = h.Sessions[1];
            Assert.AreEqual((42ul, "23/11/2026 20:33", "Bị tiêu diệt", "Hà", "5 người", true),
                (killed.Id, killed.Time, killed.Result, killed.Killer, killed.Players, killed.Killed));
            Assert.AreEqual(("Tẩu thoát", "", "0 người", false), (escaped.Result, escaped.Killer, escaped.Players, escaped.Killed));

            HudBachHo.LoadingHistory(h, 2);
            Assert.AreEqual(("Đã kết thúc 41 phiên", 2, 2), (h.Status, h.Page, h.Sessions.Count), "trang sau: giữ dòng cũ tới khi trang mới về");
            HudBachHo.HistoryRefused(h, "Không có boss 7");
            Assert.AreEqual(("Không có boss 7", 2), (h.Status, h.Sessions.Count), "server từ chối: lời của Notice, giữ dòng cũ");

            HudBachHo.ApplyHistory(h, BossMessages.History(V("s2c BossHistory(empty)", Opcodes.S2C.BossHistory).Bytes));
            Assert.AreEqual(("Chưa có phiên nào", 0, 0), (h.Status, h.Pages, h.Sessions.Count));

            HudBachHo.LoadingSession(h, 42);
            Assert.AreEqual((42ul, "Đang tải..."), (h.SessionId, h.Board.Status));
            HudBachHo.SessionRefused(h, "Không tìm thấy phiên boss 42");
            Assert.AreEqual((42ul, "Không tìm thấy phiên boss 42"), (h.SessionId, h.Board.Status), "server từ chối: hết \"Đang tải...\"");
            HudBachHo.SessionRefused(h, "");
            Assert.AreEqual("Không tải được, thử lại sau", h.Board.Status, "Notice rỗng: lời chung");
            HudBachHo.ApplySession(h, BossMessages.Session(V("s2c BossSession", Opcodes.S2C.BossSession).Bytes));
            Assert.AreEqual(("Boss đã bị tiêu diệt", "Phiên 23/11/2026 20:33", "Kết liễu: Hà (Bậc 2)  9.800"), (h.Board.Status, h.Board.Session, h.Board.Killer));
            Assert.AreEqual((1, "Bạn: Bậc 2, hạng 2 (chưa đạt ngưỡng)", "9.800"), (h.Board.Tier, h.Board.Mine, h.Board.MineValue), "về bậc của mình");

            HudBachHo.ApplySession(h, BossMessages.Session(V("s2c BossSession(escaped)", Opcodes.S2C.BossSession).Bytes));
            Assert.AreEqual((41ul, "Boss đã tẩu thoát - HP 100%", "", "Bạn chưa đánh phiên này"), (h.SessionId, h.Board.Status, h.Board.Killer, h.Board.Mine));
        }

        sealed class FakeBachHo : IHudBachHo
        {
            public readonly List<string> Calls = new List<string>();
            public bool Refresh(bool opening) { Calls.Add("refresh " + opening); return true; }
            public bool History(int page) { Calls.Add("history " + page); return true; }
            public bool Session(ulong id) { Calls.Add("session " + id); return true; }
        }

        /// <summary>Bảng → Lịch sử → một phiên → Quay lại → Quay lại; nút trang hỏi trang kề, trang cuối thì nút sau không hỏi.</summary>
        [Test]
        public void Bach_ho_window_walks_from_the_board_to_the_history_and_back()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                var fake = new FakeBachHo();
                hud.BachHoHandler = fake;
                Transform W() => hud.Windows.CurrentRoot; // tên "Title", "Status" cũng có ngoài cửa sổ
                Assert.IsTrue(hud.Open("bachho"));
                string title = Games.Core.Text.L.T("bachho.window.title"), historyTitle = Games.Core.Text.L.T("bachho.history.title");
                Assert.AreEqual(title, FindNode(W(), "Title").GetComponent<Text>().text);
                Assert.IsNotNull(FindNode(W(), "Làm mới"));

                Press(W(), "Lịch sử");
                CollectionAssert.AreEqual(new[] { "refresh True", "history 1" }, fake.Calls);
                Assert.AreEqual(historyTitle, FindNode(W(), "Title").GetComponent<Text>().text);
                Assert.IsNull(FindNode(W(), "Làm mới"), "Lịch sử không có Làm mới");

                BachHoHistoryState h = hud.State.BachHoHistory;
                HudBachHo.ApplyHistory(h, BossMessages.History(V("s2c BossHistory", Opcodes.S2C.BossHistory).Bytes));
                hud.BachHoHistoryUpdated();
                Assert.AreEqual("Đã kết thúc 41 phiên", FindNode(W(), "Status").GetComponent<Text>().text);
                Assert.AreEqual("Trang 1/3", FindNode(W(), "Page").GetComponent<Text>().text);
                Assert.AreEqual("23/11/2026 20:33", FindNode(FindNode(W(), "Session 0"), "Time").GetComponent<Text>().text);
                Assert.IsNotNull(FindNode(W(), "Session 1"));

                Press(W(), "<");
                Assert.AreEqual(2, fake.Calls.Count, "trang 1: nút trước không hỏi");
                Press(W(), ">");
                Assert.AreEqual("history 2", fake.Calls[2]);

                hud.BachHoUpdated();
                Assert.IsNotNull(FindNode(W(), "Session 0"), "bảng đang diễn ra về không vẽ đè Lịch sử");

                Press(W(), "Session 0");
                Assert.AreEqual("session 42", fake.Calls[3]);
                HudBachHo.ApplySession(h, BossMessages.Session(V("s2c BossSession", Opcodes.S2C.BossSession).Bytes));
                hud.BachHoHistoryUpdated();
                Assert.AreEqual(historyTitle, FindNode(W(), "Title").GetComponent<Text>().text);
                Assert.AreEqual("Phiên 23/11/2026 20:33", FindNode(W(), "Session").GetComponent<Text>().text);
                Assert.AreEqual("Kiếm Khách", FindNode(FindNode(W(), "Row 0"), "Name").GetComponent<Text>().text, "bậc của mình (2)");
                Assert.IsNull(FindNode(W(), "Lịch sử"));

                Press(W(), "Quay lại");
                Assert.IsNotNull(FindNode(W(), "Session 0"), "về danh sách, không hỏi lại");
                Assert.AreEqual(4, fake.Calls.Count);
                Press(W(), "Quay lại");
                Assert.AreEqual(title, FindNode(W(), "Title").GetComponent<Text>().text);
                Assert.IsNotNull(FindNode(W(), "Lịch sử"));
                Assert.AreEqual(4, fake.Calls.Count, "về bảng đang diễn ra: vẽ bảng đang có");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        static void Press(Transform root, string name)
        {
            Transform t = FindNode(root, name);
            Assert.IsNotNull(t, "không thấy " + name);
            t.GetComponent<Button>().onClick.Invoke();
        }

        static Transform FindNode(Transform t, string name)
        {
            if (t == null) return null;
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (FindNode(c, name) is Transform hit) return hit;
            return null;
        }
    }
}
