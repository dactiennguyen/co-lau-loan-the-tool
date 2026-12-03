using System.Collections.Generic;
using System.Linq;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Chế tạo ở Pháp sư: cửa sổ <see cref="CraftBench"/> (chữ công thức đo O1), menu <see cref="CraftMenu"/>, <see cref="RemoteCraft"/>
    /// (captures/evidence-craft-0312).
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

        /// <summary>Bảng như game-server data/world.toml (Nhẫn ba bậc, cánh, Băng Kiếm, đổi Băng Tâm).</summary>
        static List<CraftRecipe> Table() => new List<CraftRecipe>
        {
            R(1, 0, "Nón Bậc I", 21, 2400, 100, (592, "Da Bậc 1", 24), (610, "Linh Thạch Bậc 1", 24)),
            R(12, 0, "Nhẫn Bậc III", 101, 90000, 100, (600, "Quặng Bậc 3", 24), (612, "Linh Thạch Bậc 3", 24)),
            R(10, 0, "Nhẫn Bậc I", 21, 2400, 100, (Ore, "Quặng Bậc 1", 24), (Jade, "Linh Thạch Bậc 1", 24)),
            R(11, 0, "Nhẫn Bậc II", 51, 26500, 100, (599, "Quặng Bậc 2", 24), (611, "Linh Thạch Bậc 2", 24)),
            R(13, 1, "Cánh Tiên", 0, 0, 50, (Feather, "Lông Vũ", 1), (Gold, "Kim Thạch", 100), (Blood, "Huyết Thạch", 100)),
            R(14, 1, "Cánh Quỷ", 0, 0, 50, (Claw, "Vuốt Quỷ", 1), (Gold, "Kim Thạch", 100), (Blood, "Huyết Thạch", 100)),
            R(15, 2, "Băng Kiếm", 0, 0, 100, (Ice, "Băng Tâm", 20), (Gold, "Kim Thạch", 30), (Blood, "Huyết Thạch", 30)),
            new CraftRecipe
            {
                Id = 16, Group = 3, Name = "Đổi Bình Huyết Linh (Rỗng)", Repeat = true, Item = 16, Inputs = { new CraftInput(Ice, "Băng Tâm", 8) },
            },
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
            Assert.AreEqual("Nhẫn Bậc I\nQuặng Bậc 1: 86/24\nLinh Thạch Bậc 1: 43/24\nXu: 2.400", gear.Prompt(bag.Have));
            Assert.AreEqual(CraftSpec.TitleGear, gear.Title);
            Assert.AreEqual(2, gear.Slots);
            var wings = new CraftBench(CraftKind.Wings, t.Where(r => r.Group == CraftRecipe.Wings));
            Assert.AreEqual("Cánh Tiên (Lông Vũ) hoặc Cánh Quỷ (Vuốt Quỷ): 50% thành công\nLông Vũ / Vuốt Quỷ: 0/1\nKim Thạch: 0/100\nHuyết Thạch: 1/100\n"
                + "Thất bại mất 1 mảnh + 50 Kim Thạch + 50 Huyết Thạch", wings.Prompt(bag.Have));
            Assert.AreEqual("Chế tạo cánh", wings.Title);
            Assert.AreEqual(3, wings.Slots);
            var ice = new CraftBench(CraftKind.IceSword, t.Where(r => r.Group == CraftRecipe.IceSword));
            Assert.AreEqual("Băng Kiếm: 100% thành công\nBăng Tâm: 1/20\nKim Thạch: 0/30\nHuyết Thạch: 1/30\n"
                + "Mỗi loại cần đủ số trong một ô, mặc Băng Kiếm vào thì khoá giao dịch", ice.Prompt(bag.Have));
            Assert.AreEqual("Chế tạo Băng Kiếm", ice.Title);
            Assert.AreEqual("Đang chế tạo trang bị...", gear.BusyText);
        }

        [Test]
        public void Putting_whole_stacks_makes_the_window_ready()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Ore, 86), It(Jade, 43), It(Hammer, 3), It(Ore, 5) });
            var b = new CraftBench(CraftKind.Gear, new[] { Table().First(r => r.Id == 10) });
            b.Open(bag.Have);
            Assert.IsFalse(b.StartLit, "lưới trống: nút Kết hợp tắt (sqad.h)");
            Assert.AreEqual("", b.StartCheck());

            Assert.AreEqual(CraftSpec.NotSuitable, b.Put(2, bag.At(2), bag.At, bag.Have, 10000), "búa không phải nguyên liệu");
            Assert.IsNull(b.Put(0, bag.At(0), bag.At, bag.Have, 10000));
            Assert.IsNull(b.Shown(0, bag.At(0)), "cả chồng rời túi (sqk.h: bag[ô] = null)");
            Assert.AreSame(bag.At(1), b.Shown(1, bag.At(1)));
            Assert.AreEqual(CraftSpec.AlreadyPicked, b.Put(0, bag.At(0), bag.At, bag.Have, 10000));
            Assert.AreEqual(CraftSpec.AlreadyPicked, b.Put(3, bag.At(3), bag.At, bag.Have, 10000), "chồng Quặng thứ hai");
            Assert.IsTrue(b.StartLit);
            Assert.IsFalse(b.Ready);
            Assert.AreEqual(SmithSpec.NotEnough, b.StartCheck());

            Assert.IsNull(b.Put(1, bag.At(1), bag.At, bag.Have, 10000));
            Assert.IsTrue(b.Ready);
            Assert.IsNull(b.StartCheck());
            Assert.AreEqual(10, b.Recipe.Id);
            Assert.AreEqual("Nhẫn Bậc I\nQuặng Bậc 1: 91/24\nLinh Thạch Bậc 1: 43/24\nXu: 2.400", b.Text);

            // Thiếu Xu: không sẵn sàng.
            b.TakeOut(b.Grid[1], bag.At, bag.Have, 1000);
            Assert.IsNull(b.Put(1, bag.At(1), bag.At, bag.Have, 1000));
            Assert.IsFalse(b.Ready);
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
        public void Wings_pick_the_recipe_by_the_feather()
        {
            var bag = new Bag();
            bag.Items.AddRange(new[] { It(Gold, 100), It(Blood, 100), It(Claw, 1), It(Feather, 1) });
            var b = new CraftBench(CraftKind.Wings, Table().Where(r => r.Group == CraftRecipe.Wings));
            Assert.IsNull(b.Recipe);
            Assert.IsNull(b.Put(0, bag.At(0), bag.At, bag.Have, 0));
            Assert.IsNull(b.Put(1, bag.At(1), bag.At, bag.Have, 0));
            Assert.IsFalse(b.Ready, "chưa có mảnh");
            Assert.AreEqual(SmithSpec.NotEnough, b.StartCheck());
            Assert.IsNull(b.Put(2, bag.At(2), bag.At, bag.Have, 0));
            Assert.AreEqual(14, b.Recipe.Id);
            Assert.IsTrue(b.Ready);
            Assert.AreEqual(CraftSpec.NotSuitable, b.Put(3, bag.At(3), bag.At, bag.Have, 0), "hai mảnh cùng vai, lưới đầy");
        }

        [Test]
        public void Menu_labels_map_to_actions()
        {
            Assert.AreEqual(CraftAction.Wings, CraftMenu.ActionOf("Chế tạo cánh", out _));
            Assert.AreEqual(CraftAction.IceSword, CraftMenu.ActionOf("Chế Băng Kiếm", out _));
            Assert.AreEqual(CraftAction.ExchangeMenu, CraftMenu.ActionOf("Đổi Băng Tâm lấy bình rỗng", out _));
            Assert.AreEqual(CraftAction.GearType, CraftMenu.ActionOf("Vũ khí", out int type));
            Assert.AreEqual(2, type);
            Assert.AreEqual(CraftAction.GearTier, CraftMenu.ActionOf("Bậc III (Lv 101)", out int tier));
            Assert.AreEqual(2, tier);
            Assert.AreEqual(CraftAction.Exchange, CraftMenu.ActionOf("Đổi hết", out int times));
            Assert.AreEqual(0, times);
            CraftMenu.ActionOf("Đổi 5 bình", out times);
            Assert.AreEqual(5, times);
            Assert.AreEqual(CraftAction.None, CraftMenu.ActionOf("Chế tạo trang bị", out _), "menu con của server");
            Assert.AreEqual(CraftAction.None, CraftMenu.ActionOf("Nâng cấp [Thường]", out _));
            Assert.AreEqual(CraftAction.None, CraftMenu.ActionOf("Bậc I", out _));
        }

        [Test]
        public void Client_menus_match_the_original_npc_text()
        {
            List<CraftRecipe> tiers = CraftMenu.Tiers(Table(), "Nhẫn");
            CollectionAssert.AreEqual(new[] { 10, 11, 12 }, tiers.Select(r => r.Id));
            Assert.AreEqual("Chế tạo Nhẫn cần:\nBậc I: Quặng Bậc 1 x24, Linh Thạch Bậc 1 x24, 2.400 Xu\nBậc II: Quặng Bậc 2 x24, Linh Thạch Bậc 2 x24, 26.500 Xu\n"
                + "Bậc III: Quặng Bậc 3 x24, Linh Thạch Bậc 3 x24, 90.000 Xu", CraftMenu.TierText(tiers, "Nhẫn"));
            CollectionAssert.AreEqual(new[] { "Bậc I (Lv 21)", "Bậc II (Lv 51)", "Bậc III (Lv 101)" }, CraftMenu.TierRows(tiers, "Nhẫn").Select(r => r.Label));
            CraftRecipe ex = CraftMenu.ExchangeRecipe(Table());
            Assert.AreEqual("Đổi 8 Băng Tâm lấy 1 Bình Huyết Linh (Rỗng). Bạn đang có 8 Băng Tâm.", CraftMenu.ExchangeText(ex, "Bình Huyết Linh (Rỗng)", 8));
            CollectionAssert.AreEqual(new[] { "Đổi 1 bình", "Đổi 5 bình", "Đổi hết" }, CraftMenu.ExchangeMenuRows.Select(r => r.Label));
            CollectionAssert.AreEqual(new[] { "Chế tạo cánh", "Chế tạo trang bị", "Chế Băng Kiếm", "Đổi Băng Tâm lấy bình rỗng" }, CraftMenu.Root.Select(r => r.Label));
            CollectionAssert.AreEqual(new[] { "Nón", "Áo", "Vũ khí", "Nhẫn" }, CraftMenu.GearTypeRows.Select(r => r.Label));
            Assert.AreSame(CraftMenu.Root, SmithMenu.Sub(CraftMenu.RootRow), "Offline: Chế tạo trong menu gốc của Pháp sư");
            var ids = CraftMenu.Root.Concat(CraftMenu.GearTypeRows).Concat(CraftMenu.ExchangeMenuRows).Concat(CraftMenu.TierRows(tiers, "Nhẫn")).Select(r => r.Id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);
        }

        [Test]
        public void Remote_craft_sends_and_waits_out_unrelated_notices()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] body)>();
            var craft = new RemoteCraft(router, (op, body) => { sent.Add((op, body)); return true; });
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
            Assert.AreEqual(8, craft.Recipes.Count);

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
            craft.Craft(16, 0);
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Bạn nhận được thư").ToArray()));
            router.Dispatch(new Frame(Opcodes.S2C.CraftResult, CraftMessages.CraftResult(new CraftResultRow { Id = 16, Times = 3, Successes = 3, Items = { 16 } })));
            craft.Tick(10);
            Assert.IsNull(refused);
            Assert.AreEqual(3, done.Successes);
            Assert.IsFalse(craft.Waiting);

            craft.Craft(10, 1);
            craft.Reset();
            Assert.IsFalse(craft.Waiting);
            Assert.IsNull(craft.Recipes);
            Assert.IsTrue(craft.EnsureRecipes());
            Assert.AreEqual(Opcodes.C2S.CraftList, sent.Last().op, "phiên mới hỏi lại bảng");
        }

        [Test]
        public void A_refused_list_is_asked_again()
        {
            var router = new PacketRouter();
            int asks = 0;
            var craft = new RemoteCraft(router, (op, body) => { if (op == Opcodes.C2S.CraftList) asks++; return true; });
            craft.EnsureRecipes();
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Hãy lại gần Pháp sư").ToArray()));
            craft.EnsureRecipes();
            Assert.AreEqual(2, asks);
            Assert.IsFalse(craft.Craft(70000, 1), "mã ngoài u16");
        }
    }
}
