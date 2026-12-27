using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Craft;
using Games.Core.Mail;
using Games.Core.Map;
using Games.Core.Market;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Smith;
using Games.Core.Text;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Bảo thạch (docs/remake/bao-thach-plan.md, gói tin docs/remake/bao-thach-impl.md mục 4): <see cref="GemSpec"/>, luật của năm cửa sổ bảo thạch
    /// trong <see cref="SmithBench"/>, gói SmithGem / GemRules, đuôi đá của bản ghi món.
    /// </summary>
    public class GemTests
    {
        /// <summary><see cref="GemSpec.Rules"/> là chỗ chung: test nào đổi thì trả về số mặc định.</summary>
        [TearDown]
        public void ResetRules() => GemSpec.Rules = GemRules.Default();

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

        [Test]
        public void Unsocket_kim_and_loose_gem_stats_follow_the_server_rules()
        {
            Assert.AreEqual((GemSpec.StatOf(GemKind.Attack), 18L), GemSpec.Rules.StatOf(GemKind.Attack, 6), "mặc định bảng 1.1");
            Assert.AreEqual((GemSpec.StatOf(GemKind.Hp), 20L), GemSpec.Rules.StatOf(GemKind.Hp, 1));
            Assert.AreEqual((0, 0L), GemSpec.Rules.StatOf(GemKind.Hp, 7), "ngoài bảng");
            var rules = GemRules.Default();
            rules.UnsocketKim = new List<uint> { 3, 5 };
            GemSpec.Rules = rules;
            Assert.AreEqual(3, GemSpec.UnsocketKim(1));
            Assert.AreEqual(5, GemSpec.UnsocketKim(2));
            Assert.AreEqual(5, GemSpec.UnsocketKim(6), "cấp ngoài bảng lấy số cuối");
        }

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
            Assert.AreEqual(Opcodes.C2S.SmithGem, b.Request(false).Opcode);
        }

        [Test]
        public void Gem_jobs_go_out_as_smith_gem_125()
        {
            var sent = new List<(int op, byte[] body)>();
            var smith = new RemoteSmith(new PacketRouter(), (op, body) => { sent.Add((op, body)); return true; });
            foreach (SmithJob job in new[] { SmithJob.Socket, SmithJob.StarUp, SmithJob.Inlay, SmithJob.Unsocket, SmithJob.GemCraft, SmithJob.GemFuse })
            {
                var q = new SmithRequest { Job = job, Start = true };
                Assert.IsTrue(q.IsGemJob, job.ToString());
                Assert.IsTrue(smith.Send(q), job.ToString());
            }
            Assert.AreEqual(6, sent.Count);
            Assert.IsTrue(sent.TrueForAll(x => x.op == 125), "mọi việc bảo thạch cùng opcode 125");
            Assert.AreEqual(6, smith.Pending, "chờ trả lời như các việc Pháp sư khác");
        }

        [Test]
        public void Smith_gem_request_byte_layout()
        {
            // u8 start, u8 job, u16 seq, u8 item, u8 target, u8 hole, u8 level, u8 use_locked, u8 n, n × {u8 slot, u16 qty};
            // làm (start 1) thêm giá đã thấy: u64 phí, u64 Kim, u8 tỉ lệ, u8 n × {u32 mã, u8 cấp, u32 số} nguyên liệu.
            var none = new byte[18];
            byte[] socket = SmithMessages.Request(new SmithRequest
            {
                Job = SmithJob.Socket, Start = false, Seq = 0x1234, Item = 7, Stones = new List<(int, int)> { (12, 2), (13, 300) },
            });
            CollectionAssert.AreEqual(new byte[] { 0, 11, 0x12, 0x34, 7, 255, 255, 0, 0, 2, 12, 0, 2, 13, 1, 44 }, socket);
            byte[] inlay = SmithMessages.Request(new SmithRequest
            {
                Job = SmithJob.Inlay, Start = true, Seq = 5, Item = 3, Target = 9, Seen = new GemSeenPrice { Fee = 15000, Kim = 2, Rate = 100, Materials = Takes((1, 0, 1)) },
            });
            CollectionAssert.AreEqual(new byte[] { 1, 13, 0, 5, 3, 9, 255, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x3A, 0x98, 0, 0, 0, 0, 0, 0, 0, 2, 100, 1, 0, 0, 0, 1, 0, 0, 0, 0, 1 }, inlay);
            byte[] unsocket = SmithMessages.Request(new SmithRequest { Job = SmithJob.Unsocket, Start = true, Seq = 6, Item = 3, Hole = 0 });
            CollectionAssert.AreEqual(Join(new byte[] { 1, 14, 0, 6, 3, 255, 0, 0, 0, 0 }, none), unsocket);
            byte[] craft = SmithMessages.Request(new SmithRequest { Job = SmithJob.GemCraft, Seq = 65535, Level = 4, UseLocked = true });
            CollectionAssert.AreEqual(new byte[] { 0, 15, 255, 255, 255, 255, 255, 4, 1, 0 }, craft);
            byte[] fuse = SmithMessages.Request(new SmithRequest { Job = SmithJob.GemFuse, Start = true, Seq = 1, Stones = new List<(int, int)> { (20, 3) } });
            CollectionAssert.AreEqual(Join(new byte[] { 1, 16, 0, 1, 255, 255, 255, 0, 0, 1, 20, 0, 3 }, none), fuse);
            byte[] star = SmithMessages.Request(new SmithRequest { Job = SmithJob.StarUp, Seq = 2, Item = 1, Level = 9, UseLocked = true });
            CollectionAssert.AreEqual(new byte[] { 0, 12, 0, 2, 1, 255, 255, 0, 0, 0 }, star, "cấp, dùng khoá chỉ của Chế tạo");

            SmithRequest back = SmithMessages.Request(Opcodes.C2S.SmithGem, socket);
            Assert.AreEqual(SmithJob.Socket, back.Job);
            Assert.AreEqual(0x1234, back.Seq);
            Assert.AreEqual(7, back.Item);
            Assert.AreEqual(-1, back.Target);
            Assert.AreEqual(-1, back.Hole);
            CollectionAssert.AreEqual(new List<(int, int)> { (12, 2), (13, 300) }, back.Stones);
            SmithRequest c = SmithMessages.Request(Opcodes.C2S.SmithGem, craft);
            Assert.AreEqual((SmithJob.GemCraft, 4, true, 65535), (c.Job, c.Level, c.UseLocked, c.Seq));
            Assert.AreEqual(0, SmithMessages.Request(Opcodes.C2S.SmithGem, unsocket).Hole);
            SmithRequest i = SmithMessages.Request(Opcodes.C2S.SmithGem, inlay);
            Assert.AreEqual((15000UL, 2UL, 100), (i.Seen.Fee, i.Seen.Kim, i.Seen.Rate));
            CollectionAssert.AreEqual(Takes((1, 0, 1)), i.Seen.Materials);
        }

        /// <summary>Cửa sổ gửi một lần hỏi (sau kết quả cửa sổ luôn hỏi lại) rồi server trả <paramref name="q"/> với số của lần hỏi đó.</summary>
        static SmithQuote AfterAsk(SmithBench b, SmithQuote q)
        {
            b.Asked();
            q.Seq = b.Request(false).Seq;
            return q;
        }

        static List<GemTake> Takes(params (uint id, int plus, uint qty)[] rows)
        {
            var list = new List<GemTake>();
            foreach (var r in rows) list.Add(new GemTake(r.id, r.plus, r.qty));
            return list;
        }

        static byte[] Join(byte[] a, byte[] b)
        {
            var all = new byte[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }

        [Test]
        public void Smith_quote_of_a_gem_job_carries_the_seq()
        {
            var q = new SmithQuote { Job = SmithJob.GemFuse, Ready = true, Text = "75%", Rate = 75, Seq = 0x0102, Materials = Takes((3, 2, 5)) };
            byte[] bytes = SmithMessages.Quote(q);
            // ... u8 n xem trước = 0, rồi luôn u8 0 lựa chọn, u16 seq, u8 n nguyên liệu × {u32 mã, u8 cấp, u32 số}
            CollectionAssert.AreEqual(new byte[] { 0, 0, 1, 2, 1, 0, 0, 0, 3, 2, 0, 0, 0, 5 }, bytes[^14..]);
            SmithQuote back = SmithMessages.Quote(bytes);
            Assert.AreEqual((SmithJob.GemFuse, true, "75%", 75, 0x0102, 0), (back.Job, back.Ready, back.Text, back.Rate, back.Seq, back.Choices.Count));
            CollectionAssert.AreEqual(Takes((3, 2, 5)), back.Materials);

            SmithQuote old = SmithMessages.Quote(SmithMessages.Quote(new SmithQuote { Job = SmithJob.Upgrade, Text = "x" }));
            Assert.AreEqual(-1, old.Seq, "việc cũ không có số lần hỏi");

            // Xem trước của báo giá mang đuôi đá như mọi bản ghi món.
            var preview = new SmithQuote { Job = SmithJob.Socket, Seq = 9 };
            var row = new ItemRow { ItemId = 50, Name = "Kiếm", Holes = 2, Stars = 1 };
            row.Gems.Add(new GemSocket(GemKind.Attack, 3));
            preview.Preview.Add(row);
            SmithQuote p = SmithMessages.Quote(SmithMessages.Quote(preview));
            Assert.AreEqual((2, 1, 9), (p.Preview[0].Holes, p.Preview[0].Stars, p.Seq));
            Assert.AreEqual(GemKind.Attack, p.Preview[0].Gems[0].Kind);
            Assert.IsFalse(p.Preview[0].Gems[1].Filled);
        }

        [Test]
        public void Gem_rules_packet_round_trips_and_drives_the_benches()
        {
            var g = new GemRules { MaxLevel = 2, AllowSameKind = false, MaxHoles = 4, MaxStars = 8, GemFirst = 900, Hammer = 910, HammerTop = 911, StarStone = 912 };
            g.UnsocketKim.AddRange(new uint[] { 2, 7 });
            g.Stats.Add(new GemStatRow { Stat = 1, Values = new List<uint> { 3, 6 } });
            g.Stats.Add(new GemStatRow { Stat = 3, Values = new List<uint> { 4, 70000 } });
            byte[] bytes = SmithMessages.GemRules(g);
            CollectionAssert.AreEqual(new byte[]
            {
                2, 0, 4, 8, 0, 0, 3, 132, 0, 0, 3, 142, 0, 0, 3, 143, 0, 0, 3, 144,
                2, 0, 0, 0, 2, 0, 0, 0, 7,
                2, 1, 2, 0, 0, 0, 3, 0, 0, 0, 6, 3, 2, 0, 0, 0, 4, 0, 1, 17, 112,
            }, bytes);

            var router = new PacketRouter();
            var smith = new RemoteSmith(router, (_, __) => true);
            router.Dispatch(new Frame(Opcodes.S2C.GemRules, bytes));
            GemRules got = GemSpec.Rules;
            Assert.AreEqual((2, false, 4, 8), (got.MaxLevel, got.AllowSameKind, got.MaxHoles, got.MaxStars));
            Assert.AreEqual(7, GemSpec.UnsocketKim(2));
            Assert.AreEqual((3, 70000L), got.StatOf(GemKind.Agility, 2));

            Assert.AreEqual(2, Bench(SmithMode.GemCraft).CraftMaxLevel, "cấp tối đa của Chế tạo theo server");
            Assert.AreEqual(SmithError.HolesFull, Bench(SmithMode.Socket).Put(0, Gear(4), 1), "đủ số lỗ của server");
            Assert.AreEqual(SmithError.StarsFull, Bench(SmithMode.StarUp).Put(0, Gear(0, 8), 1));
            Assert.AreEqual(SmithError.GemMaxLevel, Bench(SmithMode.GemFuse).Put(0, Gem(GemKind.Power, 2, 2), 2), "đá cấp tối đa không dung hợp");

            smith.Reset();
            Assert.AreEqual(GemSpec.CraftMaxLevel, GemSpec.Rules.MaxLevel, "đăng xuất: về số mặc định");
        }

        [Test]
        public void Gem_stars_set_each_star_percent_without_requoting()
        {
            var router = new PacketRouter();
            var smith = new RemoteSmith(router, (_, __) => true);
            Assert.AreEqual(4, GemSpec.Rules.StarPercent(4), "server chưa gửi: mỗi sao 1%");
            int fired = 0;
            void Count() => fired++;
            GemSpec.RulesChanged += Count;
            try
            {
                router.Dispatch(new Frame(Opcodes.S2C.GemStars, SmithMessages.GemStars(new uint[] { 1, 2, 5 })));
            }
            finally
            {
                GemSpec.RulesChanged -= Count;
            }
            Assert.AreEqual(0, fired, "% sao không đổi báo giá");
            Assert.AreEqual((3L, 8L, 8L), (GemSpec.Rules.StarPercent(2), GemSpec.Rules.StarPercent(3), GemSpec.Rules.StarPercent(10)));
            smith.Reset();
            Assert.AreEqual(10, GemSpec.Rules.StarPercent(10), "đăng xuất: về mỗi sao 1%");
        }

        /// <summary>Tổng như server (<c>gear::item_lines</c>): (gốc + cường hoá + đá) × (100 + % sao) / 100, làm tròn xuống.</summary>
        static int ServerTotal(int own, int gem, int pct) => (own + gem) * (100 + pct) / 100;

        [TestCase(88, 0, 0, 0)]       // không đá, không sao: cả dòng là của món
        [TestCase(88, 6, 0, 0)]       // đá Tấn Công cấp 3, chưa sao
        [TestCase(88, 6, 4, 3)]       // (88 + 6) × 1,04 = 97,76 → 97: sao thêm 3
        [TestCase(14, 0, 4, 0)]       // 14 × 1,04 = 14,56 → 14: sao chưa thêm được điểm nào
        [TestCase(1000, 18, 10, 101)] // 1018 × 1,1 = 1119,8 → 1119: sao thêm 101
        [TestCase(0, 1, 4, 0)]        // dòng chỉ có đá (món không có Chí Mạng gốc): 1 × 1,04 → 1
        public void A_stat_line_splits_into_own_gem_and_star_parts(int own, int gem, int stars, int star)
        {
            // Số mặc định: Tấn Công cấp 3 = 6, cấp 6 = 18; Chí Mạng cấp 2 = 1.
            GemSocket socket = gem switch
            {
                6 => new GemSocket(GemKind.Attack, 3),
                18 => new GemSocket(GemKind.Attack, 6),
                1 => new GemSocket(GemKind.Crit, 2),
                _ => GemSocket.Empty,
            };
            var it = Gear(3, stars, socket);
            int stat = gem == 1 ? GemSpec.StatOf(GemKind.Crit) : GemSpec.StatOf(GemKind.Attack);
            int total = ServerTotal(own, gem, stars);
            Assert.AreEqual(((long)own, (long)gem, (long)star), GemSpec.Split(it, stat, total));
            Assert.AreEqual(total, own + gem + star, "ba phần cộng lại đúng tổng");
            int hp = ServerTotal(500, 0, stars);
            Assert.AreEqual((500L, 0L, (long)(hp - 500)), GemSpec.Split(it, GemSpec.StatOf(GemKind.Hp), hp), "dòng không có đá: chỉ phần sao");
        }

        [Test]
        public void Split_follows_the_server_star_percent()
        {
            GemSpec.Rules.StarPct = new List<uint> { 5, 5, 5 };
            var it = Gear(1, 3, new GemSocket(GemKind.Defense, 6));   // +18 Phòng Thủ, 3 sao × 5%
            int total = (100 + 18) * 115 / 100;                          // 135
            Assert.AreEqual((100L, 18L, 17L), GemSpec.Split(it, GemSpec.StatOf(GemKind.Defense), total));
        }

        [Test]
        public void Item_records_carry_the_gem_tail_before_the_stat_lines()
        {
            var weapon = new ItemRow { Slot = 3, ItemId = 50, Name = "K", Locked = true, Plus = 5, Holes = 3, Stars = 4 };
            weapon.Gems.AddRange(new[] { new GemSocket(GemKind.Crit, 2), GemSocket.Empty });   // lỗ 3 ngoài danh sách: trống
            weapon.Stats.Add(new KeyValuePair<int, int>(5, 39));
            var gem = new ItemRow { Slot = 4, ItemId = 904, Name = "G", Quantity = 7, Plus = 6 };
            byte[] bag = CharacterMessages.Bag(30, new[] { weapon, gem });
            // ô 3: u32 50, str "K", u16 1, khoá, +5, hệ, phẩm chất, rồi 3 lỗ, 4 sao, (8,2) (0,0) (0,0), rồi 1 dòng chỉ số (5, 39)
            byte[] tail = { 1, 5, 0, 0, 3, 4, 8, 2, 0, 0, 0, 0, 1, 5, 0, 0, 0, 39 };
            CollectionAssert.AreEqual(tail, bag[(2 + 1 + 4 + 2 + 1 + 2)..(2 + 1 + 4 + 2 + 1 + 2 + tail.Length)]);
            (int cap, List<ItemRow> rows) = CharacterMessages.Bag(bag);
            Assert.AreEqual(30, cap);
            Assert.AreEqual((3, 4, 3), (rows[0].Holes, rows[0].Stars, rows[0].Gems.Count));
            Assert.AreEqual(new GemSocket(GemKind.Crit, 2).Kind, rows[0].Gems[0].Kind);
            Assert.AreEqual(2, rows[0].Gems[0].Level);
            Assert.IsFalse(rows[0].Gems[2].Filled);
            Assert.AreEqual(39, rows[0].Stats[0].Value);
            Assert.AreEqual((0, 0, 6, 7), (rows[1].Holes, rows[1].Stars, rows[1].Plus, rows[1].Quantity), "đá rời: cấp ở plus");

            List<ItemRow> worn = CharacterMessages.Equipment(CharacterMessages.Equipment(new[] { weapon }));
            Assert.AreEqual((3, 4, GemKind.Crit), (worn[0].Holes, worn[0].Stars, worn[0].Gems[0].Kind), "Equipment (và PlayerInfo) cũng có đuôi");
            List<(int slot, ItemRow item)> slots = CharacterMessages.BagSlots(CharacterMessages.BagSlots(new[] { (3, weapon), (5, (ItemRow)null) }));
            Assert.AreEqual(4, slots[0].item.Stars);
            Assert.IsNull(slots[1].item);

            var result = new SmithResult { Job = SmithJob.Inlay, Success = true, Text = "ok" };
            result.Items.Add(weapon);
            Assert.AreEqual(3, SmithMessages.Result(SmithMessages.Result(result)).Items[0].Holes);
        }

        [Test]
        public void Mail_market_and_ground_records_carry_the_gem_tail()
        {
            var mail = new MailContent { Id = 1, Title = "t" };
            var mi = new MailItem { ItemId = 50, Name = "K", Holes = 1, Stars = 2 };
            mi.Gems.Add(new GemSocket(GemKind.Hp, 5));
            mi.Stats.Add(new KeyValuePair<int, int>(9, 100));
            mail.Items.Add(mi);
            MailItem m = MailMessages.MailContent(MailMessages.MailContent(mail)).Items[0];
            Assert.AreEqual((1, 2, GemKind.Hp, 5, 100), (m.Holes, m.Stars, m.Gems[0].Kind, m.Gems[0].Level, m.Stats[0].Value));

            var page = new MarketPageData { Name = "x" };
            var l = new MarketListing { Id = 9, ItemId = 905, Name = "G", Seller = "s", Plus = 3, Price = 10, ExpiresAt = 99 };
            l.Stats.Add(new KeyValuePair<int, int>(6, 2));
            page.Rows.Add(l);
            byte[] bytes = MarketMessages.PageData(page);
            CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 0, 0, 0, 0, 99, 0, 0, 1, 6, 0, 0, 0, 2 }, bytes[^16..], "chợ: đuôi đá sau u64 hết hạn, trước dòng chỉ số");
            MarketListing back = MarketMessages.PageData(bytes).Rows[0];
            Assert.AreEqual((3, 0, 2, 99UL), (back.Plus, back.Holes, back.Stats[0].Value, back.ExpiresAt));

            var ground = new GroundItemInfo { Id = 1, ItemId = 50, Name = "K", Quantity = 1 };
            ground.Stats.Add(new KeyValuePair<int, int>(5, 3));
            byte[] g = GroundMessages.Items(1, new[] { ground });
            CollectionAssert.AreEqual(new byte[] { 0, 0, 1, 5, 0, 0, 0, 3 }, g[^8..], "đồ trên đất: đuôi luôn 0 lỗ, 0 sao");
            Assert.AreEqual(3, GroundMessages.Items(g).items[0].Stats[0].Value);
        }

        [Test]
        public void Smith_result_item_takes_holes_stars_and_gems_from_the_row()
        {
            var cat = new ItemCatalog();
            ItemStack bag = Gear(2, 1, new GemSocket(GemKind.Power, 1));
            var row = new ItemRow { Slot = 0, ItemId = Weapon, Quantity = 1, Plus = 0, Holes = 2, Stars = 1 };
            row.Gems.AddRange(new[] { new GemSocket(GemKind.Power, 1), new GemSocket(GemKind.Hp, 3) });
            ItemStack after = SmithResultItem.From(row, bag, cat);
            Assert.AreEqual(GemKind.Hp, GemSpec.At(after, 1).Kind, "khảm: viên mới theo bản ghi, không theo món cũ trong túi");
            Assert.IsFalse(GemSpec.At(bag, 1).Filled, "không sửa món trong túi");

            var star = new ItemRow { Slot = 0, ItemId = Weapon, Quantity = 1, Holes = 2, Stars = 2 };
            star.Gems.Add(new GemSocket(GemKind.Power, 1));
            Assert.AreEqual(2, SmithResultItem.From(star, bag, cat).Stars);

            var same = new ItemRow { Slot = 0, ItemId = Weapon, Quantity = 1, Holes = 2, Stars = 1 };
            same.Gems.Add(new GemSocket(GemKind.Power, 1));
            Assert.AreEqual(1, SmithResultItem.From(same, bag, cat).Stars, "túi đã khớp bản ghi: lấy bản trong túi");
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
            Assert.IsFalse(b.Accepts(new ItemStack { ItemId = GemSpec.StarStone }), "Đá Tăng Sao là của Nâng sao");
            Assert.AreEqual(SmithError.None, b.Put(0, Gear(2), 1));
            Assert.AreEqual(SmithError.None, b.Put(1, new ItemStack { ItemId = GemSpec.Hammer, Quantity = 5 }, 2));
            Assert.AreEqual(2, b.GridUnits);
            Assert.AreEqual(3, b.RightItem.Holes, "ô phải là món sau một lần đục");
            Assert.AreEqual(SmithError.HolesFull, Bench(SmithMode.Socket).Put(0, Gear(GemSpec.MaxHoles), 1));
        }

        /// <summary>Như game gốc: chỉ đặt trang bị thì nút Bắt đầu chưa sáng dù server báo sẵn sàng; đặt búa / Đá Tăng Sao vào ô mới sáng.</summary>
        [TestCase(SmithMode.Socket, SmithJob.Socket, GemSpec.Hammer)]
        [TestCase(SmithMode.StarUp, SmithJob.StarUp, GemSpec.StarStone)]
        public void Start_lights_only_with_hammers_or_star_stones_placed(SmithMode mode, SmithJob job, int material)
        {
            SmithBench b = Bench(mode);
            b.Put(4, Gear(1, 0), 1);
            b.Asked();
            b.Quote(new SmithQuote { Job = job, Ready = true, Text = "ok", Seq = b.Request(false).Seq });
            Assert.IsFalse(b.StartLit, "chưa đặt búa / đá vào ô");
            Assert.AreEqual(SmithError.NothingPlaced, b.StartCheck(), "bấm cũng không gửi");
            b.Put(5, new ItemStack { ItemId = material, Quantity = 3 }, 1);
            b.Asked();
            b.Quote(new SmithQuote { Job = job, Ready = true, Text = "ok", Seq = b.Request(false).Seq });
            Assert.IsTrue(b.StartLit);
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
        public void Inlay_needs_gear_with_free_hole_and_same_kind_follows_the_server_switch()
        {
            SmithBench b = Bench(SmithMode.Inlay);
            Assert.AreEqual(SmithError.GearFirst, b.Put(5, Gem(GemKind.Power, 1), 1));
            Assert.AreEqual(SmithError.NoHoles, b.Put(0, Gear(), 1));
            Assert.AreEqual(SmithError.None, b.Put(0, Gear(3, 0, new GemSocket(GemKind.Attack, 2)), 1));
            Assert.AreEqual(SmithError.None, b.Put(5, Gem(GemKind.Attack, 1), 1), "mặc định cho khảm trùng loại (B2)");
            GemSpec.Rules = new GemRules { AllowSameKind = false };
            Assert.AreEqual(SmithError.GemSameKind, b.Put(5, Gem(GemKind.Attack, 1), 1), "admin tắt công tắc");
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
        public void Unsocket_takes_gear_with_gems_and_asks_for_the_chosen_hole()
        {
            SmithBench b = Bench(SmithMode.Unsocket);
            ItemStack gear = Gear(3, 0, GemSocket.Empty, new GemSocket(GemKind.Attack, 2), new GemSocket(GemKind.Hp, 1));
            Assert.IsTrue(b.Accepts(gear));
            Assert.IsFalse(b.Accepts(Gear(2)), "chưa khảm viên nào thì không hiện ở Hành trang");
            Assert.IsFalse(b.Accepts(Gem(GemKind.Power, 1)), "đá rời là của Khảm");
            Assert.AreEqual(SmithError.NoGems, b.Put(0, Gear(2), 1));
            Assert.AreEqual(SmithError.NothingPlaced, b.StartCheck(), "chưa đặt: bấm không làm gì");
            Assert.AreEqual(SmithError.None, b.Put(3, gear, 1));
            Assert.AreEqual(1, b.Hole, "đặt món thì chọn sẵn viên đầu");
            Assert.AreEqual(GemKind.Attack, b.ChosenGem.Kind);
            Assert.IsFalse(b.ChooseHole(0), "lỗ trống không chọn được");
            b.Quote(new SmithQuote { Job = SmithJob.Unsocket, Ready = true, Text = "ok", Kim = 2, Rate = 100 });
            Assert.IsTrue(b.StartLit);
            Assert.IsTrue(b.ChooseHole(2));
            Assert.IsFalse(b.StartLit, "đổi viên: chờ báo giá mới");
            SmithRequest ask = b.Request(false);
            Assert.AreEqual(SmithJob.Unsocket, ask.Job);
            Assert.IsFalse(ask.Start);
            Assert.AreEqual(3, ask.Item);
            Assert.AreEqual(2, ask.Hole);
            b.Quote(new SmithQuote { Job = SmithJob.Unsocket, Ready = true, Text = "ok", Kim = 1, Rate = 100 });
            Assert.IsTrue(b.StartLit);
            SmithRequest go = b.Request(true);
            Assert.IsTrue(go.Start);
            Assert.AreEqual(2, go.Hole);
            Assert.AreEqual(1UL, go.Seen.Kim, "gửi kèm giá của báo giá đang hiện");
            Assert.AreEqual(SmithJob.Unsocket, SmithMessages.Request(Opcodes.C2S.SmithGem, SmithMessages.Request(go)).Job);
        }

        [Test]
        public void Unsocket_result_keeps_the_gear_shows_the_gem_back_and_chooses_nothing()
        {
            SmithBench b = Bench(SmithMode.Unsocket);
            b.Put(3, Gear(2, 0, new GemSocket(GemKind.Attack, 2), new GemSocket(GemKind.Hp, 1)), 1);
            b.Quote(new SmithQuote { Job = SmithJob.Unsocket, Ready = true, Text = "ok", Kim = 2, Rate = 100 });
            var gear = new ItemRow { Slot = 3, ItemId = Weapon, Quantity = 1, Holes = 2, Locked = true };
            gear.Gems.AddRange(new[] { GemSocket.Empty, new GemSocket(GemKind.Hp, 1) });
            var back = new ItemRow { Slot = 7, ItemId = (uint)GemSpec.ItemOf(GemKind.Attack), Quantity = 1, Plus = 2, Locked = true };
            b.Result(new SmithResult { Job = SmithJob.Unsocket, Success = true, Text = "|2|xong", Items = { gear, back } }, null);
            Assert.AreEqual(3, b.Main.Slot);
            Assert.IsFalse(GemSpec.At(b.Main.Item, 0).Filled, "món sau khi gỡ");
            Assert.AreEqual(-1, b.Hole, "chưa chọn viên kế tiếp: không bấm nhầm gỡ tiếp");
            Assert.IsFalse(b.StartLit);
            Assert.AreEqual(SmithError.NothingPlaced, b.StartCheck());
            SmithPlaced got = b.Grid.Find(x => x.Role == SmithRole.Received);
            Assert.AreEqual(GemSpec.ItemOf(GemKind.Attack), got.Item.ItemId, "viên nhận lại ở ô phải");
            Assert.IsTrue(b.ChooseHole(1));
            Assert.IsNull(b.Grid.Find(x => x.Role == SmithRole.Received), "chọn viên mới: bỏ viên vừa nhận khỏi ô phải");
        }

        [Test]
        public void Start_sends_the_price_of_the_quote_shown()
        {
            SmithBench b = Bench(SmithMode.GemCraft);
            b.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "đủ", Fee = 30000, Rate = 100, Materials = Takes((13, 0, 2)) });
            SmithRequest go = b.Request(true);
            Assert.AreEqual(30000UL, go.Seen.Fee);
            Assert.AreEqual(0UL, go.Seen.Kim);
            Assert.AreEqual(100, go.Seen.Rate);
            CollectionAssert.AreEqual(Takes((13, 0, 2)), go.Seen.Materials);
            SmithRequest back = SmithMessages.Request(Opcodes.C2S.SmithGem, SmithMessages.Request(go));
            Assert.AreEqual(go.Seen.Fee, back.Seen.Fee);
            Assert.AreEqual(go.Seen, back.Seen);
            // Hỏi giá không mang giá.
            Assert.AreEqual(SmithMessages.Request(b.Request(false)).Length + 18 + 9, SmithMessages.Request(go).Length);
        }

        [Test]
        public void A_new_price_after_a_result_is_shown_not_hidden()
        {
            SmithBench b = Bench(SmithMode.GemCraft);
            b.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "giá cũ", Fee = 30000, Rate = 100, Materials = Takes((7, 0, 1)) });
            b.Result(new SmithResult { Job = SmithJob.GemCraft, Success = true, Text = "|2|xong" }, null);
            Assert.IsTrue(b.AsksAfterResult);
            // Lần hỏi sau kết quả cùng giá: giữ lời kết quả.
            b.Quote(AfterAsk(b, new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "giá cũ", Fee = 30000, Rate = 100, Materials = Takes((7, 0, 1)) }));
            StringAssert.Contains("xong", b.Text);
            StringAssert.DoesNotContain("giá cũ", b.Text);
            // Lần sau giá đã đổi (admin tăng phí): hiện báo giá mới.
            b.Result(new SmithResult { Job = SmithJob.GemCraft, Success = true, Text = "|2|xong" }, null);
            b.Quote(AfterAsk(b, new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "giá mới 50000", Fee = 50000, Rate = 100, Materials = Takes((7, 0, 1)) }));
            StringAssert.Contains("xong", b.Text, "lời kết quả vẫn ở trên");
            StringAssert.Contains("giá mới 50000", b.Text);
            Assert.IsTrue(b.StartLit);
            Assert.AreEqual(50000UL, b.Request(true).Seen.Fee);
        }

        [Test]
        public void The_seen_price_compares_every_material_row()
        {
            SmithBench b = Bench(SmithMode.GemCraft);
            b.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Fee = 30000, Rate = 100, Materials = Takes((406, 0, 2300), (413, 0, 4474)) });
            GemSeenPrice shown = b.SeenPrice;
            // Cùng số trong danh sách khác: vẫn bằng.
            b.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Fee = 30000, Rate = 100, Materials = Takes((406, 0, 2300), (413, 0, 4474)) });
            Assert.AreEqual(shown, b.SeenPrice);
            // Cùng phí, cùng tổng 6774 mà khác cơ cấu Huyết / Kim Thạch: khác (không băm nên không trùng).
            b.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Fee = 30000, Rate = 100, Materials = Takes((406, 0, 707), (413, 0, 6067)) });
            Assert.AreNotEqual(shown, b.SeenPrice);
            Assert.AreEqual(new GemSeenPrice { Rate = 100 }, new GemSeenPrice { Rate = 100, Materials = new List<GemTake>() }, "null như rỗng");
        }

        [Test]
        public void A_quote_asked_before_the_result_does_not_light_start()
        {
            SmithBench b = Bench(SmithMode.GemCraft);
            b.Quote(new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "đủ" });
            // Luật đổi lúc đang chờ kết quả: cửa sổ hỏi lại cho món cũ, rồi kết quả về trước báo giá đó.
            SmithQuote before = AfterAsk(b, new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "giá cho nguyên liệu cũ" });
            b.Result(new SmithResult { Job = SmithJob.GemCraft, Success = true, Text = "|2|xong" }, null);
            b.Quote(before);
            Assert.IsFalse(b.StartLit);
            StringAssert.DoesNotContain("nguyên liệu cũ", b.Text);
        }

        [Test]
        public void New_rules_change_the_craft_level_range()
        {
            SmithBench b = Bench(SmithMode.GemCraft);
            Assert.AreEqual(6, b.CraftMaxLevel);
            GemSpec.Rules = new GemRules { MaxLevel = 7 };
            Assert.IsTrue(b.GemRulesChanged());
            Assert.AreEqual(7, b.CraftMaxLevel);
            Assert.IsTrue(b.SetCraftLevel(7));
            Assert.AreEqual(7, b.CraftLevel);
            GemSpec.Rules = new GemRules { MaxLevel = 5 };
            b.GemRulesChanged();
            Assert.AreEqual((5, 5), (b.CraftMaxLevel, b.CraftLevel), "hạ cấp tối đa thì cấp đang chọn hạ theo");
        }

        [Test]
        public void A_late_result_clears_the_bench_and_ignores_old_quotes()
        {
            SmithBench b = Bench(SmithMode.StarUp);
            b.Put(4, Gear(2, 0), 1);
            b.Put(5, new ItemStack { ItemId = GemSpec.StarStone, Quantity = 3 }, 1);
            b.Asked();
            int seq = b.Request(false).Seq;
            b.Quote(new SmithQuote { Job = SmithJob.StarUp, Ready = true, Text = "ok", Seq = seq });
            Assert.IsTrue(b.StartLit);
            b.DropForLateResult("Lần làm trước đã có kết quả: xong");
            Assert.IsTrue(b.Empty);
            Assert.IsFalse(b.StartLit);
            StringAssert.Contains("xong", b.Text);
            // Báo giá của lần hỏi trước tới sau: không bật nút.
            var q = new SmithQuote { Job = SmithJob.StarUp, Ready = true, Text = "giá B", Seq = seq };
            b.Quote(q);
            Assert.IsFalse(b.StartLit);
            StringAssert.Contains("xong", b.Text);
        }

        [Test]
        public void A_quote_asked_before_the_bench_emptied_does_not_cover_the_prompt()
        {
            SmithBench b = Bench(SmithMode.Socket);
            b.Put(4, Gear(1, 0), 1);
            b.Asked();
            int seq = b.Request(false).Seq;
            b.TakeOut(b.Main!);
            b.ShowPrompt();
            b.Quote(new SmithQuote { Job = SmithJob.Socket, Ready = false, Text = "giá cũ", Seq = seq });
            Assert.AreEqual(b.Prompt, b.Text, "bàn trống: báo giá của lần hỏi lúc còn món không ghi đè lời nhắc");
        }

        [Test]
        public void The_empty_prompt_follows_the_admin_caps()
        {
            GemSpec.Rules = new GemRules { MaxHoles = 4, MaxStars = 5 };
            StringAssert.Contains("4", Bench(SmithMode.Socket).Prompt);
            StringAssert.Contains("5", Bench(SmithMode.StarUp).Prompt);
            SmithBench b = Bench(SmithMode.StarUp);
            GemSpec.Rules = new GemRules { MaxStars = 7 };
            StringAssert.Contains("7", b.Prompt, "đọc lại theo GemRules mới khi cửa sổ đang mở");
        }

        [Test]
        public void The_placed_gear_takes_new_stats_from_the_bag()
        {
            SmithBench b = Bench(SmithMode.Inlay);
            ItemStack gear = Gear(2, 0, new GemSocket(GemKind.Vitality, 1));
            gear.Stat(1, 20);
            b.Put(4, gear, 1);
            ItemStack fresh = gear.Clone();
            fresh.Stats.Clear();
            fresh.Stat(1, 40); // admin đổi chỉ số viên đá, server gửi lại túi
            b.SyncMainStats(slot => slot == 4 ? fresh : null);
            Assert.AreEqual(40, b.Main!.Item.Stats[0].Value);
            ItemStack other = Gear(2, 0, new GemSocket(GemKind.Vitality, 2));
            other.Stat(1, 99);
            b.SyncMainStats(slot => slot == 4 ? other : null);
            Assert.AreEqual(40, b.Main!.Item.Stats[0].Value, "đá khác (chưa có kết quả): để nguyên");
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
            b.Quote(AfterAsk(b, new SmithQuote { Job = SmithJob.GemCraft, Ready = false, Text = "thiếu" }));
            Assert.IsFalse(b.StartLit);
            StringAssert.StartsWith(ok, b.Text, "giữ lời kết quả, thêm lời của server bên dưới");
            StringAssert.Contains("thiếu", b.Text);
            b.Result(new SmithResult { Job = SmithJob.GemCraft, Success = true }, null);
            b.Quote(AfterAsk(b, new SmithQuote { Job = SmithJob.GemCraft, Ready = true, Text = "đủ" }));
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
            Assert.AreEqual(SmithError.NothingPlaced, s.StartCheck(), "lưới không còn búa: như chưa đặt gì (server không lấy trong túi)");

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

        /// <summary>Báo giá của lần hỏi <paramref name="ask"/> như server trả (số lần hỏi lặp lại).</summary>
        static SmithQuote Answer(SmithBench b, SmithRequest ask, bool ready, string text) =>
            new SmithQuote { Job = b.Job, Ready = ready, Text = text, Seq = ask.Seq };

        /// <summary>Cửa sổ hỏi giá như SmithWindow.SendAsk: lấy số rồi dựng gói.</summary>
        static SmithRequest Ask(SmithBench b)
        {
            b.Asked();
            return b.Request(false);
        }

        [Test]
        public void Only_the_quote_of_the_latest_ask_lights_start()
        {
            SmithBench c = Bench(SmithMode.GemCraft);
            SmithRequest one = Ask(c);          // hỏi giá cấp 1
            Assert.IsTrue(c.SetCraftLevel(6));
            SmithRequest six = Ask(c);          // hỏi giá cấp 6
            Assert.AreNotEqual(one.Seq, six.Seq);
            c.Quote(Answer(c, one, true, "cấp 1"));
            Assert.IsFalse(c.StartLit, "giá của cấp 1 tới sau khi đã đổi sang cấp 6");
            Assert.AreNotEqual("cấp 1", c.Text);
            c.Quote(Answer(c, six, true, "cấp 6"));
            Assert.IsTrue(c.StartLit);
            Assert.AreEqual("cấp 6", c.Text);
            c.Quote(Answer(c, one, false, "cấp 1 lần nữa"));
            Assert.IsTrue(c.StartLit, "báo giá cũ tới muộn không tắt nút");

            SmithBench f = Bench(SmithMode.GemFuse);
            f.Put(0, Gem(GemKind.Power, 2, 5), 2);
            SmithRequest two = Ask(f);
            f.Put(0, Gem(GemKind.Power, 2, 5), 1);
            SmithRequest three = Ask(f);
            f.Quote(Answer(f, two, true, "50%"));
            Assert.IsFalse(f.StartLit, "tỉ lệ của 2 viên tới khi đã đặt 3 viên");
            f.Quote(Answer(f, three, true, "75%"));
            Assert.IsTrue(f.StartLit);

            // Lần hỏi bị từ chối hay hết hạn im lặng: báo giá của lần mới nhất vẫn nhận, không phải đếm.
            SmithBench r = Bench(SmithMode.GemCraft);
            Ask(r);
            Ask(r);
            SmithRequest last = Ask(r);
            r.Quote(Answer(r, last, true, "lần 3"));
            Assert.IsTrue(r.StartLit);

            // Lần hỏi không gửi được: báo giá nào tới cũng là của lựa chọn cũ, tới lần hỏi sau gửi được.
            SmithBench lost = Bench(SmithMode.GemCraft);
            SmithRequest first = Ask(lost);
            Assert.IsTrue(lost.SetCraftLevel(6));
            lost.Asked();
            lost.AskLost();
            lost.Quote(Answer(lost, first, true, "cấp 1"));
            Assert.IsFalse(lost.StartLit, "giá cấp 1 không bật nút cho cấp 6 chưa hỏi được");
            SmithRequest again = Ask(lost);
            lost.Quote(Answer(lost, again, true, "cấp 6"));
            Assert.IsTrue(lost.StartLit);

            // Cửa sổ đóng rồi mở lại: bàn mới không nhận báo giá của bàn cũ.
            SmithBench old = Bench(SmithMode.GemCraft);
            SmithRequest oldAsk = Ask(old);
            SmithBench fresh = Bench(SmithMode.GemCraft);
            SmithRequest freshAsk = Ask(fresh);
            fresh.Quote(Answer(fresh, oldAsk, true, "của bàn cũ"));
            Assert.IsFalse(fresh.StartLit);
            fresh.Quote(Answer(fresh, freshAsk, true, "của bàn mới"));
            Assert.IsTrue(fresh.StartLit);

            // Sau kết quả: lần hỏi lại tự động bị người chơi đổi cấp chen ngang, chỉ báo giá của cấp mới về: lời của nó thay lời kết quả.
            SmithBench after = Bench(SmithMode.GemCraft);
            after.Result(new SmithResult { Job = SmithJob.GemCraft, Success = true }, null);
            Ask(after);                         // hỏi lại sau kết quả
            Assert.IsTrue(after.SetCraftLevel(3));
            SmithRequest level3 = Ask(after);   // người chơi đổi cấp
            after.Quote(Answer(after, level3, true, "giá cấp mới"));
            Assert.IsTrue(after.StartLit);
            Assert.AreEqual("giá cấp mới", after.Text);

            // Lần hỏi lại sau kết quả có trả lời: giữ lời kết quả ở trên.
            SmithBench kept = Bench(SmithMode.GemCraft);
            kept.Result(new SmithResult { Job = SmithJob.GemCraft, Success = true, Text = "được" }, null);
            SmithRequest re = Ask(kept);
            kept.Quote(Answer(kept, re, false, "thiếu"));
            StringAssert.StartsWith("được", kept.Text);
            StringAssert.Contains("thiếu", kept.Text);
        }

        [Test]
        public void Start_requests_get_their_own_seq_and_do_not_shift_the_ask()
        {
            SmithBench c = Bench(SmithMode.GemCraft);
            SmithRequest ask = Ask(c);
            SmithRequest start = c.Request(true);
            Assert.AreNotEqual(ask.Seq, start.Seq);
            c.Quote(Answer(c, ask, true, "đủ"));
            Assert.IsTrue(c.StartLit, "Bắt đầu không làm báo giá của lần hỏi thành cũ");
        }

        [Test]
        public void Transmute_refuses_plus_zero_gear_with_holes_or_stars()
        {
            SmithBench t = Bench(SmithMode.Transmute);
            Assert.AreEqual(SmithError.TransmuteGems, t.Put(0, Gear(1), 1), "+0 có lỗ: không làm nguồn, không làm đích");
            Assert.AreEqual(SmithError.TransmuteGems, t.Put(0, Gear(0, 2), 1), "+0 có sao");
            Assert.AreEqual(SmithError.None, t.Put(1, Gear(), 1), "+0 trơn làm đích");
            Assert.AreEqual(1, t.Target.Slot);
            ItemStack src = Gear(3, 2, new GemSocket(GemKind.Power, 4));
            src.Plus = 5;
            Assert.AreEqual(SmithError.None, t.Put(2, src, 1), "nguồn có +N mang lỗ, đá, sao sang");
            Assert.AreEqual(2, t.Main.Slot);
        }

        [Test]
        public void Ring_merge_and_craft_warn_when_gems_would_be_lost()
        {
            Assert.IsTrue(GemSpec.HasGemsOrStars(Gear(1, 0, new GemSocket(GemKind.Hp, 1))));
            Assert.IsTrue(GemSpec.HasGemsOrStars(Gear(0, 1)));
            Assert.IsFalse(GemSpec.HasGemsOrStars(Gear(3)), "lỗ trống không mất gì");
            Assert.AreEqual("hỏi?", SmithSpec.Gem.WarnLoss("hỏi?", false));
            StringAssert.Contains(L.T("smith.gem.lost_warning"), SmithSpec.Gem.WarnLoss("hỏi?", true));
            Assert.AreEqual("Đá và sao trên món có thể mất.", L.T("smith.gem.lost_warning"));

            SmithBench ring = Bench(SmithMode.RingMerge);
            Assert.IsFalse(ring.EatsGems);
            const int ring1 = 375;
            ItemDef RingDef(int id) => id == ring1 ? new ItemDef { id = id, type = 3, name = "n" } : Def(id);
            var rb = new SmithBench(SmithMode.RingMerge, RingDef);
            var a = new ItemStack { ItemId = ring1 };
            var gemmed = new ItemStack { ItemId = ring1, Stars = 3 };
            rb.Put(0, a, 1);
            Assert.IsFalse(rb.EatsGems);
            rb.Put(1, gemmed, 1);
            Assert.IsTrue(rb.EatsGems, "nhẫn có sao làm nguyên liệu Ghép Nhẫn");

            var recipe = new CraftRecipe { Id = 1, Name = "x" };
            recipe.Inputs.Add(new CraftInput(50, "Kiếm", 1));
            var craft = new CraftBench(CraftKind.Gear, new[] { recipe });
            Assert.IsFalse(craft.EatsGems(new ItemStack[] { Gear(), Gear(2, 1, new GemSocket(GemKind.Hp, 1)) }), "còn món không đá: server lấy món đó");
            Assert.IsTrue(craft.EatsGems(new ItemStack[] { Gear(2, 1, new GemSocket(GemKind.Hp, 1)), null }), "chỉ còn món có đá");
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

        [Test]
        public void New_rules_drop_the_old_gem_quote()
        {
            int fired = 0;
            Action on = () => fired++;
            GemSpec.RulesChanged += on;
            try
            {
                GemSpec.Rules = GemRules.Default();
                Assert.AreEqual(1, fired, "nhận GemRules mới thì báo cửa sổ đang mở");
            }
            finally
            {
                GemSpec.RulesChanged -= on;
            }
            SmithBench gem = Bench(SmithMode.GemCraft);
            Assert.IsTrue(gem.GemRulesChanged(), "cửa sổ Bảo thạch hỏi giá lại");
            Assert.IsFalse(gem.Ready, "báo giá cũ không còn bấm được");
            Assert.IsFalse(Bench(SmithMode.Upgrade).GemRulesChanged(), "Nâng cấp không liên quan");
        }
    }
}
