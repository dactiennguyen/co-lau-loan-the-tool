using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Specs;
using Games.Core.World;
using Games.Dev;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace Games.Tests
{
    public class VerifyFixV3Tests
    {
        [SetUp]
        public void Begin()
        {
            MapAttack.ResetFrame();
            ClearFarm();
        }

        [TearDown]
        public void End()
        {
            MapAttack.ResetFrame();
            ClearFarm();
        }

        static void ClearFarm()
        {
            MapAutoFarm.HoldingKey = false;
            MapAutoFarm.KeyUp = null;
            MapAutoFarm.PathWalking = null;
            MapAutoFarm.StopPathWalk = null;
            MapAutoFarm.Stop(0);
        }

        [Test]
        public void Select_counter_advances_once_per_logic_tick_before_the_phases()
        {
            MapAttack.ResetFrame();
            var t = new GameTicker(MapAttack.AdvanceFrame);
            var step = new List<int>();
            var hero = new List<int>();
            t.Add(TickPhase.Step, () => step.Add(MapAttack.Frame));
            t.Add(TickPhase.Hero, () => hero.Add(MapAttack.Frame));
            t.Advance(0.016f, 0.016f);
            t.Advance(0.016f, 0.032f);
            Assert.AreEqual(0, MapAttack.Frame, "chưa đủ 0,04 s");
            t.Advance(0.016f, 0.048f);
            Assert.AreEqual(1, MapAttack.Frame);
            t.Advance(0.2f, 0.248f);
            Assert.AreEqual(3, MapAttack.Frame, "sqes: tối đa 2 bước mỗi khung");
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, step, "sqla.l: f++ rồi z.j_() trong từng bước");
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 3 }, hero);
            t.Advance(-1f, 0.1f);
            Assert.AreEqual(3, MapAttack.Frame, "dt ≤ 0: không bước");
            MapAttack.ResetFrame();
        }

        [Test]
        public void Frame_counter_wraps_at_10001()
        {
            MapAttack.ResetFrame();
            for (int i = 0; i < AttackSpec.TickWrap - 1; i++) MapAttack.AdvanceFrame();
            Assert.AreEqual(10000, MapAttack.Frame);
            MapAttack.AdvanceFrame();
            Assert.AreEqual(0, MapAttack.Frame);
            for (int i = 0; i < AttackSpec.TickWrap + 7; i++) MapAttack.AdvanceFrame();
            Assert.AreEqual(7, MapAttack.Frame);
            MapAttack.ResetFrame();
        }

        [Test]
        public void Server_coordinates_turn_into_client_units_like_sqjp_c()
        {
            var want = new (int server, int client)[]
            {
                (-10, -15), (-3, -4), (-2, -3), (-1, -1), (0, 0), (1, 2), (2, 3), (3, 5), (7, 11),
                (100, 150), (101, 152), (404, 606), (505, 758), (1000, 1500), (1001, 1502),
            };
            foreach ((int server, int client) in want) Assert.AreEqual(client, MapPlayer.Client(server), "sqjp.c(" + server + ")");
        }

        [Test]
        public void Other_players_interpolate_and_truncate_in_client_units()
        {
            var t = new PlayerTrack();
            t.Push(PlayerTrack.ToClient(new PlayerMove { Id = 1, X = 100, Y = 400, State = 1, TimeMs = 1000 }));
            t.Push(PlayerTrack.ToClient(new PlayerMove { Id = 1, X = 101, Y = 400, State = 1, TimeMs = 1100 }));
            Assert.AreEqual(150, t[0].X, "khoá lưu toạ độ client");
            Assert.AreEqual(152, t[1].X);
            Assert.AreEqual(1118, t[1].TimeMs);
            PlayerPose p = t.Sample(1000 + PlayerTrackSpec.DelayMs + 59);
            Assert.AreEqual(151, p.X, "fcvtzs(150 + 0,5·2) = 151; cắt trên toạ độ server rồi ×1,5 cho 150");
            Assert.AreEqual(600, p.Y);
            Assert.AreEqual(151 + PhysicsSpec.Width / 2, MapPlayer.FeetX(p.X), 1e-4, "không nhân 1,5 lần nữa");
            Assert.AreEqual(600 + PhysicsSpec.Height, MapPlayer.FeetY(p.Y), 1e-4);
        }

        [Test]
        public void Mail_button_and_dot_move_right_when_the_top_up_button_is_hidden()
        {
            Assert.IsTrue(new HudState().TopUpButton, "chưa có nguồn: mặc định hiện");
            Assert.AreEqual(718f, HudLogic.MailX(true));
            Assert.AreEqual(768f, HudLogic.MailX(false));
            Assert.AreEqual(new Rect(750, 12, 14, 14), HudLogic.MailDot(true));
            Assert.AreEqual(new Rect(800, 12, 14, 14), HudLogic.MailDot(false));
            Assert.AreEqual(HudClusterSpec.Round.MailDot, HudLogic.MailDot(true));
        }

        static BattleFlow Flow(bool playerFirst)
        {
            var battle = new OfflineBattle(new Random(9));
            BattleStart start = battle.Open("hero", 30, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1, Button = playerFirst });
            var flow = new BattleFlow(new Stage(), start, new Random(1));
            return flow;
        }

        static void ToInput(BattleFlow flow)
        {
            for (int i = 0; i < 400 && flow.State != BattleFlow.Input; i++) flow.Tick();
            Assert.AreEqual(BattleFlow.Input, flow.State);
        }

        [Test]
        public void Stop_auto_marks_this_battle_and_keeps_auto_on()
        {
            BattleFlow flow = Flow(true);
            flow.SetAuto(true);
            flow.Begin();
            Assert.IsTrue(flow.AutoActive, "sqa.c() = g && !i");
            flow.StopAutoThisBattle();
            Assert.IsTrue(flow.Auto, "g giữ nguyên");
            Assert.IsTrue(flow.AutoStopped, "sqa.i = 1");
            Assert.IsFalse(flow.AutoActive);
            Assert.AreEqual(0, flow.AutoDelay);
            flow.OnTurn(true);
            ToInput(flow);
            Assert.AreEqual(0, flow.AutoDelay, "sqma.c13 chỉ gọi q() khi sqa.c()");
            flow.Begin();
            Assert.IsTrue(flow.AutoActive, "trận sau: sqa.a(Z) đặt i = 0");
        }

        [Test]
        public void Auto_still_plays_when_not_stopped()
        {
            BattleFlow flow = Flow(true);
            flow.SetAuto(true);
            flow.Begin();
            flow.OnTurn(true);
            ToInput(flow);
            Assert.Greater(flow.AutoDelay, 0);
        }

        [Test]
        public void Map_auto_farm_stop_releases_key_95_stops_path_walk_and_stamps_time()
        {
            var keys = new List<int>();
            int stops = 0;
            bool walking = true;
            MapAutoFarm.KeyUp = k => keys.Add(k);
            MapAutoFarm.PathWalking = () => walking;
            MapAutoFarm.StopPathWalk = () => { stops++; walking = false; };
            MapAutoFarm.HoldingKey = true;
            MapAutoFarm.TargetMob = 2;
            MapAutoFarm.Q = "q";
            MapAutoFarm.Phase = 3;
            MapAutoFarm.Stop(777000);
            CollectionAssert.AreEqual(new[] { BattleFlowSpec.AutoStop.HeldKey }, keys, "sqb.m: e_(95) khi L");
            Assert.AreEqual(95, BattleFlowSpec.AutoStop.HeldKey);
            Assert.IsFalse(MapAutoFarm.HoldingKey, "L = false");
            Assert.AreEqual(1, stops, "com.mh.b.sqa.e() khi b()");
            Assert.AreEqual((BattleFlowSpec.AutoStop.NoTarget, (string)null, BattleFlowSpec.AutoStop.Idle, 777000L),
                (MapAutoFarm.TargetMob, MapAutoFarm.Q, MapAutoFarm.Phase, MapAutoFarm.I), "G, Q = null; sqb.b(0): C = 0, I = now");
            MapAutoFarm.Stop(778000);
            Assert.AreEqual(1, keys.Count, "không giữ phím: không nhả");
            Assert.AreEqual(1, stops, "không đi đường: không tắt");
            Assert.AreEqual(778000L, MapAutoFarm.I);
        }

        sealed class Stage : IBattleStage
        {
            public void FillBoard(Board board) { }
            public void ClearBoard(Board board) { }
            public void SwapPieces(Move move) { }
            public void SwapBack(Move move) { }
            public void ClearWave(Wave wave, int index, int side) { }
            public void DropWave(Wave wave) { }
            public void ShowTurn(int side, bool changed) { }
            public void ShowCount(int side, int count) { }
            public void ClockStarted(int startTick, int turnMs) { }
            public void ClockStopped() { }
            public void ShowHint(Move move) { }
            public void HideHint() { }
            public void ApplyUnits(MoveResult result) { }
            public bool FightersSettled => true;
            public void TakeEnd(bool won) { }
            public void ShowEnd(bool won) { }
            public void ShowNoMoves() { }
            public void Leave() { }
            public void MobGlide(Move move) { }
            public void MobCursor(Move move) { }
            public void Waiting(bool on) { }
            public void Sound(string key) { }
            public void SendSwap(Move move) { }
            public void SendSkill(int skill) { }
            public void SendItem(int slot) { }
            public int CastSkill(MoveResult result) => 0;
            public void RequestMobMove() { }
        }
    }
}
