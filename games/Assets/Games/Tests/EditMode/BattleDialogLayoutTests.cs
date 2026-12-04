using Games.Core.Battle.Presentation;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class BattleDialogLayoutTests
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
    }
}
