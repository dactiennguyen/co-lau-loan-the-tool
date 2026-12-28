using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Open;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    /// <summary>Menu loại đồ của hộp chọn loại (game-server/docs/rules/open.md#hộp-chọn-loại-đồ): đúng các loại server gửi, hỏi lại rồi mới gửi.</summary>
    public class ChooseGearWindowTests
    {
        const int Slot = 3, Box = 837, PickBox = 916;
        /// <summary>Ô trang bị của client và mã loại của server.</summary>
        const int WeaponKind = 4, RingKind = 5, ServerRing = 4;

        [TestCase(1)]
        [TestCase(4)]
        [TestCase(6)]
        public void Everything_stays_inside_the_window(int count)
        {
            var inside = new Rect(0, 0, HudChooseGearSpec.W, HudChooseGearSpec.Height(count));
            Assert.LessOrEqual(inside.height, HudStageSpec.Height);
            var parts = new List<Rect> { HudChooseGearSpec.Note };
            for (int i = 0; i < count; i++) parts.Add(HudChooseGearSpec.Card.At(i, count));
            for (int i = 0; i < parts.Count; i++)
            {
                Assert.IsTrue(inside.Contains(parts[i].min) && inside.Contains(parts[i].max), $"{parts[i]} ra ngoài {inside}");
                for (int j = 0; j < i; j++) Assert.IsFalse(parts[i].Overlaps(parts[j]), $"{parts[i]} đè {parts[j]}");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void The_picked_kind_is_sent_after_one_question(bool portrait)
        {
            Run(portrait, rig =>
            {
                rig.Offer(0, 1, 2, 3, 4, 5);
                rig.Hud._windows.ChooseGear(Slot);
                string[] names = Cards(rig.Window).Select(c => Find(c, "Name").GetComponent<Text>().text).ToArray();
                CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 8, 9 }.Select(ItemCatalog.TypeName), names);

                int sent = rig.Sent.Count;
                Press(Find(rig.Window, "Kind " + RingKind));
                Assert.AreEqual(sent, rig.Sent.Count, "còn hỏi lại");
                Press(Find(Find(rig.Root.root, "Ask"), ItemActionSpec.ConfirmYes));
                CollectionAssert.AreEqual(OpenMessages.Choose(Slot, Box, ServerRing), rig.Sent.Single(s => s.op == Opcodes.C2S.OpenChoose).payload);
                Assert.IsNull(rig.Window, "về túi đồ");
            });
        }

        [Test]
        public void Only_the_kinds_in_the_box_are_shown()
        {
            Run(false, rig =>
            {
                rig.Offer(0);
                rig.Hud._windows.ChooseGear(Slot);
                Assert.AreEqual("Kind " + WeaponKind, Cards(rig.Window).Single().name);
            });
        }

        [Test]
        public void A_box_the_server_does_not_list_has_no_menu()
        {
            Run(false, rig =>
            {
                rig.Offer(0, 1);
                rig.Push(Opcodes.S2C.OpenChoosers, OpenMessages.OpenChoosers(new OpenChooserRow[0]));
                Assert.IsEmpty(rig.Hud.State.Items.Choosers, "admin tắt chọn loại");
                rig.Hud._windows.ChooseGear(Slot);
                Assert.IsNull(rig.Window);
            });
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(8)]
        [TestCase(15)]
        public void Every_pick_stays_inside_the_window(int count)
        {
            var inside = new Rect(0, 0, HudPickItemSpec.W, HudPickItemSpec.Height(count));
            Assert.LessOrEqual(inside.height, HudStageSpec.Height, "khung ngang cao 500");
            var parts = new List<Rect> { HudPickItemSpec.Note };
            for (int i = 0; i < count; i++) parts.Add(HudPickItemSpec.Card.At(i, count));
            for (int i = 0; i < parts.Count; i++)
            {
                Assert.IsTrue(inside.Contains(parts[i].min) && inside.Contains(parts[i].max), $"{parts[i]} ra ngoài {inside}");
                for (int j = 0; j < i; j++) Assert.IsFalse(parts[i].Overlaps(parts[j]), $"{parts[i]} đè {parts[j]}");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void The_picked_item_is_sent_after_one_question(bool portrait)
        {
            Run(portrait, rig =>
            {
                rig.OfferPicks(PickBox, 630, 834, 393);
                rig.Hud._windows.PickItem(Slot);
                Transform window = Find(rig.Root, PickItemWindow.Name);
                CollectionAssert.AreEqual(new[] { "Item 630", "Item 834", "Item 393" }, Picks(window).Select(c => c.name));
                Assert.AreEqual(ItemArt.Catalog.Name(834), Find(Find(window, "Item 834"), "Name").GetComponent<Text>().text);

                int sent = rig.Sent.Count;
                Press(Find(window, "Item 834"));
                Assert.AreEqual(sent, rig.Sent.Count, "còn hỏi lại");
                Press(Find(Find(rig.Root.root, "Ask"), ItemActionSpec.ConfirmYes));
                CollectionAssert.AreEqual(OpenMessages.Pick(Slot, PickBox, 834), rig.Sent.Single(s => s.op == Opcodes.C2S.OpenPick).payload);
                Assert.IsNull(Find(rig.Root, PickItemWindow.Name), "về túi đồ");
            });
        }

        [Test]
        public void A_pick_box_shows_days_and_quantities()
        {
            string name(int id) => ItemArt.Catalog.Name(id);
            Assert.AreEqual(name(630), PickItemWindow.Label(new ItemState.PickGift { Item = 630, Min = 1, Max = 1 }));
            Assert.AreEqual(name(799) + " (7 ngày)", PickItemWindow.Label(new ItemState.PickGift { Item = 799, Min = 1, Max = 1, Days = 7 }));
            Assert.AreEqual(name(220) + " ×2–3", PickItemWindow.Label(new ItemState.PickGift { Item = 220, Min = 2, Max = 3 }));
            Assert.AreEqual(name(220) + " ×5", PickItemWindow.Label(new ItemState.PickGift { Item = 220, Min = 5, Max = 5 }));
        }

        [Test]
        public void A_long_name_shrinks_to_stay_inside_its_card()
        {
            Run(false, rig =>
            {
                rig.OfferPicks(PickBox, 630);
                var row = new OpenPickerRow { Box = (uint)PickBox };
                row.Gifts.Add(new OpenPickGift { Item = 630 });
                row.Gifts.Add(new OpenPickGift { Item = 799, Days = 7 });
                rig.Push(Opcodes.S2C.OpenPickers, OpenMessages.OpenPickers(new[] { row }));
                rig.Hud._windows.PickItem(Slot);
                Transform window = Find(rig.Root, PickItemWindow.Name);
                (int used, int size) fit(string card)
                {
                    Text t = Find(Find(window, card), "Name").GetComponent<Text>();
                    Assert.AreEqual(VerticalWrapMode.Truncate, t.verticalOverflow, "không tràn sang ô dưới");
                    var gen = new TextGenerator();
                    gen.Populate(t.text, t.GetGenerationSettings(t.rectTransform.rect.size));
                    return (gen.fontSizeUsedForBestFit, t.fontSize);
                }
                var (shortUsed, shortSize) = fit("Item 630");
                Assert.AreEqual(shortSize, shortUsed, "tên ngắn giữ cỡ chữ");
                var (longUsed, longSize) = fit("Item 799");
                Assert.Less(longUsed, longSize, "Thuyền Trưởng Hải Tặc (7 ngày) ba dòng thì thu chữ");
            });
        }

        [Test]
        public void A_pick_box_the_server_does_not_list_has_no_window()
        {
            Run(false, rig =>
            {
                rig.OfferPicks(PickBox, 630);
                Assert.AreEqual(630, rig.Hud.State.Items.Pickers[PickBox].Single().Item);
                rig.Push(Opcodes.S2C.OpenPickers, OpenMessages.OpenPickers(new OpenPickerRow[0]));
                Assert.IsEmpty(rig.Hud.State.Items.Pickers, "admin tắt chọn món");
                rig.Hud._windows.PickItem(Slot);
                Assert.IsNull(Find(rig.Root, PickItemWindow.Name));
            });
        }

        static List<Transform> Picks(Transform window)
        {
            var cards = new List<Transform>();
            foreach (Transform t in window.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Item ")) cards.Add(t);
            return cards;
        }

        static List<Transform> Cards(Transform window)
        {
            var cards = new List<Transform>();
            foreach (Transform t in window.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Kind ")) cards.Add(t);
            return cards;
        }

        sealed class Rig
        {
            public readonly PacketRouter Router = new PacketRouter();
            public readonly List<(int op, byte[] payload)> Sent = new List<(int, byte[])>();
            public RemoteWorldSource Source;
            public WorldHud Hud;
            public Transform Root;

            public Transform Window => Find(Root, ChooseGearWindow.Name);

            /// <summary>Server gửi hộp <see cref="Box"/> với các loại <paramref name="kinds"/> (mã của server).</summary>
            public void Offer(params int[] kinds)
            {
                Source.Fill(Hud.State, null);
                Hud.State.Items.Bag = new List<ItemStack> { null, null, null, new ItemStack { ItemId = Box, Locked = true } };
                var row = new OpenChooserRow { Box = Box };
                row.Kinds.AddRange(kinds);
                Push(Opcodes.S2C.OpenChoosers, OpenMessages.OpenChoosers(new[] { row }));
            }

            /// <summary>Server gửi hộp chọn món <paramref name="box"/> với các món <paramref name="items"/>, hộp nằm ở ô <see cref="Slot"/>.</summary>
            public void OfferPicks(int box, params int[] items)
            {
                Source.Fill(Hud.State, null);
                Hud.State.Items.Bag = new List<ItemStack> { null, null, null, new ItemStack { ItemId = box, Locked = true } };
                var row = new OpenPickerRow { Box = (uint)box };
                foreach (int id in items) row.Gifts.Add(new OpenPickGift { Item = (uint)id });
                Push(Opcodes.S2C.OpenPickers, OpenMessages.OpenPickers(new[] { row }));
            }

            public void Push(int op, byte[] payload) => Router.Dispatch(new Frame(op, payload));
        }

        static void Run(bool portrait, Action<Rig> body)
        {
            Vector2Int? old = StageSize.ScreenOverride;
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            try
            {
                StageSize.ScreenOverride = portrait ? new Vector2Int(1080, 2307) : new Vector2Int(2307, 1080);
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var rig = new Rig { Root = root.transform };
                bool Send(int op, byte[] p)
                {
                    rig.Sent.Add((op, p));
                    return true;
                }
                rig.Source = new RemoteWorldSource(new RemoteCharacter(rig.Router, Send), null) { Opener = new RemoteOpen(rig.Router, Send) };
                // EditMode không chạy Awake: gắn tay nguồn dữ liệu mà HUD đọc.
                GameApp app = canvas.AddComponent<GameApp>();
                typeof(GameApp).GetProperty(nameof(GameApp.Services)).SetValue(app, new Services(null) { WorldData = rig.Source });
                rig.Hud = new WorldHud((RectTransform)root.transform, app);
                Assert.IsTrue(rig.Hud.Open("stash"), "một cửa sổ đang mở, thay cho túi đồ");
                body(rig);
            }
            finally
            {
                StageSize.ScreenOverride = old;
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        static void Press(Transform t)
        {
            Assert.IsNotNull(t, "không thấy nút");
            t.GetComponent<Button>().onClick.Invoke();
        }

        static Transform Find(Transform t, string name)
        {
            if (t == null) return null;
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform f)
                    return f;
            return null;
        }
    }
}
