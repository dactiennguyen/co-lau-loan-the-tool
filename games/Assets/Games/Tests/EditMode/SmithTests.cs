using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Smith;
using Games.Core.SmithNpc;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Cửa sổ Pháp sư: trạng thái <see cref="SmithBench"/>, menu NPC 161, <see cref="RemoteSmith"/> (captures/evidence-smith-0212).</summary>
    public class SmithTests
    {
        const int Sword = 6, Hat = 7, Slime = 423, Stone1 = 411, Stone3 = 413, Charm = 35, Transmuter = 616, Potion = 1;

        static ItemDef Def(int id) => id switch
        {
            Sword => new ItemDef { id = id, type = 2, name = "Kiếm sắt" },
            Hat => new ItemDef { id = id, type = 0, name = "Nón" },
            Slime => new ItemDef { id = id, type = 5, name = "Thú cưng Slime" },
            _ => new ItemDef { id = id, type = 99, name = "Vật phẩm " + id, stack = 999 },
        };

        static SmithBench Bench(SmithMode mode) => new SmithBench(mode, Def);

        static ItemStack It(int id, int qty = 1, int plus = 0, bool locked = false) => new ItemStack { ItemId = id, Quantity = qty, Plus = plus, Locked = locked };

        [Test]
        public void Window_labels_follow_the_menu_button()
        {
            Assert.AreEqual("Nâng cấp [thường]", Bench(SmithMode.Upgrade).Title);
            Assert.AreEqual("Nâng cấp [cẩn thận]", Bench(SmithMode.Careful).Title);
            Assert.AreEqual("Luyện đá", Bench(SmithMode.Fuse).Title);
            Assert.AreEqual("Luyện", Bench(SmithMode.Fuse).StartLabel, "nút ghi việc của cửa sổ");
            Assert.AreEqual("Tách đá", Bench(SmithMode.Split).StartLabel);
            Assert.AreEqual(SmithSpec.UpgradeSlots, Bench(SmithMode.Upgrade).GridSize);
            Assert.AreEqual(SmithSpec.FuseSlots, Bench(SmithMode.Fuse).GridSize);
            Assert.AreEqual(0, Bench(SmithMode.Split).GridSize);
            Assert.IsFalse(Bench(SmithMode.Split).HasRightSlot);
            Assert.IsFalse(Bench(SmithMode.Fuse).HasRightSlot);
            Assert.IsTrue(Bench(SmithMode.Transmute).HasRightSlot);
            Assert.AreEqual(Bench(SmithMode.Upgrade).Prompt, Bench(SmithMode.Upgrade).Text);
            Assert.AreEqual("Đang nâng cấp [thường]...", Bench(SmithMode.Upgrade).BusyText);
        }

        [Test]
        public void Upgrade_puts_gear_left_stones_and_one_charm_in_the_grid()
        {
            SmithBench b = Bench(SmithMode.Careful);
            ItemStack sword = It(Sword, 1, 2), stones = It(Stone3, 5), charms = It(Charm, 3);
            Assert.AreEqual(SmithError.None, b.Put(7, sword, 1));
            Assert.AreEqual(7, b.Main.Slot);
            Assert.IsNull(b.Shown(7, sword), "món đã đặt biến khỏi túi");
            Assert.AreEqual(SmithError.ItemChanged, b.Put(7, sword, 1), "không đặt một món hai lần");

            Assert.IsTrue(b.CanPickMany(12, stones));
            Assert.AreEqual(5, b.MaxMore(12, stones));
            Assert.AreEqual(SmithError.None, b.Put(12, stones, 3));
            Assert.AreEqual(3, b.GridUnits);
            Assert.AreEqual(2, b.Shown(12, stones).Quantity, "đá trừ từng viên");
            Assert.AreEqual(5, stones.Quantity, "túi không đổi");
            Assert.AreEqual(SmithError.None, b.Put(12, stones, 1));
            Assert.AreEqual(1, b.Shown(12, stones).Quantity);
            Assert.IsFalse(b.CanPickMany(12, stones), "còn 1 viên: không có Chọn nhiều");

            Assert.AreEqual(SmithError.None, b.Put(20, charms, 1));
            Assert.AreEqual(SmithError.None, b.Put(21, It(Charm + 1, 2), 1));
            Assert.AreEqual(1, b.Grid.FindAll(p => p.Role == SmithRole.Charm).Count, "bùa mới thay bùa cũ");
            Assert.AreEqual(SmithError.NotSuitable, b.Put(30, It(Potion, 1), 1));
            Assert.AreEqual(SmithError.NotSuitable, b.Put(31, It(Transmuter), 1));

            SmithRequest q = b.Request(false);
            Assert.AreEqual(SmithJob.Upgrade, q.Job);
            Assert.IsTrue(q.Careful);
            Assert.IsFalse(q.Start);
            Assert.AreEqual(7, q.Item);
            Assert.AreEqual(21, q.Charm);
            CollectionAssert.AreEqual(new[] { (12, 4) }, q.Stones, "đá cùng ô gộp lại");
        }

        [Test]
        public void Upgrade_grid_holds_at_most_18_stones()
        {
            SmithBench b = Bench(SmithMode.Upgrade);
            ItemStack many = It(Stone1, 30);
            Assert.AreEqual(18, b.MaxMore(3, many));
            Assert.AreEqual(SmithError.None, b.Put(3, many, 18));
            Assert.AreEqual(0, b.MaxMore(3, many));
            Assert.AreEqual(SmithError.GridFull, b.Put(3, many, 1));
            Assert.AreEqual("Tối đa 18 viên đá", SmithErrorText.Of(SmithError.GridFull, b.GridSize));
            Assert.AreEqual(18, b.GridUnits);
        }

        static SmithQuote Preview(SmithJob job, params ItemRow[] rows)
        {
            var q = new SmithQuote { Job = job, Ready = true, Text = "x" };
            q.Preview.AddRange(rows);
            return q;
        }

        [Test]
        public void Coming_items_follow_the_quote_and_leave_with_the_placed_gear()
        {
            SmithBench s = Bench(SmithMode.Split);
            Assert.AreEqual(SmithError.None, s.Put(0, It(Sword, plus: 5), 1));
            s.Quote(Preview(SmithJob.Split, new ItemRow { ItemId = Stone1, Quantity = 3 }, new ItemRow { ItemId = Stone3, Quantity = 1 }));
            Assert.AreEqual(2, s.Coming.Count);
            s.Quote(new SmithQuote { Job = SmithJob.Split, Text = "Cần chọn trang bị đã nâng cấp" });
            Assert.AreEqual(0, s.Coming.Count, "server từ chối: không vẽ đá của báo giá cũ");
            s.Quote(Preview(SmithJob.Split, new ItemRow { ItemId = Stone1, Quantity = 3 }));
            Assert.AreEqual(SmithError.None, s.Put(1, It(Hat, plus: 2), 1));
            Assert.AreEqual(0, s.Coming.Count, "đổi trang bị: chờ báo giá mới");
            s.Quote(Preview(SmithJob.Split, new ItemRow { ItemId = Stone1, Quantity = 3 }));
            var done = new SmithResult { Job = SmithJob.Split, Success = true };
            done.Items.Add(new ItemRow { Slot = 1, ItemId = Hat, Quantity = 1 });
            done.Items.Add(new ItemRow { Slot = 2, ItemId = Stone1, Quantity = 3 });
            s.Result(done, null);
            Assert.AreEqual(0, s.Coming.Count, "lưới đang hiện đá vừa nhận");
            Assert.AreEqual(1, s.Grid.Count);
        }

        [TestCase(12, 8, 6)]
        [TestCase(18, 8, 6)]
        [TestCase(24, 8, 8)]
        [TestCase(18, 6, 6)]
        [TestCase(5, 8, 5)]
        [TestCase(13, 8, 8)]
        public void Grid_columns_fill_every_row_when_they_can(int cells, int max, int columns) =>
            Assert.AreEqual(columns, Games.UI.Specs.HudSmithSpec.Cells.EvenColumns(cells, max));

        [Test]
        public void Transmute_split_and_fuse_rules()
        {
            SmithBench t = Bench(SmithMode.Transmute);
            Assert.AreEqual(SmithError.None, t.Put(1, It(Sword, 1, 9), 1));
            Assert.AreEqual(SmithError.None, t.Put(2, It(Sword, 1, 0), 1));
            Assert.AreEqual(1, t.Main.Slot);
            Assert.AreEqual(2, t.Target.Slot);
            Assert.AreSame(t.Target.Item, t.RightItem);
            Assert.AreEqual(SmithError.TransmuteNeed, t.Put(3, It(Stone1, 2), 1));
            Assert.AreEqual(SmithError.None, t.Put(4, It(Transmuter), 1));
            SmithRequest q = t.Request(true);
            Assert.AreEqual(SmithJob.Transmute, q.Job);
            Assert.AreEqual((1, 2, 4), (q.Item, q.Target, q.Transmuter));

            SmithBench s = Bench(SmithMode.Split);
            Assert.AreEqual(SmithError.NotUpgraded, s.Put(1, It(Hat), 1));
            Assert.AreEqual(SmithError.NotSuitable, s.Put(2, It(Stone1, 2), 1));
            Assert.AreEqual(SmithError.None, s.Put(3, It(Hat, 1, 4), 1));
            Assert.AreEqual(SmithJob.Split, s.Request(false).Job);
            Assert.AreEqual(3, s.Request(false).Item);

            SmithBench f = Bench(SmithMode.Fuse);
            Assert.AreEqual(SmithError.NotSuitable, f.Put(1, It(Sword), 1));
            Assert.IsFalse(f.StartLit);
            Assert.AreEqual(SmithError.NothingPlaced, f.StartCheck());
            Assert.AreEqual(SmithError.None, f.Put(5, It(Stone1, 30), 24));
            Assert.AreEqual(SmithError.FuseGridFull, f.Put(6, It(Stone1, 3), 1));
            Assert.IsTrue(f.StartLit, "Luyện đá: nút sáng khi lưới có đá");
            Assert.AreEqual(SmithError.NotEnough, f.StartCheck(), "chưa có báo giá sẵn sàng");
            SmithRequest fq = f.Request(true);
            CollectionAssert.AreEqual(new[] { (5, 24) }, fq.Stones);
        }

        [Test]
        public void Split_and_transmute_results_keep_each_item_in_its_own_slot()
        {
            SmithBench s = Bench(SmithMode.Split);
            Assert.AreEqual(SmithError.None, s.Put(3, It(Hat, 1, 4), 1));
            var split = new SmithResult { Job = SmithJob.Split, Success = true };
            split.Items.Add(new ItemRow { Slot = 1, ItemId = Stone1, Quantity = 6 });
            split.Items.Add(new ItemRow { Slot = 3, ItemId = Hat, Quantity = 1 });
            split.Items.Add(new ItemRow { Slot = 5, ItemId = Stone1 + 1, Quantity = 2 });
            s.Result(split, row => It((int)row.ItemId, row.Quantity, row.Plus));
            Assert.AreEqual((3, Hat), (s.Main.Slot, s.Main.Item.ItemId), "đá ở ô túi trước không chiếm ô trang bị");
            CollectionAssert.AreEqual(new[] { 1, 5 }, s.Grid.ConvertAll(p => p.Slot));

            SmithBench t = Bench(SmithMode.Transmute);
            Assert.AreEqual(SmithError.None, t.Put(4, It(Sword, 1, 3), 1));
            Assert.AreEqual(SmithError.None, t.Put(2, It(Sword, 1, 0), 1));
            var moved = new SmithResult { Job = SmithJob.Transmute, Success = true };
            moved.Items.Add(new ItemRow { Slot = 2, ItemId = Sword, Quantity = 1, Plus = 3 });
            moved.Items.Add(new ItemRow { Slot = 4, ItemId = Sword, Quantity = 1 });
            t.Result(moved, row => It((int)row.ItemId, row.Quantity, row.Plus));
            Assert.AreEqual((4, 0), (t.Main.Slot, t.Main.Item.Plus), "nguồn vẫn ở bên trái");
            Assert.AreEqual((2, 3), (t.Target.Slot, t.Target.Item.Plus));
            Assert.AreEqual((0, 3), t.TargetFlash);
        }

        [Test]
        public void Switching_the_upgrade_kind_keeps_the_placed_items()
        {
            SmithBench b = Bench(SmithMode.Upgrade);
            ItemStack gear = It(Sword, 1, 3), stone = It(Stone1, 9);
            Assert.AreEqual(SmithError.None, b.Put(1, gear, 1));
            Assert.AreEqual(SmithError.None, b.Put(5, stone, 4));
            SmithBench c = b.OtherUpgrade();
            Assert.AreEqual(SmithMode.Careful, c.Mode);
            Assert.IsFalse(c.Ready, "chờ báo giá của kiểu mới");
            SmithRequest q = c.Request(false);
            Assert.IsTrue(q.Careful);
            Assert.AreEqual(1, q.Item);
            CollectionAssert.AreEqual(new[] { (5, 4) }, q.Stones);
            Assert.AreEqual(SmithMode.Upgrade, c.OtherUpgrade().Mode);
        }

        [Test]
        public void Spirit_windows_open_from_the_linh_thu_menu_and_take_one_item_per_role()
        {
            CollectionAssert.AreEqual(new[] { "Khai Linh", "Tẩy Linh", "Phóng sinh", "Tẩy cánh, cải trang" }, System.Linq.Enumerable.Select(SmithNpcMenu.PetRows, r => r.Label));
            Assert.AreSame(SmithNpcMenu.PetRows, SmithNpcMenu.Sub(SmithNpcMenu.PetRow));
            Assert.AreEqual(SmithMode.SpiritOpen, SmithMenu.ModeOf("Khai Linh"));
            Assert.AreEqual(SmithMode.SpiritWash, SmithMenu.ModeOf("Tẩy Linh"));
            Assert.AreEqual(SmithMode.SpiritRelease, SmithMenu.ModeOf("Phóng sinh"));
            Assert.IsNull(SmithMenu.ModeOf("Linh thú & cánh"));
            SmithBench o = Bench(SmithMode.SpiritOpen), w = Bench(SmithMode.SpiritWash), r = Bench(SmithMode.SpiritRelease);
            Assert.AreEqual(("Khai Linh", 2, SmithJob.SpiritOpen), (o.Title, o.GridSize, o.Job));
            Assert.AreEqual(("Tẩy Linh", 3, SmithJob.SpiritWash), (w.Title, w.GridSize, w.Job));
            Assert.AreEqual(("Phóng sinh", 1, SmithJob.SpiritRelease), (r.Title, r.GridSize, r.Job));
            Assert.AreEqual(SmithSpec.Window.SpiritOpenPrompt, o.Text);
            Assert.IsTrue(o.IsGrid && o.IsPair && !o.HasRightSlot);
            Assert.AreEqual("Tẩy Linh", w.StartLabel);

            // Cửa sổ trống vẫn hỏi server (0 ô): lời lúc trống theo luật smith.spirit đang chạy, không phải lời viết sẵn.
            Assert.IsTrue(o.Empty && o.AsksWhenEmpty);
            CollectionAssert.AreEqual(new byte[] { 0, 0, 0 }, SmithMessages.Request(o.Request(false)));
            o.Quote(new SmithQuote { Job = SmithJob.SpiritOpen, Text = "Khai Linh: 1 thú cưng và 2 Khai Linh Đan" });
            Assert.AreEqual("Khai Linh: 1 thú cưng và 2 Khai Linh Đan", o.Text);
            o.ShowPrompt(); // lấy hết món ra: giữ lời server, không về lời viết sẵn
            Assert.AreEqual("Khai Linh: 1 thú cưng và 2 Khai Linh Đan", o.Text);
            o.Quote(new SmithQuote { Job = SmithJob.SpiritWash, Text = "Tẩy Linh" }); // trả lời muộn của cửa sổ trước
            Assert.AreEqual("Khai Linh: 1 thú cưng và 2 Khai Linh Đan", o.Text);
            Assert.IsFalse(Bench(SmithMode.Upgrade).AsksWhenEmpty);

            // Khai Linh: thú + một chồng vật phẩm; món cùng vai thay món cũ. Client không biết mã Khai Linh Đan (server giữ, admin sửa
            // được): mọi vật phẩm không phải trang bị vào ô thứ hai, lần hỏi giá của server báo sai món.
            Assert.AreEqual(SmithError.NotSuitable, o.Put(0, It(Sword), 1));
            Assert.IsFalse(o.CanPickMany(9, It(Stone1, 5)), "ô thứ hai lấy cả chồng: không có Chọn nhiều");
            Assert.AreEqual(SmithError.None, o.Put(0, It(718), 1));
            Assert.AreEqual(SmithError.None, o.Put(1, It(Slime), 1));
            Assert.AreEqual(SmithError.None, o.Put(2, It(717, 5), 1));
            Assert.AreEqual(SmithError.None, o.Put(3, It(717, 2), 1));
            Assert.AreEqual(2, o.Grid.Count);
            Assert.AreEqual(2, o.Grid[1].Item.Quantity);
            SmithRequest q = o.Request(true);
            Assert.AreEqual(Opcodes.C2S.SmithSpirit, q.Opcode);
            CollectionAssert.AreEqual(new[] { 1, 3 }, q.Slots);
            CollectionAssert.AreEqual(new byte[] { 1, 0, 2, 1, 3 }, SmithMessages.Request(q));

            // Tẩy Linh: thú và hai chồng vật phẩm khác mã (server nhận Tẩy Linh Phù, Định Linh Phù); chồng cùng mã thay chồng cũ, chồng
            // thứ ba thay chồng đặt trước nhất.
            Assert.AreEqual(3, w.GridSize);
            Assert.AreEqual(SmithError.None, w.Put(4, It(Slime), 1));
            Assert.AreEqual(SmithError.None, w.Put(6, It(719, 3), 1));
            Assert.AreEqual(SmithError.None, w.Put(5, It(718, 2), 1));
            Assert.AreEqual(SmithError.NotSuitable, w.Put(7, It(Sword), 1));
            CollectionAssert.AreEqual(new[] { 4, 6, 5 }, w.Request(false).Slots);
            Assert.AreEqual(SmithError.None, w.Put(8, It(719, 1), 1));
            CollectionAssert.AreEqual(new[] { 4, 5, 8 }, w.Request(false).Slots);
            Assert.AreEqual(SmithError.None, w.Put(9, It(717, 1), 1));
            CollectionAssert.AreEqual(new[] { 4, 8, 9 }, w.Request(false).Slots);

            // Phóng sinh: chỉ thú cưng, đặt thú khác thì thay.
            Assert.AreEqual(SmithError.NotSuitable, r.Put(0, It(717), 1));
            Assert.AreEqual(SmithError.None, r.Put(1, It(Slime), 1));
            Assert.AreEqual(SmithError.None, r.Put(2, It(Slime), 1));
            CollectionAssert.AreEqual(new[] { 2 }, r.Request(false).Slots);
            r.Result(new SmithResult { Job = SmithJob.SpiritRelease, Success = true }, null);
            Assert.AreEqual(SmithSpec.FuseOk, r.Text, "server không gửi lời thì dùng lời chung");
            Assert.AreEqual(0, r.Grid.Count);
            r.Result(new SmithResult { Job = SmithJob.SpiritRelease, Success = true, Text = "Đã phóng sinh Thú cưng Slime" }, null);
            Assert.AreEqual("|2|Đã phóng sinh Thú cưng Slime", r.Text, "Linh thú hiện lời của server");
        }

        [Test]
        public void Spirit_wash_with_keep_charm_asks_which_line_then_sends_it()
        {
            SmithBench w = Bench(SmithMode.SpiritWash);
            w.Put(1, It(Slime, plus: 5), 1);
            w.Put(2, It(718, 2), 1);
            w.Put(3, It(719, 1), 1);
            Assert.AreEqual(-1, w.Request(false).Keep);
            CollectionAssert.AreEqual(new byte[] { 0, 1, 3, 1, 2, 3 }, SmithMessages.Request(w.Request(false)), "chưa chọn: không có byte dòng");

            // Server trả các dòng giữ được: cửa sổ phải hỏi trước khi Kết hợp.
            w.Quote(new SmithQuote
            {
                Job = SmithJob.SpiritWash, Text = "Tẩy Linh: Thú cưng Slime +5\nChọn dòng Khai Linh giữ lại bằng Định Linh Phù",
                Choices = new List<string> { "9% sức tấn công (về +3)", "6% kinh nghiệm (về +2)" },
            });
            Assert.IsTrue(w.NeedsChoice);
            Assert.IsFalse(w.Ready);
            CollectionAssert.AreEqual(new[] { "9% sức tấn công (về +3)", "6% kinh nghiệm (về +2)" }, w.Choices);

            w.ChooseKeep(1);
            Assert.AreEqual(1, w.Request(false).Keep);
            CollectionAssert.AreEqual(new byte[] { 1, 1, 3, 1, 2, 3, 1 }, SmithMessages.Request(w.Request(true)));
            w.Quote(new SmithQuote { Job = SmithJob.SpiritWash, Ready = true, Text = "Giữ 6% kinh nghiệm, về +2" });
            Assert.IsFalse(w.NeedsChoice);
            Assert.IsTrue(w.Ready);
            Assert.AreEqual(1, w.Request(true).Keep, "dòng đã chọn giữ tới lúc Kết hợp");

            // Đổi món thì chọn lại.
            w.Put(4, It(718, 1), 1);
            Assert.AreEqual(-1, w.Request(false).Keep);
            w.ChooseKeep(0);
            w.Result(new SmithResult { Job = SmithJob.SpiritWash, Success = true, Text = "Tẩy Linh thành công!" }, null);
            Assert.AreEqual(-1, w.Request(false).Keep);
            Assert.IsFalse(w.NeedsChoice);

            // Khai Linh không gửi byte dòng.
            SmithBench o = Bench(SmithMode.SpiritOpen);
            o.Put(1, It(Slime), 1);
            CollectionAssert.AreEqual(new byte[] { 0, 0, 1, 1 }, SmithMessages.Request(o.Request(false)));
        }

        [Test]
        public void Gear_wash_takes_one_wing_or_costume_and_one_charm_and_keeps_them_placed()
        {
            const int Wing = 396, Costume = 799, WingCharm = 831, FaceCharm = 832;
            var b = new SmithBench(SmithMode.GearWash, id => id == Wing ? new ItemDef { id = id, type = SmithSpec.WingType, name = "Cánh Quỷ" }
                : id == Costume ? new ItemDef { id = id, type = SmithSpec.CostumeType, name = "Cải trang" } : Def(id));
            Assert.AreEqual(SmithMode.GearWash, SmithMenu.ModeOf("Tẩy cánh, cải trang"));
            Assert.AreEqual(SmithError.NotSuitable, b.Put(9, It(Sword), 1));
            Assert.AreEqual(SmithError.NotSuitable, b.Put(9, It(Slime), 1));
            Assert.AreEqual(0, b.Grid.Count);

            // Đặt món cùng vai thì thay món cũ, phù đặt lại cũng vậy.
            Assert.AreEqual(SmithError.None, b.Put(1, It(Wing, plus: 9), 1));
            Assert.AreEqual(SmithError.None, b.Put(2, It(WingCharm, 3), 1));
            Assert.AreEqual(SmithError.None, b.Put(3, It(Costume, plus: 4), 1));
            CollectionAssert.AreEquivalent(new[] { 2, 3 }, b.Request(false).Slots);
            Assert.AreEqual(SmithError.None, b.Put(4, It(FaceCharm, 2), 1));
            CollectionAssert.AreEquivalent(new[] { 3, 4 }, b.Request(false).Slots);
            Assert.AreEqual(Opcodes.C2S.SmithGearWash, b.Request(true).Opcode);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, SmithMessages.Request(b.Request(true)));

            // Lời của server có chỉ số mới; món và phù ở lại, hỏi giá xong bấm tiếp được.
            b.Quote(new SmithQuote { Job = SmithJob.GearWash, Ready = true, Text = "Tẩy chỉ số" });
            b.Result(new SmithResult
            {
                Job = SmithJob.GearWash, Success = true, Text = "Tẩy thành công! Cải trang +4: sinh lực +150",
                Items = { new ItemRow { Slot = 3, ItemId = Costume, Quantity = 1, Plus = 4 }, new ItemRow { Slot = 4, ItemId = FaceCharm, Quantity = 1 } },
            }, null);
            Assert.IsTrue(b.AsksAfterResult);
            Assert.AreEqual(SmithError.NotEnough, b.StartCheck(), "chờ lần hỏi giá sau kết quả");
            b.Quote(new SmithQuote { Job = SmithJob.GearWash, Ready = true, Text = "Tẩy chỉ số" });
            Assert.AreEqual("|2|Tẩy thành công! Cải trang +4: sinh lực +150", b.Text);
            Assert.AreEqual(SmithError.None, b.StartCheck());
            CollectionAssert.AreEquivalent(new[] { 3, 4 }, b.Request(true).Slots);

            // Túi tới sau: cùng cấp +, cùng số lượng mà khác chỉ số, khoá thì món trong lưới đổi theo.
            Assert.IsFalse(b.SyncPlaced(slot => slot == 3 ? It(Costume, plus: 4, locked: true).Stat(9, 77) : It(FaceCharm, 1)));
            ItemStack washed = b.Grid.Find(p => p.Slot == 3).Item;
            Assert.AreEqual((true, 77), (washed.Locked, washed.Stats[0].Value));

            // Hết phù: ô túi trống thì bỏ phù ra.
            Assert.IsTrue(b.SyncPlaced(slot => slot == 3 ? It(Costume, plus: 4) : null));
            Assert.AreEqual(1, b.Grid.Count);
            // Lần hỏi lại vì hết phù không xoá các dòng vừa tẩy ra; hỏi trước, hỏi sau đều thiếu phù thì chỉ ghi một lần.
            b.Quote(new SmithQuote { Job = SmithJob.GearWash, Text = "Cần 1 Tẩy Diện Phù" });
            Assert.AreEqual("|2|Tẩy thành công! Cải trang +4: sinh lực +150\n|0|Cần 1 Tẩy Diện Phù", b.Text);
            Assert.IsFalse(b.Ready);
            Assert.AreEqual(SmithError.None, b.Put(5, It(FaceCharm, 1), 1));
            b.Quote(new SmithQuote { Job = SmithJob.GearWash, Ready = true, Text = "Tẩy chỉ số" });
            Assert.AreEqual("Tẩy chỉ số", b.Text, "đặt phù mới: lời hỏi thường");
            b.Result(new SmithResult { Job = SmithJob.GearWash, Success = true, Text = "Tẩy thành công! x", Items = { new ItemRow { Slot = 3, ItemId = Costume, Quantity = 1, Plus = 4 } } }, null);
            Assert.IsTrue(b.SyncPlaced(slot => slot == 3 ? It(Costume, plus: 4) : null));
            for (int i = 0; i < 2; i++) b.Quote(new SmithQuote { Job = SmithJob.GearWash, Text = "Cần 1 Tẩy Diện Phù" });
            Assert.AreEqual("|2|Tẩy thành công! x\n|0|Cần 1 Tẩy Diện Phù", b.Text);
            // Thất bại: cửa sổ trống như Tẩy Linh.
            b.Result(new SmithResult { Job = SmithJob.GearWash, Success = false, Text = "Cần 1 Tẩy Diện Phù" }, null);
            Assert.IsFalse(b.AsksAfterResult);
            Assert.AreEqual(0, b.Grid.Count);
        }

        [Test]
        public void Spirit_open_keeps_the_pet_and_pills_placed_for_the_next_press()
        {
            SmithBench o = Bench(SmithMode.SpiritOpen);
            Assert.AreEqual(SmithError.None, o.Put(1, It(Slime, plus: 2), 1));
            Assert.AreEqual(SmithError.None, o.Put(3, It(717, 5), 1));
            o.Quote(new SmithQuote { Job = SmithJob.SpiritOpen, Ready = true, Text = "Khai Linh: Thú cưng Slime +2" });

            // Thành công: thú (bản +3 server trả) và chồng đan ở lại đúng ô, gói gửi lại đúng hai ô; cửa sổ hỏi giá ngay.
            o.Result(new SmithResult
            {
                Job = SmithJob.SpiritOpen, Success = true, Text = "Khai Linh thành công! Thú cưng Slime +3: thêm 3% phòng thủ",
                Items = { new ItemRow { Slot = 1, ItemId = Slime, Quantity = 1, Plus = 3 } },
            }, null);
            Assert.IsTrue(o.AsksAfterResult);
            Assert.AreEqual(2, o.Grid.Count);
            Assert.IsTrue(o.Grid.TrueForAll(p => p.Role == SmithRole.Stone));
            Assert.AreEqual(3, o.Grid.Find(p => p.Slot == 1).Item.Plus);
            CollectionAssert.AreEqual(new[] { 1, 3 }, o.Request(true).Slots);
            Assert.AreEqual(SmithError.NotEnough, o.StartCheck(), "chờ lần hỏi giá sau kết quả");

            // Còn nâng được: giữ lời "thành công", nút sẵn sàng.
            o.Quote(new SmithQuote { Job = SmithJob.SpiritOpen, Ready = true, Text = "Khai Linh: Thú cưng Slime +3" });
            Assert.AreEqual("|2|Khai Linh thành công! Thú cưng Slime +3: thêm 3% phòng thủ", o.Text);
            Assert.AreEqual(SmithError.None, o.StartCheck());

            // Túi tới sau: chồng đan còn 4.
            Func<int, ItemStack> bag = slot => slot == 1 ? It(Slime, plus: 3) : slot == 3 ? It(717, 4) : null;
            Assert.IsFalse(o.SyncPlaced(bag));
            Assert.AreEqual(4, o.Grid.Find(p => p.Slot == 3).Item.Quantity);

            // Lần cuối (+8): server báo hết cấp, lời thêm bên dưới lời thành công.
            o.Result(new SmithResult { Job = SmithJob.SpiritOpen, Success = true, Text = "Khai Linh thành công! Thú cưng Slime +8" }, null);
            o.Quote(new SmithQuote { Job = SmithJob.SpiritOpen, Ready = false, Text = "Thú cưng Slime +8 đã đạt cấp tối đa (+8)" });
            Assert.AreEqual("|2|Khai Linh thành công! Thú cưng Slime +8\n|0|Thú cưng Slime +8 đã đạt cấp tối đa (+8)", o.Text);
            Assert.AreEqual(SmithError.NotEnough, o.StartCheck());
            o.Quote(new SmithQuote { Job = SmithJob.SpiritOpen, Ready = false, Text = "lần hỏi thường" });
            Assert.AreEqual("lần hỏi thường", o.Text, "chỉ một lần hỏi sau kết quả");
            o.Result(new SmithResult { Job = SmithJob.SpiritOpen, Success = true, Text = "Khai Linh thành công!" }, null);
            o.SkipAfterResult(); // gửi không được
            o.Quote(new SmithQuote { Job = SmithJob.SpiritOpen, Ready = true, Text = "hỏi lại" });
            Assert.AreEqual("hỏi lại", o.Text, "lần hỏi sau kết quả không gửi được thì lần sau là lần thường");

            // Hết đan: ô túi trống thì bỏ đan ra, cửa sổ hỏi giá lại.
            Assert.IsTrue(o.SyncPlaced(slot => slot == 1 ? It(Slime, plus: 3) : null));
            Assert.AreEqual(1, o.Grid.Count);
            Assert.AreEqual(Slime, o.Grid[0].Item.ItemId);

            // Thất bại, Tẩy Linh, Phóng sinh: như trước, cửa sổ trống.
            o.Result(new SmithResult { Job = SmithJob.SpiritOpen, Success = false, Text = "Cần 1 Khai Linh Đan" }, null);
            Assert.IsFalse(o.AsksAfterResult);
            Assert.AreEqual(0, o.Grid.Count);
            SmithBench w = Bench(SmithMode.SpiritWash);
            w.Put(1, It(Slime, plus: 3), 1);
            w.Put(2, It(719, 2), 1);
            w.Result(new SmithResult { Job = SmithJob.SpiritWash, Success = true }, null);
            Assert.IsFalse(w.AsksAfterResult);
            Assert.AreEqual(0, w.Grid.Count);
        }

        /// <summary>Số admin sửa được (tỉ lệ, số Linh Châu) không viết sẵn ở client: lời lúc trống lấy của server, lấy hết món ra vẫn giữ.</summary>
        [Test]
        public void Empty_craft_windows_show_the_numbers_of_the_server()
        {
            StringAssert.DoesNotContain("%", SmithSpec.Window.RingMergePrompt);
            StringAssert.DoesNotContain("viên", SmithSpec.Window.ReelementPrompt);
            foreach ((SmithMode mode, SmithJob job, string text) in new[]
                     {
                         (SmithMode.RingMerge, SmithJob.RingMerge, "Ghép Nhẫn Luyện Ngục: 70% thành công, miễn phí"),
                         (SmithMode.Reelement, SmithJob.Reelement, "Đổi hệ: 1 trang bị và Linh Châu\nBậc 1, 21: 2 viên"),
                         (SmithMode.Fuse, SmithJob.Fuse, "Cần chọn đá số lượng 3 đến 20"),
                     })
            {
                SmithBench b = Bench(mode);
                Assert.IsTrue(b.Empty && b.AsksWhenEmpty, mode.ToString());
                b.Quote(new SmithQuote { Job = job, Text = text });
                Assert.AreEqual(text, b.Text);
                b.ShowPrompt();
                Assert.AreEqual(text, b.Text);
            }
            CollectionAssert.AreEqual(new byte[] { 0, 0 }, SmithMessages.Request(Bench(SmithMode.RingMerge).Request(false)));
        }

        [Test]
        public void Reelement_and_ring_merge_open_from_craft_as_three_and_two_slot_windows()
        {
            Assert.AreEqual(SmithMode.Reelement, SmithMenu.ModeOf("Đổi hệ trang bị"));
            Assert.AreEqual(SmithMode.RingMerge, SmithMenu.ModeOf("Ghép Nhẫn Luyện Ngục"));
            CollectionAssert.Contains(new List<string>(System.Linq.Enumerable.Select(SmithNpcMenu.CraftRows, r => r.Label)), "Ghép Nhẫn Luyện Ngục");
            SmithBench e = Bench(SmithMode.Reelement), m = Bench(SmithMode.RingMerge);
            Assert.AreEqual("Đổi hệ trang bị", e.Title);
            Assert.AreEqual("Ghép Nhẫn Luyện Ngục", m.Title);
            Assert.AreEqual(SmithSpec.Window.ReelementPrompt, e.Text);
            Assert.AreEqual(SmithSpec.Window.RingMergePrompt, m.Text);
            Assert.AreEqual(3, e.GridSize);
            Assert.AreEqual(2, m.GridSize);
            Assert.IsTrue(e.IsGrid);
            Assert.IsFalse(e.HasRightSlot);
            Assert.AreEqual("Ghép", m.StartLabel);
            Assert.AreEqual(SmithJob.Reelement, e.Job);
            Assert.AreEqual(SmithJob.RingMerge, m.Job);

            // Đổi hệ: 1 trang bị + tối đa 2 chồng Linh Châu cùng loại (khoá và không khoá); loại khác thay hết, chồng thứ ba thay chồng
            // đặt trước nhất, trang bị mới thay trang bị cũ.
            Assert.AreEqual(SmithError.NotSuitable, e.Put(0, It(Potion), 1));
            Assert.AreEqual(SmithError.None, e.Put(1, It(Sword, plus: 3), 1));
            Assert.AreEqual(SmithError.None, e.Put(2, It(19, 5), 1));
            Assert.AreEqual(SmithError.None, e.Put(3, It(20, 4), 1));
            Assert.AreEqual(SmithError.AlreadyPicked, e.Put(3, It(20, 4), 1));
            Assert.AreEqual(2, e.Grid.Count);
            Assert.IsNull(e.Shown(3, It(20, 4)));
            Assert.IsNotNull(e.Shown(2, It(19, 5)));
            Assert.AreEqual(SmithError.None, e.Put(4, It(20, 2, locked: true), 1));
            Assert.AreEqual(3, e.Grid.Count);
            Assert.AreEqual(SmithError.None, e.Put(5, It(20, 1), 1));
            CollectionAssert.AreEqual(new[] { 1, 4, 5 }, e.Request(false).Slots);
            Assert.AreEqual(SmithError.None, e.Put(6, It(Sword), 1));
            Assert.AreEqual(SmithError.None, e.Put(3, It(20, 4), 1));
            CollectionAssert.AreEqual(new[] { 5, 6, 3 }, e.Request(false).Slots);
            Assert.AreEqual(SmithError.None, e.Put(1, It(Sword, plus: 3), 1));
            Assert.AreEqual(SmithError.None, e.Put(2, It(19, 5), 1));
            Assert.AreEqual(2, e.Grid.Count);
            SmithRequest q = e.Request(false);
            Assert.AreEqual(Opcodes.C2S.SmithReelement, q.Opcode);
            CollectionAssert.AreEqual(new[] { 1, 2 }, q.Slots);
            Assert.AreEqual(SmithError.NothingPlaced, Bench(SmithMode.Reelement).StartCheck());
            Assert.AreEqual(SmithError.NotEnough, e.StartCheck());
            e.Quote(new SmithQuote { Job = SmithJob.Reelement, Ready = true, Text = "Đổi hệ: …" });
            Assert.AreEqual(SmithError.None, e.StartCheck());
            e.Result(new SmithResult { Job = SmithJob.Reelement, Success = true, Items = { new ItemRow { Slot = 1, ItemId = Sword, Quantity = 1, Element = 4 } } }, null);
            Assert.AreEqual(SmithSpec.FuseOk, e.Text);
            Assert.IsFalse(e.Ready);
            Assert.AreEqual(SmithRole.Received, e.Grid[0].Role);
            Assert.IsFalse(e.StartLit);

            // Ghép Nhẫn: chỉ nhẫn Luyện Ngục, tối đa 2.
            Assert.AreEqual(SmithError.NotSuitable, m.Put(0, It(Sword), 1));
            Assert.AreEqual(SmithError.None, m.Put(1, It(375), 1));
            Assert.AreEqual(SmithError.None, m.Put(2, It(375), 1));
            Assert.AreEqual(SmithError.Enough, m.Put(3, It(402), 1));
            CollectionAssert.AreEqual(new[] { 1, 2 }, m.Request(true).Slots);
            m.Result(new SmithResult { Job = SmithJob.RingMerge, Success = false }, null);
            Assert.AreEqual(SmithSpec.FuseFail, m.Text);
            Assert.AreEqual(0, m.Grid.Count);
        }

        [Test]
        public void Charm_merge_takes_up_to_four_charms_of_one_kind()
        {
            SmithBench b = Bench(SmithMode.CharmMerge);
            Assert.AreEqual(SmithSpec.Window.CharmMergePrompt, b.Text);
            Assert.AreEqual(SmithError.NotSuitable, b.Put(0, It(Sword), 1));
            Assert.AreEqual(SmithError.NotSuitable, b.Put(0, It(ItemSpec.StoneFirst, 9), 1));
            Assert.IsTrue(b.CanPickMany(3, It(36, 10)));
            Assert.AreEqual(4, b.MaxMore(3, It(36, 10)));
            Assert.AreEqual(SmithError.None, b.Put(3, It(36, 10), 2));
            Assert.AreEqual(8, b.Shown(3, It(36, 10))!.Quantity);
            Assert.AreEqual(SmithError.CharmSameKind, b.Put(5, It(37, 4), 1), "khác cấp");
            Assert.AreEqual(SmithError.CharmSameKind, b.Put(6, It(SmithSpec.TransmuterFirst, 4), 1), "khác loại");
            Assert.AreEqual(SmithError.None, b.Put(3, It(36, 10), 1), "đặt thêm từ cùng một chồng");
            Assert.AreEqual(SmithError.None, b.Put(4, It(36, 1, locked: true), 1));
            Assert.AreEqual(SmithError.CharmGridFull, b.Put(3, It(36, 10), 1));
            CollectionAssert.AreEqual(new[] { (3, 3), (4, 1) }, b.Grid.ConvertAll(p => (p.Slot, p.Item.Quantity)), "mỗi chồng một dòng");
            SmithRequest q = b.Request(true);
            Assert.AreEqual(Opcodes.C2S.SmithCharm, q.Opcode);
            CollectionAssert.AreEqual(new[] { (3, 3), (4, 1) }, q.Stones);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 0, 3, 4, 0, 1 }, SmithMessages.Request(q));
            b.TakeOut(b.Grid[0]);
            CollectionAssert.AreEqual(new[] { (4, 1) }, b.Request(true).Stones, "Bỏ là bỏ cả dòng");
        }

        [Test]
        public void Charm_merge_takes_as_many_charms_as_the_server_allows()
        {
            SmithBench b = Bench(SmithMode.CharmMerge);
            b.CharmLimits = new Dictionary<int, int> { { 36, 6 }, { 37, 2 } };
            Assert.AreEqual(6, b.MaxMore(3, It(36, 10)));
            Assert.AreEqual(2, b.MaxMore(4, It(37, 10)));
            Assert.AreEqual(2, b.MaxMore(4, It(37, 3)), "túi có 3 vẫn chỉ đặt được 2");
            Assert.AreEqual(SmithSpec.CharmMergeSlots, b.MaxMore(5, It(SmithSpec.TransmuterFirst, 10)), "bùa server không gửi: như trước");
            Assert.AreEqual(SmithError.CharmGridFull, b.Put(3, It(36, 10), 7));
            Assert.AreEqual(SmithError.None, b.Put(3, It(36, 10), 4));
            Assert.AreEqual(SmithError.None, b.Put(5, It(36, 9, locked: true), 2));
            Assert.AreEqual(6, b.GridUnits);
            Assert.AreEqual(0, b.MaxMore(3, It(36, 10)));
            Assert.AreEqual("Tối đa 6 bùa mỗi lần ghép", SmithErrorText.Of(b.Put(3, It(36, 10), 1), b.Capacity(36)));
            CollectionAssert.AreEqual(new[] { (3, 4), (5, 2) }, b.Request(true).Stones);
            // Cửa sổ khác không đổi.
            Assert.AreEqual(SmithSpec.FuseSlots, Bench(SmithMode.Fuse).Capacity(ItemSpec.StoneFirst));
        }

        [Test]
        public void Remote_smith_keeps_the_latest_charm_limits()
        {
            var router = new PacketRouter();
            var smith = new RemoteSmith(router, (op, payload) => true);
            Assert.IsNull(smith.CharmLimits);
            router.Dispatch(new Frame(Opcodes.S2C.SmithCharmLimits, SmithMessages.CharmLimits(new Dictionary<int, int> { { 35, 5 } })));
            Assert.AreEqual(5, smith.CharmLimits![35]);
            smith.Reset();
            Assert.IsNull(smith.CharmLimits);
        }

        [Test]
        public void Charm_merge_puts_the_same_charms_back_once_the_bag_caught_up()
        {
            SmithBench b = Bench(SmithMode.CharmMerge);
            var bag = new List<ItemStack> { It(36, 5), It(37, 1), It(36, 9, locked: true) };
            b.Put(0, bag[0], 2);
            b.Quote(new SmithQuote { Job = SmithJob.CharmMerge, Ready = true, Text = "Tỉ lệ thành công: 50%" });
            Assert.AreEqual(SmithError.None, b.StartCheck());
            b.NoteStart(bag, bag.Count);
            Assert.IsFalse(b.Refill(bag, bag.Count), "chưa có kết quả");
            b.Result(new SmithResult { Job = SmithJob.CharmMerge, Success = false, Text = "Ghép thất bại, mất 1 bùa" }, null);
            Assert.AreEqual("|1|Ghép thất bại, mất 1 bùa", b.Text);
            Assert.IsFalse(b.Ready);
            Assert.IsFalse(b.Refill(bag, bag.Count), "túi chưa trừ bùa");
            bag[0] = It(36, 4);
            Assert.IsTrue(b.Refill(bag, bag.Count));
            CollectionAssert.AreEqual(new[] { (0, 2) }, b.Request(false).Stones);
            Assert.IsFalse(b.Ready, "chờ giá mới");
            b.Quote(new SmithQuote { Job = SmithJob.CharmMerge, Ready = true, Text = "Tỉ lệ thành công: 50%" });
            Assert.IsTrue(b.Ready);
            Assert.AreEqual("|1|Ghép thất bại, mất 1 bùa\n|0|Tỉ lệ thành công: 50%", b.Text);
            Assert.IsFalse(b.Refill(bag, bag.Count), "chỉ đặt lại một lần cho mỗi kết quả");

            // Hết bùa không khoá: không tự lấy bùa khoá, cửa sổ hiện bùa vừa nhận.
            b.NoteStart(bag, bag.Count);
            b.Result(new SmithResult { Job = SmithJob.CharmMerge, Success = true, Text = "Ghép thành công", Items = { new ItemRow { Slot = 1, ItemId = 37, Quantity = 1 } } }, null);
            bag[0] = It(36);
            Assert.IsFalse(b.Refill(bag, bag.Count));
            Assert.AreEqual("|2|Ghép thành công", b.Text);
            Assert.AreEqual(SmithRole.Received, b.Grid[0].Role);

            // Trộn 1 khoá + 3 không khoá: đặt lại đúng từng loại, thiếu một loại thì thôi, dù chồng kia còn nhiều.
            SmithBench m = Bench(SmithMode.CharmMerge);
            var mixed = new List<ItemStack> { It(36, 9, locked: true), It(36, 9) };
            void Merge(int locked, int unlocked)
            {
                m.ClearAll("");
                m.Put(0, mixed[0], 1);
                m.Put(1, mixed[1], 3);
                m.NoteStart(mixed, mixed.Count);
                m.Result(new SmithResult { Job = SmithJob.CharmMerge, Success = true, Text = "x" }, null);
                mixed[0] = It(36, locked, locked: true);
                mixed[1] = It(36, unlocked);
            }
            Merge(8, 6);
            Assert.IsTrue(m.Refill(mixed, mixed.Count));
            CollectionAssert.AreEqual(new[] { (0, 1), (1, 3) }, m.Request(false).Stones);
            Merge(7, 2);
            Assert.IsFalse(m.Refill(mixed, mixed.Count));

            // Bấm đặt món khác thì bỏ việc đặt lại.
            b.Put(2, bag[2], 2);
            b.NoteStart(bag, bag.Count);
            b.Result(new SmithResult { Job = SmithJob.CharmMerge, Success = false, Text = "x" }, null);
            Assert.AreEqual(SmithError.None, b.Put(1, It(37, 1), 1));
            bag[2] = It(36, 8, locked: true);
            Assert.IsFalse(b.Refill(bag, bag.Count));
        }

        [Test]
        public void Start_needs_left_item_and_a_ready_quote()
        {
            SmithBench b = Bench(SmithMode.Upgrade);
            Assert.AreEqual(SmithError.NothingPlaced, b.StartCheck(), "không có món ô trái: nút không làm gì");
            b.Put(7, It(Sword, 1, 2), 1);
            Assert.IsFalse(b.StartLit);
            Assert.AreEqual(SmithError.NotEnough, b.StartCheck());
            b.Quote(new SmithQuote { Ready = true, Text = "Tỉ lệ thành công: 80%" });
            Assert.IsTrue(b.StartLit);
            Assert.AreEqual(SmithError.None, b.StartCheck());
            Assert.AreEqual("Tỉ lệ thành công: 80%", b.Text);
            b.TakeOut(b.Main);
            Assert.IsTrue(b.Empty);
            b.ShowPrompt();
            Assert.IsFalse(b.Ready);
            Assert.AreEqual(b.Prompt, b.Text);
        }

        [Test]
        public void Upgrade_result_replaces_left_item_and_flashes_when_plus_rises()
        {
            SmithBench b = Bench(SmithMode.Upgrade);
            b.Put(7, It(Sword, 1, 2), 1);
            b.Put(12, It(Stone3, 3), 3);
            b.Quote(new SmithQuote { Ready = true });
            b.Previewed(new SmithPreview { Slot = 7, Plus = 3, Quality = Quality.Rare, Lines = { new SmithStatLine(4, "Tấn công", 25, 12) } });
            Assert.AreEqual(3, b.RightItem.Plus);
            Assert.AreEqual(37, b.RightItem.Stats[0].Value);
            b.Previewed(new SmithPreview { Slot = 8, Plus = 9 });
            Assert.AreEqual(3, b.RightItem.Plus, "xem trước của ô khác bỏ qua");

            b.Result(new SmithResult
            {
                Job = SmithJob.Upgrade, Success = true,
                Items = { new ItemRow { Slot = 7, ItemId = Sword, Plus = 3 } },
            }, null);
            Assert.AreEqual(SmithSpec.UpgradeOk, b.Text);
            Assert.AreEqual(3, b.Main.Item.Plus);
            Assert.AreEqual((2, 3), b.MainFlash);
            Assert.IsFalse(b.Ready);
            Assert.AreEqual(0, b.Grid.Count, "đá đã dùng");
            Assert.IsNull(b.RightItem);
            Assert.IsTrue(b.WantsPreviewAfterResult);
            b.QuietNextQuote();
            b.Quote(new SmithQuote { Ready = true, Text = "khác" });
            Assert.AreEqual(SmithSpec.UpgradeOk, b.Text, "lần hỏi lấy xem trước giữ chữ kết quả");
            b.ClearFlash();
            Assert.AreEqual((-1, -1), b.MainFlash);
        }

        [Test]
        public void Fuse_result_lists_received_items_and_turns_start_off()
        {
            SmithBench f = Bench(SmithMode.Fuse);
            f.Put(5, It(Stone1, 4), 4);
            f.Quote(new SmithQuote { Job = SmithJob.Fuse, Ready = true });
            f.Result(new SmithResult
            {
                Job = SmithJob.Fuse, Success = true,
                Items = { new ItemRow { Slot = 9, ItemId = Stone1 + 1, Quantity = 1, Locked = true } },
            }, null);
            Assert.AreEqual(SmithSpec.FuseOk, f.Text);
            Assert.AreEqual(1, f.Grid.Count);
            Assert.AreEqual(SmithRole.Received, f.Grid[0].Role);
            Assert.IsFalse(f.StartLit, "món nhận được đã về túi");
            Assert.IsTrue(f.Empty);
            Assert.AreEqual(SmithError.None, f.Put(5, It(Stone1, 4), 2));
            Assert.AreEqual(2, f.Grid.Count, "đặt món mới thì bỏ món nhận được");
        }

        [Test]
        public void Quantity_box_parses_like_the_game()
        {
            Assert.AreEqual(5, SmithBench.ParseQuantity("5", 10));
            Assert.AreEqual(10, SmithBench.ParseQuantity(" 99 ", 10));
            Assert.AreEqual(0, SmithBench.ParseQuantity("abc", 10));
            Assert.AreEqual(0, SmithBench.ParseQuantity("-3", 10));
            Assert.AreEqual(0, SmithBench.ParseQuantity("", 10));
        }

        [Test]
        public void Result_text_colours()
        {
            Assert.AreEqual("<color=#228B22>Nâng cấp thành công</color>", SmithWindow.SmithRich(SmithSpec.UpgradeOk));
            Assert.AreEqual("<color=#FF0000>Kết hợp thất bại</color>", SmithWindow.SmithRich(SmithSpec.FuseFail));
            Assert.AreEqual("Tỉ lệ |x| <color=#0000FF>5</color>", SmithWindow.SmithRich("Tỉ lệ |x| 5"));
        }

        // docs/app/events/16-upgrade.md#màu-số-trong-bảng-chữ
        [Test]
        public void Numbers_in_default_text_are_coloured_by_kind()
        {
            Assert.AreEqual("Ghép: |2|70%|0| thành công\nNhẫn: |2|2/2|0|", SmithNumbers.Mark("Ghép: 70% thành công\nNhẫn: 2/2"));
            Assert.AreEqual("Nhẫn: |1|1/2|0|", SmithNumbers.Mark("Nhẫn: 1/2"), "thiếu: đỏ");
            Assert.AreEqual("Đá cấp |3|12|0|: |2|1.000/999|0|", SmithNumbers.Mark("Đá cấp 12: 1.000/999"), "phân cách nghìn so theo giá trị");
            Assert.AreEqual("Thất bại: về |3|+4|0|, tỉ lệ |2|0,5%|0|", SmithNumbers.Mark("Thất bại: về +4, tỉ lệ 0,5%"));
            Assert.AreEqual("|2|Nâng cấp thành công! Áo +5\n|0|Cần |3|3|0| viên", SmithNumbers.Mark("|2|Nâng cấp thành công! Áo +5\n|0|Cần 3 viên"),
                "chữ đã có màu của server giữ nguyên, sau |0| mới tô");
            Assert.AreEqual("Bản đồ M29", SmithNumbers.Mark("Bản đồ M29"), "số dính chữ không tô");
            Assert.AreEqual("", SmithNumbers.Mark(null));
            Assert.AreEqual("<color=#228B22>Nâng cấp thành công</color>", SmithWindow.SmithRich(SmithSpec.UpgradeOk), "không có số: như cũ");
        }

        [Test]
        public void Npc_menu_leaves_open_windows()
        {
            Assert.AreEqual(SmithMode.Upgrade, SmithMenu.ModeOf("Nâng cấp [Thường]"));
            Assert.AreEqual(SmithMode.Careful, SmithMenu.ModeOf("Nâng cấp [Cẩn thận]"));
            Assert.AreEqual(SmithMode.Transmute, SmithMenu.ModeOf("Chuyển hoá trang bị"));
            Assert.AreEqual(SmithMode.Fuse, SmithMenu.ModeOf("Luyện đá"), "dòng lá: một cửa sổ Luyện đá");
            Assert.IsNull(SmithMenu.ModeOf("Luyện đá [Xu]"), "dòng con của game gốc không còn");
            Assert.AreEqual(SmithMode.Split, SmithMenu.ModeOf("Tách đá"));
            Assert.IsNull(SmithMenu.ModeOf("Nâng cấp"));
            Assert.IsNull(SmithMenu.ModeOf("Chế tạo cánh"));
            Assert.AreEqual(SmithMode.CharmMerge, SmithMenu.ModeOf("Ghép bùa"));
            CollectionAssert.AreEqual(new[] { "Nâng cấp [Thường]", "Nâng cấp [Cẩn thận]", "Luyện đá", "Chế tạo", "Trang bị", "Bảo thạch", "Linh thú & cánh" },
                System.Linq.Enumerable.Select(SmithNpcMenu.Root, r => r.Label));
            CollectionAssert.AreEqual(new[] { SmithMode.StarUp, SmithMode.Transmute, SmithMode.Reelement, SmithMode.Split },
                System.Linq.Enumerable.Select(SmithNpcMenu.Sub(SmithNpcMenu.GearRow), r => SmithMenu.ModeOf(r.Label)));
            CollectionAssert.AreEqual(new[] { SmithMode.Socket, SmithMode.Inlay, SmithMode.Unsocket, SmithMode.GemCraft, SmithMode.GemFuse },
                System.Linq.Enumerable.Select(SmithNpcMenu.Sub(SmithNpcMenu.GemRow), r => SmithMenu.ModeOf(r.Label)));
            for (byte row = 0; row <= 2; row++) Assert.IsNull(SmithNpcMenu.Sub(row), "Nâng cấp, Luyện đá mở thẳng cửa sổ");
            Assert.IsTrue(SmithMenu.HasBothUpgrades(SmithNpcMenu.Root));
            Assert.IsFalse(SmithMenu.HasBothUpgrades(new[] { new NpcRow(1, "Nâng cấp [Cẩn thận]"), new NpcRow(2, "Luyện đá") }), "admin tắt [Thường]");
            Assert.IsFalse(SmithMenu.HasBothUpgrades(null));
            Assert.AreEqual("", SmithMenu.LabelOf(null, 1));
        }

        /// <summary>Server cũ (chưa có gói Refused): lời từ chối đoán theo Notice và hạn chờ. Giao thức mới: Smith/RemoteSmithTests.cs.</summary>
        [Test]
        public void Remote_smith_sends_and_routes_replies()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] body)>();
            var smith = new RemoteSmith(router, (op, body) => { sent.Add((op, body)); return true; }, () => Opcodes.RefusedProtocol - 1);
            SmithQuote quote = null;
            SmithResult result = null;
            SmithPreview preview = null;
            string refused = null;
            smith.Quoted += q => quote = q;
            smith.Finished += r => result = r;
            smith.Previewed += p => preview = p;
            smith.Refused += t => refused = t;

            byte[] notice = new PacketWriter().Str("Không đủ Xu").ToArray();
            router.Dispatch(new Frame(Opcodes.S2C.Notice, notice));
            Assert.IsNull(refused, "Notice khi không chờ Pháp sư: không phải lời từ chối");

            Assert.IsTrue(smith.Send(new SmithRequest { Job = SmithJob.Split, Item = 4 }));
            Assert.AreEqual(Opcodes.C2S.SmithSplit, sent[0].op);
            CollectionAssert.AreEqual(new byte[] { 0, 4 }, sent[0].body);
            Assert.AreEqual(1, smith.Pending);
            router.Dispatch(new Frame(Opcodes.S2C.SmithQuote, SmithMessages.Quote(new SmithQuote { Job = SmithJob.Split, Ready = true, Text = "ok" })));
            Assert.AreEqual("ok", quote.Text);
            Assert.AreEqual(0, smith.Pending);

            // Từ chối: chỉ Notice, sau hạn chờ mới báo.
            smith.Send(new SmithRequest { Job = SmithJob.Fuse, Start = true, Stones = { (1, 2) } });
            router.Dispatch(new Frame(Opcodes.S2C.Notice, notice));
            smith.Tick(CraftSpec.RejectWait / 2);
            Assert.IsNull(refused, "Notice chưa quá hạn chờ: chưa phải lời từ chối");
            smith.Tick(CraftSpec.RejectWait);
            Assert.AreEqual("Không đủ Xu", refused);
            Assert.AreEqual(0, smith.Pending);

            smith.Send(new SmithRequest { Job = SmithJob.Upgrade, Start = true, Item = 1 });
            router.Dispatch(new Frame(Opcodes.S2C.SmithResult, SmithMessages.Result(new SmithResult { Job = SmithJob.Upgrade, Success = true, Text = "x" })));
            router.Dispatch(new Frame(Opcodes.S2C.UpgradePreview, SmithMessages.Preview(new SmithPreview { Slot = 1, Plus = 5 })));
            Assert.IsTrue(result.Success);
            Assert.AreEqual(5, preview.Plus);
            smith.Send(new SmithRequest { Job = SmithJob.Split, Item = 4 });
            smith.Reset();
            Assert.AreEqual(0, smith.Pending);
        }

        /// <summary>
        /// Server cũ (chưa có gói Refused). Notice của việc khác (thư thưởng boss, Hiệu triệu, Đấu Trường) tới lúc đang chờ Pháp sư: giữ
        /// lại, SmithResult / SmithQuote về trong hạn chờ thì không phải lời từ chối (hộp bận không đóng, Bắt đầu không bấm lại được, Ghép
        /// nhiều không dừng).
        /// </summary>
        [Test]
        public void Remote_smith_waits_out_unrelated_notices()
        {
            var router = new PacketRouter();
            var smith = new RemoteSmith(router, (op, body) => true, () => Opcodes.RefusedProtocol - 1);
            var refused = new List<string>();
            int finished = 0, quoted = 0;
            smith.Refused += refused.Add;
            smith.Finished += _ => finished++;
            smith.Quoted += _ => quoted++;
            byte[] mail = new PacketWriter().Str("Bạn nhận được thư thưởng boss").ToArray();
            byte[] noXu = new PacketWriter().Str("Không đủ Xu").ToArray();
            byte[] result = SmithMessages.Result(new SmithResult { Job = SmithJob.Upgrade, Success = true, Text = "x" });
            byte[] quote = SmithMessages.Quote(new SmithQuote { Job = SmithJob.Upgrade, Ready = true, Text = "ok" });

            smith.Send(new SmithRequest { Job = SmithJob.Upgrade, Start = true, Item = 1 });
            router.Dispatch(new Frame(Opcodes.S2C.Notice, mail));
            smith.Tick(CraftSpec.RejectWait / 2);
            router.Dispatch(new Frame(Opcodes.S2C.SmithResult, result));
            smith.Tick(10);
            CollectionAssert.IsEmpty(refused, "thư boss trước SmithResult: không phải từ chối");
            Assert.AreEqual(1, finished);
            Assert.AreEqual(0, smith.Pending);

            // Notice sau SmithResult (lời "thành công" của server) khi cửa sổ đã hỏi giá tiếp: giá về thì bỏ.
            smith.Send(new SmithRequest { Job = SmithJob.Upgrade, Item = 1 });
            router.Dispatch(new Frame(Opcodes.S2C.Notice, mail));
            router.Dispatch(new Frame(Opcodes.S2C.SmithQuote, quote));
            smith.Tick(10);
            CollectionAssert.IsEmpty(refused);
            Assert.AreEqual(1, quoted);

            // Hai yêu cầu cùng chờ, một bị từ chối, một được: Notice vẫn là lời từ chối của cái còn lại.
            smith.Send(new SmithRequest { Job = SmithJob.Upgrade, Item = 1 });
            smith.Send(new SmithRequest { Job = SmithJob.Upgrade, Start = true, Item = 1 });
            Assert.AreEqual(2, smith.Pending);
            router.Dispatch(new Frame(Opcodes.S2C.SmithQuote, quote));
            router.Dispatch(new Frame(Opcodes.S2C.Notice, noXu));
            smith.Tick(CraftSpec.RejectWait);
            CollectionAssert.AreEqual(new[] { "Không đủ Xu" }, refused);
            Assert.AreEqual(0, smith.Pending);
            smith.Tick(10);
            Assert.AreEqual(1, refused.Count, "báo một lần");

            // Notice còn giữ lúc cửa sổ đóng (không ai đếm hạn): yêu cầu mới không bị báo từ chối thay.
            refused.Clear();
            smith.Send(new SmithRequest { Job = SmithJob.Upgrade, Start = true, Item = 1 });
            router.Dispatch(new Frame(Opcodes.S2C.Notice, noXu));
            smith.Send(new SmithRequest { Job = SmithJob.Upgrade, Item = 1 });
            Assert.AreEqual(1, smith.Pending);
            router.Dispatch(new Frame(Opcodes.S2C.SmithQuote, quote));
            smith.Tick(10);
            CollectionAssert.IsEmpty(refused);
            Assert.AreEqual(0, smith.Pending);

            // Cửa sổ mở: hỏi giá đang chờ, thư boss tới, bấm Nâng cấp trong hạn chờ. Giá về rồi Nâng cấp bị từ chối: vẫn báo từ chối
            // (trước đây lần gửi thứ hai bỏ luôn một yêu cầu đang chờ, giá về làm số chờ về 0 và lời từ chối bị bỏ qua).
            smith.Send(new SmithRequest { Job = SmithJob.Upgrade, Item = 1 });
            router.Dispatch(new Frame(Opcodes.S2C.Notice, mail));
            smith.Tick(CraftSpec.RejectWait / 2);
            smith.Send(new SmithRequest { Job = SmithJob.Upgrade, Start = true, Item = 1 });
            Assert.AreEqual(2, smith.Pending);
            router.Dispatch(new Frame(Opcodes.S2C.SmithQuote, quote));
            Assert.AreEqual(1, smith.Pending);
            router.Dispatch(new Frame(Opcodes.S2C.Notice, noXu));
            smith.Tick(CraftSpec.RejectWait);
            CollectionAssert.AreEqual(new[] { "Không đủ Xu" }, refused, "lời từ chối của lần bấm mới, không phải thư boss");
            Assert.AreEqual(0, smith.Pending);
            refused.Clear();

            smith.Send(new SmithRequest { Job = SmithJob.Upgrade, Start = true, Item = 1 });
            router.Dispatch(new Frame(Opcodes.S2C.Notice, noXu));
            smith.Reset();
            smith.Tick(10);
            CollectionAssert.IsEmpty(refused, "đăng xuất: quên Notice đang giữ");
        }

        /// <summary>
        /// Mũi tên Pháp sư cắt dải <c>pointer_arrow</c> mỗi lần DrawSmith: <see cref="Games.UI.UiKit.Strip"/> dùng lại khung đã cắt của cùng ảnh,
        /// cùng cao khung (không tạo Sprite mới mỗi lần vẽ); khung bị huỷ thì cắt lại.
        /// </summary>
        [Test]
        public void Strip_reuses_the_frames_of_a_sheet()
        {
            var tex = new UnityEngine.Texture2D(8, 32);
            UnityEngine.Sprite sheet = UnityEngine.Sprite.Create(tex, new UnityEngine.Rect(0, 0, 8, 32), new UnityEngine.Vector2(0.5f, 0.5f));
            var made = new List<UnityEngine.Sprite>();
            try
            {
                UnityEngine.Sprite[] square = Games.UI.UiKit.Strip(sheet);
                made.AddRange(square);
                Assert.AreEqual(4, square.Length, "khung vuông 8 × 8");
                Assert.AreSame(square, Games.UI.UiKit.Strip(sheet), "vẽ lại: cùng mảng, không tạo Sprite mới");
                Assert.AreSame(square, Games.UI.UiKit.Strip(sheet, 8), "cao 0 = cao bằng bề ngang");

                UnityEngine.Sprite[] tall = Games.UI.UiKit.Strip(sheet, 16);
                made.AddRange(tall);
                Assert.AreEqual(2, tall.Length);
                Assert.AreNotSame(square, tall, "cao khung khác: dải khác");
                Assert.AreSame(tall, Games.UI.UiKit.Strip(sheet, 16));

                UnityEngine.Object.DestroyImmediate(square[0]);
                UnityEngine.Sprite[] again = Games.UI.UiKit.Strip(sheet);
                made.AddRange(again);
                Assert.AreNotSame(square, again, "khung đã bị huỷ: cắt lại");
                Assert.AreEqual(4, again.Length);
                Assert.IsTrue(again[0] != null);
            }
            finally
            {
                foreach (UnityEngine.Sprite f in made)
                    if (f != null) UnityEngine.Object.DestroyImmediate(f);
                UnityEngine.Object.DestroyImmediate(sheet);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        /// <summary>Nâng cấp (chủ game 29/12): sau mỗi kết quả, túi mới tới thì đặt lại đúng đá và bùa của lần vừa nâng; thiếu đá thì không đặt, hết bùa thì báo.</summary>
        [Test]
        public void Upgrade_puts_the_same_stones_and_charm_back_after_each_result()
        {
            SmithBench b = Bench(SmithMode.Upgrade);
            var bag = new List<ItemStack> { It(Sword, 1, 2), It(Stone1, 10), It(Stone3, 5, locked: true), It(Charm, 3) };
            void Press(bool success, int plus)
            {
                b.Quote(new SmithQuote { Job = SmithJob.Upgrade, Ready = true, Text = "Tỉ lệ thành công: 40%" });
                Assert.AreEqual(SmithError.None, b.StartCheck());
                b.NoteStart(bag, bag.Count);
                b.Result(new SmithResult
                {
                    Job = SmithJob.Upgrade, Success = success, Text = success ? "|2|Nâng cấp thành công!" : "|1|Nâng cấp thất bại!",
                    Items = { new ItemRow { Slot = 0, ItemId = Sword, Quantity = 1, Plus = plus } },
                }, null);
            }
            b.Put(0, bag[0], 1);
            b.Put(1, bag[1], 4);
            b.Put(2, bag[2], 2);
            b.Put(3, bag[3], 1);
            Press(true, 3);
            Assert.IsFalse(b.Refill(bag, bag.Count), "túi chưa trừ đá");
            bag[1] = It(Stone1, 6);
            bag[2] = It(Stone3, 3, locked: true);
            bag[3] = It(Charm, 2);
            Assert.IsTrue(b.Refill(bag, bag.Count), "thành công cũng đặt lại");
            SmithRequest q = b.Request(false);
            Assert.AreEqual((0, 3), (q.Item, q.Charm));
            CollectionAssert.AreEqual(new[] { (1, 4), (2, 2) }, q.Stones);
            Assert.IsNull(b.TakeRefillNote());
            // Báo giá mới (tỉ lệ của cấp sau) hiện dưới lời kết quả, kể cả khi sẵn sàng.
            b.Quote(new SmithQuote { Job = SmithJob.Upgrade, Ready = true, Text = "Tỉ lệ thành công: 20%" });
            Assert.IsTrue(b.Ready);
            Assert.AreEqual(SmithSpec.UpgradeOk + "\n|0|Tỉ lệ thành công: 20%", b.Text);
            Assert.IsFalse(b.Refill(bag, bag.Count), "chỉ đặt lại một lần cho mỗi kết quả");

            // Hết bùa: vẫn đặt đá, báo lần này không có bùa.
            Press(false, 3);
            bag[1] = It(Stone1, 2);
            bag[2] = It(Stone3, 2, locked: true);
            bag[3] = null;
            bag.Add(It(Stone1, 5, locked: true));
            Assert.IsTrue(b.Refill(bag, bag.Count));
            q = b.Request(false);
            Assert.AreEqual(-1, q.Charm);
            // Đá khoá trước: 4 Đá 1 lấy ở chồng khoá (ô 4) chứ không ở ô 1.
            CollectionAssert.AreEqual(new[] { (4, 4), (2, 2) }, q.Stones);
            Assert.AreEqual(SmithSpec.Auto.NoCharm("Vật phẩm " + Charm), b.TakeRefillNote());
        }

        [Test]
        public void Upgrade_refill_needs_every_stone_or_places_nothing()
        {
            SmithBench b = Bench(SmithMode.Careful);
            var bag = new List<ItemStack> { It(Sword, 1, 5), It(Stone1, 10), It(Stone1, 2, locked: true), It(Stone3, 2) };
            b.Put(0, bag[0], 1);
            b.Put(1, bag[1], 3);
            b.Put(3, bag[3], 2);
            b.Quote(new SmithQuote { Job = SmithJob.Upgrade, Ready = true, Text = "x" });
            b.NoteStart(bag, bag.Count);
            b.Result(new SmithResult { Job = SmithJob.Upgrade, Success = false, Text = "|1|y", Items = { new ItemRow { Slot = 0, ItemId = Sword, Plus = 4 } } }, null);
            bag[1] = It(Stone1, 7);
            bag[3] = null;
            Assert.IsFalse(b.Refill(bag, bag.Count), "hết Đá 3: không đặt gì");
            Assert.AreEqual(SmithSpec.Auto.RefillShort, b.TakeRefillNote());
            CollectionAssert.IsEmpty(b.Request(false).Stones);
            Assert.AreEqual(0, b.Request(false).Item, "món vẫn ở ô trái");

            // Đủ đá: chồng khoá trước rồi tới chồng không khoá.
            bag[3] = It(Stone3, 4);
            b.Put(1, bag[1], 3);
            b.Put(3, bag[3], 1);
            b.NoteStart(bag, bag.Count);
            b.Result(new SmithResult { Job = SmithJob.Upgrade, Success = false, Text = "|1|y", Items = { new ItemRow { Slot = 0, ItemId = Sword, Plus = 4 } } }, null);
            bag[1] = It(Stone1, 4);
            bag[3] = It(Stone3, 3);
            Assert.IsTrue(b.Refill(bag, bag.Count));
            CollectionAssert.AreEqual(new[] { (2, 2), (1, 1), (3, 1) }, b.Request(false).Stones);
        }

        /// <summary>Tự chọn đá: các viên server chọn thay các viên đang đặt, giữ bùa; không còn đúng thì không đổi gì.</summary>
        [Test]
        public void Auto_stones_replace_the_placed_stones_and_keep_the_charm()
        {
            SmithBench b = Bench(SmithMode.Upgrade);
            var bag = new List<ItemStack> { It(Sword, 1, 2), It(Stone1, 10), It(Stone3, 5, locked: true), It(Charm, 3) };
            ItemStack At(int i) => i >= 0 && i < bag.Count ? bag[i] : null;
            b.Put(0, bag[0], 1);
            b.Put(1, bag[1], 2);
            b.Put(3, bag[3], 1);
            var pick = new SmithAutoPick { Item = 0, Rate = 60, Best = true, Picks = { (2, 3), (1, 1) } };
            int v = b.Version;
            Assert.IsTrue(b.ApplyAutoStones(pick, At));
            Assert.Greater(b.Version, v);
            SmithRequest q = b.Request(false);
            Assert.AreEqual((0, 3), (q.Item, q.Charm));
            CollectionAssert.AreEqual(new[] { (2, 3), (1, 1) }, q.Stones);

            Assert.IsFalse(b.ApplyAutoStones(new SmithAutoPick { Item = 5, Picks = { (1, 1) } }, At), "món ô trái đã đổi");
            Assert.IsFalse(b.ApplyAutoStones(new SmithAutoPick { Item = 0, Picks = { (1, 11) } }, At), "túi không còn đủ");
            Assert.IsFalse(b.ApplyAutoStones(new SmithAutoPick { Item = 0, Picks = { (3, 1) } }, At), "không phải đá");
            Assert.IsFalse(b.ApplyAutoStones(new SmithAutoPick { Item = 0, Picks = { (1, 19) } }, i => It(Stone1, 99)), "quá 18 ô");
            CollectionAssert.AreEqual(new[] { (2, 3), (1, 1) }, b.Request(false).Stones, "lần sai không đổi gì");
            Assert.IsFalse(Bench(SmithMode.Fuse).ApplyAutoStones(pick, At), "chỉ Nâng cấp");
            Assert.IsFalse(Bench(SmithMode.Upgrade).ApplyAutoStones(pick, At), "chưa đặt món");
        }

        [Test]
        public void Upgrade_flash_constants_match_sqbl()
        {
            Assert.AreEqual(0.48f, HudSmithSpec.Flash.Seconds);
            Assert.AreEqual(0.25f, HudSmithSpec.Flash.Grow, 1e-6f);
            Assert.AreEqual(0.40f, HudSmithSpec.Flash.GrowTier, 1e-6f);
        }
    }
}
