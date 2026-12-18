using System.Collections.Generic;
using System.Linq;
using Games.Core.Ai;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using SkillEffect = Games.Core.Ai.SkillEffect;

namespace Games.Tests
{
    // docs/app/battle-screen.md#đủ-mana-thanh-mana-nháy
    public class ManaCueTests
    {
        [Test]
        public void The_mana_bar_flashes_each_time_it_fills_one_more_step_and_fades()
        {
            var cue = new ManaCue(50);
            cue.Step(10);
            cue.Step(24);
            Assert.AreEqual(0, cue.Flash, "chưa đầy cọc đầu");
            cue.Step(25);
            Assert.AreEqual(BattleCueSpec.FlashTicks, cue.Flash, "vừa đầy một cọc");
            Assert.AreEqual(BattleCueSpec.FlashAlpha, cue.FlashAlpha, 1e-6);
            cue.Step(30);
            Assert.AreEqual(BattleCueSpec.FlashTicks - 1, cue.Flash, "trong cùng cọc: tắt dần");
            for (int i = 0; i < BattleCueSpec.FlashTicks; i++) cue.Step(30);
            Assert.AreEqual(0, cue.Flash);
            Assert.AreEqual(0, cue.FlashAlpha);
            cue.Step(0);
            Assert.AreEqual(0, cue.Flash, "tung chưởng, mana tụt: không chớp");
            cue.Step(75);
            Assert.AreEqual(BattleCueSpec.FlashTicks, cue.Flash, "uống bình, lên cọc mới");
        }

        [Test]
        public void The_first_tick_never_flashes_even_with_mana_already_full()
        {
            var cue = new ManaCue(25);
            cue.Step(100);
            Assert.AreEqual(0, cue.Flash);
            Assert.IsTrue(cue.Ready);
        }

        [Test]
        public void Ready_when_the_bar_holds_the_cheapest_strike_and_never_without_one()
        {
            var cue = new ManaCue(50);
            cue.Step(49);
            Assert.IsFalse(cue.Ready);
            cue.Step(50);
            Assert.IsTrue(cue.Ready);
            var none = new ManaCue(0);
            none.Step(100);
            Assert.IsFalse(none.Ready, "không học chưởng đánh nào");
        }

        [Test]
        public void The_blink_stops_after_three_one_second_pulses()
        {
            Assert.AreEqual(1000, BattleCueSpec.PulseTicks * BattleFlowSpec.TickMs, "một nhịp một giây");
            var cue = new ManaCue(25);
            cue.Step(0);
            Assert.AreEqual(3, Peaks(cue, 25, 10 * BattleCueSpec.PulseTicks), "nháy 3 lần rồi thôi");
            Assert.IsTrue(cue.Ready);
            Assert.AreEqual(0f, cue.BarAlpha, "hết nhịp thì xanh hẳn");
            Assert.AreEqual(0, Peaks(cue, 49, 5 * BattleCueSpec.PulseTicks), "mana thêm nhưng vẫn đủ: không nháy lại");
        }

        [Test]
        public void The_blink_starts_again_only_after_the_mana_drops_below_the_cost()
        {
            var cue = new ManaCue(50);
            cue.Step(0);
            Assert.AreEqual(3, Peaks(cue, 50, 5 * BattleCueSpec.PulseTicks));
            Assert.AreEqual(0, Peaks(cue, 10, BattleCueSpec.PulseTicks), "tung chưởng: thôi nháy");
            Assert.AreEqual(3, Peaks(cue, 50, 5 * BattleCueSpec.PulseTicks), "đủ lại thì nháy 3 lần nữa");
            cue.Step(0);
            Peaks(cue, 50, BattleCueSpec.PulseTicks / 2);
            cue.Step(0);
            Assert.AreEqual(0f, cue.Wave, "tụt giữa nhịp thì tắt ngay");
        }

