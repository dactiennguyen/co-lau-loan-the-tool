using Games.Core.Battle;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class BattleAreaATests
    {
        static void Same(Rect expected, Rect actual) => Assert.AreEqual(expected, actual, $"{expected} vs {actual}");

        [Test]
        public void SkillFrameIsPanePlus64AndSitsThreeAboveCentre()
        {
            BattleDialogLayout.Boxed b = BattleDialogLayout.Box(300, 222);
            Same(new Rect(364, 104, 340, 286), b.Frame);
            Same(new Rect(414, 99, 240, 40), b.Plate);
            Same(new Rect(384, 148, 300, 222), b.Pane);
            Assert.AreEqual(HudStageSpec.Height / 2 - 3, b.Frame.y + b.Frame.height / 2);
        }

        [Test]
        public void BagFrameFloorsTheOddHalves()
        {
            BattleDialogLayout.Boxed b = BattleDialogLayout.Box(323, 200);
            Same(new Rect(352, 115, 363, 264), b.Frame);
            Same(new Rect(413, 110, 240, 40), b.Plate);
            Same(new Rect(372, 159, 323, 200), b.Pane);
        }

        [Test]
        public void OddFrameHeightFloorsTheBottomInYUp()
        {
            BattleDialogLayout.Boxed b = BattleDialogLayout.Box(300, 223);
            Assert.AreEqual(287, b.Frame.height);
            Assert.AreEqual(104, b.Frame.y);
            Assert.AreEqual(b.Frame.y - 5, b.Plate.y);
            Assert.AreEqual(b.Frame.y + 44, b.Pane.y);
        }

        [Test]
        public void TitlePlateUsesTheSkinNinePatch()
        {
            Assert.AreEqual(new Vector4(24, 24, 20, 20), HudFrameSpec.Dialog.PlateSlice);
            Assert.AreEqual(40, HudFrameSpec.Dialog.PlateH);
        }

        [Test]
        public void ChatFrameIsWindowBgWithInset21()
        {
            Same(new Rect(216, 327, 636, 143), BattleDialogLayout.Chat(600));
            Assert.AreEqual(21, BattleDialogLayout.ChatInsetStart);
            Assert.AreEqual(15, BattleDialogLayout.ChatInsetEnd);
            Assert.AreEqual(20, BattleUiSpec.Chat.LabelH);
            Assert.AreEqual("ui/x1/window_bg", DialogSpec.Notice.Frame);
            Same(new Rect(466, 327, 136, 143), BattleDialogLayout.Chat(BattleGeometry.ChatWidth(150)));
        }

        [Test]
        public void SettingsPadsAndContentTop()
        {
            Assert.AreEqual(-3, BattleDialogLayout.SettingsPlateTop);
            Assert.AreEqual(48, BattleDialogLayout.SettingsContentTop);
            Assert.AreEqual(256, BattleDialogLayout.SettingsInnerWidth);
            Assert.AreEqual(100 + 32 + 8 + 20, BattleDialogLayout.SettingsHeight(100, 32));
        }

        [Test]
        public void NegativePadTopRowHasNoHeightAndCentresTheActor()
        {
            Assert.AreEqual((0f, -49f), BattleDialogLayout.PaddedRow(-58, 40));
            Assert.AreEqual((0f, -47f), BattleDialogLayout.PaddedRow(-54, 40));
            Assert.AreEqual((13f, -6f), BattleDialogLayout.PaddedRow(-6, 15, 4));
            Assert.AreEqual((40f, -4f), BattleDialogLayout.PaddedRow(-4, 44));
        }

        [Test]
        public void SettingsRowStacksHeaderSliderAndMarks()
        {
            Assert.AreEqual(16, BattleUiSpec.Settings.HeaderH);
            Assert.AreEqual(16 + 44 - 6, BattleDialogLayout.SettingsMarkTop);
            Assert.AreEqual(16 + 44 + 13, BattleDialogLayout.SettingsRowH);
            Assert.AreEqual(200, BattleUiSpec.Settings.MarkW);
            Assert.AreEqual(15, BattleUiSpec.Settings.MarkH);
        }

        [Test]
        public void FullScreenTitlePlatesAre240By40AtTheTop()
        {
            Assert.AreEqual(new Vector3(240, 40, 0), new Vector3(HudGuideSpec.PlateW, HudGuideSpec.PlateH, HudGuideSpec.PlateTop));
            Assert.AreEqual(414, (HudStageSpec.Width - HudGuideSpec.PlateW) / 2);
            Same(new Rect(414, 0, 240, 40), HudBaoDienSpec.PlateRect);
        }

        [Test]
        public void HpFillIsThreeSliceWithSixUnitCaps()
        {
            Assert.AreEqual(new Vector4(6, 0, 6, 0), BattleViewSpec.Side.HpSlice);
            CollectionAssert.AreEqual(new[] { "hud_bar_fill_hp", "bhud_hp_fill_bonus1", "bhud_hp_fill_bonus2", "bhud_hp_fill_bonus3", "bhud_hp_fill_bonus4" },
                BattleViewSpec.Side.HpFills);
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

        [Test]
        public void NoBonusSourceYet()
        {
            Assert.AreEqual(0, new Fighter().HpBonus);
            Assert.AreEqual(3, new Fighter { HpBonus = 3 }.Clone().HpBonus);
        }
    }
}
