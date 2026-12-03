using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class PlayAuditFixTests
    {
        static List<(int cell, int kind)> Cells(int kind, params (int r, int c)[] cells)
        {
            var l = new List<(int, int)>();
            foreach ((int r, int c) in cells) l.Add((r * 8 + c, kind));
            return l;
        }

        [Test]
        public void Combo_counts_waves_per_piece_kind_not_groups_and_shows_from_two()
        {
            var k = new ComboCounter();
            var two = Cells(0, (2, 3), (2, 4), (2, 5));
            two.AddRange(Cells(0, (6, 0), (6, 1), (6, 2)));
            List<ComboRun> runs = ComboCounter.Runs(two, 8);
            Assert.AreEqual(2, runs.Count);
            Assert.AreEqual(0, k.Wave(runs).Count, "a10: two sword groups in one wave -> F[0] = 1, no label");
            Assert.AreEqual(1, k.Count(0));
            List<(ComboRun run, int n)> shown = k.Wave(runs);
            Assert.AreEqual(2, shown.Count, "a10 F0=1: both groups get sqmx.c(2, ...)");
            Assert.AreEqual(2, shown[0].n);
            Assert.AreEqual(2, shown[1].n);
            Assert.AreEqual(2, k.Count(0));
        }

        [Test]
        public void Combo_counter_is_per_kind_and_resets_at_turn()
        {
            var k = new ComboCounter();
            k.Wave(ComboCounter.Runs(Cells(1, (0, 0), (0, 1), (0, 2)), 8));
            Assert.AreEqual(0, k.Wave(ComboCounter.Runs(Cells(2, (5, 0), (5, 1), (5, 2)), 8)).Count, "other kind starts at 1");
            Assert.AreEqual(2, k.Wave(ComboCounter.Runs(Cells(1, (7, 5), (7, 6), (7, 7)), 8))[0].n);
            k.Reset();
            Assert.AreEqual(0, k.Count(1), "sqnc.v68 clears F[0..20] on every turn entry");
        }

        [Test]
        public void Combo_ignores_gold()
        {
            var k = new ComboCounter();
            List<ComboRun> gold = ComboCounter.Runs(Cells(6, (0, 0), (0, 1), (0, 2)), 8);
            k.Wave(gold);
            Assert.AreEqual(0, k.Wave(gold).Count, "a10: f = 70 only plays the sound");
        }

        [Test]
        public void Combo_label_position_follows_sqmx_c64()
        {
            Assert.AreEqual((78, -7), ComboCounter.Place(new ComboRun(0, 0, 1, 1, 3)), "c(2, r, c, 1, 3): x (c + 1)*42 - 6, y r*42 - 7");
            Assert.AreEqual((105, -7), ComboCounter.Place(new ComboRun(0, 0, 1, 1, 4)), "len 4: (c + 2)*42 - 21");
            Assert.AreEqual((162, 35), ComboCounter.Place(new ComboRun(0, 0, 4, 3, 1)), "vertical len 3: x c*42 - 6, y (r + 1)*42 - 7");
            Assert.AreEqual((162, 63), ComboCounter.Place(new ComboRun(0, 0, 4, 4, 1)));
            Assert.AreEqual(BattleParticleSpec.ComboLabelDrop, ComboStars.LabelTop(0, 0));
            Assert.AreEqual(BattleParticleSpec.ComboLabelDrop - 5, ComboStars.LabelTop(0, 5), "sqnn draws at b - e, e + 1 per tick");
            Assert.IsFalse(ComboStars.LabelShown(11, 2), "label needs sqel.d (stars alive)");
            Assert.IsTrue(ComboStars.LabelShown(12, 3));
            Assert.IsFalse(ComboStars.LabelShown(13, 5), "sqnn life 12");
        }

        [Test]
        public void Chat_closes_on_outside_touch_down_and_keeps_the_target()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                var panel = new GameObject("panel", typeof(RectTransform));
                panel.transform.SetParent(root.transform);
                var expand = new GameObject("expand", typeof(RectTransform));
                expand.transform.SetParent(panel.transform);
                var button = new GameObject("button", typeof(RectTransform));
                button.transform.SetParent(root.transform);
                var map = new GameObject("map", typeof(RectTransform));
                map.transform.SetParent(root.transform);
                Assert.IsTrue(HudChat.ClosesOn(true, map.transform, panel.transform, button.transform), "sqbb.touchDown 0x36ed7d4: sqba.b()");
                Assert.IsTrue(HudChat.ClosesOn(true, null, panel.transform, button.transform), "target null: still closes");
                Assert.IsFalse(HudChat.ClosesOn(true, expand.transform, panel.transform, button.transform), "isDescendantOf(chat) 0x36ed200");
                Assert.IsFalse(HudChat.ClosesOn(true, panel.transform, panel.transform, button.transform));
                Assert.IsFalse(HudChat.ClosesOn(true, button.transform, panel.transform, button.transform), "target == sqlf.r (chat button sqci)");
                Assert.IsFalse(HudChat.ClosesOn(false, map.transform, panel.transform, button.transform), "isVisible 0x36ed370");

                var hud = new GameObject("hud", typeof(RectTransform));
                hud.transform.SetParent(root.transform);
                var chat = new HudChat((RectTransform)hud.transform);
                Transform outside = hud.transform.Find("Chat/Outside");
                Assert.IsNotNull(outside);
                Assert.IsNull(outside.GetComponent<UnityEngine.UI.Graphic>(), "no full-screen catcher: the outside target gets the touch (listener returns false 0x36ec524)");
                chat.Open();
                chat.TouchDown(map.transform);
                Assert.IsFalse(chat.IsOpen);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Mini_chat_rects_follow_sqba_layout()
        {
            Assert.AreEqual(new Rect(92, 120, 312, 44), HudChatSpec.InputRect, "setBounds(92, 10, send.x − 98, 44) y-up 0x3701ed8");
            Assert.AreEqual(new Rect(10, 4, 404, 112), HudChatSpec.Messages, "setBounds(10, 58, W − 60, H − 62) 0x3702884");
            Assert.AreEqual(new Rect(420, 6, 36, 36), HudChatSpec.ExpandRect, "setBounds(W − 44, H − 42, 36, 36) 0x37023b0");
        }

        [Test]
        public void Battle_chat_button_is_the_landscape_44_rect()
        {
            Assert.AreEqual(1068 - 149, BattleGeometry.ChatX(1068), "sqad.layout3 sqo.g = false: j = (W − 149, H − 44, 44, 44)");
            Assert.AreEqual(44, BattleLayoutSpec.Buttons.Small);
        }

        [Test]
        public void Side_panel_hp_text_is_hp_slash_max_clamped_at_zero()
        {
            Assert.AreEqual("900/1000", BattleGeometry.HpText(900, 1000), "o.sqh.a(JJ) 0x1cbeef4: hp + \"/\" + max");
            Assert.AreEqual("0/1000", BattleGeometry.HpText(-5, 1000), "o.sqa.a5 Math.max 0x1c95914");
            Assert.AreEqual(103, BattleLayoutSpec.Side.HpTextX, "draw x = panel x + 103 (0x1c95d84)");
        }

        [Test]
        public void Tile_uv_inset_is_a_quarter_pixel()
        {
            Assert.AreEqual(0.25f, MapViewSpec.TileUvInset, "sqz.a: (edge + 0.25)/size 0x2611068, (edge + size − 0.25)/size 0x2611108");
        }
    }
}
