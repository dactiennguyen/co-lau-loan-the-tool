using System.Collections.Generic;
using System.IO;
using System.Linq;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    public class ItemSetTests
    {
        static ItemCatalog _catalog;

        static ItemCatalog Catalog => _catalog ??= ItemCatalog.Parse(File.ReadAllText("Assets/Games/Resources/ItemCatalog.txt"));

        static readonly int[] Pieces = { 78, 178, 286, 366, 683, 711 };

        static ItemStack Piece(int id, int element = 1, int y = 0, int z = 0, int b = 0, int c = 0, int x = 0, int durability = 10, int setId = 0) =>
            new ItemStack
            {
                ItemId = id, Element = element, Durability = durability, SetInfo = true, MatchPercent = x, SetAttack = y, SetHp = z, Set2Attack = b,
                Set2Hp = c, SetId = setId,
            };

        static ItemStack[] Worn(int n, int y = 0, int z = 0, int b = 0, int c = 0, int element = 1)
        {
            var worn = new ItemStack[10];
            for (int i = 0; i < n; i++) worn[i] = Piece(Pieces[i % Pieces.Length], element, y, z, b, c);
            return worn;
        }

        static ItemStack Ring(int element = 1, int x = 5, int y = 8, int z = 8, int b = 10, int c = 10) => Piece(366, element, y, z, b, c, x);

        static string Show(IEnumerable<SetLine> lines) => string.Join(" | ", lines.Select(l => l.Text + (l.Active ? " [on]" : " [off]")));

        static string Lines(ItemStack it, ItemStack[] worn, int element = 1, GearSetConfig cfg = null) =>
            Show(ItemSets.Lines(it, worn, element, cfg ?? new GearSetConfig(), Catalog));

        [Test]
        public void Lines_match_the_emulated_game_for_the_live_config()
        {
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on] | Bộ cùng hệ (4/6) [on] | Đủ 4 món: +8% tấn công, +8% sinh lực [off] | "
                + "Đủ 6 món: thêm +10% tấn công, +10% sinh lực [off]", Lines(Ring(), Worn(4)), "đồ đang mặc y = z = 0");
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on] | Bộ cùng hệ (4/6) [on] | Đủ 4 món: +8% tấn công, +8% sinh lực [on] | "
                + "Đủ 6 món: thêm +10% tấn công, +10% sinh lực [off]", Lines(Ring(), Worn(4, 8, 8)));
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on] | Bộ cùng hệ (6/6) [on] | Đủ 4 món: +8% tấn công, +8% sinh lực [on] | "
                + "Đủ 6 món: thêm +10% tấn công, +10% sinh lực [on]", Lines(Ring(), Worn(6, 8, 8, 10, 10)));
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [off] | Bộ cùng hệ (0/6) [off] | Đủ 4 món: +8% tấn công, +8% sinh lực [off] | "
                + "Đủ 6 món: thêm +10% tấn công, +10% sinh lực [off]", Lines(Ring(), Worn(4, 8, 8), 2), "nhân vật khác hệ");
            Assert.AreEqual("", Lines(Ring(x: 0, y: 0, z: 0, b: 0, c: 0), Worn(4)), "mọi số 0: không dòng nào (mọi đồ Hiếm đo được)");
            Assert.AreEqual("Bộ cùng hệ (4/6) [on] | Đủ 6 món: thêm +10% tấn công, +10% sinh lực [off]", Lines(Ring(x: 0, y: 0, z: 0), Worn(4)));
            Assert.AreEqual("Bộ cùng hệ (4/6) [on] | Đủ 4 món: +8% tấn công [on]", Lines(Ring(x: 0, z: 0, b: 0, c: 0), Worn(4, 8)));
            Assert.AreEqual("Bộ cùng hệ (4/6) [off] | Đủ 4 món: +8% tấn công, +8% sinh lực [off]", Lines(Ring(-1, b: 0, c: 0), Worn(4)),
                "món không hệ: không dòng đúng hệ, vẫn đếm đồ đang mặc");
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on] | Bộ cùng hệ (3/6) [off] | Đủ 4 món: +8% tấn công, +8% sinh lực [off]",
                Lines(Ring(b: 0, c: 0), Worn(3, 8, 8)));
        }

        [Test]
        public void Active_tiers_show_the_worn_values_not_the_items()
        {
            ItemStack[] worn = Worn(4, 8, 8);
            worn[3].SetAttack = 5;
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on] | Bộ cùng hệ (4/6) [on] | Đủ 4 món: +5% tấn công, +8% sinh lực [on] | "
                + "Đủ 6 món: thêm +10% tấn công, +10% sinh lực [off]", Lines(Ring(), worn), "món thứ l lớn nhất (sqc.a([III) sắp xếp)");
            worn = Worn(4, 1);
            StringAssert.Contains("Đủ 4 món: +1% tấn công [on]", Lines(Ring(), worn));
            worn = Worn(6, 8, 8, 10, 10);
            worn[5].Set2Attack = worn[5].Set2Hp = 1;
            StringAssert.Contains("Đủ 6 món: thêm +1% tấn công, +1% sinh lực [on]", Lines(Ring(), worn), "bậc hai lấy số nhỏ nhất");
            worn[5].Set2Attack = worn[5].Set2Hp = 0;
            StringAssert.Contains("Đủ 6 món: thêm +10% tấn công, +10% sinh lực [off]", Lines(Ring(), worn));
            Assert.AreEqual(5, ItemSets.Nth(new[] { 8, 8, 8, 5, 0, 0 }, 4, 4));
            Assert.AreEqual(8, ItemSets.Nth(new[] { 8, 8, 8, 0, 8 }, 5, 4));
        }

        [Test]
        public void Only_wearable_unbroken_same_element_pieces_count()
        {
            ItemStack[] worn = Worn(4, 8, 8);
            worn[3] = Piece(393, 1, 8, 8);
            StringAssert.Contains("Bộ cùng hệ (3/6) [off]", Lines(Ring(), worn), "cánh (loại 4) không tính");
            worn[3] = Piece(711, 1, 8, 8, durability: 0);
            StringAssert.Contains("Bộ cùng hệ (3/6) [off]", Lines(Ring(), worn), "đồ hết độ bền");
            worn[3] = Piece(711, 2, 8, 8);
            StringAssert.Contains("Bộ cùng hệ (3/6) [off]", Lines(Ring(), worn), "khác hệ nhân vật");
            worn[3] = Piece(711, 1, 8, 8);
            worn[3].SetInfo = false;
            StringAssert.Contains("Bộ cùng hệ (3/6) [off]", Lines(Ring(), worn), "bản ghi không có khối hệ (sqf.D)");
            ItemStack broken = Ring();
            broken.Durability = 0;
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [off] | Bộ cùng hệ (4/6) [off] | Đủ 4 món: +8% tấn công, +8% sinh lực [off] | "
                + "Đủ 6 món: thêm +10% tấn công, +10% sinh lực [off]", Lines(broken, Worn(4, 8, 8)), "món đang xem hết độ bền");
            ItemStack wing = Piece(393, 1, 8, 8, 10, 10, 5);
            Assert.AreEqual("", Lines(wing, Worn(4, 8, 8)), "món loại 4: không dòng nào");
            ItemStack bare = Ring();
            bare.SetInfo = false;
            Assert.AreEqual("", Lines(bare, Worn(4, 8, 8)));
        }

        [Test]
        public void Config_without_second_tier_uses_the_short_form()
        {
            var cfg = new GearSetConfig { Need2 = 0 };
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on] | Bộ cùng hệ (4/4) [on] | +8% tấn công, +8% sinh lực [on]", Lines(Ring(), Worn(4, 8, 8), 1, cfg));
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on] | Bộ cùng hệ (4/4) [on]", Lines(Ring(), Worn(4), 1, cfg));
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on] | Bộ cùng hệ (3/4) [off] | Đủ 4 món: +8% tấn công, +8% sinh lực [off]",
                Lines(Ring(), Worn(3, 8, 8), 1, cfg));
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on]", Lines(Ring(y: 0, z: 0), Worn(4, 8, 8), 1, cfg));
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on]", Lines(Ring(), Worn(6, 8, 8, 10, 10), 1, new GearSetConfig { Need = 0 }));
            var swapped = new GearSetConfig { Need = 6, Need2 = 4 };
            Assert.AreEqual("Đúng hệ nhân vật: +5% chỉ số trang bị [on] | Bộ cùng hệ (5/6) [off] | Đủ 6 món: +8% tấn công, +8% sinh lực [off] | "
                + "Đủ 4 món: thêm +10% tấn công, +10% sinh lực [on]", Lines(Ring(), Worn(5, 8, 8, 10, 10), 1, swapped));
        }

        [Test]
        public void Named_set_lines_follow_the_set_table()
        {
            var cfg = new GearSetConfig();
            var set = new NamedSet { Id = 7, Name = "Bộ Thử" };
            set.Parts.Add(new SetPart { Need = 2, Stats = { new KeyValuePair<int, int>(1, 10) } });
            set.Parts.Add(new SetPart { Need = 4, Stats = { new KeyValuePair<int, int>(1, 20), new KeyValuePair<int, int>(3, 30) } });
            cfg.Sets.Add(set);
            ItemStack[] Named(int n, int element = 1)
            {
                var worn = new ItemStack[10];
                for (int i = 0; i < n; i++) worn[i] = Piece(Pieces[i], element, setId: 7);
                return worn;
            }
            ItemStack it = Piece(366, setId: 7);
            Assert.AreEqual("Bộ Thử (1/4) [off] | (2) + 10 cường lực [off] | (4) + 20 cường lực, + 30 thân pháp [off]", Lines(it, Named(1), 1, cfg));
            Assert.AreEqual("Bộ Thử (2/4) [on] | (2) + 10 cường lực [on] | (4) + 20 cường lực, + 30 thân pháp [off]", Lines(it, Named(2), 1, cfg));
            Assert.AreEqual("Bộ Thử (4/4) [on] | (2) + 10 cường lực [on] | (4) + 20 cường lực, + 30 thân pháp [on]", Lines(it, Named(4, 2), 1, cfg),
                "không cờ đúng hệ: đếm mọi hệ");
            set.Flags = 1;
            Assert.AreEqual("Bộ Thử (0/4) [off] | (2) + 10 cường lực [off] | (4) + 20 cường lực, + 30 thân pháp [off] | Chỉ tính món đúng hệ [off]",
                Lines(it, Named(4, 2), 1, cfg));
            set.Flags = 2;
            StringAssert.DoesNotContain("Chỉ tính", Lines(it, Named(4, 2), 1, cfg), "cờ là bit 1 (sqo.a)");
            set.Flags = 0;
            ItemStack[] wingSet = Named(3);
            wingSet[3] = Piece(393, setId: 7);
            StringAssert.StartsWith("Bộ Thử (4/4) [on]", Lines(it, wingSet, 1, cfg), "bộ có tên không lọc loại món");
            StringAssert.StartsWith("Bộ Thử (4/4) [on]", Lines(Piece(393, setId: 7), Named(4), 1, cfg), "món loại 4 vẫn có dòng bộ có tên");
            set.Parts[0].Stats[0] = new KeyValuePair<int, int>(5000, 1);
            Assert.AreEqual("Bộ Thử (4/4) [on] | (4) + 20 cường lực, + 30 thân pháp [on]", Lines(it, Named(4), 1, cfg), "chỉ số lạ bị bỏ, phần rỗng không vẽ");
            Assert.AreEqual("", Lines(Piece(366, setId: 8), Named(4), 1, cfg));
        }

        [Test]
        public void Bonus_text_keeps_the_game_format()
        {
            Assert.AreEqual("+3% tấn công", ItemSets.Bonus(3, 0));
            Assert.AreEqual("+3% sinh lực", ItemSets.Bonus(0, 3));
            Assert.AreEqual("+3% tấn công, +4% sinh lực", ItemSets.Bonus(3, 4));
            Assert.AreEqual("+5% sinh lực", ItemSets.Bonus(-1, 5));
        }

        // Bố cục như game-server/crates/server/src/packets/snapshots.rs (GearBonus): bậc 4 và 6 món, chưa bậc nào chạy.
        const string GearBonusHex = "010704000501040008000803000204000800080306000400040300";

        static byte[] Hex(string hex)
        {
            var b = new byte[hex.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = System.Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return b;
        }

        [Test]
        public void GearBonus_ReadsEveryTierOfTheServerPacket()
        {
            GearBonusRow b = CharacterMessages.GearBonus(Hex(GearBonusHex));
            Assert.AreEqual((1, 7, 4, 5, true, 0), (b.Place, b.Slot, b.Element, b.MatchPercent, b.MatchActive, b.ActiveNeed));
            Assert.AreEqual(2, b.Tiers.Count);
            Assert.AreEqual((4, 8, 8, 3), (b.Tiers[0].Need, b.Tiers[0].Attack, b.Tiers[0].Hp, b.Tiers[0].Count));
            Assert.AreEqual((6, 4, 4, 3), (b.Tiers[1].Need, b.Tiers[1].Attack, b.Tiers[1].Hp, b.Tiers[1].Count));
            Assert.AreEqual(new byte[] { 0, 3 }, CharacterMessages.ItemDetail(0, 3));

            // Server cũ: gói dừng sau "bộ đang chạy" (bố cục trước khi có danh sách bậc).
            GearBonusRow old = CharacterMessages.GearBonus(Hex("01070400050104000800080301"));
            Assert.AreEqual(1, old.Tiers.Count);
            Assert.AreEqual((4, 8, 8, 3, 4), (old.Tiers[0].Need, old.Tiers[0].Attack, old.Tiers[0].Hp, old.Tiers[0].Count, old.ActiveNeed));
        }

        [Test]
        public void FromBonus_DrawsMatchSetHeaderAndEachTier()
        {
            GearBonusRow b = CharacterMessages.GearBonus(Hex(GearBonusHex));
            List<SetLine> lines = ItemSets.FromBonus(b);
            Assert.AreEqual(new[]
            {
                "Đúng hệ nhân vật: +5% chỉ số trang bị", "Bộ cùng hệ (3/6)", "Đủ 4 món: +8% tấn công, +8% sinh lực",
                "Đủ 6 món: thêm +4% tấn công, +4% sinh lực",
            }, lines.Select(l => l.Text).ToArray());
            Assert.AreEqual(new[] { true, false, false, false }, lines.Select(l => l.Active).ToArray());

            b.ActiveNeed = 4;
            lines = ItemSets.FromBonus(b);
            Assert.AreEqual(new[] { true, true, true, false }, lines.Select(l => l.Active).ToArray());

            // Đủ 6 món: bậc 6 cộng dồn lên bậc 4, cả hai dòng sáng (đo 05/12, Bộ cùng hệ 6/6).
            b.ActiveNeed = 6;
            lines = ItemSets.FromBonus(b);
            Assert.AreEqual(new[] { true, true, true, true }, lines.Select(l => l.Active).ToArray());

            b.MatchPercent = 0;
            b.Tiers.Clear();
            Assert.IsEmpty(ItemSets.FromBonus(b), "đồ Hiếm: không dòng nào");
            Assert.IsEmpty(ItemSets.FromBonus(null));
        }
    }
}
