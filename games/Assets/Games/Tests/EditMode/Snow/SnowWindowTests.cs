using System.Collections.Generic;
using System.Linq;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Map;
using Games.Core.Snow;
using Games.Core.Spend;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Cửa sổ Sự kiện Noel (docs/app/hud-windows.md#sự-kiện-noel): gửi đúng lệnh, cập nhật tại chỗ, đóng khi hết sự kiện.</summary>
    public class SnowWindowTests
    {
        const int Scarf = 819, Hat = 818, Red = 817, Flake = 821, Block = 822;

        sealed class Handler : ISnowHandler
        {
            public readonly List<string> Sent = new List<string>();
            public bool Waiting => false;

            string Add(string s)
            {
                Sent.Add(s);
                return "";
            }

            public string Craft(uint item, int quantity) => Add($"craft {item} {quantity}");
            public string Free() => Add("free");
            public string Buy(int quantity) => Add($"buy {quantity}");
            public string Build(int quantity) => Add($"build {quantity}");
            public string Claim(SnowTrack track, uint id) => Add($"claim {track} {id}");
        }

        static SpendMilestone Row(uint id, uint need, int status) => new SpendMilestone(id, need, status, new[] { new LuckyCard(39, "Quà", 5, true) });

        static SnowInfo Sample(SnowState state = SnowState.Running) => new SnowInfo
        {
            State = state, Name = "Sự kiện Noel", EndMs = 1797872400000, CloseMs = 1798131600000,
            Npc = new SnowNpc(900, "Cây Thông Noel", 1, 1056, 704), Token = new SnowToken(Flake, "Hoa Tuyết", 5, false, 1, 2, 12),
            Recipes = new[]
            {
                new SnowRecipe(823, "Hộp Đỏ", 10000, 1, new[] { new LuckyCard(Scarf, "", 1, false), new LuckyCard(Hat, "", 1, false), new LuckyCard(Red, "", 1, false) }),
            },
            SnowItem = Block, SnowName = "Khối Tuyết", Built = 7, BuildTop = 15, Boxes = 120, BoxRows = new[] { Row(1, 50, 2), Row(2, 100, 1), Row(3, 200, 0) },
            BuildRows = new[] { Row(1, 5, 1), Row(2, 15, 0) },
        };

        [Test]
        public void Craft_asks_how_many_and_still_sends_when_something_is_missing([Values] bool portrait) => Run(portrait, "snow-craft", (hud, win, sent) =>
        {
            Assert.AreEqual("Chế được 3", TextOf(win(), "Craftable"));
            Press(Find(Find(win(), "Recipe 0"), L.T("snow.button.craft")));
            Transform box = Find(win(), "QuantityDialog");
            Assert.AreEqual("3", box.GetComponentInChildren<InputField>().text);
            Confirm(box, L.T("snow.button.craft"));
            Assert.AreEqual("craft 823 3", sent.Last());

            hud.State.Items.Bag.RemoveAll(it => it.ItemId == Red);
            hud.ServerUpdated();
            Assert.AreEqual("Chế được 0", TextOf(win(), "Craftable"));
            Press(Find(Find(win(), "Recipe 0"), L.T("snow.button.craft")));
            Assert.AreEqual("craft 823 1", sent.Last(), "server báo thiếu món nào");
        });

        [Test]
        public void Snowflakes_are_free_once_a_day_and_bought_from_one() => Run(true, "snow-craft", (hud, win, sent) =>
        {
            Press(Find(win(), "Nhận 5 bông"));
            Press(Find(Find(win(), "Token"), L.T("snow.button.buy")));
            Transform box = Find(win(), "QuantityDialog");
            Assert.AreEqual("1", box.GetComponentInChildren<InputField>().text, "mua bằng Ken: mở ra chọn sẵn 1 bông");
            Confirm(box, L.T("snow.button.buy"));
            CollectionAssert.AreEqual(new[] { "free", "buy 1" }, sent);

            hud.State.Snow = Sample(SnowState.Cleanup);
            hud.SnowUpdated();
            Assert.IsNull(Find(Find(win(), "Token"), L.T("snow.button.buy")), "hết sự kiện thì không bán");
            Assert.AreEqual(L.T("snow.text.buy_over"), TextOf(Find(win(), "Token"), "Price"));
        });

        [Test]
        public void Gifts_are_claimed_one_by_one_or_all_at_once([Values] bool portrait) => Run(portrait, "snow-boxes", (hud, win, sent) =>
        {
            Press(Find(Find(win(), "Milestone 2"), L.T("snow.button.claim")));
            Press(Find(win(), L.T("snow.button.claim_all")));
            Assert.IsNull(Find(Find(win(), "Milestone 3"), L.T("snow.button.claim")), "mốc chưa đủ không có nút");
            Press(Find(win(), L.T("snow.tab.build")));
            Press(Find(win(), L.T("snow.button.build_one")));
            Press(Find(win(), L.T("snow.button.build_all")));
            Press(Find(Find(win(), "Milestone 1"), L.T("snow.button.claim")));
            CollectionAssert.AreEqual(new[] { "claim Boxes 2", "claim Boxes 0", "build 1", "build 6", "claim Build 1" }, sent);
        });

        [Test]
        public void An_open_quantity_box_is_kept_until_it_closes_and_the_window_closes_with_the_event() => Run(false, "snow-craft", (hud, win, sent) =>
        {
            Press(Find(Find(win(), "Recipe 0"), L.T("snow.button.craft")));
            SnowInfo next = Sample();
            next.Recipes = new SnowRecipe[0];
            hud.State.Snow = next;
            hud.SnowUpdated();
            Assert.IsNotNull(Find(win(), "QuantityDialog"), "đang chọn số lượng thì chưa vẽ lại");
            Object.DestroyImmediate(Find(win(), "QuantityDialog").gameObject);
            hud.RetryWindows();
            Assert.IsNull(Find(win(), "Recipe 0"));

            hud.State.Snow = SnowInfo.Off;
            hud.SnowUpdated();
            Assert.IsNull(win());
            hud.Open("snow-boxes");
            Assert.IsNull(win(), "không có sự kiện thì không mở");
        });

        [Test]
        public void The_npc_stands_only_on_its_own_map_while_the_event_is_shown()
        {
            MapPlace p = WorldScreen.EventNpc(Sample(), 1);
            Assert.AreEqual((MapPlace.Npc, 900u, "Cây Thông Noel", 1056, 704), (p.type, p.id, p.name, p.x, p.y));
            Assert.IsNull(WorldScreen.EventNpc(Sample(), 2));
            Assert.IsNull(WorldScreen.EventNpc(SnowInfo.Off, 1));
            Assert.IsNotNull(WorldScreen.EventNpc(Sample(SnowState.Cleanup), 1));
        }

        static void Run(bool portrait, string open, System.Action<WorldHud, System.Func<Transform>, List<string>> body)
        {
            Vector2Int? old = StageSize.ScreenOverride;
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            try
            {
                StageSize.ScreenOverride = portrait ? new Vector2Int(1080, 2307) : new Vector2Int(2307, 1080);
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var handler = new Handler();
                var hud = new WorldHud((RectTransform)root.transform, null) { SnowHandler = handler };
                HudState s = hud.State;
                (s.Money.XuLock, s.Money.Luong) = (1000000, 50);
                s.Items.Bag = new[] { (Scarf, 4), (Hat, 3), (Red, 2), (Red, 2), (Block, 6) }.Select(p => new ItemStack { ItemId = p.Item1, Quantity = p.Item2 }).ToList();
                s.Snow = Sample();
                Assert.IsTrue(hud.Open(open));
                body(hud, () => Find(root.transform, SnowWindow.Name), handler.Sent);
            }
            finally
            {
                StageSize.ScreenOverride = old;
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        static string TextOf(Transform win, string name) => Find(win, name).GetComponent<Text>().text;

        static Transform Find(Transform t, string name)
        {
            if (t == null) return null;
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
                if (Find(t.GetChild(i), name) is Transform found) return found;
            return null;
        }

        /// <summary>Bấm nút đồng ý của hộp số lượng. EditMode không chạy <c>Destroy</c> nên huỷ hộp ở đây, như lúc chơi nó tự đóng.</summary>
        static void Confirm(Transform box, string label)
        {
            Press(Find(box, "Content").Find(label));
            Object.DestroyImmediate(box.gameObject);
        }

        static void Press(Transform t) => t.GetComponent<Button>().onClick.Invoke();
    }
}
