using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using Games.Core.Ranking;
using Games.Core.Social;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>
    /// Bảng xếp hạng Online (bước 6): <see cref="HudRanking.Apply"/> đổ bảng của <see cref="RemoteRanking"/> vào <see cref="HudState"/>,
    /// cửa sổ BXH gửi qua <see cref="IHudRanking"/> và vẽ lại khi số tới.
    /// </summary>
    public class HudRankingTests
    {
        sealed class FakeRanking : IHudRanking
        {
            public readonly List<string> Calls = new List<string>();
            public void Opened(int tab) => Calls.Add("open " + tab);
            public void TabPicked(int tab) => Calls.Add("tab " + tab);
            public void Opening(bool arena) => Calls.Add("opening " + arena);
        }

        static RemoteRanking Remote(out PacketRouter router)
        {
            router = new PacketRouter();
            return new RemoteRanking(router, (op, data) => true);
        }

        static void Receive(PacketRouter router, RankingBoard b) => router.Dispatch(new Frame(Opcodes.S2C.RankingList, RankingMessages.List(b)));

        static RankingBoard Masters() => new RankingBoard
        {
            Tab = 0,
            Rows =
            {
                new RankingRow { Rank = 1, Id = 1001, Name = "Kiếm Khách", Value = 121, ReachedAt = 1795440780000 },
                new RankingRow { Rank = 2, Id = 1002, Name = "Hà", Value = 120, ReachedAt = 1795440790000 },
            },
            MyRank = 1094, MyValue = 4, MyReachedAt = 1795000000000,
        };

        [Test]
        public void Server_boards_replace_the_sample_and_unloaded_tabs_wait()
        {
            var s = new HudState();
            s.Ranking.Lists.Add(new RankingState.RankList { Rows = { new RankingState.RankRow { Rank = 1, Name = "NguoiChoiA" } } });
            RemoteRanking r = Remote(out PacketRouter router);

            HudRanking.Apply(s.Ranking, r);
            Assert.AreEqual(7, s.Ranking.Tabs.Count, "chưa có RankingTabs: giữ tab của client");
            Assert.AreEqual(7, s.Ranking.Lists.Count);
            Assert.IsTrue(s.Ranking.Lists.All(l => l.Loading && l.Rows.Count == 0), "không còn bảng mẫu");

            router.Dispatch(new Frame(Opcodes.S2C.RankingTabs, RankingMessages.Tabs(new[]
            {
                new RankingTab { Id = 0, Name = "Cao thủ", Column = "Cấp độ" }, new RankingTab { Id = 3, Name = "Cường hoá", Column = "Tổng cấp" },
            })));
            Receive(router, Masters());
            Receive(router, new RankingBoard { Tab = 3 });
            HudRanking.Apply(s.Ranking, r);
            Assert.AreEqual(new[] { (0, "Cao thủ", "Cấp độ"), (3, "Cường hoá", "Tổng cấp") },
                s.Ranking.Tabs.Select(t => (t.Id, t.Name, t.Column)).ToArray());
            RankingState.RankList top = s.Ranking.Lists[0];
            Assert.IsFalse(top.Loading);
            Assert.AreEqual((1, 1001L, "Kiếm Khách", 121, 1795440780000L),
                (top.Rows[0].Rank, top.Rows[0].Id, top.Rows[0].Name, top.Rows[0].Value, top.Rows[0].ReachedAt));
            Assert.AreEqual((1094, 4, 1795000000000L), (top.MyRank, top.MyValue, top.MyReachedAt));
            Assert.AreEqual((-1, false), (s.Ranking.Lists[1].MyRank, s.Ranking.Lists[1].Loading), "hạng 0 của server: chưa có tên");
        }

        [Test]
        public void Window_asks_the_server_and_redraws_when_the_board_arrives()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt, vẽ lại bằng Object.Destroy trong EditMode
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                var fake = new FakeRanking();
                hud.RankingHandler = fake;
                RemoteRanking r = Remote(out PacketRouter router);
                HudRanking.Apply(hud.State.Ranking, r);

                Assert.IsTrue(hud.Open("ranking"));
                CollectionAssert.AreEqual(new[] { "opening False", "open 0" }, fake.Calls, "nút cúp: BXH chung rồi RankingOpen");
                Assert.AreEqual(L("common.text.loading"), Find(root.transform, "Empty").GetComponent<Text>().text);
                Assert.IsNull(Find(Find(root.transform, "Mine"), "None"), "chờ server: dòng của mình để trống");

                Receive(router, Masters());
                HudRanking.Apply(hud.State.Ranking, r);
                hud.RankingUpdated();
                Assert.IsFalse(Find(root.transform, "Empty").gameObject.activeSelf);
                Assert.IsNotNull(Find(root.transform, "Row 1"));
                Assert.AreEqual("1094", Find(Find(root.transform, "Mine"), "Rank").GetComponent<Text>().text);

                Find(root.transform, hud.State.Ranking.Tabs[3].Name).GetComponent<Button>().onClick.Invoke();
                CollectionAssert.AreEqual(new[] { "opening False", "open 0", "tab 3" }, fake.Calls);
                Assert.AreEqual(3, hud.State.Ranking.TabIndex);
                Assert.IsNull(Find(root.transform, "Row 0"), "tab chưa tải: không còn dòng của tab trước");

                Receive(router, new RankingBoard { Tab = 3 });
                HudRanking.Apply(hud.State.Ranking, r);
                hud.RankingUpdated();
                Assert.AreEqual(L("ranking.window.empty"), Find(root.transform, "Empty").GetComponent<Text>().text);
                Assert.IsNotNull(Find(Find(root.transform, "Mine"), "None"), "Bạn chưa có tên trong bảng");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void Row_menu_opens_only_for_other_players_on_player_tabs()
        {
            Assert.IsTrue(RankingMenu.Opens(0, 1001, "Kiếm Khách", "Hà"));
            Assert.IsFalse(RankingMenu.Opens(0, 1002, "Hà", "Hà"), "dòng của mình");
            Assert.IsFalse(RankingMenu.Opens(RankingMenu.LordsTab, 1001, "Kiếm Khách", "Hà"), "Sứ quân");
            Assert.IsFalse(RankingMenu.Opens(RankingMenu.ProvincesTab, 1001, "Kiếm Khách", "Hà"), "12 châu");
            Assert.IsFalse(RankingMenu.Opens(0, 0, "Kiếm Khách", "Hà"), "dòng không có mã");
            Assert.IsTrue(RankingMenu.Opens(3, 1001, "Kiếm Khách", null), "chưa có nhân vật");
            CollectionAssert.AreEqual(new[] { PlayerAction.ViewInfo, PlayerAction.AddFriend }, RankingMenu.Items);
            Assert.AreEqual((121, 121, 0), (RankingMenu.LevelOf(0, 121), RankingMenu.LevelOf(6, 121), RankingMenu.LevelOf(3, 121)));
        }

        /// <summary>Số đo trên máy 05/12 (docs/app/hud-windows.md#chạm-dòng-bxh): cột tên giữa 500, đáy khung danh sách 430.</summary>
        [Test]
        public void Row_menu_sits_under_the_row_or_flips_above_at_the_list_bottom()
        {
            PlayerMenuPopup.Placement under = PlayerMenuPopup.ForRow(500, 160, 200, 430, 2);
            Assert.AreEqual((400f, 212.8f, true), (under.At.x, under.At.y, under.Up));
            PlayerMenuPopup.Placement row3 = PlayerMenuPopup.ForRow(500, 248, 288, 430, 2);
            Assert.AreEqual((300.8f, true), (row3.At.y, row3.Up), "đáy nền 426,8 ≤ 430");
            PlayerMenuPopup.Placement row4 = PlayerMenuPopup.ForRow(500, 292, 332, 430, 2);
            Assert.AreEqual((400f, false), (row4.At.x, row4.Up));
            Assert.AreEqual(153.2f, row4.At.y, 1e-3f, "đáy nền = đỉnh dòng − 12,8");
            Rect nub = PlayerMenuPopup.NubBelowRect(row4.At, 126);
            Assert.AreEqual((482f, 153.2f + 126 + 12.8f - 21), (nub.x, nub.y));
        }

        sealed class FakeSocial : ISocialHandler
        {
            public readonly List<string> Calls = new List<string>();
            public string RequestInfo(long id, InfoFrom from) { Calls.Add("info " + id + " " + from); return ""; }
            public string Block(long id, string name) => "";
            public string Unblock(long id) => "";
            public string Report(long id, string name, ReportReason reason) => "";
            public void ReportTimedOut() { }
        }

        sealed class FakeFriends : IFriendHandler
        {
            public readonly List<string> Calls = new List<string>();
            public void Opened() { }
            public string Add(long id) { Calls.Add("add " + id); return ""; }
            public string Remove(long id) => "";
            public string Whisper(long id, string text) => "";
        }

        [Test]
        public void Tapping_a_row_offers_info_from_the_ranking_and_closing_it_returns_to_the_ranking()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                hud.Show(new Games.Core.Common.CharacterRecord { name = "Hà", level = 120 }, null);
                var social = new FakeSocial();
                var friends = new FakeFriends();
                hud.SocialHandler = social;
                hud.FriendHandler = friends;
                hud.RankingHandler = new FakeRanking();
                RemoteRanking r = Remote(out PacketRouter router);
                Receive(router, Masters());
                HudRanking.Apply(hud.State.Ranking, r);
                Assert.IsTrue(hud.Open("ranking"));
                RankingWindow w = hud.Windows.RankingView;

                Assert.IsNull(Find(root.transform, "Row 1").GetComponent<Button>(), "dòng của mình không chạm được");
                Find(root.transform, "Row 0").GetComponent<Button>().onClick.Invoke();
                Assert.IsNotNull(w.RowMenu);
                CollectionAssert.AreEqual(new[] { PlayerAction.ViewInfo, PlayerAction.AddFriend }, w.RowMenu.Items);

                w.RowMenu.Press(PlayerAction.AddFriend);
                CollectionAssert.AreEqual(new[] { "add 1001" }, friends.Calls);
                Assert.IsNull(w.RowMenu);
                Assert.AreEqual("Ranking", hud.Windows.Current, "Kết bạn: BXH vẫn mở");

                Find(root.transform, "Row 0").GetComponent<Button>().onClick.Invoke();
                w.RowMenu.Press(PlayerAction.ViewInfo);
                CollectionAssert.AreEqual(new[] { "info 1001 Ranking" }, social.Calls);
                Assert.AreEqual(PlayerInfoWindow.Name, hud.Windows.Current);

                Transform close = Find(Find(root.transform, PlayerInfoWindow.Name), "Close");
                close.GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual("Ranking", hud.Windows.Current, "đóng Thông tin mở từ BXH: về BXH");

                hud.RunPlayerAction(PlayerAction.ViewInfo, new PlayerMenuTarget { Id = 1002, Name = "Hà" });
                Find(Find(root.transform, PlayerInfoWindow.Name), "Close").GetComponent<Button>().onClick.Invoke();
                Assert.IsNull(hud.Windows.Current, "mở từ bản đồ: chỉ đóng");

                Assert.IsTrue(hud.Open("ranking"));
                Find(root.transform, hud.State.Ranking.Tabs[1].Name).GetComponent<Button>().onClick.Invoke();
                hud.State.Ranking.Lists[1] = new RankingState.RankList { Rows = { new RankingState.RankRow { Rank = 1, Id = 7, Name = "Sứ quân A", Value = 9 } } };
                hud.RankingUpdated();
                Assert.IsNull(Find(root.transform, "Row 0").GetComponent<Button>(), "tab Sứ quân: không popup");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        static string L(string key) => Games.Core.Text.L.T(key);

        static Transform Find(Transform t, string name)
        {
            if (t == null) return null;
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform hit) return hit;
            return null;
        }
    }
}
