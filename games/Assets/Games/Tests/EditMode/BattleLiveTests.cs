using System;
using System.Linq;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Specs;
using Games.Dev;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    public class BattleLiveTests
    {
        GameObject _host;
        BattleStage _stage;
        BattleController _ctl;
        OfflineBattleSource _src;
        float _alpha;
        bool _buff;

        [SetUp]
        public void Open()
        {
            _buff = OfflineBattle.BuffPlayer;
            OfflineBattle.BuffPlayer = false;
            Open(7);
        }

        void Open(int seed)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
            _host = new GameObject("Host", typeof(RectTransform));
            var look = new CharacterRecord { name = "test", level = 15, element = 1 };
            look.appearance.gender = 1;
            _src = new OfflineBattleSource { Seed = seed };
            BattleStart start = null;
            _src.Started += s => start = s;
            _src.Challenge(BattlePoses.Target(), look);
            for (int i = 0; i < 1000 && start == null; i++) _src.Tick();
            var rng = new System.Random(seed);
            RectTransform root = Bu.Node(_host.transform, "Stage");
            _stage = new BattleStage(root, start, look, null, 1068, 500, BattleLayoutSpec.BoardScaleDefault, rng);
            _ctl = new BattleController(start, _src, _stage, rng);
            _ctl.Begin();
        }

        [TearDown]
        public void Close()
        {
            UnityEngine.Object.DestroyImmediate(_host);
            OfflineBattle.BuffPlayer = _buff;
        }

        void Tick(int n = 1)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            for (int i = 0; i < n; i++)
            {
                _ctl.Step();
                for (int f = 0; f < 3; f++)
                {
                    _alpha = (_alpha + 0.37f) % 1f;
                    _ctl.Present(_alpha);
                }
            }
        }

        bool Until(Func<bool> done, int max = 2000)
        {
            for (int i = 0; i < max; i++)
            {
                if (done()) return true;
                Tick();
            }
            return done();
        }

        bool Play(short kind)
        {
            BattleFlow f = _ctl.Flow;
            int n = f.Board.Size;
            foreach (Move m in Rules.LegalMoves(f.Board))
            {
                Board b = f.Board.Clone();
                short t = b[m.From(n)];
                b[m.From(n)] = b[m.To(n)];
                b[m.To(n)] = t;
                bool[] hit = Rules.FindRuns(b, out _);
                for (int i = 0; i < hit.Length; i++)
                    if (hit[i] && Piece.Kind(b[i]) == kind) return f.TryMove(m);
            }
            return false;
        }

        static int Visible(Transform t) =>
            t == null ? 0 : t.GetComponentsInChildren<Graphic>().Count(g => g.enabled && g.color.a > 0 && (g is Image i ? i.sprite != null : g is RawImage r && r.texture != null));

        int VisibleEffects() => Visible(_stage.Effects.Root);

        float Fill(int side, string bar) =>
            _host.transform.GetComponentsInChildren<Image>(true).First(i => i.name == bar && i.transform.parent.parent.name == (side == 0 ? "Player Panel" : "Opponent Panel")).fillAmount;

        [Test]
        public void A_peach_match_flies_bits_and_then_grows_the_power_bar()
        {
            bool played = false;
            float before = 0;
            for (int seed = 1; seed < 30 && !played; seed++)
            {
                Open(seed);
                Assert.IsTrue(Until(() => _ctl.Flow.AcceptsInput), "tới lượt mình");
                Tick(40);
                before = Fill(0, "Power");
                played = Play(Piece.Peach);
            }
            Assert.IsTrue(played, "có nước ăn đào");
            int most = 0;
            for (int t = 0; t < 30; t++)
            {
                Tick();
                most = Math.Max(most, VisibleEffects());
            }
            Assert.Greater(most, 0, "hạt sqld bay khi ăn đào");
            Assert.IsTrue(Until(() => Fill(0, "Power") > before, 400), "thanh nộ tăng sau chuỗi ăn");
        }

        [Test]
        public void A_sword_match_lunges_hits_and_shows_a_number_and_sparks()
        {
            Assert.IsTrue(Until(() => _ctl.Flow.AcceptsInput));
            Tick(40);
            Assert.IsTrue(Play(Piece.Sword), "có nước ăn kiếm");
            bool swung = false, number = false;
            int sparks = 0;
            for (int t = 0; t < 200; t++)
            {
                Tick();
                swung |= _stage.Fighter(0).Motion.State == BattleFighterSpec.Swing;
                number |= _stage.Effects.Root.GetComponentsInChildren<Image>().Any(i => i.enabled && i.transform.parent.name.StartsWith("Damage"));
                sparks = Math.Max(sparks, Visible(_host.transform.Find("Stage/Center/Opponent Sparks")));
            }
            Assert.IsTrue(swung, "người chơi lao tới và vung đòn");
            Assert.Greater(sparks, 0, "tia sqlc khi trúng");
            Assert.IsTrue(number, "số sát thương nổi");
        }

        [Test]
        public void A_full_power_sword_match_burns_rage_for_13_ticks_before_the_lunge()
        {
            Assert.IsTrue(Until(() => _ctl.Flow.AcceptsInput));
            Tick(40);
            Fighter p = _ctl.Start.Player;
            p.Power = p.PowerMax;
            _src.Battle.Start.Player.Power = p.PowerMax;
            Assert.IsTrue(Play(Piece.Sword), "có nước ăn kiếm");
            Transform rage = _host.transform.Find("Stage/Center/Fighters/Rage");
            int firstRage = -1, firstLunge = -1;
            for (int t = 0; t < 200; t++)
            {
                Tick();
                if (firstRage < 0 && Visible(rage) > 0) firstRage = t;
                if (firstLunge < 0 && _stage.Fighter(0).Motion.State == BattleFighterSpec.Lunge) firstLunge = t;
            }
            Assert.GreaterOrEqual(firstRage, 0, "lửa giận 9200 hiện (sqa.h 0x6d7604)");
            Assert.GreaterOrEqual(firstLunge - firstRage, BattleFighterSpec.Delay - 1, "lao sau 13 tick (i = 13)");
        }

        [Test]
        public void Every_learned_skill_plays_something_when_cast_in_tick_play()
        {
            OfflineBattle.BuffPlayer = true;
            var silent = new System.Collections.Generic.List<int>();
            foreach (int id in BattleSkillSpec.Ids)
            {
                Open(7);
                Assert.IsTrue(Until(() => _ctl.Flow.AcceptsInput), "tới lượt mình");
                Tick(40);
                Assert.IsTrue(_ctl.Cast(id), "dùng được " + id);
                int most = 0;
                for (int t = 0; t < 160; t++)
                {
                    Tick();
                    most = Math.Max(most, Visible(_host.transform.Find("Stage/Center/Skills")) + VisibleEffects());
                }
                if (most == 0) silent.Add(id);
            }
            Assert.IsEmpty(silent, "kỹ năng không vẽ gì: " + string.Join(", ", silent));
        }

        [Test]
        public void Turn_and_end_banners_show_in_tick_play()
        {
            bool banner = false;
            for (int t = 0; t < 300 && !banner; t++)
            {
                Tick();
                banner = _stage.TurnBanner.Kind != BattleBannerSpec.None;
            }
            Assert.IsTrue(banner, "biển lượt hiện");
            _stage.End.Show(true);
            Tick(5);
            Assert.IsTrue(_stage.End.Showing);
            Assert.IsTrue(_host.transform.GetComponentsInChildren<Image>().Any(i => i.name == "End Banner" && i.enabled && i.sprite != null));
        }
    }
}
