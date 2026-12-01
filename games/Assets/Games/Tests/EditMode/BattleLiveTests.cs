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

        void Open(int seed) => Open(seed, null);

        void Open(int seed, CharacterRecord rival)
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
            if (rival != null)
            {
                start.Opponent.IsMob = false;
                start.Opponent.Look = rival;
            }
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

        int Index(string name) => _host.transform.Find("Stage/Center/" + name).GetSiblingIndex();

        [Test]
        public void Layers_put_buff_icons_over_fighters_sword_bursts_over_skills_and_numbers_over_everything()
        {
            Assert.Less(Index("Fighters"), Index("Buff Icons"), "sqmx.a40: sqll.a 0x1418984 rồi sqop.a_ 0x141ccc8");
            Assert.Less(Index("Opponent Sparks"), Index("Buff Icons"));
            Assert.Less(Index("Skills"), Index("Sword Bursts"), "U[] 0x1423e64 sau H 0x14219d0");
            Assert.Less(Index("Sword Bursts"), Index("Sword Slashes"), "V[] 0x1425530 sau U[]");
            Assert.Less(Index("Sword Slashes"), Index("Numbers"));
            Assert.Less(Index("Clock"), Index("Numbers"), "R[][] 0x14277a4 sau đồng hồ");
            Assert.Less(Index("Effects"), Index("Numbers"));
        }

        [Test]
        public void Rage_burns_behind_the_fighter_with_three_front_flames_on_steps_three_and_four()
        {
            Assert.IsTrue(Until(() => _ctl.Flow.AcceptsInput));
            Transform player = _host.transform.Find("Stage/Center/Fighters/Player");
            Assert.Less(player.Find("Rage").GetSiblingIndex(), player.Find("Shadow").GetSiblingIndex(), "m.b trước bóng (sqeb.a_13 0xb51978)");
            Assert.Less(player.Find("Shadow").GetSiblingIndex(), player.Find("Body").GetSiblingIndex());
            Assert.Less(player.Find("Body").GetSiblingIndex(), player.Find("Rage Front").GetSiblingIndex(), "m.c sau G (0xb52cc8)");
            _stage.Fighter(0).Attack(_stage.Fighter(1), BattleFighterSpec.Flags.SwordHits, 0, true);
            var front = new System.Collections.Generic.List<int>();
            for (int t = 1; t <= 12; t++)
            {
                _stage.Fighter(0).Step();
                if (Visible(player.Find("Rage Front")) > 0) front.Add(t);
                if (t <= 11) Assert.IsTrue(player.Find("Rage").gameObject.activeSelf && Visible(player.Find("Rage")) > 0, "tick " + t);
            }
            CollectionAssert.AreEqual(new[] { 8, 9 }, front, "sqec.c 0xb65ab4: động tác 1 bước 3–4");
            Assert.AreEqual(3, player.Find("Rage Front").GetComponentsInChildren<RawImage>(true).Length);
            Assert.IsFalse(player.Find("Rage").gameObject.activeSelf, "tắt sau động tác 2");
            Assert.AreEqual((-1, -1), _stage.Fighter(0).Rage);
        }

        [Test]
        public void A_sword_skill_sends_the_caster_lunging_after_ten_ticks()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var r = new MoveResult { Side = 0, Skill = 1003 };
            _stage.Fighter(0).Cast();
            _stage.Skills.Cast(r, 1);
            int lunge = -1;
            for (int t = 1; t <= 40 && lunge < 0; t++)
            {
                _stage.Step();
                if (_stage.Fighter(0).Motion.State == BattleFighterSpec.Lunge) lunge = t;
            }
            Assert.AreEqual(SkillScriptSpec.Sword.HitDelay, lunge, "sqef: sqmx.a(1 − bên, 34, 24, true) 0xb8ffac");
        }

        [Test]
        public void A_player_opponent_is_built_with_its_look()
        {
            var rival = new CharacterRecord { name = "rival", level = 30, weapon = 83100, wing = 130000 };
            rival.appearance.gender = 0;
            Open(7, rival);
            Transform body = _host.transform.Find("Stage/Center/Fighters/Opponent/Body");
            Assert.Greater(Visible(body), 2, "sqll.c(…, 1) dựng sqeb như bên 0 (sqll.c6 0x11b2afc)");
            Assert.IsNotNull(_host.transform.Find("Stage/Center/Fighters/Opponent/Shadow"));
            Assert.AreEqual(0, _stage.Fighter(1).Rig.WingAction);
        }

        [Test]
        public void The_shadow_scales_with_the_character_setting()
        {
            int keep = HudPrefs.CharacterScale;
            try
            {
                HudPrefs.CharacterScale = 150;
                Open(7);
                RectTransform shadow = (RectTransform)_host.transform.Find("Stage/Center/Fighters/Player/Shadow");
                Assert.AreEqual(BattleFighterSpec.Shadow.W * 1.5f * Bu.S, shadow.sizeDelta.x, 0.01f, "bóng vẽ trong ma trận sqll.a11 0x11c5d54");
                (float x, float y, float w, float h) box = _stage.Fighter(0).Box;
                Assert.AreEqual(-(box.y + box.h - BattleFighterSpec.Shadow.Drop * 1.5f) * Bu.S, shadow.anchoredPosition.y, 0.01f);
            }
            finally
            {
                HudPrefs.CharacterScale = keep;
            }
        }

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
                number |= _stage.Effects.Numbers.GetComponentsInChildren<Image>().Any(i => i.enabled && i.transform.parent.name.StartsWith("Damage"));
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
            Transform rage = _host.transform.Find("Stage/Center/Fighters/Player/Rage");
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
                    most = Math.Max(most, Visible(_host.transform.Find("Stage/Center/Skills")) + Visible(_host.transform.Find("Stage/Center/Sword Slashes")) +
                        Visible(_host.transform.Find("Stage/Center/Sword Bursts")) + VisibleEffects());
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

        [Test]
        public void Breaking_a_fire_sword_piece_draws_no_board_explosion()
        {
            _stage.Board.Morph(new[] { 0 }, Piece.FireSword);
            for (int i = 0; i < 40 && _stage.Board.CodeAt(0) != Piece.FireSword; i++) _stage.Board.Step();
            Assert.AreEqual(Piece.FireSword, _stage.Board.CodeAt(0));
            var wave = new Wave();
            wave.Cleared.Add(0);
            _ctl.ClearWave(wave, 0, 0);
            Assert.IsEmpty(_stage.Effects.BurstStates.ToArray(), "sqke chỉ do sqef/sqnt/sqnu/sqoi dựng; sqmx.k chỉ gọi trong a74 (0x146dbd8, 0x1470ad8, 0x1471884)");
        }
    }
}
