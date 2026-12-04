using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class BoardPaceArrowTests
    {
        GameObject _host;

        [TearDown]
        public void Close()
        {
            if (_host != null) Object.DestroyImmediate(_host);
        }

        BattleStage Stage()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _host = new GameObject("Host", typeof(RectTransform));
            var look = new CharacterRecord { name = "test", level = 15, element = 1 };
            var src = new OfflineBattleSource { Seed = 7 };
            BattleStart start = null;
            src.Started += s => start = s;
            src.Challenge(BattlePoses.Target(), look);
            for (int i = 0; i < 1000 && start == null; i++) src.Tick();
            var stage = new BattleStage(BattleUi.Node(_host.transform, "Stage"), start, look, null, 1068, 500, BattleLayoutSpec.BoardScaleDefault, new System.Random(7));
            stage.Board.Fill(new Board(start.Board));
            return stage;
        }

        BoardView Board()
        {
            _host = new GameObject("Host", typeof(RectTransform));
            return new BoardView(_host.transform, 0, 0, BattleBoardSpec.Cell, 0) { CanTouch = () => true };
        }

        [Test]
        public void Pieces_step_once_per_tick_outside_the_skill_state()
        {
            BattleStage stage = Stage();
            PieceMotion top = stage.Board.MotionAt(0);
            Assert.AreEqual(BattleBoardSpec.Grid - 1, top.Delay, "ô (0, 0) chờ (N − 1 − r) + c");
            for (int i = 1; i <= 4; i++)
            {
                stage.Step();
                Assert.AreEqual(BattleBoardSpec.Grid - 1 - i, top.Delay, "sqmx.j: N sai thì sqbl.a_ một lần mỗi tick");
            }
        }

        [Test]
        public void In_the_skill_state_pieces_step_as_often_as_A_and_the_marks_once()
        {
            BattleStage stage = Stage();
            PieceMotion top = stage.Board.MotionAt(0);
            stage.Board.ShowHint(new Move(1, 1, 1, 2));
            var steps = new List<int>();
            int before = top.Delay;
            for (int i = 0; i < 4; i++)
            {
                stage.Step(true);
                steps.Add(stage.LastSteps);
                Assert.AreEqual(before - stage.LastSteps, top.Delay, "sqmx.j 0x13fec1c: một n = sqjv.a() cho cả sqbl.a_ và A()");
                before = top.Delay;
            }
            CollectionAssert.AreEqual(new[] { 1, 2, 1, 2 }, steps, "sqjv 1, 2, 1, 2");
            Assert.AreEqual(4, stage.Board.HintPhase, "sqdp.a_ vẫn một lần mỗi tick");
        }

        [Test]
        public void The_arrow_sits_where_sqex_draws_frame_0_for_each_direction()
        {
            int[][] near = { new[] { 120, 145, 5, 6 }, new[] { 105, 165, 3, 17 }, new[] { 91, 148, 6, 10 }, new[] { 105, 130, 0, 33 } };
            int[][] far = { new[] { 121, 145, 5, 6 }, new[] { 105, 166, 3, 17 }, new[] { 90, 148, 6, 10 }, new[] { 105, 129, 0, 33 } };
            for (int dir = 0; dir < 4; dir++)
                for (int e = 0; e < BattleBoardSpec.Cursor.Loop; e++)
                {
                    (int x, int y, int t, int a) = BoardView.ArrowAt(105, 147, dir, e);
                    int[] want = e < 3 ? near[dir] : far[dir];
                    CollectionAssert.AreEqual(want, new[] { x, y, t, a }, $"sqex a_ 0xbf7c14, hướng {dir}, e = {e}");
                }
        }

        [Test]
        public void The_arrow_counter_steps_only_while_pointing_or_gliding_and_select_point_glide_keep_it()
        {
            BoardView b = Board();
            b.Select(3 * 8 + 3);
            for (int i = 0; i < 4; i++) b.Step();
            Assert.AreEqual(0, b.ArrowPhase, "trạng thái 2 (c 0xbff238): e đứng");
            b.Point(1, new Move(3, 3, 3, 4));
            for (int i = 0; i < 4; i++) b.Step();
            Assert.AreEqual(4, b.ArrowPhase, "trạng thái 1 (a 0xbff6d8): e tăng");
            b.Select(3 * 8 + 3);
            b.Step();
            Assert.AreEqual(4, b.ArrowPhase, "c() không đặt lại e");
            b.Point(1, new Move(3, 3, 2, 3));
            for (int i = 0; i < 3; i++) b.Step();
            Assert.AreEqual(0, b.ArrowPhase, "4 + 3 vòng 7");
            b.Glide(1, 3 * 8 + 3);
            b.Step();
            Assert.AreEqual(1, b.ArrowPhase, "trạng thái 3 tăng cả ở tick tới nơi (0xbfdd18 sau khi đọc trạng thái)");
            Assert.IsFalse(b.Gliding);
            b.Step();
            Assert.AreEqual(1, b.ArrowPhase, "tới nơi → trạng thái 2");
            b.Glide(1, 3 * 8 + 5);
            for (int i = 0; i < 3; i++) b.Step();
            Assert.AreEqual(4, b.ArrowPhase);
            Assert.IsTrue(b.Gliding);
            b.Deselect();
            Assert.IsFalse(b.Gliding, "hide() → trạng thái 0");
            b.Step();
            Assert.AreEqual(4, b.ArrowPhase, "ẩn thì e đứng");
        }

        [Test]
        public void The_arrow_specs_match_the_hint_transforms_and_the_emulated_offsets()
        {
            CollectionAssert.AreEqual(BattleBoardSpec.Cursor.HintTransform, BattleBoardSpec.Cursor.ArrowTransform);
            CollectionAssert.AreEqual(BattleBoardSpec.Cursor.HintAnchor, BattleBoardSpec.Cursor.ArrowAnchor);
            Assert.AreEqual(3, BattleBoardSpec.Cursor.ArrowSwitch);
            Assert.AreEqual(BattleViewSpec.ArrowMine, 9241);
            Assert.AreEqual(BattleViewSpec.ArrowTheirs, 9244);
        }
    }
}
