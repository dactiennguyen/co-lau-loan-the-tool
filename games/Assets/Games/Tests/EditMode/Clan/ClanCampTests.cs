using Games.Core.Clan;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Luật phía client của bảng Hậu cần và hộp khu ở Doanh Trại (<c>com.mh.ah.sqac</c>, <c>sqai</c>; docs/app/events/21-doanh-trai.md):
    /// số giống giả lập 7 hàng thật của gói <c>doanh.jsonl:168</c> (sứ quân cấp 5) và 7 mục Quân nhu của dòng 172.
    /// </summary>
    public class ClanCampTests
    {
        static ClanTactic Tactic(int id, string name, int level, int max, int need, ulong cost, bool active) =>
            new ClanTactic { Id = id, Name = name, Level = level, Max = max, Need = need, Cost = cost, Active = active };

        [Test]
        public void Tactic_rows_match_the_emulated_sqac_lines()
        {
            const int clanLevel = 5;
            ClanTactic drill = Tactic(1, "Luyện binh", 1, 5, 2, 100_000, true);
            ClanTactic formation = Tactic(2, "Trận pháp", 2, 5, 3, 200_000, true);
            ClanTactic supply = Tactic(3, "Tiếp tế", 0, 5, 4, 50_000, false);
            ClanTactic call = Tactic(5, "Hiệu triệu", 0, 5, 6, 50_000, false);
            ClanTactic fame = Tactic(7, "Uy danh", 0, 1, 10, 500_000, false);

            Assert.AreEqual("Luyện binh  Cấp 1 / 5", ClanText.TacticTitle(drill));
            Assert.AreEqual("Lên cấp 2: 100.000 Xu quân lương", ClanText.TacticNote(drill, clanLevel));
            Assert.AreEqual("Lên cấp 3: 200.000 Xu quân lương", ClanText.TacticNote(formation, clanLevel));
            Assert.AreEqual("Lên cấp 1: 50.000 Xu quân lương", ClanText.TacticNote(supply, clanLevel));
            Assert.AreEqual("Mở ở sứ quân cấp 6", ClanText.TacticNote(call, clanLevel));
            Assert.AreEqual("Mở ở sứ quân cấp 10", ClanText.TacticNote(fame, clanLevel));
            Assert.AreEqual("Đã đạt cấp tối đa", ClanText.TacticNote(Tactic(7, "Uy danh", 1, 1, 10, 0, true), 10));

            Assert.IsFalse(ClanCamp.NotOpen(supply, clanLevel));
            Assert.IsTrue(ClanCamp.NotOpen(call, clanLevel));
            Assert.IsTrue(ClanCamp.Dimmed(supply, clanLevel), "chưa học: f = 0");
            Assert.IsFalse(ClanCamp.Dimmed(drill, clanLevel));
            Assert.IsTrue(ClanCamp.CanResearch(drill, clanLevel));
            Assert.IsFalse(ClanCamp.CanResearch(call, clanLevel));
            Assert.IsFalse(ClanCamp.CanResearch(Tactic(7, "Uy danh", 1, 1, 10, 0, true), 10), "đã tối đa");
        }

        [Test]
        public void Suspended_when_learned_but_not_working()
        {
            ClanTactic drill = Tactic(1, "Luyện binh", 1, 5, 2, 100_000, false);
            Assert.IsTrue(ClanCamp.Suspended(drill));
            Assert.IsTrue(ClanCamp.Dimmed(drill, 5));
            Assert.AreEqual("Tạm ngưng: sứ quân thiếu lương", ClanText.TacticNote(drill, 5));
            Assert.IsFalse(ClanCamp.Suspended(Tactic(3, "Tiếp tế", 0, 5, 4, 50_000, false)), "chưa học không tính tạm ngưng");
        }

        [Test]
        public void Research_button_only_for_strategist_and_leader()
        {
            for (int r = 0; r <= 4; r++) Assert.AreEqual(r >= 3, ClanCamp.ShowsResearch((ClanRole)r), $"e({r})");
        }

        [Test]
        public void Research_confirm_and_detail_lines()
        {
            ClanTactic drill = Tactic(1, "Luyện binh", 1, 5, 2, 100_000, true);
            drill.Effects.AddRange(new[] { "+2% EXP đánh quái", "+4% EXP đánh quái" });
            Assert.AreEqual("Nghiên cứu Luyện binh cấp 2?\nTiêu 100.000 Xu quân lương (đang có 16.011).", ClanText.ResearchConfirm(drill, 16_011));
            Assert.AreEqual("Cấp 1: +2% EXP đánh quái (đang có)", ClanText.TacticEffect(drill, 1));
            Assert.AreEqual("Cấp 2: +4% EXP đánh quái", ClanText.TacticEffect(drill, 2));
        }

        [Test]
        public void Supply_status_in_sqac_order()
        {
            var egg = new ClanSupply { Row = 1, Item = 10003, Price = 7, Week = 7, Need = 1, Open = true };
            Assert.AreEqual(SupplyStatus.Ready, ClanCamp.Status(egg, 216));
            Assert.AreEqual("", ClanText.SupplyLine(egg, 216));
            var phoenix = new ClanSupply { Row = 6, Item = 6, Price = 230, Week = 1, Need = 8, Open = false };
            Assert.AreEqual("Cần sứ quân cấp 8 để mở mục này", ClanText.SupplyLine(phoenix, 216));
            // Chưa mở đứng trước cả hết lượt lẫn thiếu quân công.
            phoenix.Bought = 1;
            Assert.AreEqual(SupplyStatus.Locked, ClanCamp.Status(phoenix, 0));
            var eagle = new ClanSupply { Row = 5, Item = 5, Price = 77, Week = 1, Need = 5, Open = true, Bought = 1 };
            Assert.AreEqual("Đã đủ giới hạn tuần", ClanText.SupplyLine(eagle, 0));
            var dragon = new ClanSupply { Row = 7, Item = 12, Price = 1550, Week = 1, Need = 9, Open = true };
            Assert.AreEqual("Không đủ quân công, cần 1.550", ClanText.SupplyLine(dragon, 216));
        }

        [Test]
        public void Zone_box_names_the_clan_in_camp_and_pass_elsewhere()
        {
            var config = new ClanConfig();
            Assert.AreEqual("SuQuanA", ClanText.ZoneBox(config, 26, "Khu 3", "SuQuanA"));
            Assert.AreEqual("Doanh trại", ClanText.ZoneBox(config, 26, "Khu 3", ""));
            Assert.AreEqual("Ải", ClanText.ZoneBox(config, 27, "Khu 3", "SuQuanA"));
            Assert.AreEqual("Khu 3", ClanText.ZoneBox(config, 1, "Khu 3", "SuQuanA"));
            Assert.IsTrue(ClanCamp.ZoneFixed(config, 26));
            Assert.IsTrue(ClanCamp.ZoneFixed(config, 28));
            Assert.IsFalse(ClanCamp.ZoneFixed(config, 29), "Đấu Trường đổi khu được");
            var off = new ClanConfig { CampMap = 0, FixedMaps = new System.Collections.Generic.List<int>() };
            Assert.AreEqual(ZoneLabel.Zone, ClanCamp.Label(off, 26));
        }
    }
}
