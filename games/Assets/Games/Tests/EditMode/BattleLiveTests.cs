using System;
using System.Linq;
using Games.Core.Battle.Net;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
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

        void Open(int seed, CharacterRecord rival, int kind = 0)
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
            start.Kind = kind;
            var rng = new System.Random(seed);
            RectTransform root = UiKit.Node(_host.transform, "Stage");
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
            Assert.Less(Index("Hit Sparks"), Index("Buff Icons"));
            Assert.Less(Index("Mana Sparks"), Index("Buff Icons"));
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
            _stage.Skills.Cast(r, Element.Fire);
            int lunge = -1;
            for (int t = 1; t <= 40 && lunge < 0; t++)
            {
                _stage.Advance();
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
        public void Everything_sqmx_draws_sits_under_the_shaking_center_and_the_buttons_do_not()
        {
            Open(7);
            foreach (string name in new[] { "Background", "Player Panel", "Opponent Panel", "Fighters", "Notice", "Turn Banner", "Effects", "Clock", "Numbers", "End Banner" })
                Assert.IsNotNull(_stage.Center.Find(name), name + ": sqmx.a40 0x140d550 vẽ bằng sql trong sqla.k() 0x10d93fc (camera đã dời)");
            Assert.IsNull(_stage.Center.Find("Left"), "com.g.t.sqad là scene2d, vẽ trong Stage.draw() sau k()");
            Assert.IsNull(_stage.Center.Find("Right"));
            Assert.AreSame(_stage.Root, _stage.Center.parent);
        }

        [Test]
        public void A_heavy_hit_shakes_the_battle_center_not_the_buttons_and_vibrates_only_when_crit_vibrate_is_on()
        {
            bool keepVibrate = HudPrefs.CritVibrate;
            try
            {
                foreach (bool on in new[] { false, true })
                {
                    Open(7);
                    HudPrefs.CritVibrate = on;
                    var pulses = new System.Collections.Generic.List<(int, int, int)>();
                    int hit = -1, now = 0;
                    _stage.Vibrate = (ms, amplitude) => pulses.Add((now, ms, amplitude));
                    _stage.Fighter(0).Motion.Heavy += () => hit = now;
                    _stage.Fighter(0).Attack(_stage.Fighter(1), BattleFighterSpec.Flags.SwordHits, BattleFighterSpec.Flags.Heavy, false);
                    var seen = new System.Collections.Generic.List<Vector2>();
                    Vector2 rest = BattleStage.CenterAt(_stage.Width);
                    Transform left = _stage.Root.Find("Left"), right = _stage.Root.Find("Right");
                    Vector2 leftAt = ((RectTransform)left).anchoredPosition, rightAt = ((RectTransform)right).anchoredPosition;
                    for (now = 0; now < 40; now++)
                    {
                        _stage.Step();
                        seen.Add(_stage.Center.anchoredPosition - rest);
                        Assert.AreEqual(Vector2.zero, _stage.Root.anchoredPosition, "sqla.render 0x10e3fc8: Stage.draw() sau k(), camera.update() bỏ độ lệch");
                        Assert.AreEqual(leftAt, ((RectTransform)left).anchoredPosition, "thanh nút com.g.t.sqad là scene2d, không rung");
                        Assert.AreEqual(rightAt, ((RectTransform)right).anchoredPosition, "thanh nút com.g.t.sqad là scene2d, không rung");
                    }
                    Assert.AreEqual(3, hit, "trúng ở bước A() thứ 5: sqjv 1, 2, 1, 2 → tick 3");
                    var expected = on
                        ? new[] { (hit, 120, 255), (hit + 5, 60, 179), (hit + 10, 60, 115), (hit + 15, 60, 64) }
                        : new (int, int, int)[0];
                    CollectionAssert.AreEqual(expected, pulses, "sqdb.a() 0xa2cf8c vibrate(120,255), sqdb.b() 0xa2d72c (60,179/115/64) ở d = 5/10/15");
                    var cycle = new[] { (0, 0), (0, -7), (0, 7), (7, 0), (-7, 0) };
                    for (int t = 0; t < 19; t++)
                    {
                        (int x, int y) = cycle[t % 5];
                        Assert.Less(Vector2.Distance(new Vector2(x * HudStageSpec.Scale, -y * HudStageSpec.Scale), seen[hit + 1 + t]), 1e-3f, "camera sqla.i += (−k, l) trong sqla.k() 0x10d93fc, q = " + (19 - t));
                    }
                    Assert.Less(seen[hit + 20].magnitude, 1e-3f);
                }
            }
            finally
            {
                HudPrefs.CritVibrate = keepVibrate;
            }
        }

        [Test]
        public void Crit_vibrate_is_off_until_the_player_turns_it_on()
        {
            const string key = "cllt.crit_vibrate";
            bool had = PlayerPrefs.HasKey(key);
            string keep = PlayerPrefs.GetString(key, "");
            try
            {
                PlayerPrefs.DeleteKey(key);
                Assert.IsFalse(HudPrefs.CritVibrate, "sqlr.m() 0x12a983c: chưa có tệp → \"on\".equals(null) = false");
                HudPrefs.CritVibrate = true;
                Assert.IsTrue(HudPrefs.CritVibrate);
            }
            finally
            {
                if (had) PlayerPrefs.SetString(key, keep);
                else PlayerPrefs.DeleteKey(key);
            }
        }

        [Test]
        public void Every_fighter_sound_key_has_a_clip()
        {
            foreach (string key in new[] { BattleFighterSpec.Fx.Dash, BattleFighterSpec.Fx.Swing, BattleFighterSpec.Fx.HitMiss, BattleFighterSpec.Fx.HitBlock,
                         BattleFighterSpec.Fx.HitHeavy, BattleFighterSpec.Fx.Hit, BattleFighterSpec.Fx.Roar, SkillFxSpec.Icons.UpSound, SkillFxSpec.Icons.DownSound,
                         BattleParticleSpec.Potion.Sound, BattleResultSpec.LevelUpSound })
                Assert.IsNotNull(BattleArt.Load().Sound(key), key);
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
                Assert.AreEqual(38 * 1.5f * HudStageSpec.Scale, shadow.sizeDelta.x, 0.01f, "bóng vẽ trong ma trận sqll.a11 0x11c5d54; 77 / 2 = 38 (sqj.e2 0x1e060dc)");
                Assert.AreEqual(8 * 1.5f * HudStageSpec.Scale, shadow.sizeDelta.y, 0.01f, "17 / 2 = 8");
                (float x, float y, float w, float h) box = _stage.Fighter(0).Box;
                Assert.AreEqual((box.x + box.w / 2 + (-6 - 19) * 1.5f) * HudStageSpec.Scale, shadow.anchoredPosition.x, 0.01f, "sqcg.a 0x9477d4: G.h = 2 ở bên 0 → lùi round(4·38/26) = 6");
                Assert.AreEqual(-(box.y + box.h - BattleFighterSpec.Shadow.Drop * 1.5f) * HudStageSpec.Scale, shadow.anchoredPosition.y, 0.01f);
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
                sparks = Math.Max(sparks, Visible(_host.transform.Find("Stage/Center/Hit Sparks")));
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
                if (firstRage < 0 && Visible(rage) > 0) firstRage = _stage.Steps;
                if (firstLunge < 0 && _stage.Fighter(0).Motion.State == BattleFighterSpec.Lunge) firstLunge = _stage.Steps;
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
                        Visible(_host.transform.Find("Stage/Center/Sword Bursts")) + Visible(_host.transform.Find("Stage/Center/Buff Icons")) + VisibleEffects());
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
        public void The_end_banner_steps_3_per_2_ticks_and_sits_at_integer_halves()
        {
            foreach (bool won in new[] { true, false })
            {
                Open(7);
                _stage.End.Show(won);
                Assert.AreEqual(won ? (448, 203, 172, 65) : (461, 207, 146, 56), _stage.End.Box, "sqdr.a8 0xacfbbc neo 3: (534 − C/2, 235 − D/2) chia nguyên");
                var frames = new System.Collections.Generic.List<int>();
                for (int t = 0; t < 16; t++)
                {
                    _stage.Step();
                    frames.Add(_stage.End.Frame);
                }
                CollectionAssert.AreEqual(new[] { 0, 2, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 }, frames, "sqmx.j: A() × sqjv.a() = 1, 2, 1, 2");
                Assert.AreEqual(24, _stage.Steps, "16 tick = 24 bước, chưa tới bước 51");
                _stage.Present(0);
                Assert.AreEqual(won ? (448, 203, 172, 65) : (461, 207, 146, 56), _stage.End.Box);
            }
        }

        [Test]
        public void A_killing_blow_waits_for_both_fighters_then_the_banner_shows_at_T31_and_the_battle_leaves_at_T47()
        {
            Assert.IsTrue(Until(() => _ctl.Flow.AcceptsInput));
            Tick(40);
            _ctl.Start.Opponent.Hp = 1;
            _src.Battle.Start.Opponent.Hp = 1;
            bool left = false;
            _ctl.Left += () => left = true;
            Assert.IsTrue(Play(Piece.Sword), "có nước ăn kiếm");
            bool waited = false;
            Assert.IsTrue(Until(() =>
            {
                if (_ctl.Flow.Ended && _ctl.Flow.State == BattleState.Idle && !_ctl.FightersSettled) waited = true;
                return _ctl.Flow.State == BattleState.End;
            }, 400), "lấy gói hết trận");
            Assert.IsTrue(waited, "đòn kết liễu còn đang chạy khi kết quả áp: sqnc.w chờ");
            Assert.IsTrue(_stage.Fighter(0).Motion.Settled && _stage.Fighter(1).Motion.Settled, "T: cả hai sqa.f()");
            Assert.AreNotEqual(BattleFighterSpec.Down, _stage.Fighter(1).Motion.State, "máu về 0 không có tư thế chết");
            Assert.AreEqual(0, _stage.Effects.Live, "sqmx.c(true) xoá G, F, I");
            Assert.AreEqual(0, _stage.Skills.Live, "sqmx.c(true) xoá H");
            Assert.IsTrue(_ctl.Finished);
            Assert.IsTrue(_ctl.Flow.Reward.Won);
            for (int t = 1; t <= 30; t++)
            {
                Tick();
                Assert.IsFalse(_stage.End.Showing, "T+" + t);
            }
            Tick();
            Assert.IsTrue(_stage.End.Showing, "T+31");
            Assert.AreEqual(0, _stage.End.Frame);
            for (int t = 32; t <= 46; t++)
            {
                Tick();
                Assert.IsFalse(left, "T+" + t);
                Assert.IsTrue(_stage.End.Showing);
            }
            Tick();
            Assert.IsTrue(left, "T+47: rời trận");
        }

        [Test]
        public void Surrender_still_works_while_the_end_waits_for_the_fighters()
        {
            Assert.IsTrue(Until(() => _ctl.Flow.AcceptsInput));
            Tick(40);
            _ctl.Start.Opponent.Hp = 1;
            _src.Battle.Start.Opponent.Hp = 1;
            bool left = false;
            _ctl.Left += () => left = true;
            Assert.IsTrue(Play(Piece.Sword), "có nước ăn kiếm");
            Assert.IsTrue(Until(() => _ctl.Flow.Ended && _ctl.Flow.State == BattleState.Idle && !_ctl.FightersSettled, 400), "đang chờ hai người rảnh");
            _ctl.Present(0);
            Assert.IsTrue(ButtonBar.Enabled(BattleViewSpec.Buttons.Surrender, _ctl.ButtonMode), "sqdk.a(ZZI) 0x3816390: q ≠ 0 tới destroyall");
            _ctl.Surrender();
            Assert.IsTrue(left, "sqnd.run: d(15), sqnc.o() exitGame");
            Assert.IsNull(_ctl.Reward, "a48 chưa chạy: chưa có số thưởng");
            Assert.AreEqual(BattleViewSpec.ButtonMode.Off, _ctl.ButtonMode);
        }

        [Test]
        public void The_last_result_no_longer_drops_the_loser_and_the_banner_tick_does()
        {
            Fighter mob = _ctl.Start.Opponent;
            var r = new MoveResult { Side = 0, End = true, Won = true };
            r.Units.Add(new UnitChange(mob.Id, 50, 0, UnitChange.Same, UnitChange.Same));
            _ctl.ApplyUnits(r);
            Assert.AreEqual(BattleFighterSpec.Idle, _stage.Fighter(1).Motion.State, "sqnc.a3 chỉ cập nhật thanh");
            _ctl.ShowEnd(false);
            Assert.AreEqual(BattleFighterSpec.Down, _stage.Fighter(0).Motion.State, "sqll.h(0): H[*].d() → b(4)");
            Assert.IsTrue(_stage.End.Showing);
        }

        [Test]
        public void A_damage_number_shows_only_over_the_side_whose_hp_fell()
        {
            Fighter me = _ctl.Start.Player, mob = _ctl.Start.Opponent;
            bool Shown() => _stage.Effects.Numbers.GetComponentsInChildren<Image>().Any(i => i.enabled && i.transform.parent.name.StartsWith("Damage"));
            var r = new MoveResult { Side = 0 };
            r.Units.Add(new UnitChange(me.Id, 40, UnitChange.Same, UnitChange.Same, UnitChange.Same));
            r.Units.Add(new UnitChange(mob.Id, 0, mob.Hp, UnitChange.Same, UnitChange.Same));
            _ctl.ApplyUnits(r);
            Tick();
            Assert.IsFalse(Shown(), "sqnc.a3 0x14adb50: máu mới − máu cũ = 0, sqmb.q tắt (s2c/22 không có byte đuôi, 0x18b12c8) → không hiện");
            r = new MoveResult { Side = 0 };
            r.Units.Add(new UnitChange(me.Id, 40, UnitChange.Same, UnitChange.Same, UnitChange.Same));
            r.Units.Add(new UnitChange(mob.Id, 0, mob.Hp - 40, UnitChange.Same, UnitChange.Same));
            _ctl.ApplyUnits(r);
            Tick();
            Assert.IsTrue(Shown(), "máu bên bị đánh giảm (0x14ae3a4 tbnz) và dam ≥ 1 → \"-40\"");
        }

        // game-server/docs/rules/trials.md: chiêu hồi máu của sứ quân nằm ngay trong gói nước đi của người chơi.
        [Test]
        public void A_mending_boss_still_shows_the_damage_it_took()
        {
            Fighter me = _ctl.Start.Player, mob = _ctl.Start.Opponent;
            bool Shown() => _stage.Effects.Numbers.GetComponentsInChildren<Image>().Any(i => i.enabled && i.transform.parent.name.StartsWith("Damage"));
            void Hit(int damage)
            {
                var r = new MoveResult { Side = 0, Trial = new Games.Core.Trials.TrialCharge { Charging = true, Trick = Games.Core.Trials.TrialTrick.Heal } };
                r.Units.Add(new UnitChange(me.Id, damage, UnitChange.Same, UnitChange.Same, UnitChange.Same));
                r.Units.Add(new UnitChange(mob.Id, 0, mob.Hp, UnitChange.Same, UnitChange.Same));
                _ctl.ApplyUnits(r);
                Tick();
            }
            Hit(0);
            Assert.IsFalse(Shown(), "không gây sát thương thì không có số");
            Hit(40);
            Assert.IsTrue(Shown());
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

        Fighter Unit(int side) => side == 0 ? _ctl.Start.Player : _ctl.Start.Opponent;

        void Bars(int side, int hp, int mana, bool instant)
        {
            Fighter f = Unit(side);
            f.HpMax = f.ManaMax = f.PowerMax = 1000;
            f.Hp = hp;
            f.Mana = mana;
            f.Power = mana;
            _stage.Panel(side).Set(f, instant);
        }

        [Test]
        public void A_struck_side_keeps_its_three_bars_still_for_m_ticks_while_the_other_side_runs()
        {
            foreach (int hit in new[] { 0, 1 })
            {
                Open(7);
                Bars(0, 1000, 1000, true);
                Bars(1, 1000, 1000, true);
                Bars(0, 0, 0, false);
                Bars(1, 0, 0, false);
                _stage.Struck(hit, BattleFighterSpec.Flags.SwordHits, 10);
                var still = _stage.Panel(hit).Shown;
                for (int t = 1; t <= 10; t++)
                {
                    var other = _stage.Panel(1 - hit).Shown;
                    _stage.Advance();
                    Assert.AreEqual(still, _stage.Panel(hit).Shown, "gate.out: T" + t + " ba thanh bên " + hit + " đứng yên");
                    Assert.AreNotEqual(other, _stage.Panel(1 - hit).Shown, "T" + t + " bên kia vẫn chạy");
                    Assert.AreEqual(10 - t, _stage.Hold.Ticks);
                }
                _stage.Advance();
                Assert.AreEqual((834, 834, 834), _stage.Panel(hit).Shown, "T11: bên " + hit + " chạy tiếp từ giá trị đang hiện (1000 → 834)");
            }
        }

        [Test]
        public void Full_power_hides_the_power_fill_every_other_step_on_that_side_only_even_while_its_bars_are_held()
        {
            foreach (int full in new[] { 0, 1 })
            {
                Open(7);
                Bars(full, 1000, 1000, true);
                Bars(1 - full, 1000, 500, true);
                _stage.Struck(full, BattleFighterSpec.Flags.SwordHits, 10);
                _stage.Advance();
                bool hidden = _stage.Panel(full).PowerHidden;
                for (int t = 1; t <= 12; t++)
                {
                    _stage.Advance();
                    Assert.AreEqual(!hidden, _stage.Panel(full).PowerHidden, "ns.out: n 1, 0, 1, 0 mỗi bước A(), cả khi bị giữ thanh (gate_v.out)");
                    hidden = !hidden;
                    Assert.IsFalse(_stage.Panel(1 - full).PowerHidden, "bên chưa đầy nộ không chớp");
                }
            }
        }

        /// <summary>
        /// docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ: trận tính giờ (kiểu 1), hàng nộ bên quái thành bhud_time_*; ruột = giây
        /// nguyên đã qua × 179 / giây tới đòn (1–179), đầy thì chớp 1, 0, 1, 0 mỗi bước A(). Bên mình vẫn là thanh nộ.
        /// </summary>
        [Test]
        public void A_timed_battle_shows_a_time_bar_on_the_mob_side_that_fills_by_whole_seconds_and_blinks_when_full()
        {
            Open(7, null, BattleFlowSpec.TimedKind);
            Assert.IsTrue(_stage.Panel(1).TimeBar);
            Assert.IsFalse(_stage.Panel(0).TimeBar);
            Image fill = _host.transform.GetComponentsInChildren<Image>(true).First(i => i.name == "Power" && i.transform.parent.parent.name == "Opponent Panel");
            Image trough = _host.transform.GetComponentsInChildren<Image>(true).First(i => i.name == "Power Trough" && i.transform.parent.parent.name == "Opponent Panel");
            if (BattleArt.Load() != null && BattleArt.Load().Get(BattleViewSpec.Side.TimeFill) != null)
            {
                Assert.AreEqual(BattleArt.Load().Get(BattleViewSpec.Side.TimeFill), fill.sprite);
                Assert.AreEqual(BattleArt.Load().Get(BattleViewSpec.Side.TimeTrough), trough.sprite);
            }
            BattleFlow f = _ctl.Flow;
            int periodS = f.TurnMs / BattleFlowSpec.SecondMs;
            Assert.Greater(periodS, 1);
            Tick();
            Assert.AreEqual(BattleBarSpec.TimeMin, _stage.Panel(1).Time, "0 s: 1");
            Assert.IsTrue(Until(() => f.TurnElapsedMs >= BattleFlowSpec.SecondMs * (periodS / 2), 5000));
            Tick();
            Assert.AreEqual(f.TurnElapsedMs / BattleFlowSpec.SecondMs * BattleBarSpec.TimeFull / periodS, _stage.Panel(1).Time);
            Assert.AreEqual(_stage.Panel(1).Time / (float)BattleBarSpec.TimeFull, fill.fillAmount, 1e-4);
            Assert.IsFalse(_stage.Panel(1).PowerHidden, "chưa đầy không chớp");
            Assert.IsTrue(Until(() => f.TurnElapsedMs >= f.TurnMs, 5000));
            Tick();
            Assert.AreEqual(BattleBarSpec.TimeFull, _stage.Panel(1).Time);
            bool hidden = _stage.Panel(1).PowerHidden;
            for (int t = 0; t < 8; t++)
            {
                _stage.Advance();
                Assert.AreEqual(!hidden, _stage.Panel(1).PowerHidden, "đầy: chớp mỗi bước A()");
                hidden = !hidden;
            }
        }

        [Test]
        public void Power_dropping_below_max_stops_the_blink_within_one_step()
        {
            Bars(0, 1000, 1000, true);
            for (int t = 0; t < 5; t++) _stage.Advance();
            Bars(0, 1000, 999, true);
            _stage.Advance();
            for (int t = 0; t < 10; t++)
            {
                _stage.Advance();
                Assert.IsFalse(_stage.Panel(0).PowerHidden, "p() sai → n chỉ đếm về 0, không đặt lại");
            }
        }

        [Test]
        public void Skill_4003_bursts_the_mana_pool_from_the_fill_end_then_15_hp_sparks_and_holds_the_target_16_ticks()
        {
            Bars(1, 600, 300, true);
            _stage.Skills.Cast(new MoveResult { Side = 0, Skill = 4003 }, Element.Water);
            GemTarget mana = _stage.Panel(1).ManaTarget, hp = _stage.Panel(1).HpTarget;
            int fw = BattleLayoutSpec.Side.FillW, hw = BattleLayoutSpec.Side.HpW;
            (int x, int y) m = (mana.X - fw / 2 + fw - fw * 300 / 1000, mana.Y), h = (hp.X - hw / 2 + hw - hw * 600 / 1000, hp.Y);
            Assert.AreEqual(BattleFighterSpec.ManaSpark.Pool, _stage.ManaSparks.Live, "sqll.c: mọi chỗ trống của k (10)");
            Assert.AreEqual(BattleFighterSpec.Spark.Count, _stage.Sparks.Live, "sqmx.c(t, 15, 16) → a34: 15 tia");
            Assert.AreEqual((1, 16), (_stage.Hold.Side, _stage.Hold.Ticks), "a34 đặt d = t rồi g(16)");
            for (int i = 0; i < _stage.ManaSparks.Size; i++)
            {
                HitSpark s = _stage.ManaSparks[i];
                Assert.AreEqual(m, (s.X, s.Y), "sqll_c_s0.out: bên 1, gốc = q.x + q.w − q.w·n/o, q.y + q.h/2");
                Assert.That(s.ToX, Is.InRange(m.x - 5, m.x + 74));
                Assert.That(s.ToY, Is.InRange(m.y - 99, m.y + 99));
            }
            for (int i = 0; i < BattleFighterSpec.Spark.Count; i++)
                Assert.AreEqual(h, (_stage.Sparks[i].X, _stage.Sparks[i].Y), "struck_origin.out: a33(q[3], true, m(), l())");
            for (int t = 1; t <= 10; t++)
            {
                _stage.Advance();
                for (int i = 0; i < _stage.ManaSparks.Size; i++)
                {
                    HitSpark s = _stage.ManaSparks[i];
                    Assert.AreEqual(m, (s.X, s.Y), "T" + t + " còn chờ (chờ 10)");
                    Assert.AreEqual(t == 10, s.Visible);
                }
            }
            _stage.Advance();
            for (int i = 0; i < _stage.ManaSparks.Size; i++)
            {
                HitSpark s = _stage.ManaSparks[i];
                Assert.IsTrue((s.X, s.Y) != m || (s.ToX, s.ToY) == m, "T11 bắt đầu bay");
            }
        }

        [Test]
        public void The_mana_burst_uses_the_fill_end_on_the_left_too()
        {
            Bars(0, 1000, 250, true);
            _stage.ManaBurst(0);
            GemTarget mana = _stage.Panel(0).ManaTarget;
            int fw = BattleLayoutSpec.Side.FillW;
            Assert.AreEqual((mana.X - fw / 2 + fw * 250 / 1000, mana.Y), (_stage.ManaSparks[0].X, _stage.ManaSparks[0].Y), "a33(q[1], false, n, o)");
        }

        [Test]
        public void Hit_sparks_share_one_pool_of_25_and_a_hit_takes_at_most_15_free_slots()
        {
            _stage.Struck(1, 15, 10);
            Assert.AreEqual(15, _stage.Sparks.Live);
            _stage.Struck(0, 15, 10);
            Assert.AreEqual(BattleFighterSpec.Spark.Pool, _stage.Sparks.Live, "struck_pool.out: còn trống bao nhiêu thì bắn bấy nhiêu");
            Assert.AreEqual(BattleFighterSpec.ManaSpark.Pool, _stage.ManaBurst(1));
            for (int i = 0; i < 4; i++) _stage.Advance();
            HitSpark[] live = Enumerable.Range(0, _stage.ManaSparks.Size).Select(i => _stage.ManaSparks[i]).ToArray();
            Assert.AreEqual(0, _stage.ManaBurst(0), "tia còn sống chiếm chỗ: không còn chỗ trống");
            Assert.AreEqual(BattleFighterSpec.ManaSpark.Pool, _stage.ManaSparks.Live);
            for (int i = 0; i < live.Length; i++) Assert.AreSame(live[i], _stage.ManaSparks[i], "chỗ " + i + " vẫn là tia của bên 1");
        }

        [Test]
        public void Heal_4001_merges_10_into_the_hold_and_keeps_the_last_struck_side()
        {
            _stage.Skills.Cast(new MoveResult { Side = 1, Skill = 4001 }, Element.Water);
            Assert.AreEqual((0, 10), (_stage.Hold.Side, _stage.Hold.Ticks), "a74 4001: g(10), không đổi d");
            _stage.Struck(1, 15, 16);
            _stage.Skills.Cast(new MoveResult { Side = 1, Skill = 4001 }, Element.Water);
            Assert.AreEqual((1, 13), (_stage.Hold.Side, _stage.Hold.Ticks), "g(16) gộp 10 → 13, rồi g(10) giữ 13");
        }

        [Test]
        public void Eating_a_sword_holds_the_struck_sides_bars_26_ticks()
        {
            Assert.IsTrue(Until(() => _ctl.Flow.AcceptsInput));
            Board b = _ctl.Flow.Board;
            int cell = -1;
            for (int i = 0; i < b.Size * b.Size && cell < 0; i++)
                if (Piece.Kind(b[i]) == Piece.Sword) cell = i;
            Assert.GreaterOrEqual(cell, 0, "bàn có ô kiếm");
            var wave = new Wave();
            wave.Cleared.Add(cell);
            _ctl.ClearWave(wave, 0, 0);
            Assert.AreEqual((1, BattleFighterSpec.Flags.SwordHold), (_stage.Hold.Side, _stage.Hold.Ticks), "a56: a(1 − j, 36, 26, true) → d = 1 − j, g(26)");
            for (int k = 1; k <= 3; k++)
            {
                _stage.Advance();
                Assert.AreEqual(BattleFighterSpec.Flags.SwordHold - k, _stage.Hold.Ticks, "mỗi bước A() trừ 1 (sqll.a_ 0x11eb848), dù tick chạy 1 hay 2 bước");
            }
        }

        [Test]
        public void Fighters_step_after_the_skill_effects_so_a_rush_lunge_moves_on_the_tick_it_starts()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            FighterMotion caster = _stage.Fighter(0).Motion;
            _stage.Fighter(0).Cast();
            _stage.Skills.Cast(new MoveResult { Side = 0, Skill = 1003 }, Element.Fire);
            for (int t = 1; t < SkillScriptSpec.Sword.HitDelay; t++) _stage.Advance();
            Assert.AreEqual(caster.HomeX, caster.X);
            _stage.Advance();
            Assert.AreEqual(BattleFighterSpec.Lunge, caster.State);
            Assert.AreNotEqual(caster.HomeX, caster.X, "sqmx.A: U (sqef → a66 → b(2)) rồi sqll.a_ → H/I a_() cùng tick");
        }

        [Test]
        public void A_plain_skill_hit_hurts_the_struck_fighter_when_e_drops_to_9()
        {
            FighterMotion target = _stage.Fighter(0).Motion;
            _stage.Skills.Cast(new MoveResult { Side = 1, Skill = 4003 }, Element.Water);
            Assert.AreEqual((15, false), (_stage.Count.Left, _stage.Count.Rush), "sqmx.c(t, 15, 16) → a34: e = 15, aa = 0");
            for (int t = 1; t <= 6; t++)
            {
                Assert.AreEqual(BattleFighterSpec.Idle, target.State, "T" + t);
                _stage.Advance();
            }
            Assert.AreEqual(BattleFighterSpec.Hurt, target.State, "react_e2e.out #0: T6 e = 9 → a[d].a(jr.a, jr.h) → b(3)");
        }

        [Test]
        public void The_reaction_takes_the_miss_flag_of_the_last_move()
        {
            FighterMotion target = _stage.Fighter(0).Motion;
            _stage.MoveFlag = BattleFighterSpec.Flags.Miss;
            _stage.Struck(0, 10, 4);
            _stage.Advance();
            Assert.AreEqual(BattleFighterSpec.Dodge, target.State, "a(jr.a = trượt, jr.h) → lùi né");
        }

        [Test]
        public void A_down_fighter_still_reacts_because_sqll_a_and_both_a_ZZ_skip_only_state_3()
        {
            foreach (int side in new[] { 0, 1 })
            {
                Open(7);
                FighterMotion target = _stage.Fighter(side).Motion;
                _stage.Fighter(side).Die();
                Assert.AreEqual(BattleFighterSpec.Down, target.State);
                _stage.Struck(side, 10, 4);
                _stage.Advance();
                Assert.AreEqual(BattleFighterSpec.Hurt, target.State,
                    "react_dead_" + (target.IsMob ? "sqed" : "sqeb") + ".out: r = 4 → b(3); e_probe_r.out: a[d].e() = 4 vẫn gọi a(ZZ)");
            }
        }

        [Test]
        public void A_rush_hit_leaves_the_reaction_to_the_lunge()
        {
            FighterMotion target = _stage.Fighter(1).Motion;
            _stage.Struck(1, BattleFighterSpec.Flags.SwordHits, BattleFighterSpec.Flags.SwordHold, true);
            for (int t = 1; t <= BattleFighterSpec.Flags.SwordHits; t++)
            {
                _stage.Advance();
                Assert.AreNotEqual(BattleFighterSpec.Hurt, target.State, "aa = 1: T" + t);
            }
        }

        // Nguồn Online (RemoteBattleSource) sống suốt phiên: Detach gỡ mọi sự kiện, không thì trận cũ còn bị giữ.
        [Test]
        public void Detach_unhooks_every_source_event()
        {
            var src = new HookCountingSource();
            var ctl = new BattleController(_ctl.Start, src, _stage, new System.Random(1));
            Assert.AreEqual(4, src.Hooked);
            ctl.Detach();
            Assert.AreEqual(0, src.Hooked, "Turn, Moved, Rejected, TurnLost đều gỡ");
        }

        sealed class HookCountingSource : IBattleSource
        {
            Action<bool> _turn;
            Action<MoveResult> _moved;
            Action<string> _rejected;
            Action _lost;

            public int Hooked => (_turn?.GetInvocationList().Length ?? 0) + (_moved?.GetInvocationList().Length ?? 0)
                + (_rejected?.GetInvocationList().Length ?? 0) + (_lost?.GetInvocationList().Length ?? 0);

            public event Action<BattleStart> Started { add { } remove { } }
            public event Action<bool> Turn { add => _turn += value; remove => _turn -= value; }
            public event Action<MoveResult> Moved { add => _moved += value; remove => _moved -= value; }
            public event Action<string> Rejected { add => _rejected += value; remove => _rejected -= value; }
            public event Action TurnLost { add => _lost += value; remove => _lost -= value; }
            public event Action<string, int> Heard { add { } remove { } }
            public void Challenge(BattleTarget target, CharacterRecord player) { }
            public void Join() { }
            public bool Swap(Move move) => true;
            public bool UseSkill(int skill) => true;
            public bool UseItem(int slot) => true;
            public void Say(string text) { }
            public void RequestMobMove() { }
            public void Surrender() { }
            public void StopAuto(int first, int second) { }
            public void Tick() { }
            public bool Behind => false;
        }
    }
}
