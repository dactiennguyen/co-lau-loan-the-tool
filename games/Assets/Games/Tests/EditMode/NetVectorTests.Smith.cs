using System.Collections.Generic;
using System.Linq;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Net;
using Games.Core.Items;
using Games.Core.Smith;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Gói Pháp sư (c2s 110–113, 116, 117, s2c 110, 111, 151) so với vector của vectors.rs.</summary>
    public partial class NetVectorTests
    {
        static void SameRequest(string key, int opcode, SmithRequest q)
        {
            byte[] want = V(key, opcode).Bytes;
            Assert.AreEqual(opcode, q.Opcode, key);
            Same(want, SmithMessages.Request(q), key);
            Same(want, SmithMessages.Request(SmithMessages.Request(opcode, want)), key + " (đọc rồi ghi lại)");
        }

        [Test]
        public void Smith_requests()
        {
            SameRequest("c2s SmithUpgrade", Opcodes.C2S.SmithUpgrade, new SmithRequest
            {
                Job = SmithJob.Upgrade, Careful = true, Item = 7, Charm = 9, Stones = new List<(int, int)> { (12, 2), (15, 1) },
            });
            SameRequest("c2s SmithUpgrade(start)", Opcodes.C2S.SmithUpgrade, new SmithRequest
            {
                Job = SmithJob.Upgrade, Start = true, Item = 7, Stones = new List<(int, int)> { (12, 3) },
            });
            SameRequest("c2s SmithFuse", Opcodes.C2S.SmithFuse, new SmithRequest
            {
                Job = SmithJob.Fuse, Start = true, Stones = new List<(int, int)> { (20, 4), (21, 1) },
            });
            SameRequest("c2s SmithSplit", Opcodes.C2S.SmithSplit, new SmithRequest { Job = SmithJob.Split, Item = 7 });
            SameRequest("c2s SmithTransmute", Opcodes.C2S.SmithTransmute, new SmithRequest
            {
                Job = SmithJob.Transmute, Start = true, Item = 7, Target = 8, Transmuter = 26,
            });
            SameRequest("c2s SmithReelement", Opcodes.C2S.SmithReelement, new SmithRequest
            {
                Job = SmithJob.Reelement, Slots = new List<int> { 7, 26 },
            });
            SameRequest("c2s SmithRingMerge", Opcodes.C2S.SmithRingMerge, new SmithRequest
            {
                Job = SmithJob.RingMerge, Start = true, Slots = new List<int> { 4, 5 },
            });
            SameRequest("c2s SmithSpirit", Opcodes.C2S.SmithSpirit, new SmithRequest
            {
                Job = SmithJob.SpiritWash, Slots = new List<int> { 3, 9 },
            });
            SameRequest("c2s SmithSpirit(keep)", Opcodes.C2S.SmithSpirit, new SmithRequest
            {
                Job = SmithJob.SpiritWash, Start = true, Slots = new List<int> { 0, 2, 3 }, Keep = 1,
            });
            SameRequest("c2s SmithCharm", Opcodes.C2S.SmithCharm, new SmithRequest
            {
                Job = SmithJob.CharmMerge, Start = true, Stones = new List<(int slot, int qty)> { (4, 3), (9, 1) },
            });
            SameRequest("c2s SmithGearWash", Opcodes.C2S.SmithGearWash, new SmithRequest
            {
                Job = SmithJob.GearWash, Start = true, Slots = new List<int> { 6, 12 },
            });
            Assert.AreEqual(1, SmithMessages.Request(Opcodes.C2S.SmithSpirit, V("c2s SmithSpirit(keep)", Opcodes.C2S.SmithSpirit).Bytes).Keep);
            Assert.AreEqual(-1, SmithMessages.Request(Opcodes.C2S.SmithSpirit, V("c2s SmithSpirit", Opcodes.C2S.SmithSpirit).Bytes).Keep);

            SmithRequest up = SmithMessages.Request(Opcodes.C2S.SmithUpgrade, V("c2s SmithUpgrade", Opcodes.C2S.SmithUpgrade).Bytes);
            Assert.AreEqual(SmithJob.Upgrade, up.Job);
            Assert.IsFalse(up.Start);
            Assert.IsTrue(up.Careful);
            Assert.AreEqual(7, up.Item);
            Assert.AreEqual(9, up.Charm);
            CollectionAssert.AreEqual(new[] { (12, 2), (15, 1) }, up.Stones);
            Assert.AreEqual(-1, SmithMessages.Request(Opcodes.C2S.SmithUpgrade, V("c2s SmithUpgrade(start)", Opcodes.C2S.SmithUpgrade).Bytes).Charm);
        }

        [Test]
        public void Smith_charm_limits()
        {
            byte[] bytes = V("s2c SmithCharmLimits", Opcodes.S2C.SmithCharmLimits).Bytes;
            Dictionary<int, int> limits = SmithMessages.CharmLimits(bytes);
            CollectionAssert.AreEquivalent(new Dictionary<int, int> { { 35, 5 }, { 616, 20 } }, limits);
            Same(bytes, SmithMessages.CharmLimits(limits), "SmithCharmLimits");
        }

        [Test]
        public void Smith_quotes()
        {
            byte[] bytes = V("s2c SmithQuote", Opcodes.S2C.SmithQuote).Bytes;
            SmithQuote q = SmithMessages.Quote(bytes);
            Assert.AreEqual(SmithJob.Upgrade, q.Job);
            Assert.IsTrue(q.Ready);
            Assert.AreEqual("Cần: 83 Xu\nCần: 5 Kim\nTỉ lệ thành công: 96%", q.Text);
            Assert.AreEqual(96, q.Rate);
            Assert.AreEqual(83UL, q.Fee);
            Assert.AreEqual(0, q.FeeCurrency, "phí trả Xu");
            Assert.AreEqual(5UL, q.Kim);
            Assert.AreEqual(0, q.Preview.Count);
            Same(bytes, SmithMessages.Quote(q), "SmithQuote");

            bytes = V("s2c SmithQuote(fuse)", Opcodes.S2C.SmithQuote).Bytes;
            q = SmithMessages.Quote(bytes);
            Assert.AreEqual(SmithJob.Fuse, q.Job);
            Assert.AreEqual(100, q.Rate);
            Assert.AreEqual(7UL, q.Fee);
            Assert.AreEqual(0UL, q.Kim);
            Assert.AreEqual(1, q.Preview.Count);
            Assert.AreEqual(413u, q.Preview[0].ItemId);
            Assert.AreEqual(1, q.Preview[0].Quantity);
            Assert.IsTrue(q.Preview[0].Locked);
            StringAssert.StartsWith("Luyện thành Đá cấp 3 Khóa\n", q.Text);
            Assert.AreEqual(0, q.Choices.Count);
            Same(bytes, SmithMessages.Quote(q), "SmithQuote(fuse)");

            bytes = V("s2c SmithQuote(choices)", Opcodes.S2C.SmithQuote).Bytes;
            q = SmithMessages.Quote(bytes);
            Assert.AreEqual(SmithJob.SpiritWash, q.Job);
            Assert.IsFalse(q.Ready);
            Assert.AreEqual(0, q.Preview.Count);
            CollectionAssert.AreEqual(new[] { "9% sức tấn công (về +3)", "6% kinh nghiệm (về +2)" }, q.Choices);
            Same(bytes, SmithMessages.Quote(q), "SmithQuote(choices)");

            // Việc bảo thạch: thêm u8 0 lựa chọn, u16 lần hỏi và nguyên liệu; món xem trước mang đuôi đá (2 lỗ, 1 sao, Tấn Công cấp 3 ở lỗ 1).
            bytes = V("s2c SmithQuote(gem)", Opcodes.S2C.SmithQuote).Bytes;
            q = SmithMessages.Quote(bytes);
            Assert.AreEqual(SmithJob.Inlay, q.Job);
            Assert.IsTrue(q.Ready);
            Assert.AreEqual(15000UL, q.Fee);
            Assert.AreEqual(7, q.Seq);
            CollectionAssert.AreEqual(new[] { new GemTake(0x01020304u, 3, 1) }, q.Materials);
            Assert.AreEqual(0, q.Choices.Count);
            Assert.AreEqual(1, q.Preview.Count);
            Assert.AreEqual(3, q.Preview[0].Plus);
            Assert.AreEqual(2, q.Preview[0].Holes);
            Assert.AreEqual(1, q.Preview[0].Stars);
            Assert.AreEqual(2, q.Preview[0].Gems.Count);
            Assert.AreEqual(GemKind.Attack, q.Preview[0].Gems[0].Kind);
            Assert.AreEqual(3, q.Preview[0].Gems[0].Level);
            Assert.IsFalse(q.Preview[0].Gems[1].Filled);
            Same(bytes, SmithMessages.Quote(q), "SmithQuote(gem)");
        }

        [Test]
        public void Smith_gem_requests()
        {
            SameRequest("c2s SmithGem(inlay)", Opcodes.C2S.SmithGem, new SmithRequest { Job = SmithJob.Inlay, Seq = 7, Item = 4, Target = 9 });
            SameRequest("c2s SmithGem(drill)", Opcodes.C2S.SmithGem, new SmithRequest
            {
                Job = SmithJob.Socket, Start = true, Seq = 8, Item = 4, Stones = new List<(int, int)> { (10, 2), (11, 1) },
                Seen = new GemSeenPrice { Fee = 10000, Rate = 100, Materials = new[] { new GemTake(910, 0, 1) } },
            });
            SameRequest("c2s SmithGem(craft)", Opcodes.C2S.SmithGem, new SmithRequest
            {
                Job = SmithJob.GemCraft, Start = true, Seq = 9, Level = 3, UseLocked = true,
                Seen = new GemSeenPrice { Fee = 30000, Rate = 100, Materials = new[] { new GemTake(406, 0, 4600), new GemTake(413, 0, 2300) } },
            });
            SmithRequest craft = SmithMessages.Request(Opcodes.C2S.SmithGem, V("c2s SmithGem(craft)", Opcodes.C2S.SmithGem).Bytes);
            Assert.AreEqual(9, craft.Seq);
            Assert.AreEqual(3, craft.Level);
            Assert.IsTrue(craft.UseLocked);
            Assert.AreEqual(-1, craft.Item);
            Assert.AreEqual(30000UL, craft.Seen.Fee);
            CollectionAssert.AreEqual(new[] { new GemTake(406, 0, 4600), new GemTake(413, 0, 2300) }, craft.Seen.Materials);
        }

        [Test]
        public void Gem_rules()
        {
            byte[] bytes = V("s2c GemRules", Opcodes.S2C.GemRules).Bytes;
            GemRules g = SmithMessages.GemRules(bytes);
            Assert.AreEqual(6, g.MaxLevel);
            Assert.IsTrue(g.AllowSameKind);
            Assert.AreEqual(6, g.MaxHoles);
            Assert.AreEqual(10, g.MaxStars);
            Assert.AreEqual(900, g.GemFirst);
            Assert.AreEqual(910, g.Hammer);
            Assert.AreEqual(911, g.HammerTop);
            Assert.AreEqual(912, g.StarStone);
            CollectionAssert.AreEqual(new uint[] { 1, 2, 3, 4, 5, 6 }, g.UnsocketKim);
            Assert.AreEqual(10, g.Stats.Count);
            CollectionAssert.AreEqual(new uint[] { 1, 2, 4, 6, 9, 12 }, g.Stats[0].Values);
            Same(bytes, SmithMessages.GemRules(g), "GemRules");
        }

        [Test]
        public void Auto_stones_and_smith_features()
        {
            byte[] ask = V("c2s SmithAutoStones", Opcodes.C2S.SmithAutoStones).Bytes;
            Assert.AreEqual((7, true), SmithMessages.AutoStonesRequest(ask));
            Same(ask, SmithMessages.AutoStonesRequest(7, true), "c2s SmithAutoStones");

            byte[] bytes = V("s2c SmithAutoStones", Opcodes.S2C.SmithAutoStones).Bytes;
            SmithAutoPick p = SmithMessages.AutoStones(bytes);
            Assert.AreEqual((7, 65, true), (p.Item, p.Rate, p.Best));
            CollectionAssert.AreEqual(new[] { (15, 2), (12, 300) }, p.Picks);
            Same(bytes, SmithMessages.AutoStones(p), "s2c SmithAutoStones");

            byte[] flags = V("s2c SmithFeatures", Opcodes.S2C.SmithFeatures).Bytes;
            const int all = SmithMessages.FeatureAutoStones | SmithMessages.FeatureUseMany | SmithMessages.FeatureWorn | SmithMessages.FeatureWornGear;
            Assert.AreEqual(all, SmithMessages.Features(flags));
            Same(flags, SmithMessages.Features(all), "s2c SmithFeatures");
        }

        [Test]
        public void Gem_stars()
        {
            byte[] bytes = V("s2c GemStars", Opcodes.S2C.GemStars).Bytes;
            List<uint> pct = SmithMessages.GemStars(bytes);
            CollectionAssert.AreEqual(Enumerable.Repeat(1u, 10).ToArray(), pct);
            Same(bytes, SmithMessages.GemStars(pct), "GemStars");
        }

        [Test]
        public void Smith_results_and_preview()
        {
            byte[] bytes = V("s2c SmithResult", Opcodes.S2C.SmithResult).Bytes;
            SmithResult r = SmithMessages.Result(bytes);
            Assert.AreEqual(SmithJob.Upgrade, r.Job);
            Assert.IsTrue(r.Success);
            Assert.AreEqual("Nâng cấp thành công! Kiếm sắt +3", r.Text);
            Assert.AreEqual(1, r.Items.Count);
            ItemRow it = r.Items[0];
            Assert.AreEqual(7, it.Slot);
            Assert.AreEqual(6u, it.ItemId);
            Assert.AreEqual("Kiếm sắt", it.Name);
            Assert.AreEqual(1, it.Quantity);
            Assert.IsTrue(it.Locked);
            Assert.AreEqual(3, it.Plus);
            Assert.AreEqual(1, it.Element);
            Assert.AreEqual(Quality.Precious, it.Quality);
            CollectionAssert.AreEqual(new[] { new KeyValuePair<int, int>(5, 8) }, it.Stats, "Kiếm sắt +3: tấn công (it0 5)");
            Same(bytes, SmithMessages.Result(r), "SmithResult");

            bytes = V("s2c SmithResult(fail)", Opcodes.S2C.SmithResult).Bytes;
            r = SmithMessages.Result(bytes);
            Assert.AreEqual(SmithJob.Fuse, r.Job);
            Assert.IsFalse(r.Success);
            Assert.AreEqual("Luyện đá thất bại! Mất 1 viên đá, còn lại 1 Đá cấp 5", r.Text);
            Assert.AreEqual(20, r.Items[0].Slot);
            Assert.AreEqual(415u, r.Items[0].ItemId);
            Assert.AreEqual(3, r.Items[0].Quantity);
            Assert.IsEmpty(r.Items[0].Stats, "đá: n = 0");
            Same(bytes, SmithMessages.Result(r), "SmithResult(fail)");

            bytes = V("s2c UpgradePreview", Opcodes.S2C.UpgradePreview).Bytes;
            SmithPreview p = SmithMessages.Preview(bytes);
            Assert.AreEqual(1, p.Place);
            Assert.AreEqual(7, p.Slot);
            Assert.AreEqual(6u, p.ItemId);
            Assert.AreEqual("Kiếm sắt", p.Name);
            Assert.AreEqual(Quality.Precious, p.Quality);
            Assert.AreEqual(4, p.Plus);
            Assert.AreEqual(1, p.Element);
            Assert.AreEqual(21, p.Tier);
            Assert.AreEqual(2, p.Lines.Count);
            Assert.AreEqual(5, p.Lines[0].Stat, "mã it0 của sức tấn công");
            Assert.AreEqual(8, p.Lines[1].Stat, "mã it0 của chí mạng");
            Assert.AreEqual("Tấn công", p.Lines[0].Name);
            Assert.AreEqual(25u, p.Lines[0].Base);
            Assert.AreEqual(12u, p.Lines[0].Plus);
            Assert.AreEqual("Chí mạng", p.Lines[1].Name);
            Assert.AreEqual(2u, p.Lines[1].Base);
            Assert.AreEqual(1u, p.Lines[1].Plus);
            Same(bytes, SmithMessages.Preview(p), "UpgradePreview");
        }
    }
}