        static int Peaks(ManaCue cue, int mana, int ticks)
        {
            int n = 0;
            bool up = false;
            for (int i = 0; i < ticks; i++)
            {
                cue.Step(mana);
                bool high = cue.Wave > 0.5f;
                if (high && !up) n++;
                up = high;
            }
            return n;
        }

        [Test]
        public void With_enough_mana_the_bar_blinks_from_blue_to_white_each_pulse()
        {
            var cue = new ManaCue(25);
            float low = 1, high = 0;
            cue.Step(0);
            cue.Step(25);
            for (int i = 0; i < BattleCueSpec.FlashTicks; i++) cue.Step(25);
            for (int i = 0; i < BattleCueSpec.PulseTicks; i++)
            {
                cue.Step(25);
                low = System.Math.Min(low, cue.BarAlpha);
                high = System.Math.Max(high, cue.BarAlpha);
            }
            Assert.Less(low, 0.03f, "đầu nhịp về xanh");
            Assert.AreEqual(BattleCueSpec.BlinkAlpha, high, 0.03f, "giữa nhịp trắng nhất");
            var poor = new ManaCue(50);
            for (int i = 0; i < BattleCueSpec.PulseTicks; i++)
            {
                poor.Step(25);
                Assert.AreEqual(0f, poor.BarAlpha, "chưa đủ mana chưởng thì không nháy");
            }
        }

        [Test]
        public void A_new_step_flash_wins_over_a_dim_blink()
        {
            var cue = new ManaCue(25);
            cue.Step(25);
            for (int i = 0; i < BattleCueSpec.PulseTicks - 1; i++) cue.Step(25);
            cue.Step(50);
            Assert.AreEqual(BattleCueSpec.FlashAlpha, cue.BarAlpha, 1e-6);
        }

        [Test]
        public void Cheapest_counts_strikes_and_fire_sword_that_fit_the_bar_not_heals_or_buffs()
        {
            var skills = new List<SkillEffect>
            {
                new SkillEffect { Id = 1, Kind = SkillKind.Damage, Cost = 50 },
                new SkillEffect { Id = 2, Kind = SkillKind.Heal, Cost = 25 },
                new SkillEffect { Id = 3, Kind = SkillKind.Buff, Cost = 25 },
                new SkillEffect { Id = 4, Kind = SkillKind.Damage, Cost = 150 },
            };
            Assert.AreEqual(50, ManaPlan.Cheapest(skills, 100));
            skills.Add(new SkillEffect { Id = 5, Kind = SkillKind.Fire, Cost = 25 });
            Assert.AreEqual(25, ManaPlan.Cheapest(skills, 100));
            Assert.AreEqual(0, ManaPlan.Cheapest(skills.GetRange(1, 2), 100), "chỉ có chưởng hồi máu, tăng chỉ số");
            Assert.AreEqual(0, ManaPlan.Cheapest(new List<SkillEffect> { skills[3] }, 100), "giá quá thanh mana");
        }

        GameObject _host;

        [TearDown]
        public void Close()
        {
            if (_host != null) Object.DestroyImmediate(_host);
        }

        [Test]
        public void The_flash_covers_only_the_filled_part_of_the_mana_bar()
        {
            _host = new GameObject("Host", typeof(RectTransform));
            var f = new Fighter { Mana = 50, ManaMax = 100, Hp = 10, HpMax = 10, Level = 1, Name = "a" };
            var panel = new SidePanelView(_host.transform, 0, 0, false, f);
            panel.Set(f, true);
            panel.Present();
            panel.FlashMana(0.5f);
            Assert.AreEqual(0.5f, panel.ManaFlashAlpha, 1e-6);
            Transform flash = _host.transform.GetComponentsInChildren<Transform>(true).First(t => t.name == "Mana Flash");
            Assert.AreEqual(0.5f, ((RectTransform)flash).anchorMax.x, 0.02f, "chỉ phần mana đã đầy");
            panel.FlashMana(0);
            Assert.AreEqual(0, panel.ManaFlashAlpha);
        }
    }
}
