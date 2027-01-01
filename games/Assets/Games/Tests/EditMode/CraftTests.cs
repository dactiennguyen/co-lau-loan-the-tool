using System.Collections.Generic;
using System.Linq;
using Games.Core.Craft;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.SmithNpc;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Chế tạo ở Pháp sư: cửa sổ <see cref="CraftBench"/> (chữ công thức đo O1, CR1), menu <see cref="CraftMenu"/>, <see cref="RemoteCraft"/>
    /// (captures/evidence-craft-0312, captures/cr1-2026-12-03).
    /// </summary>
    public class CraftTests
    {
        const int Ore = 598, Jade = 610, Gold = 9, Blood = 10, Feather = 13, Claw = 14, Ice = 21, Hammer = 1;

        static CraftRecipe R(int id, int group, string name, int level, ulong xu, int rate, params (int item, string name, int qty)[] inputs)
        {
            var r = new CraftRecipe { Id = id, Group = group, Name = name, Level = level, Xu = xu, Rate = rate };
            foreach ((int item, string n, int qty) in inputs) r.Inputs.Add(new CraftInput((uint)item, n, qty));
            return r;
        }

        /// <summary>Bảng như game-server data/world.toml (Nón Bậc I, II, Nhẫn ba bậc, Giày Bậc I, cánh, Băng Kiếm; phí đo CR1).</summary>
        static List<CraftRecipe> Table() => new List<CraftRecipe>
        {
            R(1, 0, "Nón Bậc I", 21, 1710, 100, (592, "Da Bậc 1", 24), (610, "Linh Thạch Bậc 1", 24)),
            R(2, 0, "Nón Bậc II", 51, 18900, 100, (593, "Da Bậc 2", 24), (611, "Linh Thạch Bậc 2", 24)),
            R(12, 0, "Nhẫn Bậc III", 101, 80400, 100, (600, "Quặng Bậc 3", 24), (612, "Linh Thạch Bậc 3", 24)),
            R(10, 0, "Nhẫn Bậc I", 21, 2140, 100, (Ore, "Quặng Bậc 1", 24), (Jade, "Linh Thạch Bậc 1", 24)),
            R(11, 0, "Nhẫn Bậc II", 51, 23700, 100, (599, "Quặng Bậc 2", 24), (611, "Linh Thạch Bậc 2", 24)),
            R(17, 0, "Giày Bậc I", 21, 1890, 100, (592, "Da Bậc 1", 24), (604, "Gỗ Bậc 1", 24)),
            R(13, 1, "Cánh Tiên", 0, 0, 50, (Feather, "Lông Vũ", 1), (Gold, "Kim Thạch", 100), (Blood, "Huyết Thạch", 100)),
            R(14, 1, "Cánh Quỷ", 0, 0, 50, (Claw, "Vuốt Quỷ", 1), (Gold, "Kim Thạch", 100), (Blood, "Huyết Thạch", 100)),
            R(15, 2, "Băng Kiếm", 0, 0, 100, (Ice, "Băng Tâm", 20), (Gold, "Kim Thạch", 30), (Blood, "Huyết Thạch", 30)),
        };

        static ItemStack It(int id, int qty) => new ItemStack { ItemId = id, Quantity = qty };

        sealed class Bag
        {
            public readonly List<ItemStack> Items = new List<ItemStack>();
            public ItemStack At(int slot) => slot >= 0 && slot < Items.Count ? Items[slot] : null;
            public long Have(uint id) => Items.Where(i => i != null && i.ItemId == id).Sum(i => (long)i.Quantity);
        }

        [Test]
        public void Prompts_match_the_original_window_text()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ore, 86), It(Jade, 43), It(Blood, 1), It(Ice, 1) });
            List<CraftRecipe> t = Table();
            var gear = new CraftBench(CraftKind.Gear, new[] { t.First(r => r.Id == 10) });
            Assert.AreEqual("Nhẫn Bậc I\nQuặng Bậc 1: 86/24\nLinh Thạch Bậc 1: 43/24\nXu: 2.140", gear.Prompt(bag.Have));
            Assert.AreEqual(CraftSpec.TitleGear, gear.Title);
            Assert.AreEqual(2, gear.Slots);
            var hat = new CraftBench(CraftKind.Gear, new[] { t.First(r => r.Id == 1) });
            Assert.AreEqual("Nón Bậc I\nDa Bậc 1: 0/24\nLinh Thạch Bậc 1: 43/24\nXu: 1.710", hat.Prompt(bag.Have), "CR1 hat-I");
            var wings = new CraftBench(CraftKind.Wings, t.Where(r => r.Group == CraftRecipe.Wings));
            Assert.AreEqual("Cánh Tiên (Lông Vũ) hoặc Cánh Quỷ (Vuốt Quỷ): 50% thành công\nLông Vũ / Vuốt Quỷ: 0/1\nKim Thạch: 0/100\nHuyết Thạch: 1/100\n"
                + "Thất bại mất 1 mảnh + 50 Kim Thạch + 50 Huyết Thạch\nKim Thạch, Huyết Thạch khoá dùng trước, có dùng thì cánh khoá giao dịch", wings.Prompt(bag.Have));
            Assert.AreEqual("Chế tạo cánh", wings.Title);
            Assert.AreEqual(5, wings.Slots);
            foreach (CraftRecipe r in wings.Recipes) r.Rate = 100;
            Assert.AreEqual("Cánh Tiên (Lông Vũ) hoặc Cánh Quỷ (Vuốt Quỷ): 100% thành công\nLông Vũ / Vuốt Quỷ: 0/1\nKim Thạch: 0/100\nHuyết Thạch: 1/100\n"
                + "Kim Thạch, Huyết Thạch khoá dùng trước, có dùng thì cánh khoá giao dịch", wings.Prompt(bag.Have), "100%: không có lần hỏng");
            wings.Recipes[1].Rate = 80;
            StringAssert.Contains("Thất bại mất", wings.Prompt(bag.Have), "một công thức còn hỏng được thì giữ dòng");
            var ice = new CraftBench(CraftKind.IceSword, t.Where(r => r.Group == CraftRecipe.IceSword));
            Assert.AreEqual("Băng Kiếm: 100% thành công\nBăng Tâm: 1/20\nKim Thạch: 0/30\nHuyết Thạch: 1/30\n"
                + "Kim Thạch, Huyết Thạch khoá dùng trước, có dùng thì Băng Kiếm khoá giao dịch", ice.Prompt(bag.Have));
            Assert.AreEqual("Chế tạo Băng Kiếm", ice.Title);
            Assert.AreEqual(5, ice.Slots);
            Assert.AreEqual("Đang chế tạo trang bị...", gear.BusyText);
        }

        /// <summary>Tab Hành trang chỉ hiện nguyên liệu của cửa sổ (chủ game đặt 07/12, như Pháp sư).</summary>
        [Test]
        public void The_bag_tab_lists_only_the_windows_materials()
        {
            List<CraftRecipe> t = Table();
            var ring = new CraftBench(CraftKind.Gear, new[] { t.First(r => r.Id == 10) });
            Assert.IsTrue(ring.Accepts(It(Ore, 1)));
            Assert.IsTrue(ring.Accepts(It(Jade, 1)));
            Assert.IsFalse(ring.Accepts(It(592, 1)), "Da Bậc 1 là nguyên liệu của Nón, không phải Nhẫn");
            Assert.IsFalse(ring.Accepts(It(Hammer, 1)));
            Assert.IsFalse(ring.Accepts(null));

            var wings = new CraftBench(CraftKind.Wings, t.Where(r => r.Group == CraftRecipe.Wings));
            foreach (int id in new[] { Feather, Claw, Gold, Blood }) Assert.IsTrue(wings.Accepts(It(id, 1)), "cánh nhận " + id);
            Assert.IsFalse(wings.Accepts(It(Ice, 1)), "Băng Tâm chỉ ở cửa sổ Băng Kiếm");

            var ice = new CraftBench(CraftKind.IceSword, t.Where(r => r.Group == CraftRecipe.IceSword));
            foreach (int id in new[] { Ice, Gold, Blood }) Assert.IsTrue(ice.Accepts(It(id, 1)), "Băng Kiếm nhận " + id);
            Assert.IsFalse(ice.Accepts(It(Feather, 1)));
        }

        [Test]
        public void Putting_whole_stacks_makes_the_window_ready()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ore, 86), It(Jade, 43), It(Hammer, 3), It(Ore, 5) });
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 10) });
            b.Open(bag.Have);
            Assert.AreEqual("Nhẫn Bậc I\nQuặng Bậc 1: 91/24\nLinh Thạch Bậc 1: 43/24\nXu: 2.140", b.Text, "lúc mở: tổng mọi chồng");
            Assert.IsFalse(b.StartLit, "lưới trống: nút Kết hợp tắt (sqad.h)");
            Assert.AreEqual(CraftError.NothingPlaced, b.StartCheck());

            Assert.AreEqual(CraftError.NotSuitable, b.Put(2, bag.At(2), bag.At, bag.Have, 10000).Error, "búa không phải nguyên liệu");
            Assert.AreEqual(CraftError.None, b.Put(0, bag.At(0), bag.At, bag.Have, 10000).Error);
            Assert.IsNull(b.Shown(0, bag.At(0)), "cả chồng rời túi (sqk.h: bag[ô] = null)");
            Assert.AreSame(bag.At(1), b.Shown(1, bag.At(1)));
            Assert.AreEqual(CraftError.AlreadyPicked, b.Put(0, bag.At(0), bag.At, bag.Have, 10000).Error);
            Assert.AreEqual("Nhẫn Bậc I\nQuặng Bậc 1: 86/24\nLinh Thạch Bậc 1: 43/24\nXu: 2.140", b.Text, "chồng đã đặt: số của chồng (86, không 91)");
            Assert.AreEqual(CraftSpec.Enough + "\n" + b.Text, CraftErrorText.Of(b.Put(3, bag.At(3), bag.At, bag.Have, 10000), b.Text), "chồng Quặng thứ hai khi đã đủ (CR1)");
            Assert.IsFalse(b.StartLit, "chưa đủ nguyên liệu: nút Chế tạo tắt");
            Assert.IsFalse(b.Ready);
            Assert.AreEqual(CraftError.NotEnough, b.StartCheck());

            Assert.AreEqual(CraftError.None, b.Put(1, bag.At(1), bag.At, bag.Have, 10000).Error);
            Assert.IsTrue(b.Ready);
            Assert.AreEqual(CraftError.None, b.StartCheck());
            Assert.AreEqual(10, b.Recipe.Id);
            Assert.AreEqual("Nhẫn Bậc I\nQuặng Bậc 1: 86/24\nLinh Thạch Bậc 1: 43/24\nXu: 2.140", b.Text);

            // Thiếu Xu: không sẵn sàng; đủ Xu thì sẵn sàng.
            b.TakeOut(b.Grid[1], bag.At, bag.Have, 1000);
            Assert.AreEqual(CraftError.None, b.Put(1, bag.At(1), bag.At, bag.Have, 1000).Error);
            Assert.IsFalse(b.Ready);
            b.Sync(bag.At, 2140);
            Assert.IsTrue(b.Ready, "Bậc I: đủ 2.140 Xu");
            b.Sync(bag.At, 2139);
            Assert.IsFalse(b.Ready, "thiếu 1 Xu");
        }

        [Test]
        public void The_window_counts_all_stacks_until_one_is_put_like_cr1()
        {
            // CR1: Nón Bậc II, túi 3 chồng Da Bậc 2 ×999 và 4 chồng Linh Thạch Bậc 2 ×999.
            var bag = new Bag();
            for (int i = 0; i < 3; i++) bag.Items.Add(It(593, 999));
            for (int i = 0; i < 4; i++) bag.Items.Add(It(611, 999));
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 2) });
            b.Open(bag.Have);
            Assert.AreEqual("Nón Bậc II\nDa Bậc 2: 2997/24\nLinh Thạch Bậc 2: 3996/24\nXu: 18.900", b.Text);
            Assert.AreEqual(CraftError.None, b.Put(0, bag.At(0), bag.At, bag.Have, 100000).Error);
            Assert.AreEqual("Nón Bậc II\nDa Bậc 2: 999/24\nLinh Thạch Bậc 2: 3996/24\nXu: 18.900", b.Text);
            Assert.IsFalse(b.Ready);
            Assert.AreEqual(CraftError.None, b.Put(3, bag.At(3), bag.At, bag.Have, 100000).Error);
            Assert.AreEqual("Nón Bậc II\nDa Bậc 2: 999/24\nLinh Thạch Bậc 2: 999/24\nXu: 18.900", b.Text);
            Assert.IsTrue(b.Ready);
            const string enough = "Đã đủ nguyên liệu cần thiết\nNón Bậc II\nDa Bậc 2: 999/24\nLinh Thạch Bậc 2: 999/24\nXu: 18.900";
            Assert.AreEqual(enough, CraftErrorText.Of(b.Put(1, bag.At(1), bag.At, bag.Have, 100000), b.Text));
            Assert.AreEqual(enough, CraftErrorText.Of(b.Put(5, bag.At(5), bag.At, bag.Have, 100000), b.Text));
            Assert.AreEqual(2, b.Grid.Count);
            Assert.IsFalse(b.IsReady(bag.At, 18899), "Bậc II: thiếu 1 Xu");
        }

        [Test]
        public void A_short_stack_takes_a_second_stack_of_the_same_material()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ore, 10), It(Jade, 24), It(Ore, 20) });
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 10) });
            Assert.AreEqual(CraftError.None, b.Put(0, bag.At(0), bag.At, bag.Have, 5000).Error);
            Assert.AreEqual(CraftError.None, b.Put(1, bag.At(1), bag.At, bag.Have, 5000).Error);
            Assert.IsFalse(b.Ready, "Quặng 10/24");
            Assert.AreEqual(CraftError.None, b.Put(2, bag.At(2), bag.At, bag.Have, 5000).Error, "chồng đầu thiếu: đặt thêm (project đặt)");
            Assert.AreEqual("Nhẫn Bậc I\nQuặng Bậc 1: 30/24\nLinh Thạch Bậc 1: 24/24\nXu: 2.140", b.Text, "hai chồng Quặng cộng lại");
            Assert.IsTrue(b.Ready, "ba chồng cho hai nguyên liệu: lưới thêm ô");
        }

        static ItemStack Lock(ItemStack it)
        {
            it.Locked = true;
            return it;
        }

        static int[] Slots(CraftBench b) => b.Grid.Select(p => p.Slot).ToArray();

        [Test]
        public void Fill_puts_just_enough_stacks_locked_first()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ore, 60), It(Hammer, 1), Lock(It(Ore, 10)), It(Jade, 80), It(Ore, 99) });
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 10) });
            b.Open(bag.Have);
            string text = b.Text;
            b.Fill(bag.Items.Count, bag.At, bag.Have, 5000);
            CollectionAssert.AreEqual(new[] { 2, 4, 3 }, Slots(b), "chồng khoá trước, rồi ô túi sau cùng như server");
            CollectionAssert.AreEqual(new[] { 10, 14, 24 }, b.Grid.Select(p => b.Used(p, bag.At)));
            Assert.IsTrue(b.StartLit);
            Assert.AreEqual(text, b.Text, "số có vẫn là cả túi");
            Assert.AreEqual(2, b.Times(bag.Have, 5000), "Xu chỉ đủ hai lần 2.140");
            Assert.AreEqual(3, b.Times(bag.Have, 1000000), "Linh Thạch 80/24");

            b.TakeOut(b.Grid[2], bag.At, bag.Have, 5000);
            b.Fill(bag.Items.Count, bag.At, bag.Have, 5000);
            CollectionAssert.AreEqual(new[] { 2, 4 }, Slots(b), "người chơi bỏ ra thì không tự đặt lại");
            Assert.AreEqual(CraftError.None, b.Put(3, bag.At(3), bag.At, bag.Have, 5000).Error);
            b.Begin(bag.Items);
            bag.Items[2] = null;
            b.Fill(bag.Items.Count, bag.At, bag.Have, 5000);
            CollectionAssert.AreEqual(new[] { 4, 3 }, Slots(b), "chế xong thì tự điền lại từ các chồng còn");
        }

        /// <summary>Tự xếp sau "Bỏ ra": số trên ô theo thứ tự server lấy cả túi, không theo thứ tự đặt.</summary>
        [Test]
        public void Used_follows_the_server_order_after_manual_placing()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ore, 60), It(Hammer, 1), Lock(It(Ore, 10)), It(Jade, 80), It(Ore, 99) });
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 10) });
            b.Open(bag.Have);
            b.Fill(bag.Items.Count, bag.At, bag.Have, 5000);
            b.TakeOut(b.Grid[0], bag.At, bag.Have, 5000);
            CraftPlaced loose = b.Grid.First(p => p.Slot == 4);
            Assert.AreEqual(14, b.Used(loose, bag.At, bag.Items.Count), "chồng khoá ô 2 còn trong túi vẫn bị lấy trước");
            Assert.AreEqual(24, b.Used(loose, bag.At), "chỉ xét chồng đã đặt");
        }

        /// <summary>Bốn bậc trang bị (cấp 21, 51, 101, 151) với mọi cặp nguyên liệu của world.toml: túi lẫn đủ bậc thì chỉ lấy đúng bậc của công thức.</summary>
        [Test]
        public void Fill_takes_the_tier_of_the_recipe([Values(1, 2, 3, 4)] int tier, [Values(592, 598)] int first, [Values(604, 610)] int second)
        {
            int need = tier == 4 ? 48 : 24, a = first + tier - 1, c = second + tier - 1;
            var bag = new Bag();
            foreach (int family in new[] { 592, 598, 604, 610 })
                for (int k = 0; k < 4; k++) bag.Items.Add(It(family + k, 100));
            var b = new CraftBench(CraftKind.Gear, new[] { R(1, 0, "Món", 1, 300000, 100, (a, "A", need), (c, "B", need)) });
            b.Open(bag.Have);
            b.Fill(bag.Items.Count, bag.At, bag.Have, 1000000);
            CollectionAssert.AreEqual(new[] { a, c }, b.Grid.Select(p => bag.At(p.Slot).ItemId));
            CollectionAssert.AreEqual(new[] { need, need }, b.Grid.Select(p => b.Used(p, bag.At)));
            Assert.IsTrue(b.StartLit);
        }

        [Test]
        public void Fill_keeps_the_amounts_current_under_the_result()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ore, 10), It(Jade, 60) });
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 10) });
            b.Open(bag.Have);
            b.Fill(2, bag.At, bag.Have, 9000);
            StringAssert.Contains("Quặng Bậc 1: 10/24", b.Text);
            bag.Items[0].Quantity = 30;
            b.Fill(2, bag.At, bag.Have, 9000);
            StringAssert.Contains("Quặng Bậc 1: 30/24", b.Text, "nhặt thêm lúc cửa sổ đang mở");
            Assert.IsTrue(b.StartLit);

            b.Begin(bag.Items);
            b.Result(new CraftResultRow { Id = 10, Times = 1, Successes = 1, Items = new List<uint>() });
            bag.Items[0].Quantity = 6;
            bag.Items[1].Quantity = 36;
            b.Fill(2, bag.At, bag.Have, 9000);
            Assert.AreEqual(CraftSpec.Ok + "\nNhẫn Bậc I\nQuặng Bậc 1: 6/24\nLinh Thạch Bậc 1: 36/24\nXu: 2.140", b.Text);
            b.TakeOut(b.Grid[0], bag.At, bag.Have, 9000);
            StringAssert.DoesNotContain(CraftSpec.Ok, b.Text);
        }

        [Test]
        public void Cells_adds_one_only_when_a_stack_can_still_go_in()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ore, 10), It(Ore, 50), It(Jade, 80) });
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 10) });
            b.Open(bag.Have);
            Assert.AreEqual(2, b.Cells(3, bag.At));
            b.Put(0, bag.At(0), bag.At, bag.Have, 9000);
            b.Put(2, bag.At(2), bag.At, bag.Have, 9000);
            Assert.AreEqual(3, b.Cells(3, bag.At), "Quặng 10/24, túi còn chồng 50");
            Assert.AreEqual(2, b.Cells(1, bag.At), "chồng kia ở ô túi chưa mở");
            b.Put(1, bag.At(1), bag.At, bag.Have, 9000);
            Assert.AreEqual(3, b.Cells(3, bag.At));
        }

        [Test]
        public void Fill_leaves_out_ice_hearts_when_short_like_put()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ice, 2), It(Gold, 50), It(Blood, 50) });
            var b = new CraftBench(CraftKind.IceSword, Table().Where(r => r.Group == CraftRecipe.IceSword));
            b.Open(bag.Have);
            b.Fill(3, bag.At, bag.Have, 0);
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, Slots(b));
            Assert.IsFalse(b.StartLit);
        }

        [Test]
        public void Fill_puts_what_there_is_when_short()
        {
            var bag = new Bag();
            bag.Items.Add(It(Ore, 10));
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 10) });
            b.Open(bag.Have);
            b.Fill(1, bag.At, bag.Have, 5000);
            CollectionAssert.AreEqual(new[] { 0 }, Slots(b));
            Assert.AreEqual(10, b.Used(b.Grid[0], bag.At));
            Assert.IsFalse(b.StartLit);
            Assert.AreEqual(0, b.Times(bag.Have, 5000));
        }

        [Test]
        public void Fill_never_chooses_between_two_wings_for_the_player()
        {
            CraftBench Wings() => new CraftBench(CraftKind.Wings, Table().Where(r => r.Group == CraftRecipe.Wings));
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Gold, 300), It(Blood, 300), It(Feather, 1), It(Claw, 2) });
            CraftBench both = Wings();
            both.Fill(4, bag.At, bag.Have, 0);
            CollectionAssert.AreEqual(new[] { 0, 1 }, Slots(both), "có cả hai mảnh: chỉ đặt Kim Thạch, Huyết Thạch");
            Assert.IsNull(both.Recipe);
            Assert.IsFalse(both.StartLit);

            both.Put(2, bag.At(2), bag.At, bag.Have, 0);
            Assert.IsTrue(both.StartLit);
            both.Begin(bag.Items);
            bag.Items[2] = null;
            both.Sync(bag.At, 0);
            both.Fill(4, bag.At, bag.Have, 0);
            Assert.IsFalse(both.StartLit, "hết Lông Vũ: không tự đổi sang Cánh Quỷ");
            CollectionAssert.DoesNotContain(Slots(both), 3);

            CraftBench one = Wings();
            one.Fill(4, bag.At, bag.Have, 0);
            Assert.AreEqual(14, one.Recipe.Id, "chỉ có Vuốt Quỷ");
            Assert.IsTrue(one.StartLit);
        }

        /// <summary>Người chơi tự đặt một chồng lúc lưới đang tự điền: túi mới tới không điền lại, chồng vừa đặt vẫn nằm đó.</summary>
        [Test]
        public void Fill_keeps_a_stack_the_player_put_by_hand()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Gold, 300), It(Blood, 300), It(Feather, 1), It(Claw, 2), Lock(It(Feather, 1)) });
            var b = new CraftBench(CraftKind.Wings, Table().Where(r => r.Group == CraftRecipe.Wings));
            b.Open(bag.Have);
            b.Fill(5, bag.At, bag.Have, 0);
            CollectionAssert.AreEqual(new[] { 0, 1 }, Slots(b));
            Assert.AreEqual(CraftError.None, b.Put(2, bag.At(2), bag.At, bag.Have, 0).Error);
            b.Fill(5, bag.At, bag.Have, 0);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, Slots(b), "không đổi sang Lông Vũ khoá ở ô 4");
            Assert.IsTrue(b.StartLit);
        }

        [Test]
        public void Ice_hearts_short_in_the_whole_bag_are_refused_like_cr1()
        {
            var few = new Bag();
            few.Items.Add(It(Ice, 2));
            var b = new CraftBench(CraftKind.IceSword, Table().Where(r => r.Group == CraftRecipe.IceSword));
            Assert.AreEqual("Cần 20 Băng Tâm (đang có 2)", CraftErrorText.Of(b.Put(0, few.At(0), few.At, few.Have, 0), b.Text));
            Assert.AreEqual(0, b.Grid.Count, "không đặt");

            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ice, 2), It(Gold, 30), It(Ice, 15), It(Ice, 5) });
            Assert.AreEqual(CraftError.None, b.Put(0, bag.At(0), bag.At, bag.Have, 0).Error, "cả túi có 22");
            Assert.AreEqual(CraftError.None, b.Put(2, bag.At(2), bag.At, bag.Have, 0).Error);
            Assert.AreEqual(CraftError.None, b.Put(3, bag.At(3), bag.At, bag.Have, 0).Error, "2 + 15 + 5 ≥ 20");
            Assert.AreEqual(CraftError.None, b.Put(1, bag.At(1), bag.At, bag.Have, 0).Error);
            Assert.AreEqual("Băng Kiếm: 100% thành công\nBăng Tâm: 22/20\nKim Thạch: 30/30\nHuyết Thạch: 0/30\n"
                + "Kim Thạch, Huyết Thạch khoá dùng trước, có dùng thì Băng Kiếm khoá giao dịch", b.Text);
            Assert.IsFalse(b.Ready, "thiếu Huyết Thạch");
            bag.Items.Add(It(Blood, 30));
            Assert.AreEqual(CraftError.None, b.Put(4, bag.At(4), bag.At, bag.Have, 0).Error, "ô thứ năm");
            Assert.IsTrue(b.Ready);
            Assert.AreEqual(5, b.Grid.Count);
        }

        [Test]
        public void Ice_hearts_are_found_by_item_not_by_input_order()
        {
            // Admin production (12/12) lưu Băng Kiếm mã 25 với Huyết Thạch đứng đầu.
            var recipe = R(25, 2, "Băng Kiếm", 0, 0, 100, (Blood, "Huyết Thạch", 50), (Gold, "Kim Thạch", 50), (Ice, "Băng Tâm", 50));
            var b = new CraftBench(CraftKind.IceSword, new[] { recipe });
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Blood, 30), It(Ice, 2) });
            Assert.AreEqual(CraftError.None, b.Put(0, bag.At(0), bag.At, bag.Have, 0).Error, "thiếu Huyết Thạch vẫn đặt được");
            Assert.AreEqual("Cần 50 Băng Tâm (đang có 2)", CraftErrorText.Of(b.Put(1, bag.At(1), bag.At, bag.Have, 0), b.Text));
        }

        [Test]
        public void A_short_stack_is_not_ready_and_the_result_keeps_the_flag()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ore, 30), It(Jade, 10) });
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 10) });
            b.Put(0, bag.At(0), bag.At, bag.Have, 5000);
            b.Put(1, bag.At(1), bag.At, bag.Have, 5000);
            Assert.IsFalse(b.Ready, "Linh Thạch 10/24");
            bag.Items[1].Quantity = 40;
            b.TakeOut(b.Grid[1], bag.At, bag.Have, 5000);
            b.Put(1, bag.At(1), bag.At, bag.Have, 5000);
            Assert.IsTrue(b.Ready);

            b.Result(new CraftResultRow { Id = 10, Times = 1, Successes = 1, Items = { 333 } });
            Assert.AreEqual(CraftSpec.Ok, b.Text);
            Assert.IsTrue(b.Ready, "bq giữ nguyên sau s2c/93");
            // Server trả túi: Quặng còn 6, Linh Thạch còn 16; chồng hết thì bỏ khỏi lưới.
            bag.Items[0].Quantity = 6;
            bag.Items[1] = null;
            b.Sync(bag.At, 2600);
            Assert.AreEqual(1, b.Grid.Count);
            Assert.AreEqual(Ore, b.Grid[0].ItemId);
            Assert.IsFalse(b.Ready, "túi đổi: thiếu Linh Thạch, Quặng còn 6/24 thì hết sẵn sàng");
            Assert.AreEqual(CraftSpec.Ok, b.Text, "chữ kết quả giữ nguyên");
            b.Result(new CraftResultRow { Id = 10, Times = 1, Successes = 0 });
            Assert.AreEqual(CraftSpec.Fail, b.Text);
        }

        [Test]
        public void The_made_item_is_found_once_the_new_bag_arrives()
        {
            const int Ring = 333;
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ring, 1), It(Ore, 24), It(Jade, 48), null });
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 10) });
            b.Begin(bag.Items);
            Assert.AreEqual(-1, b.TakeMade(bag.Items), "chưa có kết quả");
            b.Result(new CraftResultRow { Id = 10, Times = 1, Successes = 1, Items = { Ring } });
            Assert.AreEqual(-1, b.TakeMade(bag.Items), "CraftResult về trước túi: chiếc nhẫn cũ ở ô 0 không phải món vừa chế");
            bag.Items[1] = It(Ring, 1); // ô Quặng vừa hết nhận món mới
            bag.Items[2] = It(Jade, 24);
            Assert.AreEqual(1, b.TakeMade(bag.Items));
            Assert.AreEqual(-1, b.TakeMade(bag.Items), "chỉ hiện một lần");

            b.Begin(bag.Items);
            b.Result(new CraftResultRow { Id = 10, Times = 1, Successes = 0 });
            bag.Items[3] = It(Ring, 1);
            Assert.AreEqual(-1, b.TakeMade(bag.Items), "chế hỏng");
        }

        [Test]
        public void Wings_pick_the_recipe_by_the_feather()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Gold, 100), It(Blood, 100), It(Claw, 1), It(Feather, 1) });
            var b = new CraftBench(CraftKind.Wings, Table().Where(r => r.Group == CraftRecipe.Wings));
            Assert.IsNull(b.Recipe);
            Assert.AreEqual(CraftError.None, b.Put(0, bag.At(0), bag.At, bag.Have, 0).Error);
            Assert.AreEqual(CraftError.None, b.Put(1, bag.At(1), bag.At, bag.Have, 0).Error);
            Assert.IsFalse(b.Ready, "chưa có mảnh");
            Assert.AreEqual(CraftError.NotEnough, b.StartCheck());
            Assert.AreEqual(CraftError.None, b.Put(2, bag.At(2), bag.At, bag.Have, 0).Error);
            Assert.AreEqual(14, b.Recipe.Id);
            Assert.IsTrue(b.Ready);
            Assert.AreEqual(CraftError.NotSuitable, b.Put(3, bag.At(3), bag.At, bag.Have, 0).Error, "hai mảnh cùng vai");
        }

        [Test]
        public void Menu_labels_map_to_actions()
        {
            Assert.AreEqual(CraftAction.Wings, CraftMenu.ActionOf("Chế tạo cánh", out _));
            Assert.AreEqual(CraftAction.IceSword, CraftMenu.ActionOf("Chế Băng Kiếm", out _));
            Assert.AreEqual(CraftAction.None, CraftMenu.ActionOf("Đổi Băng Tâm lấy bình rỗng", out _), "không còn ở menu (CR1)");
            Assert.AreEqual(CraftAction.GearType, CraftMenu.ActionOf("Vũ khí", out int type));
            Assert.AreEqual(2, type);
            Assert.AreEqual(CraftAction.GearType, CraftMenu.ActionOf("Giày", out type));
            Assert.AreEqual(4, type);
            Assert.AreEqual(CraftAction.GearType, CraftMenu.ActionOf("Dây chuyền", out type));
            Assert.AreEqual(5, type);
            Assert.AreEqual(CraftAction.GearTier, CraftMenu.ActionOf("Bậc III (Lv 101)", out int tier));
            Assert.AreEqual(2, tier);
            Assert.AreEqual(CraftAction.None, CraftMenu.ActionOf("Đổi hết", out _));
            Assert.AreEqual(CraftAction.None, CraftMenu.ActionOf("Chế tạo trang bị", out _), "menu con của server");
            Assert.AreEqual(CraftAction.None, CraftMenu.ActionOf("Nâng cấp [Thường]", out _));
            Assert.AreEqual(CraftAction.None, CraftMenu.ActionOf("Bậc I", out _));
        }

        [Test]
        public void Client_menus_match_the_original_npc_text()
        {
            List<CraftRecipe> tiers = CraftMenu.Tiers(Table(), "Nhẫn");
            CollectionAssert.AreEqual(new[] { 10, 11, 12 }, tiers.Select(r => r.Id));
            // Lời theo CR1 (gear-type 3); mọi bậc trả Xu, không có dòng cuối về khoá giao dịch của game gốc.
            Assert.AreEqual("Chế tạo Nhẫn cần:\nBậc I: Quặng Bậc 1 x24, Linh Thạch Bậc 1 x24, 2.140 Xu\nBậc II: Quặng Bậc 2 x24, Linh Thạch Bậc 2 x24, 23.700 Xu\n"
                + "Bậc III: Quặng Bậc 3 x24, Linh Thạch Bậc 3 x24, 80.400 Xu", CraftMenu.TierText(tiers, "Nhẫn"));
            CollectionAssert.AreEqual(new[] { "Bậc I (Lv 21)", "Bậc II (Lv 51)", "Bậc III (Lv 101)" }, CraftMenu.TierRows(tiers, "Nhẫn").Select(r => r.Label));
            CollectionAssert.AreEqual(new[] { 17 }, CraftMenu.Tiers(Table(), "Giày").Select(r => r.Id));
            CollectionAssert.AreEqual(new[] { "Chế tạo trang bị", "Chế tạo cánh", "Chế Băng Kiếm", "Ghép Nhẫn Luyện Ngục", "Ghép bùa" }, SmithNpcMenu.CraftRows.Select(r => r.Label));
            CollectionAssert.AreEqual(new[] { "Nón", "Áo", "Vũ khí", "Nhẫn", "Giày", "Dây chuyền" }, CraftMenu.GearTypeRows.Select(r => r.Label));
            Assert.AreSame(SmithNpcMenu.CraftRows, SmithNpcMenu.Sub(SmithNpcMenu.CraftRow), "Offline: Chế tạo trong menu gốc của Pháp sư");
            var ids = SmithNpcMenu.CraftRows.Concat(CraftMenu.GearTypeRows).Concat(CraftMenu.TierRows(tiers, "Nhẫn")).Select(r => r.Id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);
        }

        /// <summary>
        /// Bậc IV (game-server world.toml <c>[[craft]]</c> 23–28, project đặt): loại nào có công thức Bậc IV trong CraftList thì menu loại đó có
        /// bốn nút, loại chưa có vẫn ba; nút "Bậc IV (Lv 151)" mở đúng công thức, cửa sổ đòi 48 + 48 nguyên liệu Bậc 4 và 300.000 Xu.
        /// </summary>
        [Test]
        public void Gear_types_have_a_fourth_tier_that_opens_the_tier_four_window()
        {
            var t = new List<CraftRecipe>
            {
                R(23, 0, "Vũ khí Bậc IV", 151, 300000, 100, (601, "Quặng Bậc 4", 48), (607, "Gỗ Bậc 4", 48)),
                R(26, 0, "Nhẫn Bậc IV", 151, 300000, 100, (601, "Quặng Bậc 4", 48), (613, "Linh Thạch Bậc 4", 48)),
                R(7, 0, "Vũ khí Bậc I", 21, 2400, 100, (Ore, "Quặng Bậc 1", 24), (604, "Gỗ Bậc 1", 24)),
                R(8, 0, "Vũ khí Bậc II", 51, 26500, 100, (599, "Quặng Bậc 2", 24), (605, "Gỗ Bậc 2", 24)),
                R(9, 0, "Vũ khí Bậc III", 101, 90000, 100, (600, "Quặng Bậc 3", 24), (606, "Gỗ Bậc 3", 24)),
            };
            t.AddRange(Table());
            List<CraftRecipe> tiers = CraftMenu.Tiers(t, "Vũ khí");
            CollectionAssert.AreEqual(new[] { 7, 8, 9, 23 }, tiers.Select(r => r.Id), "theo cấp cần, Bậc IV cuối");
            CollectionAssert.AreEqual(new[] { "Bậc I (Lv 21)", "Bậc II (Lv 51)", "Bậc III (Lv 101)", "Bậc IV (Lv 151)" },
                CraftMenu.TierRows(tiers, "Vũ khí").Select(r => r.Label));
            Assert.AreEqual("Chế tạo Vũ khí cần:\nBậc I: Quặng Bậc 1 x24, Gỗ Bậc 1 x24, 2.400 Xu\nBậc II: Quặng Bậc 2 x24, Gỗ Bậc 2 x24, 26.500 Xu\n"
                + "Bậc III: Quặng Bậc 3 x24, Gỗ Bậc 3 x24, 90.000 Xu\nBậc IV: Quặng Bậc 4 x48, Gỗ Bậc 4 x48, 300.000 Xu",
                CraftMenu.TierText(tiers, "Vũ khí"));
            List<CraftRecipe> rings = CraftMenu.Tiers(t, "Nhẫn");
            CollectionAssert.AreEqual(new[] { 10, 11, 12, 26 }, rings.Select(r => r.Id));
            Assert.AreEqual("Chế tạo Nhẫn cần:\nBậc I: Quặng Bậc 1 x24, Linh Thạch Bậc 1 x24, 2.140 Xu\nBậc II: Quặng Bậc 2 x24, Linh Thạch Bậc 2 x24, 23.700 Xu\n"
                + "Bậc III: Quặng Bậc 3 x24, Linh Thạch Bậc 3 x24, 80.400 Xu\nBậc IV: Quặng Bậc 4 x48, Linh Thạch Bậc 4 x48, 300.000 Xu",
                CraftMenu.TierText(rings, "Nhẫn"));
            Assert.AreEqual(1, CraftMenu.Tiers(t, "Giày").Count, "loại chưa có Bậc IV trong bảng thì không có nút");
            Assert.AreEqual(CraftAction.GearTier, CraftMenu.ActionOf("Bậc IV (Lv 151)", out int tier));
            Assert.AreEqual(3, tier);
            Assert.AreEqual(23, tiers[tier].Id);
            var ids = CraftMenu.GearTypeRows.Concat(CraftMenu.TierRows(tiers, "Vũ khí")).Select(r => r.Id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);

            var shortBag = new Bag();
            shortBag.Items.AddRange(new[] { It(601, 60), It(607, 47) });
            var s = new CraftBench(CraftKind.Gear, new[] { tiers[tier] });
            s.Open(shortBag.Have);
            Assert.AreEqual("Vũ khí Bậc IV\nQuặng Bậc 4: 60/48\nGỗ Bậc 4: 47/48\nXu: 300.000", s.Text);
            Assert.AreEqual(CraftError.None, s.Put(0, shortBag.At(0), shortBag.At, shortBag.Have, 300000).Error);
            Assert.AreEqual(CraftError.None, s.Put(1, shortBag.At(1), shortBag.At, shortBag.Have, 300000).Error);
            Assert.IsFalse(s.Ready, "Gỗ mới 47/48");

            var bag = new Bag();
            bag.Items.AddRange(new[] { It(601, 60), It(607, 50) });
            var b = new CraftBench(CraftKind.Gear, new[] { tiers[tier] });
            b.Open(bag.Have);
            Assert.AreEqual(CraftError.None, b.Put(0, bag.At(0), bag.At, bag.Have, 300000).Error);
            Assert.AreEqual(CraftError.None, b.Put(1, bag.At(1), bag.At, bag.Have, 300000).Error);
            Assert.IsTrue(b.Ready);
            Assert.AreEqual(23, b.Recipe.Id);
            b.Sync(bag.At, 299999);
            Assert.IsFalse(b.Ready, "Bậc IV: thiếu 1 Xu");
        }

        [Test]
        public void Remote_craft_sends_and_waits_out_unrelated_notices()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] body)>();
            var craft = new RemoteCraft(router, (op, body) => { sent.Add((op, body)); return true; }, () => Opcodes.RefusedProtocol - 1);
            CraftResultRow done = null;
            string refused = null;
            int lists = 0;
            craft.Crafted += r => done = r;
            craft.Refused += t => refused = t;
            craft.RecipesChanged += () => lists++;
            byte[] notice = new PacketWriter().Str("Cần đạt cấp 51 mới chế tạo được Áo Bậc II").ToArray();

            Assert.IsTrue(craft.EnsureRecipes());
            Assert.IsTrue(craft.EnsureRecipes());
            Assert.AreEqual(1, sent.Count, "hỏi bảng một lần");
            Assert.AreEqual(Opcodes.C2S.CraftList, sent[0].op);
            CollectionAssert.IsEmpty(sent[0].body);
            router.Dispatch(new Frame(Opcodes.S2C.CraftList, CraftMessages.CraftList(Table())));
            Assert.AreEqual(1, lists);
            Assert.AreEqual(Table().Count, craft.Recipes.Count);
            Assert.AreEqual(Table().First(r => r.Id == 1).Xu, craft.Recipes.First(r => r.Id == 1).Xu, "phí Bậc I qua gói");

            // Notice khi không chờ: bỏ qua.
            router.Dispatch(new Frame(Opcodes.S2C.Notice, notice));
            craft.Tick(5);
            Assert.IsNull(refused);

            // Từ chối: chỉ Notice, sau hạn chờ mới báo.
            Assert.IsTrue(craft.Craft(5, 1));
            CollectionAssert.AreEqual(new byte[] { 0, 5, 0, 1 }, sent[1].body);
            Assert.IsTrue(craft.Waiting);
            router.Dispatch(new Frame(Opcodes.S2C.Notice, notice));
            craft.Tick(CraftSpec.RejectWait / 2);
            Assert.IsNull(refused);
            craft.Tick(CraftSpec.RejectWait);
            Assert.AreEqual("Cần đạt cấp 51 mới chế tạo được Áo Bậc II", refused);
            Assert.IsFalse(craft.Waiting);

            // Notice khác (thư boss) tới trước CraftResult: không phải từ chối.
            refused = null;
            craft.Craft(15, 1);
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Bạn nhận được thư").ToArray()));
            router.Dispatch(new Frame(Opcodes.S2C.CraftResult, CraftMessages.CraftResult(new CraftResultRow { Id = 15, Times = 1, Successes = 1, Items = { 292 } })));
            craft.Tick(10);
            Assert.IsNull(refused);
            Assert.AreEqual(1, done.Successes);
            Assert.IsFalse(craft.Waiting);

            craft.Craft(10, 1);
            craft.Reset();
            Assert.IsFalse(craft.Waiting);
            Assert.IsNull(craft.Recipes);
            Assert.IsTrue(craft.EnsureRecipes());
            Assert.AreEqual(Opcodes.C2S.CraftList, sent.Last().op, "phiên mới hỏi lại bảng");
        }

        /// <summary>Server cũ (chưa có gói Refused): Notice lúc đang chờ bảng là bảng bị từ chối.</summary>
        [Test]
        public void A_refused_list_is_asked_again()
        {
            var router = new PacketRouter();
            int asks = 0;
            var craft = new RemoteCraft(router, (op, body) => { if (op == Opcodes.C2S.CraftList) asks++; return true; }, () => Opcodes.RefusedProtocol - 1);
            craft.EnsureRecipes();
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Hãy lại gần Pháp sư").ToArray()));
            craft.EnsureRecipes();
            Assert.AreEqual(2, asks);
            Assert.IsFalse(craft.Craft(70000, 1), "mã ngoài u16");
        }

        /// <summary>
        /// Giao thức có gói Refused: lệnh chế chờ tới CraftResult hay Refused của Craft. Notice của việc khác (thư thưởng boss) tới lúc
        /// kết quả về chậm không nhả hộp bận, nên không bấm chế lần hai được.
        /// </summary>
        [Test]
        public void Remote_craft_waits_for_the_result_or_an_explicit_refusal()
        {
            var router = new PacketRouter();
            var craft = new RemoteCraft(router, (op, body) => true, () => Opcodes.RefusedProtocol);
            var refused = new List<(string text, bool shown)>();
            int crafted = 0;
            craft.Refused += t => refused.Add((t, craft.RefusalShown));
            craft.Crafted += _ => crafted++;
            byte[] mail = new PacketWriter().Str("Bạn nhận được thư").ToArray();
            byte[] low = new PacketWriter().Str("Cần đạt cấp 51 mới chế tạo được Áo Bậc II").ToArray();
            byte[] result = CraftMessages.CraftResult(new CraftResultRow { Id = 15, Times = 1, Successes = 1, Items = { 292 } });

            // Thư boss tới, kết quả về rất chậm: vẫn chờ, không báo từ chối.
            Assert.IsTrue(craft.Craft(15, 1));
            router.Dispatch(new Frame(Opcodes.S2C.Notice, mail));
            craft.Tick(CraftSpec.RejectWait * 4);
            Assert.IsTrue(craft.Waiting, "Notice của việc khác không làm hết chờ");
            CollectionAssert.IsEmpty(refused);
            router.Dispatch(new Frame(Opcodes.S2C.CraftResult, result));
            Assert.IsFalse(craft.Waiting);
            Assert.AreEqual(1, crafted);

            // Refused của gói khác: không phải của lệnh chế.
            Assert.IsTrue(craft.Craft(5, 1));
            router.Dispatch(new Frame(Opcodes.S2C.Notice, mail));
            router.Dispatch(new Frame(Opcodes.S2C.Refused, SessionMessages.Refused(Opcodes.C2S.SmithUpgrade)));
            Assert.IsTrue(craft.Waiting);
            CollectionAssert.IsEmpty(refused);
            // Notice từ chối rồi Refused của Craft: báo ngay một lần, lời là Notice ngay trước (đã hiện qua RemoteWorld).
            router.Dispatch(new Frame(Opcodes.S2C.Notice, low));
            router.Dispatch(new Frame(Opcodes.S2C.Refused, SessionMessages.Refused(Opcodes.C2S.Craft)));
            Assert.IsFalse(craft.Waiting);
            CollectionAssert.AreEqual(new[] { ("Cần đạt cấp 51 mới chế tạo được Áo Bậc II", true) }, refused);
            craft.Tick(CraftSpec.AnswerWait * 2);
            Assert.AreEqual(1, refused.Count, "báo một lần");

            // Không có gì về: hết hạn an toàn thì thôi chờ, lời của client (cửa sổ tự báo).
            refused.Clear();
            Assert.IsTrue(craft.Craft(5, 1));
            craft.Tick(CraftSpec.AnswerWait - 1);
            Assert.IsTrue(craft.Waiting);
            craft.Tick(1);
            Assert.IsFalse(craft.Waiting);
            CollectionAssert.AreEqual(new[] { (CraftSpec.NoAnswer, false) }, refused);

            // Mất kết nối lúc đang chờ: hết chờ, cửa sổ đang mở nhả hộp bận ở khung kế, không báo lời lần hai.
            refused.Clear();
            Assert.IsTrue(craft.Craft(5, 1));
            craft.Reset();
            Assert.IsFalse(craft.Waiting);
            CollectionAssert.IsEmpty(refused);
            craft.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { (CraftSpec.Lost, true) }, refused);
            craft.Tick(CraftSpec.AnswerWait * 2);
            Assert.AreEqual(1, refused.Count);
        }

        /// <summary>Giao thức có gói Refused: bảng bị từ chối là Refused của CraftList, không phải một Notice bất kỳ.</summary>
        [Test]
        public void A_list_refused_explicitly_is_asked_again()
        {
            var router = new PacketRouter();
            int asks = 0;
            var craft = new RemoteCraft(router, (op, body) => { if (op == Opcodes.C2S.CraftList) asks++; return true; }, () => Opcodes.RefusedProtocol);
            craft.EnsureRecipes();
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Bạn nhận được thư").ToArray()));
            craft.EnsureRecipes();
            Assert.AreEqual(1, asks, "Notice của việc khác: bảng vẫn đang tới");
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Hãy lại gần Pháp sư").ToArray()));
            router.Dispatch(new Frame(Opcodes.S2C.Refused, SessionMessages.Refused(Opcodes.C2S.CraftList)));
            craft.EnsureRecipes();
            Assert.AreEqual(2, asks);
        }
    }
}
