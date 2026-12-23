using System.Collections.Generic;
using System.Linq;
using Games.Core.Map;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>
    /// Nút chém khi đang chọn NPC (docs/app/events/06-map-mobs.md#nút-chém-khi-chọn-npc): <c>sqir.a(95)</c> 0xf70714 gọi
    /// <c>sqir.G()</c> 0xfb637c trước khi chém. Chọn NPC: trong tầm (|dx| &lt; 60, |dy| &lt; 40 giữa góc trên-trái hitbox và
    /// <c>sqjn.d, e</c>) thì <c>sqir.R()</c> (xoá phím, <c>c2s/13</c>), ngoài tầm thì <c>sqcf.d()</c> + bấm 96/97 và tự đi, dừng
    /// trong tick chạy khi |dx| &lt; 60 (<c>sqcf.a1</c> 0x8da148). Không chém.
    /// </summary>
    public class NpcAttackTests
    {
        static MapData OfflineMap()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            return MapPacket.Read(offline.bytes);
        }

        static void WithView(System.Action<MapView> body, bool villageMobs = false)
        {
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                body(new MapView(rt, OfflineMap(), null, null, villageMobs ? null : new List<MobInfo>()));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        static int Left(MapEntityLayer.NpcView n) => NpcPlacement.RecordLeft(n.Place.x);
        static int Top(MapEntityLayer.NpcView n) => NpcPlacement.RecordTop(n.Place.y);

        static void PlaceAt(MapView v, int heroLeft, int heroTop) => v.Body.Place(heroLeft + PhysicsSpec.Width / 2, heroTop + PhysicsSpec.Height);

        /// <summary>Đứng trên mặt đất của NPC (chân NPC = y server × 1,5), lệch <paramref name="dx"/> so với góc bản ghi.</summary>
        static void StandBeside(MapView v, MapEntityLayer.NpcView n, int dx)
        {
            v.Body.Place(Left(n) + dx + PhysicsSpec.Width / 2, n.Place.y * MapSpec.ClientPerServer);
            for (int i = 0; i < 60 && v.Body.State != MoveState.Stand; i++) Step(v);
        }

        /// <summary>Một tick, camera theo nhân vật như màn thật (không thì NPC ra khỏi khung, tự bỏ chọn tay).</summary>
        static void Step(MapView v)
        {
            v.StepHero();
            v.Follow();
        }

        // docs/app/hud-windows.md#sự-kiện-noel: NPC do SnowInfo đặt, không nằm trong gói Map.
        [Test]
        public void Event_npc_comes_and_goes_and_takes_the_selection_with_it()
        {
            WithView(view =>
            {
                int before = view.Entities.Npcs.Count;
                MapPlace Tree(int x) => new MapPlace { type = MapPlace.Npc, id = 900, name = "Cây Thông Noel", x = x, y = 704 };
                view.SetEventNpc(Tree(1056));
                Assert.AreEqual(before + 1, view.Entities.Npcs.Count);
                MapEntityLayer.NpcView tree = view.Entities.Npcs[before];
                view.SetEventNpc(Tree(1056));
                Assert.AreSame(tree, view.Entities.Npcs[before], "cùng chỗ thì giữ nguyên");
                view.SelectNpc(tree);

                view.SetEventNpc(Tree(1200));
                Assert.AreEqual((before + 1, 1200), (view.Entities.Npcs.Count, view.Entities.Npcs[before].Place.x), "admin dời NPC");
                Assert.IsNull(view.TargetNpc, "NPC cũ không còn thì bỏ chọn");
                view.SetEventNpc(null);
                view.SetEventNpc(null);
                Assert.AreEqual(before, view.Entities.Npcs.Count);
            });
        }

        // Chỗ mặc định của Cây Thông Noel: hai Gà Điên của M1 đi cả đường cột 8–21, chạy ngang trước cây.
        [Test]
        public void Mobs_of_the_village_stay_out_of_the_event_npc_gap()
        {
            WithView(view =>
            {
                Assume.That(view.Map.id, Is.EqualTo(1));
                Assume.That(view.Entities.Mobs.Count, Is.GreaterThan(0));
                const int from = 13 * (int)MapSpec.ClientTile, to = 19 * (int)MapSpec.ClientTile;
                int Near() => view.Entities.Mobs.Count(m => m.Walker.Row == 20 && m.Walker.CenterX > from && m.Walker.CenterX < to);
                view.SetEventNpc(new MapPlace { type = MapPlace.Npc, id = 900, name = "Cây Thông Noel", x = 512, y = 672 }, 3);
                for (int i = 0; i < 500; i++)
                {
                    Assert.AreEqual(0, Near());
                    foreach (MapEntityLayer.MobView m in view.Entities.Mobs) m.Tick();
                }
            }, villageMobs: true);
        }

        // docs/app/player-menu-ui.md#chạm-bản-đồ: chạm lại hòm đang chọn khi xa thì tự đi (sqcg.a(hòm)), tới nơi chỉ đứng lại.
        [Test]
        public void Retap_on_a_far_chosen_drop_walks_to_it_and_stands_without_asking()
        {
            WithView(view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                StandBeside(view, npc, 150);
                Assume.That(view.Body.State, Is.EqualTo(MoveState.Stand));
                int asked = 0;
                view.DropTapped += _ => asked++;
                // hòm trên đất của NPC, bên trái nhân vật (đường đi tới NPC đã thử ở test dưới)
                GroundDrop drop = view.AddDrop(new GroundDropRecord { Uid = "w", ItemId = 1, Seconds = 600, X = Left(npc), Y = (int)(npc.Place.y * MapSpec.ClientPerServer) }, 1);
                for (int i = 0; i < 30; i++) Step(view);
                int heroLeft = MapAttack.HeroLeft(view.Body.X);
                Assume.That(MapAttack.ReachDrop(heroLeft, MapAttack.HeroTop(view.Body.Y), drop.X, drop.Y, drop.Width, drop.Height),
                    Is.EqualTo(MapAttack.DropReach.Walk));

                view.TapDrop(drop);
                Assert.AreSame(drop, view.TargetDrop);
                Assert.IsFalse(view.WalkingTo, "chạm lần đầu chỉ chọn");
                view.TapDrop(drop);
                Assert.IsTrue(view.WalkingTo, "chạm lại hòm xa: tự đi");
                Assert.IsTrue(view.Body.KeyFlag(AttackSpec.Key.Left), "hòm bên trái: bấm 97");
                int ticks = 0;
                while (view.WalkingTo && ticks++ < 120) Step(view);
                Assert.IsFalse(view.WalkingTo);
                Assert.IsTrue(MapAttack.WalkReachedDrop(MapAttack.HeroLeft(view.Body.X), drop.X, drop.Width), "dừng khi cắt ngang hộp hòm");
                Assert.AreEqual(MoveState.Stand, view.Body.State);
                Assert.AreEqual(0, asked, "tới nơi không tự hỏi nhặt");
                Assert.AreSame(drop, view.TargetDrop, "vẫn chọn hòm");
            });
        }

        [Test]
        public void Reach_is_dx_under_60_and_dy_under_40_from_the_record_corner()
        {
            Assert.IsTrue(MapAttack.InActReach(539, 879, 480, 840));
            Assert.IsTrue(MapAttack.InActReach(421, 801, 480, 840));
            Assert.IsFalse(MapAttack.InActReach(540, 840, 480, 840), "dx 60");
            Assert.IsFalse(MapAttack.InActReach(420, 840, 480, 840), "dx −60");
            Assert.IsFalse(MapAttack.InActReach(480, 880, 480, 840), "dy 40");
            Assert.IsFalse(MapAttack.InActReach(480, 800, 480, 840), "dy −40");
            Assert.AreEqual(AttackSpec.Key.Right, MapAttack.WalkKey(479, 480));
            Assert.AreEqual(AttackSpec.Key.Left, MapAttack.WalkKey(480, 480), "m.a = d: trái (97)");
            Assert.AreEqual(AttackSpec.Key.Left, MapAttack.WalkKey(600, 480));
            Assert.IsTrue(MapAttack.WalkArrived(539, 480));
            Assert.IsFalse(MapAttack.WalkArrived(540, 480));
            Assert.IsFalse(MapAttack.WalkArrived(420, 480));
        }

        [Test]
        public void Attack_with_an_npc_in_reach_talks_and_does_not_swing()
        {
            WithView(view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                var asked = new List<uint>();
                view.Entities.TalkOverride = n => { asked.Add(n.Place.id); return true; };
                view.SelectNpc(npc);
                PlaceAt(view, Left(npc) + 30, Top(npc));
                view.Body.KeyDown(AttackSpec.Key.Right);
                Assert.IsFalse(view.Attack(), "sqir.G() trả true: không chém");
                Assert.AreEqual(new List<uint> { npc.Place.id }, asked, "sqir.R(): c2s/13 với mã NPC");
                Assert.AreNotEqual(MoveState.Attack, view.Body.State);
                Assert.IsFalse(view.Body.KeyFlag(AttackSpec.Key.Right), "sqcf.b() xoá cờ phím");
                Assert.IsFalse(view.WalkingTo);
            });
        }

        [Test]
        public void Attack_with_a_far_npc_walks_to_it_and_stops_without_talking()
        {
            WithView(view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                int asked = 0;
                view.Entities.TalkOverride = n => { asked++; return true; };
                StandBeside(view, npc, 150);
                view.SelectNpc(npc);
                Assume.That(view.Body.State, Is.EqualTo(MoveState.Stand));
                Assert.IsFalse(view.Attack(), "ngoài tầm: không chém");
                Assert.AreEqual(0, asked);
                Assert.IsTrue(view.WalkingTo, "sqcf.d(): h = 1");
                Assert.IsTrue(view.Body.KeyFlag(AttackSpec.Key.Left), "NPC bên trái: bấm 97");
                int ticks = 0;
                while (view.WalkingTo && ticks++ < 60) Step(view);
                Assert.IsFalse(view.WalkingTo, "tới nơi thì tắt h");
                Assert.Less(Mathf.Abs(MapAttack.HeroLeft(view.Body.X) - Left(npc)), AttackSpec.ActReachX);
                Assert.AreEqual(MoveState.Stand, view.Body.State, "sqlp.f(0)");
                Assert.IsFalse(view.Body.KeyFlag(AttackSpec.Key.Left), "sqcf.b() xoá cờ phím");
                Assert.AreEqual(0, asked, "tới nơi không tự nói chuyện");
                float x = view.Body.X;
                for (int i = 0; i < 5; i++) Step(view);
                Assert.AreEqual(x, view.Body.X, "đứng yên sau khi tới");
                if (MapAttack.InActReach(MapAttack.HeroLeft(view.Body.X), MapAttack.HeroTop(view.Body.Y), Left(npc), Top(npc)))
                {
                    Assert.IsFalse(view.Attack());
                    Assert.AreEqual(1, asked, "bấm lần nữa khi đã trong tầm thì nói chuyện");
                }
            });
        }

        [Test]
        public void Walk_stops_on_the_next_run_tick_when_the_npc_target_is_dropped()
        {
            WithView(view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                StandBeside(view, npc, -200);
                view.SelectNpc(npc);
                Assume.That(view.Body.State, Is.EqualTo(MoveState.Stand));
                view.Attack();
                Assert.IsTrue(view.Body.KeyFlag(AttackSpec.Key.Right), "NPC bên phải: bấm 96");
                Step(view);
                Assume.That(view.Body.State, Is.EqualTo(MoveState.Run));
                view.SelectDrop(null);
                Assert.IsNull(view.TargetNpc);
                Step(view);
                Assert.IsFalse(view.WalkingTo, "sqlp.H = null trong tick chạy: dừng");
                Assert.AreEqual(MoveState.Stand, view.Body.State);
            });
        }

        [Test]
        public void Direction_key_while_walking_to_an_npc_keeps_the_manual_target()
        {
            WithView(view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                view.SelectNpc(npc);
                PlaceAt(view, Left(npc) + 150, Top(npc));
                view.Attack();
                Assume.That(view.WalkingTo, Is.True);
                view.KeyPressed(AttackSpec.Key.Right);
                Assert.AreSame(npc, view.TargetNpc, "sqcf.h bật: phím hướng không bỏ chọn tay (0x93a884)");
            });
        }

        [Test]
        public void Tapping_a_selected_far_npc_walks_instead_of_talking()
        {
            WithView(view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                int asked = 0;
                view.Entities.TalkOverride = n => { asked++; return true; };
                PlaceAt(view, Left(npc) + 150, Top(npc));
                view.Entities.TapBody(npc);
                Assert.AreSame(npc, view.TargetNpc);
                view.Entities.TapBody(npc);
                Assert.AreEqual(0, asked, "sqir.g(II) → sqir.G(): ngoài tầm thì đi tới");
                Assert.IsTrue(view.WalkingTo);
                PlaceAt(view, Left(npc), Top(npc));
                view.Entities.TapBody(npc);
                Assert.AreEqual(1, asked, "trong tầm thì nói chuyện");
            });
        }

        [Test]
        public void Attack_without_an_npc_target_still_swings()
        {
            WithView(view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                for (int i = 0; i < 120 && view.Body.State != MoveState.Stand; i++) view.StepHero();
                Assume.That(view.Body.State, Is.EqualTo(MoveState.Stand));
                Assert.IsFalse(view.TargetAct(), "sqir.G(): không có H thì trả false");
                Assert.IsTrue(view.Attack());
                Assert.AreEqual(MoveState.Attack, view.Body.State);
            });
        }

        // Khác game gốc (chủ game chọn 08/12): đứng trong tầm nói chuyện của NPC, không có quái gần, thì NPC tự thành mục tiêu (tam
        // giác trên đầu) và bấm chém là nói chuyện; đi xa thì bỏ.
        [Test]
        public void Npc_in_reach_is_picked_without_a_tap_and_attack_talks()
        {
            WithView(view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                Assume.That(npc.Place.type, Is.EqualTo(MapPlace.Npc));
                var asked = new List<uint>();
                view.Entities.TalkOverride = n => { asked.Add(n.Place.id); return true; };
                StandBeside(view, npc, 20);
                for (int i = 0; i < 8; i++) Step(view);
                Assume.That(MapAttack.InActReach(MapAttack.HeroLeft(view.Body.X), MapAttack.HeroTop(view.Body.Y), Left(npc), Top(npc)), Is.True);
                Assert.AreSame(npc, view.TargetNpc, "trong tầm: tự chọn NPC");
                Assert.IsTrue(view.AutoNpc);
                Assert.IsFalse(npc.Selected, "tự chọn không bật ảnh chọn, chỉ tam giác");
                Assert.AreEqual(npc.Place.name, view.TargetLabel);

                Assert.IsFalse(view.Attack(), "bấm chém: nói chuyện, không chém");
                Assert.AreEqual(new List<uint> { npc.Place.id }, asked);
                Assert.AreNotEqual(MoveState.Attack, view.Body.State);
                Assert.IsTrue(npc.Selected, "nói chuyện thì thành chọn tay như chạm NPC");
                Assert.IsFalse(view.AutoNpc);
            });
        }

        [Test]
        public void Auto_picked_npc_is_dropped_out_of_reach()
        {
            WithView(view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                StandBeside(view, npc, 20);
                for (int i = 0; i < 8; i++) Step(view);
                Assume.That(view.TargetNpc, Is.SameAs(npc));
                StandBeside(view, npc, 150);
                for (int i = 0; i < 8; i++) Step(view);
                Assert.IsNull(view.TargetNpc, "ra khỏi tầm thì bỏ");
                Assert.IsFalse(npc.Selected);
                Assert.IsFalse(view.TargetAct());
            });
        }

        [Test]
        public void Auto_fight_swing_ignores_an_auto_picked_npc()
        {
            WithView(view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                int asked = 0;
                view.Entities.TalkOverride = n => { asked++; return true; };
                StandBeside(view, npc, 20);
                for (int i = 0; i < 8; i++) Step(view);
                Assume.That(view.AutoNpc, Is.True);
                Assert.IsTrue(view.Attack(-1, _ => true), "Tự động chém như thường");
                Assert.AreEqual(0, asked, "Tự động không mở lời NPC đi ngang");
                Assert.AreEqual(MoveState.Attack, view.Body.State);
            });
        }

        // Sửa 12/12: NPC chọn tay (Selected) trước đây làm nhát chém của Tự động đi TargetAct (gần thì TalkNpc mỗi tick, xa thì kéo
        // nhân vật về phía NPC). Tự động không bao giờ nói chuyện hay đi tới NPC, gần hay xa.
        [Test]
        public void Auto_fight_swing_ignores_a_hand_picked_npc_near_or_far()
        {
            foreach (int dx in new[] { 20, 150 })
                WithView(view =>
                {
                    Assume.That(view.Body, Is.Not.Null);
                    Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                    MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                    int asked = 0;
                    view.Entities.TalkOverride = n => { asked++; return true; };
                    StandBeside(view, npc, dx);
                    view.SelectNpc(npc);
                    Assume.That(npc.Selected, Is.True);
                    Assume.That(view.Body.State, Is.EqualTo(MoveState.Stand));
                    Assert.IsTrue(view.Attack(-1, _ => true), "dx " + dx + ": Tự động chém như thường");
                    Assert.AreEqual(0, asked, "dx " + dx + ": không gửi TalkNpc");
                    Assert.IsFalse(view.WalkingTo, "dx " + dx + ": không tự đi tới NPC");
                    Assert.AreEqual(MoveState.Attack, view.Body.State);
                    Assert.AreSame(npc, view.TargetNpc, "NPC chọn tay vẫn giữ");
                });
        }
    }
}
