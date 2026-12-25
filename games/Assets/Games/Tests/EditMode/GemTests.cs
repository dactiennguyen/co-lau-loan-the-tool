using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Smith;
using Games.Core.Text;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Bảo thạch (docs/remake/bao-thach-plan.md): <see cref="GemSpec"/> và luật của năm cửa sổ bảo thạch trong <see cref="SmithBench"/>.</summary>
    public class GemTests
    {
        const int Weapon = 50, Costume = 60, Other = 70, Title = 80;

        static ItemDef Def(int id) => new ItemDef
        {
            id = id, name = "x", stack = id == Weapon || id == Costume || id == Title ? 1 : 999,
            type = id == Weapon ? 2 : id == Costume ? SmithSpec.CostumeType : id == Title ? SmithSpec.TitleType : 99,
        };

        static SmithBench Bench(SmithMode mode) => new SmithBench(mode, Def);

        static ItemStack Gear(int holes = 0, int stars = 0, params GemSocket[] gems)
        {
            var it = new ItemStack { ItemId = Weapon, Holes = holes, Stars = stars };
            it.Gems.AddRange(gems);
            return it;
        }

        static ItemStack Gem(GemKind kind, int level, int qty = 1) => new ItemStack { ItemId = GemSpec.ItemOf(kind), Plus = level, Quantity = qty };

        [Test]
        public void Gem_ids_map_to_kinds_and_back()
        {
            for (int k = 1; k <= 10; k++)
            {
                var kind = (GemKind)k;
                int id = GemSpec.ItemOf(kind);
                Assert.IsTrue(GemSpec.IsGem(id));
                Assert.AreEqual(kind, GemSpec.KindOf(id));
                Assert.IsNotEmpty(GemSpec.KindName(kind));
                Assert.Greater(GemSpec.StatOf(kind), 0);
            }
            Assert.IsFalse(GemSpec.IsGem(GemSpec.GemFirst - 1));
            Assert.IsFalse(GemSpec.IsGem(GemSpec.Hammer));
            Assert.AreEqual(GemKind.None, GemSpec.KindOf(GemSpec.Hammer));
            Assert.AreEqual("Cường Lực", GemSpec.KindName(GemKind.Power));
        }

        [Test]
        public void Holes_free_hole_same_kind_and_count()
        {
            ItemStack g = Gear(4, 0, new GemSocket(GemKind.Attack, 2), GemSocket.Empty, new GemSocket(GemKind.Crit, 1));
            Assert.AreEqual(1, GemSpec.FirstFreeHole(g));
            Assert.AreEqual(2, GemSpec.Filled(g));
            Assert.IsTrue(GemSpec.HasKind(g, GemKind.Crit));
            Assert.IsFalse(GemSpec.HasKind(g, GemKind.Hp));
            Assert.IsFalse(GemSpec.At(g, 3).Filled, "lỗ ngoài danh sách đá là lỗ trống");
            Assert.IsFalse(GemSpec.At(g, 4).Filled, "ngoài số lỗ");
            Assert.AreEqual(-1, GemSpec.FirstFreeHole(Gear()), "chưa đục lỗ");
            Assert.AreEqual(-1, GemSpec.FirstFreeHole(Gear(1, 0, new GemSocket(GemKind.Hp, 1))), "khảm đầy");
        }

        [Test]
        public void Gem_stack_keeps_level_in_plus_and_clone_copies_gems()
        {
            ItemStack s = GemSpec.StackOf(new GemSocket(GemKind.Hp, 4), true);
            Assert.AreEqual(GemSpec.ItemOf(GemKind.Hp), s.ItemId);
            Assert.AreEqual(4, s.Plus);
            Assert.IsTrue(s.Locked);
            Assert.AreEqual(new GemSocket(GemKind.Hp, 4).Level, GemSpec.SocketOf(s).Level);

            ItemStack g = Gear(2, 3, new GemSocket(GemKind.Power, 1));
            ItemStack c = g.Clone();
            c.Gems[0] = GemSocket.Empty;
            Assert.IsTrue(g.Gems[0].Filled, "bản sao không dùng chung danh sách đá");
            Assert.AreEqual(2, c.Holes);
            Assert.AreEqual(3, c.Stars);
        }

        [TestCase(1, 1)]
        [TestCase(6, 6)]
        [TestCase(0, 1)]
        public void Unsocket_costs_kim_by_level(int level, long kim) => Assert.AreEqual(kim, GemSpec.UnsocketKim(level));

        [TestCase(SmithMode.Socket, SmithJob.Socket, "smith.window.socket", "smith.tab.socket", "common.button.start", 12)]
        [TestCase(SmithMode.StarUp, SmithJob.StarUp, "smith.window.star_up", "smith.tab.star_up", "common.button.start", 12)]
        [TestCase(SmithMode.Inlay, SmithJob.Inlay, "smith.window.inlay", "smith.tab.inlay", "smith.gem.inlay", 1)]
        [TestCase(SmithMode.GemCraft, SmithJob.GemCraft, "smith.window.gem_craft", "smith.tab.gem_craft", "smith.gem.craft", 0)]
        [TestCase(SmithMode.GemFuse, SmithJob.GemFuse, "smith.window.gem_fuse", "smith.tab.gem_fuse", "smith.gem.fuse", 4)]
        public void Gem_windows_have_their_job_texts_and_grid(SmithMode mode, SmithJob job, string title, string tab, string start, int grid)
        {
            SmithBench b = Bench(mode);
            Assert.AreEqual(job, b.Job);
            Assert.AreEqual(L.T(title), b.Title);
            Assert.AreEqual(L.T(tab), b.TabLabel);
            Assert.AreEqual(L.T(start), b.StartLabel);
            Assert.AreEqual(grid, b.GridSize);
            Assert.IsFalse(b.IsGrid, "vẽ riêng, không dùng khung lưới của Luyện đá");
            Assert.AreEqual(-1, b.Request(false).Opcode, "chưa có gói server");
        }

        [Test]
        public void Gem_jobs_are_not_sent_by_the_remote_service()
        {
            var sent = new List<int>();
            var smith = new RemoteSmith(new PacketRouter(), (op, body) => { sent.Add(op); return true; });
            foreach (SmithJob job in new[] { SmithJob.Socket, SmithJob.StarUp, SmithJob.Inlay, SmithJob.Unsocket, SmithJob.GemCraft, SmithJob.GemFuse })
            {
                var q = new SmithRequest { Job = job, Start = true };
                Assert.IsTrue(q.IsGemJob, job.ToString());
                Assert.IsFalse(smith.Send(q), job + ": chưa có gói server");
            }
            Assert.IsEmpty(sent, "không gói bảo thạch nào ra mạng");
            Assert.IsTrue(smith.Send(new SmithRequest { Job = SmithJob.Upgrade }), "việc cũ vẫn gửi");
            Assert.AreEqual(1, sent.Count);
        }

        [Test]
        public void Socket_takes_gear_then_hammers_and_refuses_full_gear()
        {
            SmithBench b = Bench(SmithMode.Socket);
            Assert.IsTrue(b.Accepts(Gear(2)));
            Assert.IsFalse(b.Accepts(Gear(GemSpec.MaxHoles)), "đủ 6 lỗ thì không hiện ở Hành trang");
            Assert.IsFalse(b.Accepts(new ItemStack { ItemId = Costume }), "cải trang không đục lỗ");
            Assert.IsFalse(b.Accepts(new ItemStack { ItemId = Title }), "danh hiệu không đục lỗ");
            Assert.IsFalse(Bench(SmithMode.StarUp).Accepts(new ItemStack { ItemId = Title }), "danh hiệu không nâng sao");
            Assert.IsFalse(b.Accepts(new ItemStack { ItemId = GemSpec.StarDust }), "Bụi Sao là của Nâng sao");
            Assert.AreEqual(SmithError.None, b.Put(0, Gear(2), 1));
            Assert.AreEqual(SmithError.None, b.Put(1, new ItemStack { ItemId = GemSpec.Hammer, Quantity = 5 }, 2));
            Assert.AreEqual(2, b.GridUnits);
            Assert.AreEqual(3, b.RightItem.Holes, "ô phải là món sau một lần đục");
            Assert.AreEqual(SmithError.HolesFull, Bench(SmithMode.Socket).Put(0, Gear(GemSpec.MaxHoles), 1));
        }

        [Test]
        public void Star_up_shows_one_more_star_and_stops_at_ten()
        {
            SmithBench b = Bench(SmithMode.StarUp);
            b.Put(0, Gear(0, 4), 1);
            Assert.AreEqual(5, b.RightItem.Stars);
            Assert.AreEqual(SmithError.StarsFull, Bench(SmithMode.StarUp).Put(0, Gear(0, GemSpec.MaxStars), 1));
        }

        [Test]
        public void Inlay_needs_gear_with_free_hole_and_a_new_kind()
        {
            SmithBench b = Bench(SmithMode.Inlay);
            Assert.AreEqual(SmithError.GearFirst, b.Put(5, Gem(GemKind.Power, 1), 1));
            Assert.AreEqual(SmithError.NoHoles, b.Put(0, Gear(), 1));
            Assert.AreEqual(SmithError.None, b.Put(0, Gear(3, 0, new GemSocket(GemKind.Attack, 2)), 1));
            Assert.AreEqual(SmithError.GemSameKind, b.Put(5, Gem(GemKind.Attack, 1), 1));
            Assert.AreEqual(SmithError.None, b.Put(6, Gem(GemKind.Power, 1, 3), 1));
            Assert.AreEqual(1, b.Target.Item.Quantity, "khảm một viên");
            Assert.IsFalse(b.StartLit, "chờ server báo sẵn sàng");
            b.Quote(new SmithQuote { Job = SmithJob.Inlay, Ready = true, Text = "ok" });
            Assert.IsTrue(b.StartLit);
            SmithRequest q = b.Request(true);
            Assert.AreEqual(0, q.Item);
            Assert.AreEqual(6, q.Target);

            SmithBench full = Bench(SmithMode.Inlay);
            full.Put(0, Gear(1, 0, new GemSocket(GemKind.Hp, 1)), 1);
            Assert.AreEqual(SmithError.SocketsFull, full.Put(5, Gem(GemKind.Power, 1), 1));
        }

        [Test]
        public void Unsocket_request_points_at_a_filled_hole()
        {
            SmithBench b = Bench(SmithMode.Inlay);
            Assert.IsNull(b.UnsocketRequest(0), "chưa đặt trang bị");
            b.Put(3, Gear(2, 0, new GemSocket(GemKind.Attack, 2)), 1);
            Assert.IsNull(b.UnsocketRequest(1), "lỗ trống");
            SmithRequest q = b.UnsocketRequest(0);
            Assert.AreEqual(SmithJob.Unsocket, q.Job);
            Assert.AreEqual(3, q.Item);
            Assert.AreEqual(0, q.Hole);
            Assert.IsTrue(q.Start);
        }

        [Test]
        public void Gem_craft_sends_level_and_lock_choice_and_clamps_level()
        {
            SmithBench b = Bench(SmithMode.GemCraft);
            Assert.IsTrue(b.AsksWhenEmpty);
            Assert.AreEqual(1, b.CraftLevel);
            Assert.IsFalse(b.SetCraftLevel(0));
            Assert.IsTrue(b.SetCraftLevel(GemSpec.CraftMaxLevel + 1), "kẹp về cấp cao nhất");
            Assert.AreEqual(GemSpec.CraftMaxLevel, b.CraftLevel);
            Assert.IsTrue(b.SetCraftLevel(3));
            Assert.IsFalse(b.SetCraftLevel(3), "cùng cấp: không hỏi lại");
            Assert.IsTrue(b.SetCraftLocked(!b.CraftLocked));
            SmithRequest q = b.Request(false);
            Assert.AreEqual(3, q.Level);
            Assert.AreEqual(b.CraftLocked, q.UseLocked);
            Assert.AreEqual(SmithError.NotSuitable, b.Put(0, new ItemStack { ItemId = GemSpec.KimThach, Quantity = 5 }, 1), "không đặt món, lấy trong túi");
            Assert.IsTrue(b.Accepts(new ItemStack { ItemId = GemSpec.HuyetThach }));
        }

        [Test]
        public void Gem_level_is_not_shown_as_upgrade_plus()
        {
            int gem = GemSpec.ItemOf(GemKind.Power);
            string title = GemSpec.Title(gem, "Đá", 3);
            StringAssert.DoesNotContain("+3", title);
            StringAssert.Contains("3", title);
            Assert.AreEqual("Kiếm +3", GemSpec.Title(Weapon, "Kiếm", 3));
            Assert.AreEqual(0, GemSpec.UpgradePlus(gem, 3), "không góc +N, không hiệu ứng cường hoá");
            Assert.AreEqual(3, GemSpec.UpgradePlus(Weapon, 3));
        }

        [Test]
        public void Gem_craft_turns_start_off_after_result_until_server_says_ready()
        {
            SmithBench b = Bench(SmithMode.GemCraft);
            b.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "đủ" });
            Assert.IsTrue(b.StartLit);
            b.Result(new SmithResult { Job = SmithJob.GemCraft, Success = true }, null);
            Assert.IsFalse(b.StartLit, "nguyên liệu đã trừ");
            Assert.IsTrue(b.AsksAfterResult, "cửa sổ hỏi lại ngay");
            string ok = b.Text;
            b.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = false, Text = "thiếu" });
            Assert.IsFalse(b.StartLit);
            StringAssert.StartsWith(ok, b.Text, "giữ lời kết quả, thêm lời của server bên dưới");
            StringAssert.Contains("thiếu", b.Text);
            b.Result(new SmithResult { Job = SmithJob.GemCraft, Success = true }, null);
            b.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "đủ" });
            Assert.IsTrue(b.StartLit, "còn đủ: sáng lại");
        }

        [Test]
        public void Gem_fuse_takes_same_gem_and_shows_next_level()
        {
            SmithBench b = Bench(SmithMode.GemFuse);
            Assert.AreEqual(SmithError.None, b.Put(0, Gem(GemKind.Power, 2, 5), 2));
            Assert.AreEqual(SmithError.FuseSameGem, b.Put(1, Gem(GemKind.Power, 3), 1));
            Assert.AreEqual(SmithError.FuseSameGem, b.Put(2, Gem(GemKind.Hp, 2), 1));
            Assert.AreEqual(2, b.GridUnits);
            Assert.AreEqual(3, b.FuseResult.Plus);
            Assert.AreEqual(GemSpec.ItemOf(GemKind.Power), b.FuseResult.ItemId);
            Assert.AreEqual(SmithError.None, b.Put(0, Gem(GemKind.Power, 2, 5), 2));
            Assert.AreEqual(SmithError.GridFull, b.Put(0, Gem(GemKind.Power, 2, 5), 1), "tối đa 4 viên");
        }

        [Test]
        public void Gem_fuse_waits_for_a_new_quote_after_each_change_and_after_result()
        {
            SmithBench b = Bench(SmithMode.GemFuse);
            Assert.AreEqual(SmithError.None, b.Put(0, Gem(GemKind.Power, 2, 5), 1));
            Assert.AreEqual(SmithError.NothingPlaced, b.StartCheck(), "1 viên: bấm không làm gì");
            Assert.AreEqual(SmithError.None, b.Put(0, Gem(GemKind.Power, 2, 5), 1));
            b.Quote(new SmithQuote { Job = SmithJob.GemFuse, Ready = true, Text = "50%" });
            Assert.IsTrue(b.StartLit);
            Assert.AreEqual(SmithError.None, b.Put(0, Gem(GemKind.Power, 2, 5), 1));
            Assert.IsFalse(b.StartLit, "thêm viên: tỉ lệ đổi, chờ báo giá mới");
            Assert.AreEqual(SmithError.NotEnough, b.StartCheck());
            b.Quote(new SmithQuote { Job = SmithJob.GemFuse, Ready = true, Text = "75%" });
            b.TakeOut(b.Grid[0]);
            Assert.IsFalse(b.StartLit, "bỏ viên ra: chờ báo giá mới");
            b.Quote(new SmithQuote { Job = SmithJob.GemFuse, Ready = true, Text = "50%" });
            b.Result(new SmithResult { Job = SmithJob.GemFuse, Success = true }, null);
            Assert.IsFalse(b.Ready, "viên đã dùng: báo giá cũ hết hiệu lực");
            Assert.IsFalse(b.StartLit);
        }

        [Test]
        public void Socket_inlay_and_craft_wait_for_a_new_quote_after_a_change()
        {
            SmithBench s = Bench(SmithMode.Socket);
            s.Put(0, Gear(2), 1);
            s.Put(1, new ItemStack { ItemId = GemSpec.Hammer, Quantity = 5 }, 1);
            s.Quote(new SmithQuote { Job = SmithJob.Socket, Ready = true, Text = "ok" });
            Assert.IsTrue(s.StartLit);
            s.TakeOut(s.Grid[0]);
            Assert.IsFalse(s.StartLit, "bỏ búa cuối cùng: chờ báo giá mới");
            Assert.AreEqual(SmithError.NotEnough, s.StartCheck());

            SmithBench i = Bench(SmithMode.Inlay);
            i.Put(0, Gear(3), 1);
            i.Put(5, Gem(GemKind.Power, 1), 1);
            i.Quote(new SmithQuote { Job = SmithJob.Inlay, Ready = true, Text = "ok" });
            Assert.IsTrue(i.StartLit);
            Assert.AreEqual(SmithError.None, i.Put(6, Gem(GemKind.Hp, 2), 1));
            Assert.IsFalse(i.StartLit, "đổi viên: chờ báo giá mới");

            SmithBench c = Bench(SmithMode.GemCraft);
            c.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "đủ" });
            Assert.IsTrue(c.SetCraftLevel(6));
            Assert.IsFalse(c.StartLit, "đổi cấp: chờ báo giá mới");
            c.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "đủ" });
            Assert.IsTrue(c.SetCraftLocked(false));
            Assert.IsFalse(c.StartLit, "đổi loại nguyên liệu: chờ báo giá mới");
        }

        [Test]
        public void A_late_quote_of_an_old_choice_does_not_light_start()
        {
            SmithBench c = Bench(SmithMode.GemCraft);
            c.Asked();                      // hỏi giá cấp 1
            Assert.IsTrue(c.SetCraftLevel(6));
            c.Asked();                      // hỏi giá cấp 6
            c.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "cấp 1" });
            Assert.IsFalse(c.StartLit, "giá của cấp 1 tới sau khi đã đổi sang cấp 6");
            Assert.AreNotEqual("cấp 1", c.Text);
            c.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "cấp 6" });
            Assert.IsTrue(c.StartLit);
            Assert.AreEqual("cấp 6", c.Text);

            SmithBench f = Bench(SmithMode.GemFuse);
            f.Put(0, Gem(GemKind.Power, 2, 5), 2);
            f.Asked();
            f.Put(0, Gem(GemKind.Power, 2, 5), 1);
            f.Asked();
            f.Quote(new SmithQuote { Job = SmithJob.GemFuse, Ready = true, Text = "50%" });
            Assert.IsFalse(f.StartLit, "tỉ lệ của 2 viên tới khi đã đặt 3 viên");
            f.Quote(new SmithQuote { Job = SmithJob.GemFuse, Ready = true, Text = "75%" });
            Assert.IsTrue(f.StartLit);

            SmithBench r = Bench(SmithMode.GemCraft);
            r.Asked();
            r.Asked();
            r.ForgetAsks();                 // mất kết nối
            r.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "đủ" });
            Assert.IsTrue(r.StartLit, "không còn chờ lần hỏi nào");
            r.Asked();
            r.AskLost();                    // gửi không được
            r.Asked();
            r.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = false, Text = "thiếu" });
            Assert.IsFalse(r.StartLit);
            Assert.AreEqual("thiếu", r.Text, "lần hỏi không gửi được không làm lệch số lần chờ");

            SmithBench lost = Bench(SmithMode.GemCraft);
            lost.Asked();                   // hỏi cấp 1, đang chờ
            Assert.IsTrue(lost.SetCraftLevel(6));
            lost.Asked();
            lost.AskLost();                 // lần hỏi cấp 6 không gửi được
            lost.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "cấp 1" });
            Assert.IsFalse(lost.StartLit, "giá cấp 1 không bật nút cho cấp 6 chưa hỏi được");
            lost.Asked();
            lost.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "cấp 6" });
            Assert.IsTrue(lost.StartLit);

            SmithBench refused = Bench(SmithMode.GemCraft);
            refused.Asked();
            refused.Asked();
            refused.Asked();
            refused.AskRefused();           // server từ chối lần đầu
            refused.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "lần 2" });
            Assert.IsFalse(refused.StartLit, "lần 3 còn đang chờ");
            refused.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "lần 3" });
            Assert.IsTrue(refused.StartLit);

            // Lần 1 hết hạn im lặng (lần 2 còn chờ), server chỉ trả lần 2: dịch vụ không còn gì chờ thì báo giá này được nhận.
            SmithBench dropped = Bench(SmithMode.GemCraft);
            dropped.Asked();
            dropped.Asked();
            dropped.NothingElsePending();
            dropped.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "lần 2" });
            Assert.IsTrue(dropped.StartLit, "không kẹt mãi ở báo giá cũ");

            // Sau kết quả: lần hỏi lại tự động hết hạn im lặng, chỉ báo giá của cấp mới về: lời của nó thay lời kết quả.
            SmithBench after = Bench(SmithMode.GemCraft);
            after.Result(new SmithResult { Job = SmithJob.GemCraft, Success = true }, null);
            after.Asked();                  // hỏi lại sau kết quả
            after.Asked();                  // người chơi đổi cấp
            after.NothingElsePending();
            after.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "giá cấp mới" });
            Assert.IsTrue(after.StartLit);
            Assert.AreEqual("giá cấp mới", after.Text);
        }

        [Test]
        public void Same_gems_compares_hole_by_hole()
        {
            ItemStack a = Gear(3, 2, new GemSocket(GemKind.Power, 2));
            Assert.IsTrue(GemSpec.SameGems(a, Gear(3, 2, new GemSocket(GemKind.Power, 2), GemSocket.Empty)), "lỗ trống ở cuối danh sách");
            Assert.IsFalse(GemSpec.SameGems(a, Gear(3, 3, new GemSocket(GemKind.Power, 2))), "khác sao");
            Assert.IsFalse(GemSpec.SameGems(a, Gear(4, 2, new GemSocket(GemKind.Power, 2))), "khác số lỗ");
            Assert.IsFalse(GemSpec.SameGems(a, Gear(3, 2, new GemSocket(GemKind.Power, 3))), "khác cấp đá");
            Assert.IsFalse(GemSpec.SameGems(a, Gear(3, 2, GemSocket.Empty, new GemSocket(GemKind.Power, 2))), "khác lỗ");
        }

        [Test]
        public void Inlay_keeps_the_rest_of_the_gem_stack_in_the_bag_tab()
        {
            SmithBench b = Bench(SmithMode.Inlay);
            b.Put(0, Gear(3), 1);
            ItemStack stack = Gem(GemKind.Power, 1, 3);
            Assert.AreEqual(SmithError.None, b.Put(6, stack, 1));
            Assert.AreEqual(2, b.Shown(6, stack)?.Quantity, "đặt một viên: chồng còn hai");
            Assert.IsFalse(b.CanPickMany(6, stack), "khảm từng viên");
            Assert.IsNull(b.Shown(0, Gear(3)), "trang bị đã đặt thì ẩn khỏi túi");
        }
    }
}
