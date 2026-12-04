using Games.Core.Common;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class GuideWindowTests
    {
        [Test]
        public void IconCodesFollowComMhNSqf()
        {
            Assert.AreEqual("unclassified/m-xu", HudGuideSpec.Icon.ArtKey("m-xu"));
            Assert.AreEqual("pets-wings/i-wing", HudGuideSpec.Icon.ArtKey("i-wing"));
            Assert.AreEqual("unclassified/battle_skill", HudGuideSpec.Icon.ArtKey("battle_skill"));
            Assert.IsNull(HudGuideSpec.Icon.ArtKey("lobby0"));
            Assert.IsNull(HudGuideSpec.Icon.ArtKey(""));
            Assert.AreEqual(9, HudGuideSpec.Icon.ChessCount);
            Assert.AreEqual(9, HudGuideSpec.Icon.SkillCells);
            Assert.AreEqual(4, HudGuideSpec.Icon.ElementCount);
            Assert.AreEqual("skills/skill1", HudGuideSpec.Icon.Skills);
        }

        [Test]
        public void LayoutFollowsTheRealStageLikeSqbw()
        {
            Assert.AreEqual(new Rect(1014, 18, 36, 36), HudGuideSpec.CloseRect(1068));
            Assert.AreEqual(new Rect(906, 18, 36, 36), HudGuideSpec.CloseRect(960));
            Assert.AreEqual(1044, HudGuideSpec.ContentW(1068, 0));
            Assert.AreEqual(330, HudGuideSpec.ListW(HudGuideSpec.ContentW(1068, 0)));
            Assert.AreEqual(330, HudGuideSpec.ListW(HudGuideSpec.ContentW(960, 0)));
            Assert.AreEqual(304, HudGuideSpec.ListW(HudGuideSpec.ContentW(760, 10)));
            Assert.AreEqual(400, HudGuideSpec.BodyH(500));
            Assert.AreEqual(440, HudGuideSpec.BodyH(540));
            Assert.AreEqual(new Rect(22, 54, 1034, 432), HudGuideSpec.Empty(1068, 500, 10));
        }

        [Test]
        public void ChatChannelsFollowSqfAndSqbaRead0312()
        {
            Assert.AreEqual("Lân cận", HudState.ChatChannelName(HudState.ChatNear));
            Assert.AreEqual("Hệ thống", HudState.ChatChannelName(HudState.ChatSystem));
            Assert.AreEqual("Chung", HudState.ChatChannelName(6));
            Assert.AreEqual("Chung", HudState.ChatChannelName(-1));
            Assert.AreEqual(UiColor.Of(Palette.Chat.Near), WorldChatWindow.ChannelColor(HudState.ChatAll));
            Assert.AreEqual(UiColor.Of(Palette.Chat.Near), WorldChatWindow.ChannelColor(HudState.ChatNear));
            Assert.AreEqual(UiColor.Of(Palette.Chat.World), WorldChatWindow.ChannelColor(HudState.ChatWorld));
            Assert.AreEqual(UiColor.Of(Palette.Chat.Clan), WorldChatWindow.ChannelColor(HudState.ChatClan));
            Assert.AreEqual(UiColor.Of(Palette.Chat.Private), WorldChatWindow.ChannelColor(HudState.ChatPrivate));
            Assert.AreEqual(UiColor.Of(Palette.Chat.Other), WorldChatWindow.ChannelColor(HudState.ChatSystem));
            Assert.AreEqual(UiColor.Of(Palette.Chat.Near), WorldChatWindow.ChannelColor(6));
        }

        static void Same(Rect expected, Rect actual) => Assert.AreEqual(expected, actual, $"{expected} vs {actual}");

        [Test]
        public void FullScreenTitlePlatesAre240By40AtTheTop()
        {
            Assert.AreEqual(new Vector3(240, 40, 0), new Vector3(HudGuideSpec.PlateW, HudGuideSpec.PlateH, HudGuideSpec.PlateTop));
            Assert.AreEqual(414, (HudStageSpec.Width - HudGuideSpec.PlateW) / 2);
            Same(new Rect(414, 0, 240, 40), HudBaoDienSpec.PlateRect);
        }
    }
}
