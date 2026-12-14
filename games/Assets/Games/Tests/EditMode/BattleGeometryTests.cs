using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleGeometryTests
    {
        [Test]
        public void The_hp_bar_width_is_clamped_to_12_177()
        {
            Assert.AreEqual(177, BattleGeometry.HpWidth(150, 100));
            Assert.AreEqual(0, BattleGeometry.HpWidth(0, 100));
            Assert.AreEqual(0, BattleGeometry.HpWidth(10, 0));
            Assert.AreEqual(12, BattleGeometry.HpWidth(1, 1000));
            Assert.AreEqual(88, BattleGeometry.HpWidth(50, 100));
        }

        [Test]
        public void The_battle_sliders_snap_to_multiples_of_5()
        {
            Assert.AreEqual(50, BattleGeometry.SliderValue(0, 100, 0.52f));
            Assert.AreEqual(55, BattleGeometry.SliderValue(0, 100, 0.53f));
            Assert.AreEqual(60, BattleGeometry.SliderValue(0, 100, 0.58f));
            Assert.AreEqual(50, BattleGeometry.SliderValue(50, 200, 0));
            Assert.AreEqual(200, BattleGeometry.SliderValue(50, 200, 1));
        }

        [Test]
        public void The_chat_box_is_600_wide_until_the_stage_is_narrower_than_660()
        {
            Assert.AreEqual(600, BattleGeometry.ChatWidth(983));
            Assert.AreEqual(540, BattleGeometry.ChatWidth(600));
            Assert.AreEqual(100, BattleGeometry.ChatWidth(120));
        }

        [Test]
        public void The_banner_shift_scale_is_cell_over_52_clamped_to_0_8_1_3()
        {
            Assert.AreEqual(0.8f, BattleGeometry.ShiftScale(24), 1e-4);
            Assert.AreEqual(48 / 52f, BattleGeometry.ShiftScale(48), 1e-4);
            Assert.AreEqual(58 / 52f, BattleGeometry.ShiftScale(58), 1e-4);
            Assert.AreEqual(1.3f, BattleGeometry.ShiftScale(80), 1e-4);
        }

        [Test]
        public void Battle_chat_button_is_the_landscape_44_rect()
        {
            Assert.AreEqual(1068 - 149, BattleGeometry.ChatX(1068), "sqad.layout3 sqo.g = false: j = (W − 149, H − 44, 44, 44)");
            Assert.AreEqual(44, BattleLayoutSpec.Buttons.Small);
        }

        [Test]
        public void Side_panel_hp_text_is_hp_slash_max_clamped_at_zero()
        {
            Assert.AreEqual("900/1000", BattleGeometry.HpText(900, 1000), "o.sqh.a(JJ) 0x1cbeef4: hp + \"/\" + max");
            Assert.AreEqual("0/1000", BattleGeometry.HpText(-5, 1000), "o.sqa.a5 Math.max 0x1c95914");
            Assert.AreEqual(103, BattleLayoutSpec.Side.HpTextX, "draw x = panel x + 103 (0x1c95d84)");
            Assert.AreEqual(37, BattleLayoutSpec.Side.HpTextMid, "số máu nằm giữa thanh: công thức y + 38 (sqv.a 0x1d05888, sqd.a 0x6ca8fc), máy thật ~36,8");
        }

        [Test]
        public void Turn_banners_use_0_6_and_other_banners_0_8_for_size_and_shift()
        {
            Assert.AreEqual(0.6f, BattleGeometry.BannerFactor(BattleBannerSpec.Mine, 24), 1e-6);
            Assert.AreEqual(0.6f, BattleGeometry.BannerFactor(BattleBannerSpec.Theirs, 30), 1e-6);
            Assert.AreEqual(0.8f, BattleGeometry.BannerFactor(BattleBannerSpec.NoMove, 24), 1e-6);
            Assert.AreEqual(0.8f, BattleGeometry.BannerFactor(BattleBannerSpec.Waiting, 30), 1e-6);
            Assert.AreEqual(48 / 52f, BattleGeometry.BannerFactor(BattleBannerSpec.Mine, 48), 1e-6);
            Assert.AreEqual(1.3f, BattleGeometry.BannerFactor(BattleBannerSpec.Count, 80), 1e-6);
        }

        [TestCase(0, 88, new[] { 0, 88 })]
        [TestCase(0, 0, new int[0])]
        [TestCase(-1, 5, new[] { 0, 5 })]
        [TestCase(1, 88, new[] { 0, 177, 1, 88 })]
        [TestCase(2, 0, new[] { 1, 177 })]
        [TestCase(3, 12, new[] { 2, 177, 3, 12 })]
        [TestCase(5, 177, new[] { 3, 177, 4, 177 })]
        public void HpBonusLayers(int bonus, int width, int[] expected)
        {
            var layers = BattleGeometry.HpLayers(bonus, width);
            var flat = new int[layers.Length * 2];
            for (int i = 0; i < layers.Length; i++)
            {
                flat[2 * i] = layers[i].layer;
                flat[2 * i + 1] = layers[i].width;
            }
            CollectionAssert.AreEqual(expected, flat);
        }
    }
}
