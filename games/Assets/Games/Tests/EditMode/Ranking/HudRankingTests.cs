using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using Games.Core.Ranking;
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
                CollectionAssert.AreEqual(new[] { "open 0" }, fake.Calls);
                Assert.AreEqual(L("common.text.loading"), Find(root.transform, "Empty").GetComponent<Text>().text);
                Assert.IsNull(Find(Find(root.transform, "Mine"), "None"), "chờ server: dòng của mình để trống");

                Receive(router, Masters());
                HudRanking.Apply(hud.State.Ranking, r);
                hud.RankingUpdated();
                Assert.IsFalse(Find(root.transform, "Empty").gameObject.activeSelf);
                Assert.IsNotNull(Find(root.transform, "Row 1"));
                Assert.AreEqual("1094", Find(Find(root.transform, "Mine"), "Rank").GetComponent<Text>().text);

                Find(root.transform, hud.State.Ranking.Tabs[3].Name).GetComponent<Button>().onClick.Invoke();
                CollectionAssert.AreEqual(new[] { "open 0", "tab 3" }, fake.Calls);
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
