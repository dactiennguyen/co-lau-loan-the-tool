using System.Collections.Generic;
using System.Text;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    public class FighterRigTests
    {
        static string Shown(Transform rig)
        {
            var sb = new StringBuilder();
            foreach (Image img in rig.GetComponentsInChildren<Image>())
                if (img.enabled && img.sprite != null) sb.Append(img.sprite.name).Append(img.sprite.rect).Append('@').Append(img.rectTransform.anchoredPosition).Append(';');
            return sb.ToString();
        }

        [Test]
        public void The_player_rig_shows_every_step_of_the_lunge_and_swing_tick_by_tick()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                RectTransform stage = UiKit.Node(host.transform, "Stage");
                RectTransform fighters = UiKit.Node(stage, "Fighters");
                var look = new CharacterRecord { name = "test", level = 15 };
                look.appearance.gender = 1;
                var me = new FighterView(fighters, new Fighter { Name = "a", Hp = 100, HpMax = 100 }, 232, 420, false, look, null);
                var foe = new FighterView(fighters, new Fighter { Name = "b", Hp = 100, HpMax = 100 }, 860, 420, true, look, null);
                Transform rig = fighters.Find("Player");
                me.Attack(foe, BattleFighterSpec.Flags.SwordHits, 0, false);
                var swing = new HashSet<string>();
                var lunge = new HashSet<string>();
                string last = Shown(rig);
                int changes = 0;
                for (int t = 0; t < 60; t++)
                {
                    me.Step();
                    foe.Step();
                    string now = Shown(rig);
                    if (now != last) changes++;
                    last = now;
                    if (me.Motion.State == BattleFighterSpec.Swing) swing.Add(now);
                    if (me.Motion.State == BattleFighterSpec.Lunge && me.Motion.Motion == BattleFighterSpec.Player.LungeMotion) lunge.Add(now);
                }
                Assert.AreEqual(new HashSet<int>(BattleFighterSpec.Player.Swing).Count, swing.Count, "vung = hàng 2 (sqeb.t), bảng 9 bước sqci.b: 4 khung 0…3");
                Assert.GreaterOrEqual(lunge.Count, 1, "lao tới vẽ hàng 1 (sqeb.u)");
                Assert.Greater(changes, 2 * swing.Count, "khung đổi theo tick khi vung đòn lặp");
                Assert.AreEqual(BattleFighterSpec.Idle, me.Motion.State);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
