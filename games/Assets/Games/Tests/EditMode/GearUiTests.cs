using System.IO;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class GearUiTests
    {
        static ItemCatalog _catalog;

        static ItemCatalog Catalog => _catalog ??= ItemCatalog.Parse(File.ReadAllText("Assets/Games/Resources/ItemCatalog.txt"));

        [Test]
        public void Own_wing_is_the_graphic_of_the_first_worn_wing_item()
        {
            var worn = new ItemStack[10];
            Assert.AreEqual(WingSpec.None, WornLook.Wing(worn, Catalog), "không mặc cánh");
            worn[0] = new ItemStack { ItemId = 130 };
            worn[4] = new ItemStack { ItemId = 286 };
            Assert.AreEqual(WingSpec.None, WornLook.Wing(worn, Catalog), "mũ, vũ khí không phải loại 4");
            worn[6] = new ItemStack { ItemId = 396 };
            Assert.AreEqual(130100, WornLook.Wing(worn, Catalog), "Cánh Quỷ");
            worn[2] = new ItemStack { ItemId = 393 };
            Assert.AreEqual(130000, WornLook.Wing(worn, Catalog), "món loại 4 đầu tiên trong danh sách");
            var c = new CharacterRecord();
            WornLook.ApplyWing(worn, Catalog, c);
            Assert.AreEqual(130000, c.wing);
            Assert.IsTrue(Games.Core.Map.PlatformBody.Flies(c), "sqcc.ak theo món loại 4");
            WornLook.ApplyWing(new ItemStack[10], Catalog, c);
            Assert.AreEqual(WingSpec.None, c.wing);
            Assert.IsFalse(Games.Core.Map.PlatformBody.Flies(c));
        }

        [Test]
        public void Own_pet_is_the_graphic_of_the_worn_pet_item()
        {
            var worn = new ItemStack[10];
            Assert.AreEqual(0, WornLook.Pet(worn, Catalog), "không mặc thú");
            worn[6] = new ItemStack { ItemId = 396 };
            Assert.AreEqual(0, WornLook.Pet(worn, Catalog), "cánh không phải thú");
            worn[7] = new ItemStack { ItemId = 424 };
            Assert.AreEqual(9300, WornLook.Pet(worn, Catalog), "Chồn nhỏ");
            worn[7] = new ItemStack { ItemId = 423 };
            Assert.AreEqual(9302, WornLook.Pet(worn, Catalog), "Slime");
            Assert.AreEqual(5, Catalog.Get(424).type);
            Assert.AreEqual(7, ItemCatalog.EquipKind(PetSpec.ItemType), "ô Thú");
            Assert.AreEqual(0, WornLook.Pet(null, Catalog));
        }

        [Test]
        public void Element_icon_falls_back_to_the_template_element()
        {
            Assert.AreEqual(2, ItemSlotRules.Element(2, 7));
            Assert.AreEqual(7, ItemSlotRules.Element(0, 7));
            Assert.AreEqual(1, ItemSlotRules.Element(-1, 1));
            Assert.AreEqual(0, ItemSlotRules.Element(0, 0));
            Assert.AreEqual(7, ItemSlotRules.Element(0, Catalog.Get(396).elementBits), "Cánh Quỷ: bit hệ của mẫu");
        }

        [Test]
        public void Element_icon_cell_is_half_the_element_code()
        {
            Assert.AreEqual(0, ItemSlotRules.ElementCell(1), "sqds.a 0xaf31d4: asr w5, w23, 1");
            Assert.AreEqual(1, ItemSlotRules.ElementCell(2));
            Assert.AreEqual(2, ItemSlotRules.ElementCell(4));
            Assert.AreEqual(3, ItemSlotRules.ElementCell(7), "cánh: hệ mẫu 7 → ô 3 (mov w6, 4: 4 ô)");
        }

        [Test]
        public void Market_quantity_shows_for_stackable_items_from_one()
        {
            Assert.IsTrue(ItemSlotRules.ShowQuantity(999, 1));
            Assert.IsTrue(ItemSlotRules.ShowQuantity(2, 1));
            Assert.IsFalse(ItemSlotRules.ShowQuantity(1, 99), "không chồng được");
            Assert.IsFalse(ItemSlotRules.ShowQuantity(999, 0));
            Assert.AreEqual("1", ItemSlotRules.Quantity(1));
            Assert.AreEqual("1000", ItemSlotRules.Quantity(1000));
            Assert.AreEqual("9999", ItemSlotRules.Quantity(9999));
            Assert.AreEqual("10K", ItemSlotRules.Quantity(10000));
            Assert.AreEqual("12.3K", ItemSlotRules.Quantity(12345));
            Assert.AreEqual("99.9K", ItemSlotRules.Quantity(99999));
            Assert.AreEqual("1Tr", ItemSlotRules.Quantity(1000000));
            Assert.AreEqual("1.2Tr", ItemSlotRules.Quantity(1234567));
            Assert.AreEqual("1.5Tỷ", ItemSlotRules.Quantity(1500000000));
            Assert.AreEqual(48f, Games.UI.Specs.HudMarketSpec.List.CellSize);
        }

        [Test]
        public void Claimed_gifts_are_darkened_to_045_keeping_their_alpha()
        {
            var go = new UnityEngine.GameObject("Gift", typeof(UnityEngine.RectTransform));
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = new UnityEngine.Color(1, 1, 1, 0.8f);
            var label = new UnityEngine.GameObject("Qty", typeof(UnityEngine.RectTransform)).AddComponent<UnityEngine.UI.Text>();
            label.transform.SetParent(go.transform, false);
            label.color = UnityEngine.Color.white;
            HudChrome.Tint(go.transform, Games.UI.Specs.HudMailSpec.Content.ClaimedTint);
            Assert.AreEqual(new UnityEngine.Color(0.45f, 0.45f, 0.45f, 0.8f), img.color, "sqdc.draw setColor(0.45, 0.45, 0.45, alpha) 0x37e6918");
            Assert.AreEqual(UnityEngine.Color.white, label.color);
            UnityEngine.Object.DestroyImmediate(go);
        }

        [Test]
        public void Mail_draws_every_gift_50_apart_and_claimed_ones_at_045()
        {
            var cells = MailWindow.GiftCells(8, true);
            Assert.AreEqual(8, cells.Count, "không giới hạn 6 quà");
            for (int i = 0; i < cells.Count; i++)
            {
                Assert.AreEqual(Games.UI.Specs.HudMailSpec.Content.GiftX + 50 * i, cells[i].x, 1e-4);
                Assert.AreEqual(0.45f, cells[i].tint, 1e-6);
            }
            Assert.AreEqual(1f, MailWindow.GiftCells(3, false)[2].tint);
            Assert.AreEqual(0, MailWindow.GiftCells(0, false).Count);
        }

        [Test]
        public void Sell_tab_fills_the_panel_and_adds_rows_for_more_items()
        {
            Assert.AreEqual(16, Games.UI.Specs.HudMarketSpec.Sell.Cols);
            const float h = Games.UI.Specs.HudMarketSpec.Sell.GridH; // 262: kín 5 hàng ô 50
            Assert.AreEqual(80, MarketWindow.SellCells(1, 16, h), "ít món: ô trống lấp kín khung");
            Assert.AreEqual(80, MarketWindow.SellCells(80, 16, h));
            Assert.AreEqual(96, MarketWindow.SellCells(81, 16, h), "tràn 5 hàng thì thêm hàng để cuộn");
            Assert.AreEqual(1, MarketWindow.SellQuantity(0, 999));
            Assert.AreEqual(999, MarketWindow.SellQuantity(5000, 999));
            Assert.AreEqual(7, MarketWindow.SellQuantity(7, 999));
            Assert.AreEqual(1, MarketWindow.SellQuantity(3, 1));
        }

        [Test]
        public void Main_attribute_is_c_of_half_the_element_code()
        {
            Assert.AreEqual(0, AttributeRules.Main(1), "Hỏa: Cường Lực");
            Assert.AreEqual(2, AttributeRules.Main(2), "Lôi: Thân Pháp");
            Assert.AreEqual(1, AttributeRules.Main(4), "Thủy: Nội Lực");
            Assert.AreEqual(AttributeSpec.None, AttributeRules.Main(-1));
            Assert.AreEqual(AttributeSpec.None, AttributeRules.Main(8));
            Assert.IsTrue(AttributeRules.IsMain(2, 2));
            Assert.IsFalse(AttributeRules.IsMain(2, 1));
            Assert.AreEqual(AttributeSpec.AgilityAttack, AttributeRules.Description(2, 2));
            Assert.AreEqual(AttributeSpec.AgilityGuard, AttributeRules.Description(1, 2));
            Assert.AreEqual(AttributeSpec.NoStrength, AttributeRules.Description(4, 0));
            Assert.AreEqual(AttributeSpec.Vitality, AttributeRules.Description(4, 3));
            Assert.AreEqual("", AttributeRules.Description(0, 0));
            Assert.IsFalse(AttributeRules.CanAdd(0));
            Assert.IsTrue(AttributeRules.CanAdd(1));
        }

        [Test]
        public void Add_many_rejects_empty_out_of_range_and_non_numbers_like_sqe_run()
        {
            Assert.AreEqual(AttributeError.BadAmount, AttributeRules.ManyError("", 5, out _), "isEmpty 0x281f934 → 0x281fab0");
            Assert.AreEqual(AttributeError.BadAmount, AttributeRules.ManyError("0", 5, out _), "n < 1 → 0x28202b0");
            Assert.AreEqual(AttributeError.BadAmount, AttributeRules.ManyError("6", 5, out _), "n > sqcc.Q");
            Assert.AreEqual(AttributeError.BadAmount, AttributeRules.ManyError("abc", 5, out _), "parseInt ném lỗi bị bắt, n = 0 → 0x28202b0");
            Assert.AreEqual(AttributeError.BadAmount, AttributeRules.ManyError(" 3", 5, out _), "parseInt không nhận khoảng trắng");
            Assert.AreEqual(AttributeError.None, AttributeRules.ManyError("5", 5, out int n));
            Assert.AreEqual(AttributeSpec.BadAmount, AttributeErrorText.Of(AttributeError.BadAmount));
            Assert.AreEqual(5, n);
        }

        [Test]
        public void Item_panel_shrinks_only_on_a_narrow_phone_stage()
        {
            Assert.AreEqual(360f, HudWindows.DetailWidth(false, 225));
            Assert.AreEqual(360f, HudWindows.DetailWidth(true, 1068));
            Assert.AreEqual(184f, HudWindows.DetailWidth(true, 225));
            Assert.AreEqual(270f, Games.UI.Specs.HudItemInfoSpec.IH);
            Assert.AreEqual(118f, Games.UI.Specs.HudItemInfoSpec.AddPoint.ContentH, "5 × 20 + 18");
            Assert.AreEqual(166f, Games.UI.Specs.HudItemInfoSpec.AddPoint.PaneH);
        }

        [Test]
        public void Weapon_glow_pulse_is_the_slot_glow_table()
        {
            CollectionAssert.AreEqual(SlotFxSpec.GlowPulse, WeaponFxSpec.Pulse);
            Assert.AreEqual(0.8696f, WeaponFxSpec.Pulse[1]);
            Assert.AreEqual(0.8304f, WeaponFxSpec.Pulse[47]);
        }
    }
}
