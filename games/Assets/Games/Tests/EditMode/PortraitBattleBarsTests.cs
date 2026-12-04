using Games.Core.Battle.Net;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md#trận-đánh: màn dọc, Bảng ghép trên 100 % thì nội lực / nộ vào khung bên như màn ngang
    // (sqll.c(Z) 0x11cd274 cờ N, sqll.a28 0x11df098 giả lập với N = 0 / 1).
    public class PortraitBattleBarsTests
    {
        const int W = 500, H = 1068;
        GameObject _host;
        Vector2Int? _old;

        [SetUp]
        public void SetUp()
        {
            _old = StageSize.ScreenOverride;
            StageSize.ScreenOverride = new Vector2Int(1080, 2307);
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null) Object.DestroyImmediate(_host);
            StageSize.ScreenOverride = _old;
        }

        BattleStage Open(int scale, int kind = 0)
        {
            _host = new GameObject("Host", typeof(RectTransform));
            var look = new CharacterRecord { name = "test", level = 15, element = 1 };
            var src = new OfflineBattleSource { Seed = 7 };
            BattleStart start = null;
            src.Started += s => start = s;
            src.Challenge(BattlePoses.Target(), look);
            for (int i = 0; i < 1000 && start == null; i++) src.Tick();
            start.Kind = kind;
            return new BattleStage(UiKit.Node(_host.transform, "Stage"), start, look, null, W, H, scale, new System.Random(7));
        }

        static bool Active(BattleStage s, string path) => s.Root.Find(path).gameObject.activeSelf;

        static float PanelHeight(BattleStage s) =>
            s.Root.Find("Center/Player Panel/Back/Panel").GetComponent<RectTransform>().sizeDelta.y / HudStageSpec.Scale;

        static float HpTop(BattleStage s) =>
            -s.Root.Find("Center/Player Panel/Back/Hp").GetComponent<RectTransform>().anchoredPosition.y / HudStageSpec.Scale;

        [Test]
        public void Board_at_100_keeps_vertical_bars_and_the_short_panel()
        {
            BattleStage s = Open(100);
            Assert.IsTrue(s.Portrait);
            Assert.AreEqual(52, s.Cell);
            Assert.IsTrue(s.Panel(0).BarsBeside);
            Assert.IsTrue(Active(s, "Center/Player Bars"));
            Assert.IsTrue(Active(s, "Center/Opponent Bars"));
            Assert.IsFalse(Active(s, "Center/Player Panel/Back/Mana"));
            Assert.IsFalse(Active(s, "Center/Player Panel/Back/Power Trough"));
            Assert.AreEqual(BattleViewSpec.Portrait.PanelHeight, PanelHeight(s), 1e-3f);
            Assert.AreEqual(BattleLayoutSpec.Side.HpY + BattleViewSpec.Portrait.RowShift, HpTop(s), 1e-3f);
        }

        [Test]
        public void Board_at_110_moves_mana_and_power_into_the_tall_panel_and_back()
        {
            BattleStage s = Open(110);
            Assert.AreEqual(57, s.Cell);
            Assert.IsFalse(s.Panel(0).BarsBeside);
            Assert.IsFalse(s.Panel(1).BarsBeside);
            Assert.IsFalse(Active(s, "Center/Player Bars"));
            Assert.IsFalse(Active(s, "Center/Opponent Bars"));
            Assert.IsTrue(Active(s, "Center/Player Panel/Back/Mana"));
            Assert.IsTrue(Active(s, "Center/Opponent Panel/Back/Power"));
            Assert.AreEqual(BattleLayoutSpec.Side.PanelHeight, PanelHeight(s), 1e-3f);
            Assert.AreEqual(BattleLayoutSpec.Side.HpY, HpTop(s), 1e-3f);
            (int left, _, int top) = BattlePortrait.Panels(W, BattlePortrait.Origin(W, H, 57).y);
            GemTarget mana = s.Panel(0).ManaTarget;
            GemTarget landscape = GemTarget.Bar(left + BattleLayoutSpec.Side.TroughX + BattleLayoutSpec.Side.FillInset,
                top + BattleLayoutSpec.Side.ManaY + BattleLayoutSpec.Side.FillInset, BattleLayoutSpec.Side.FillW, BattleLayoutSpec.Side.FillH);
            Assert.AreEqual((landscape.X, landscape.Y), (mana.X, mana.Y), "tia đá bay vào hàng nội lực trong khung");

            s.Layout(W, H, 100);
            Assert.IsTrue(s.Panel(0).BarsBeside, "kéo Bảng ghép về 100 % trong trận: thanh dọc lại");
            Assert.IsTrue(Active(s, "Center/Player Bars"));
            Assert.IsFalse(Active(s, "Center/Player Panel/Back/Mana"));
            Assert.AreEqual(BattleViewSpec.Portrait.PanelHeight, PanelHeight(s), 1e-3f);
        }

        [Test]
        public void Timed_battle_shows_the_time_row_only_inside_the_panel()
        {
            BattleStage wide = Open(110, BattleFlowSpec.TimedKind);
            Assert.IsTrue(wide.Panel(1).TimeBar, "khung bên như màn ngang: hàng thời gian");
            Object.DestroyImmediate(_host);
            BattleStage narrow = Open(100, BattleFlowSpec.TimedKind);
            Assert.IsFalse(narrow.Panel(1).TimeBar, "thanh dọc thời gian chưa làm: giữ thanh nộ");
        }
    }
}
