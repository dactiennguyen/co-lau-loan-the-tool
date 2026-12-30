using System.Collections.Generic;
using System.Linq;
using Games.Core.Map;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>Bản đồ dựng từ dữ liệu server (bước 2, chế độ Online): quái theo gói Mobs, Position kéo về, lời NPC.</summary>
    public class MapServerTests
    {
        static MapData OfflineMap()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            return MapPacket.Read(offline.bytes);
        }

        static MobInfo Mob(uint spawn, string name, int x, MobState state = MobState.Ready) =>
            new MobInfo { Spawn = spawn, MobId = 1, Name = name, Level = 3, Element = 2, X = x, Y = 608, State = state };

        static void WithView(MapData map, IReadOnlyList<MobInfo> mobs, System.Action<MapView> body)
        {
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                body(new MapView(rt, map, null, null, mobs));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Server_mobs_replace_the_local_spawns_and_follow_each_Mobs_packet()
        {
            MapData map = OfflineMap();
            var first = new List<MobInfo> { Mob(1, "Gà Điên", 300), Mob(2, "Không Có Hình", 600), Mob(3, "Gà Điên", 900, MobState.Dead) };
            WithView(map, first, view =>
            {
                Assume.That(view.Entities, Is.Not.Null);
                IReadOnlyList<MapEntityLayer.MobView> mobs = view.Entities.Mobs;
                Assert.AreEqual(3, mobs.Count, "chỉ quái của server, không thêm quái có sẵn");
                Assert.AreEqual(new uint[] { 1, 2, 3 }, new[] { mobs[0].Spawn, mobs[1].Spawn, mobs[2].Spawn });
                Assert.AreEqual("Gà Điên", mobs[0].Kind.name);
                Assert.Greater(mobs[0].Kind.sprite, 0, "tên có trong dữ liệu bản đồ: lấy hình đó");
                Assert.AreEqual(0, mobs[1].Kind.sprite, "tên lạ: hình tròn theo hệ");
                Assert.IsFalse(mobs[2].Node.gameObject.activeSelf, "chưa hồi sinh thì ẩn");
                int col = Mathf.FloorToInt(300 * MapSpec.ClientPerServer / MapSpec.ClientTile);
                Assert.AreEqual(col, Mathf.FloorToInt((mobs[0].Walker.X + mobs[0].Walker.Width - 1) / MapSpec.ClientTile), "đứng ở cột server đặt");

                MapEntityLayer.MobView keep = mobs[0];
                view.Entities.SetServerMobs(new List<MobInfo> { Mob(1, "Gà Điên", 300, MobState.Fighting), Mob(3, "Gà Điên", 900), Mob(4, "Gà Điên", 1200) });
                mobs = view.Entities.Mobs;
                Assert.AreEqual(new uint[] { 1, 3, 4 }, new[] { mobs[0].Spawn, mobs[1].Spawn, mobs[2].Spawn }, "bỏ con 2, thêm con 4");
                Assert.AreSame(keep, mobs[0], "con cũ giữ nguyên (không đặt lại chỗ đi)");
                Assert.IsTrue(mobs[0].Fighting, "đang bị đánh");
                Assert.IsTrue(mobs[1].Node.gameObject.activeSelf, "đã hồi sinh thì hiện");
            });
        }

        [Test]
        public void A_boss_shows_the_element_the_server_sends()
        {
            // MapEntities.json không có hệ của boss (−1): trước đây nó đè hệ server gửi nên nhãn mất icon.
            var mobs = new List<MobInfo> { Mob(9, "Thủ Lĩnh Sơn Tặc", 600) };
            foreach ((int element, int icon) in new[] { (1, 0), (2, 1), (4, 2) })
            {
                mobs[0].Element = element;
                WithView(OfflineMap(), mobs, view =>
                {
                    MapEntityLayer.MobView boss = view.Entities.Mobs[0];
                    Assert.AreEqual(element, boss.Kind.element);
                    Assert.AreEqual(icon, MobLabel.ElementIcon(boss.Kind.element));
                    Assert.IsTrue(boss.Node.Find("Label/Element").GetComponent<UnityEngine.UI.RawImage>().enabled, "hiện icon hệ");
                });
            }
            Assert.AreEqual(4, MapEntityLayer.ElementOnline(0, 4), "server không cho biết hệ: theo dữ liệu sẵn có");
            Assert.AreEqual(0, MapEntityLayer.ElementOnline(0, null));
        }

        [Test]
        public void A_boss_back_on_another_cell_is_built_again_there()
        {
            var mobs = new List<MobInfo> { Mob(1, "Gà Điên", 300), Mob(9, "Thủ Lĩnh Sơn Tặc", 600) };
            WithView(OfflineMap(), mobs, view =>
            {
                MapEntityLayer.MobView boss = view.Entities.Mobs[1];
                MapEntityLayer.MobView mob = view.Entities.Mobs[0];
                view.SetServerMobs(new List<MobInfo> { Mob(1, "Gà Điên", 300), Mob(9, "Thủ Lĩnh Sơn Tặc", 600, MobState.Dead) });
                Assert.AreSame(boss, view.Entities.Mobs[1], "đang chờ ra lại: giữ con cũ (ẩn)");
                view.SetServerMobs(new List<MobInfo> { Mob(1, "Gà Điên", 300), Mob(9, "Thủ Lĩnh Sơn Tặc", 1200) });
                Assert.AreEqual(2, view.Entities.Mobs.Count);
                Assert.AreSame(mob, view.Entities.Mobs[0], "quái cùng ô giữ nguyên");
                MapEntityLayer.MobView back = view.Entities.Mobs[1];
                Assert.AreNotSame(boss, back, "ô mới: dựng con mới như s2c/1177");
                Assert.AreEqual(9u, back.Spawn);
                Assert.AreEqual(Mathf.FloorToInt(1200 * MapSpec.ClientPerServer / MapSpec.ClientTile), back.Col);
                Assert.IsTrue(back.Node.gameObject.activeSelf);
                Assert.IsTrue(boss.Node == null || !boss.Node, "con cũ đã gỡ");
            });
        }

        /// <summary>Quái ở ô (60, 19) của M1, trên đường cột 58–67 (docs/app/mob-paths.md#m1).</summary>
        static MobInfo OnLane(uint spawn, string name, MobState state = MobState.Ready, bool boss = false)
        {
            MobInfo m = Mob(spawn, name, 60 * 32, state);
            (m.Y, m.Boss) = (20 * 32, boss);
            return m;
        }

        [Test]
        public void Mobs_next_to_a_boss_take_another_speed_and_keep_it_after_a_fight()
        {
            var mobs = new List<MobInfo>();
            for (uint i = 1; i <= 12; i++) mobs.Add(OnLane(i, "Gà Điên"));
            WithView(OfflineMap(), mobs, view =>
            {
                MapEntityLayer.MobView[] all = view.Entities.Mobs.ToArray();
                Assume.That(all.Select(v => v.Walker.Speed).Distinct().Count(), Is.EqualTo(3), "đủ ba mức trước khi có boss");
                view.SetServerMobs(mobs.Append(OnLane(99, "Boss", MobState.Dead, true)).ToList());
                CollectionAssert.AreEqual(all, view.Entities.Mobs.Take(12));
                int speed = view.Entities.Mobs[12].Walker.Speed;
                Assert.IsTrue(all.Any(v => v.Walker.Speed == speed), "boss chưa ra: quái giữ tốc độ");

                view.Fight(System.Array.FindIndex(all, v => v.Walker.Speed == speed));
                view.SetServerMobs(mobs.Append(OnLane(99, "Boss", boss: true)).ToList());
                view.EndFight();
                Assert.AreEqual(speed, view.Entities.Mobs[12].Walker.Speed);
                Assert.IsFalse(all.Any(v => v.Walker.Speed == speed), "cả con vừa đánh xong cũng đổi mức");
                Assert.IsTrue(all.All(v => v.Walker.Speed > 0));
            });
        }

        [Test]
        public void The_attack_button_hits_the_selected_mob_first()
        {
            var mobs = new List<MobInfo> { OnLane(1, "Gà Điên"), OnLane(99, "Boss", boss: true) };
            foreach (int chosen in new[] { 1, 0, -1 })
                WithView(OfflineMap(), mobs, view =>
                {
                    MobWalker near = view.Entities.Mobs[0].Walker, boss = view.Entities.Mobs[1].Walker;
                    view.Body.Place(60 * MapSpec.ClientTile, 20 * MapSpec.ClientTile);
                    Assume.That(view.Body.State, Is.EqualTo(MoveState.Stand));
                    foreach (MobWalker w in new[] { near, boss }) (w.X, w.Speed) = ((int)view.Body.X, 0);
                    view.Body.FacingRight = true;
                    if (chosen >= 0) view.SelectMob(chosen, true);
                    Assert.AreEqual(chosen, view.Target);
                    Assert.IsTrue(view.Attack());
                    view.CheckAttackHit();
                    Assert.AreEqual(Mathf.Max(0, chosen), view.Fighting, "chọn " + chosen);
                });
        }

        [Test]
        public void A_Mobs_packet_keeps_the_target_by_spawn_and_drops_a_dead_one()
        {
            var mobs = new List<MobInfo> { Mob(1, "Gà Điên", 300), Mob(2, "Gà Điên", 600), Mob(3, "Gà Điên", 900) };
            WithView(OfflineMap(), mobs, view =>
            {
                view.Fight(2);
                Assert.AreEqual(2, view.Fighting);
                view.SetServerMobs(new List<MobInfo> { Mob(2, "Gà Điên", 600), Mob(3, "Gà Điên", 900) });
                Assert.AreEqual(1, view.Fighting, "con 3 giờ ở chỉ số 1");
                Assert.AreEqual(3u, view.Entities.Mobs[view.Fighting].Spawn);
                Assert.IsTrue(view.Entities.Mobs[view.Fighting].Fighting, "trận trên máy: giữ tư thế đánh dù server báo sẵn sàng");
                view.EndFight();
                Assert.IsFalse(view.Entities.Mobs[1].Fighting);

                view.Fight(0);
                view.EndFight();
                Assert.AreEqual(0, view.Target);
                view.SetServerMobs(new List<MobInfo> { Mob(2, "Gà Điên", 600, MobState.Dead), Mob(3, "Gà Điên", 900) });
                Assert.AreEqual(-1, view.Target, "con đang nhắm chưa hồi sinh: bỏ nhắm");
                Assert.AreEqual("", view.TargetLabel);
            });
        }

        [Test]
        public void Placing_the_body_drops_a_jump_in_progress()
        {
            MapData map = OfflineMap();
            WithView(map, new List<MobInfo>(), view =>
            {
                PlatformBody b = view.Body;
                Assume.That(b, Is.Not.Null);
                var at = new Vector2(map.x, map.y) * MapSpec.ClientPerServer;
                b.Place(at.x, at.y);
                int guard = 0;
                while (b.State != MoveState.Stand && guard++ < 200) b.Step(0, false);
                Assume.That(b.State, Is.EqualTo(MoveState.Stand));
                float groundY = b.Y;
                b.Step(0, true);
                b.Step(0, false);
                Assume.That(b.State, Is.EqualTo(MoveState.Jump));
                view.Teleport(new Vector2(b.X, groundY));
                Assert.AreEqual(MoveState.Stand, b.State, "về mặt đứng, hết đà nhảy");
                b.Step(0, false);
                Assert.AreEqual(groundY, b.Y, 0.01f, "bước sau không bay lên tiếp");
            });
        }

        [Test]
        public void Without_server_mobs_the_map_keeps_its_local_spawns()
        {
            WithView(OfflineMap(), null, view =>
            {
                Assert.Greater(view.Entities.Mobs.Count, 0);
                foreach (MapEntityLayer.MobView m in view.Entities.Mobs) Assert.AreEqual(0u, m.Spawn);
            });
        }

        [Test]
        public void Position_moves_the_hero_back_and_npc_talk_goes_to_the_server()
        {
            MapData map = OfflineMap();
            WithView(map, new List<MobInfo>(), view =>
            {
                Assume.That(view.Body, Is.Not.Null);
                var at = new Vector2(map.x, map.y) * MapSpec.ClientPerServer;
                view.Teleport(at);
                Assert.AreEqual(at.x, view.Feet.x, 0.01f);
                Assert.AreEqual(at.x, view.Body.X, 0.01f);
                Assert.AreEqual(at.x, view.Body.PrevX, 0.01f, "không nội suy từ chỗ cũ");

                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                uint asked = 0;
                view.Entities.TalkOverride = n =>
                {
                    asked = n.Place.id;
                    return true;
                };
                view.Entities.Talk(npc);
                Assert.AreEqual(npc.Place.id, asked);
                Assert.IsTrue(npc.Selected || npc.Look == null, "chọn NPC ngay khi bấm");
                Assert.IsTrue(view.Entities.Dialog == null || !view.Entities.Dialog.Open, "chưa mở lời có sẵn: chờ server");

                view.Entities.ShowSay(npc.Place.id, npc.Place.name, "Chào con.\nHãy giúp ta.");
                Assert.IsNotNull(view.Entities.Dialog);
                Assert.IsTrue(view.Entities.Dialog.Open, "lời server hiện trong hộp thoại");
            });
        }

        // docs/app/events/06-map-mobs.md#nút-chém-khi-chọn-npc: sqir.G() chỉ nói chuyện khi nhân vật trong tầm NPC.
        static void NearNpc(MapView view, MapEntityLayer.NpcView npc)
        {
            Assume.That(view.Body, Is.Not.Null);
            view.Body.Place(NpcPlacement.RecordLeft(npc.Place.x) + PhysicsSpec.Width / 2, NpcPlacement.RecordTop(npc.Place.y) + PhysicsSpec.Height);
        }

        [Test]
        public void First_tap_on_an_npc_body_only_selects_it_the_second_talks()
        {
            WithView(OfflineMap(), new List<MobInfo>(), view =>
            {
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView npc = view.Entities.Npcs[0];
                int asked = 0;
                view.Entities.TalkOverride = n => { asked++; return true; };
                view.Entities.TapBody(npc);
                Assert.IsTrue(npc.Selected);
                Assert.AreEqual(0, asked, "sqir.g: chạm thân NPC chưa chọn chỉ chọn (sqlp.a(Object))");
                NearNpc(view, npc);
                view.Entities.TapBody(npc);
                Assert.AreEqual(1, asked, "đã chọn thì chạm thân đi đường hành động sqir.G()");
            });
        }

        [Test]
        public void Npc_body_tap_selects_through_the_map_target_and_clears_others()
        {
            WithView(OfflineMap(), new List<MobInfo> { Mob(1, "Gà Điên", 300) }, view =>
            {
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(1));
                MapEntityLayer.NpcView a = view.Entities.Npcs[0], b = view.Entities.Npcs[1];
                int asked = 0;
                view.Entities.TalkOverride = n => { asked++; return true; };
                typeof(MapView).GetProperty(nameof(MapView.Target)).SetValue(view, 0);
                Assume.That(view.Target, Is.EqualTo(0));

                view.Entities.TapBody(a);
                Assert.AreSame(a, view.TargetNpc, "sqlp.a(Object): H = NPC");
                Assert.AreEqual(-1, view.Target, "chọn NPC bỏ quái đang nhắm (I)");
                Assert.AreEqual(a.Place.name, view.TargetLabel);
                Assert.IsTrue(a.Selected);
                Assert.AreEqual(0, asked);

                view.Entities.TapBody(b);
                Assert.AreSame(b, view.TargetNpc);
                Assert.IsFalse(a.Selected, "chỉ một NPC được chọn");
                Assert.IsTrue(b.Selected);
                Assert.AreEqual(0, asked, "NPC khác chưa chọn: chỉ chọn");
                view.Entities.TapBody(a);
                Assert.AreEqual(0, asked, "A đã bị bỏ chọn nên chạm lại chỉ chọn, không nói");
                Assert.AreSame(a, view.TargetNpc);
                NearNpc(view, a);
                view.Entities.TapBody(a);
                Assert.AreEqual(1, asked, "chạm lần hai mới nói");

                GroundDrop drop = view.AddDrop(new GroundDropRecord { Uid = "u", ItemId = 1, Seconds = 600, X = 300, Y = 600 }, 1);
                view.SelectDrop(drop);
                Assert.IsNull(view.TargetNpc);
                Assert.IsFalse(a.Selected, "chọn đồ rơi bỏ chọn NPC");
                view.Entities.TapBody(b);
                Assert.IsNull(view.TargetDrop, "chọn NPC bỏ đồ rơi (J)");
                Assert.AreSame(b, view.TargetNpc);

                view.SwitchTarget();
                if (view.TargetNpc != b) Assert.IsFalse(b.Selected, "đổi mục tiêu sang thứ khác thì bỏ chọn NPC");
                view.Entities.TapBody(a);
                Assume.That(view.TargetNpc, Is.SameAs(a));
                view.KeyPressed(AttackSpec.Key.DropManual[0]);
                Assert.IsNull(view.TargetNpc, "phím bỏ chọn tay: bỏ NPC");
                foreach (MapEntityLayer.NpcView n in view.Entities.Npcs) Assert.IsFalse(n.Selected, "bỏ chọn: không NPC nào sáng");
            });
        }

        static Vector2 RecordMiddle(MapPlace p)
        {
            (int l, int t, int w, int h) = PortalPlacement.Record(p);
            return new Vector2(l + w / 2, t + h / 2);
        }

        static bool AnyNpcAt(MapView view, Vector2 at)
        {
            foreach (MapEntityLayer.NpcView n in view.Entities.Npcs)
                if (n.Place.type == MapPlace.Npc && MapAttack.NpcTapHits((int)at.x, (int)at.y, n.Place)) return true;
            return false;
        }

        // docs/app/player-menu-ui.md#chạm-bản-đồ: sqis.g(II) 0x1021a58 (giả lập 1.2.0, 08/12).
        [Test]
        public void Map_tap_checks_npc_records_before_drops_and_mobs()
        {
            WithView(OfflineMap(), new List<MobInfo>(), view =>
            {
                view.Camera = Vector2.zero;
                MapEntityLayer.NpcView npc = view.Entities.Npcs.First(n => n.Place.type == MapPlace.Npc);
                int asked = 0;
                view.Entities.TalkOverride = n => { asked++; return true; };
                Vector2 at = RecordMiddle(npc.Place);
                GroundDrop drop = view.AddDrop(new GroundDropRecord { Uid = "u", ItemId = 1, Seconds = 600, X = (int)at.x - 19, Y = (int)at.y + 13 }, 1);
                Assume.That(MapAttack.DropTapHits((int)at.x, (int)at.y, drop.X, drop.Y, drop.Width, drop.Height));

                view.TapAt(at);
                Assert.AreSame(npc, view.TargetNpc, "NPC đứng trước đồ rơi trong sqis.g");
                Assert.IsNull(view.TargetDrop);
                Assert.AreEqual(0, asked, "chạm NPC chưa chọn chỉ chọn");

                NearNpc(view, npc);
                view.TapAt(at);
                Assert.AreEqual(1, asked, "chạm lại NPC đang chọn: sqis.G() nói chuyện trong tầm");

                view.Body.Place(NpcPlacement.RecordLeft(npc.Place.x) + 400, NpcPlacement.RecordTop(npc.Place.y) + PhysicsSpec.Height);
                Assume.That(npc.Selected);
                Vector2 icon = new Vector2(npc.CenterX, npc.BubbleBottom - 1);
                Assume.That(npc.SelectHitAt((int)icon.x, (int)icon.y));
                view.TapAt(icon);
                Assert.AreEqual(1, asked, "biểu tượng nói chuyện xa NPC: không nói");
                Assert.IsTrue(view.WalkingTo, "biểu tượng nói chuyện xa NPC: tự đi tới (sqis.G)");
            });
        }

        [Test]
        public void Map_tap_selects_the_last_mob_hit_without_turning_the_hero()
        {
            WithView(OfflineMap(), new List<MobInfo> { Mob(1, "Gà Điên", 900), Mob(2, "Heo Mọi", 900) }, view =>
            {
                view.Camera = Vector2.zero;
                Assume.That(view.Entities.Mobs.Count, Is.EqualTo(2));
                MobWalker a = view.Entities.Mobs[0].Walker, b = view.Entities.Mobs[1].Walker;
                var at = new Vector2(Mathf.Max(a.X, b.X), Mathf.Max(a.Y, b.Y));
                Assume.That(MapAttack.MobTapHits((int)at.x, (int)at.y, a) && MapAttack.MobTapHits((int)at.x, (int)at.y, b));
                Assume.That(AnyNpcAt(view, at), Is.False);
                view.Body.FacingRight = at.x < view.Body.X;
                bool facing = view.Body.FacingRight;

                view.TapAt(at);
                Assert.AreEqual(1, view.Target, "hai con cùng trúng: con sau cùng trong mảng");
                Assert.AreEqual(facing, view.Body.FacingRight, "sqlr.a không quay mặt nhân vật");
                Assert.AreEqual(-1, view.Fighting, "chạm quái chỉ chọn, không đánh");
                StringAssert.StartsWith(view.Entities.Mobs[1].Kind.name, view.TargetLabel);

                view.TapAt(new Vector2(-50, -50));
                Assert.AreEqual(1, view.Target, "chạm chỗ trống: không bỏ chọn");
            });
        }

        [Test]
        public void Npc_menu_buttons_send_the_row_and_redraw_in_the_same_dialog()
        {
            WithView(OfflineMap(), new List<MobInfo>(), view =>
            {
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                uint npc = view.Entities.Npcs[0].Place.id;
                var picked = new List<(uint, byte)>();
                view.Entities.ChooseOverride = (n, row) =>
                {
                    picked.Add((n, row));
                    return true;
                };
                UiWait.Hide();

                view.Entities.ShowSay(npc, "Pháp sư", "Cậu muốn ta giúp việc gì.",
                    new[] { new NpcRow(0, "Bảo thạch"), new NpcRow(1, "Luyện đá"), new NpcRow(2, "Tách đá") });
                NpcDialog dialog = view.Entities.Dialog;
                Assert.IsTrue(dialog.Open);
                CollectionAssert.AreEqual(new[] { "Bảo thạch", "Luyện đá", "Tách đá" }, dialog.Options);
                Assert.IsFalse(dialog.CanGoBack, "menu gốc không có nút quay lại");

                Button(dialog, 0).onClick.Invoke();
                CollectionAssert.AreEqual(new[] { (npc, (byte)0) }, picked, "bấm nút gửi mã dòng của nút");
                // Như com.mh.sqlf.g: ẩn hộp thoại trước khi gửi, rồi hiện "Vui lòng chờ..." tới khi server trả lời.
                Assert.IsFalse(dialog.Open, "hộp thoại ẩn khi chờ server");
                Assert.IsNotNull(UiWait.Current, "hộp chờ sau khi gửi");
                Assert.AreEqual("Vui lòng chờ...", UiWait.Current.Message);

                view.Entities.ShowSay(npc, "Pháp sư", "Cậu muốn ta giúp việc gì.",
                    new[] { new NpcRow(0, "Đục lỗ"), new NpcRow(1, "Khảm bảo thạch") });
                Assert.AreSame(dialog, view.Entities.Dialog, "menu con vẽ trong cùng hộp thoại");
                Assert.IsTrue(dialog.Open);
                Assert.IsNull(UiWait.Current, "NpcSay tắt hộp chờ");
                CollectionAssert.AreEqual(new[] { "Đục lỗ", "Khảm bảo thạch" }, dialog.Options);
                Assert.AreEqual("Bảo thạch", dialog.Title, "tên nhóm trên dải lời");
                Assert.IsTrue(dialog.CanGoBack);
                Assert.IsNull(Find(dialog.Root, "Option 2"), "nút cũ thứ ba đã bỏ");
                Assert.AreEqual("Khảm", Button(dialog, 1).GetComponentInChildren<UnityEngine.UI.Text>().text);
                // Hai NpcSay liền nhau trong một khung hình: menu sau thay chỗ menu trước, vẫn quay lại được.
                view.Entities.ShowSay(npc, "Pháp sư", "Cậu muốn ta giúp việc gì.", new[] { new NpcRow(0, "Đục lỗ") });
                Assert.AreEqual("Bảo thạch", dialog.Title);
                Assert.IsTrue(dialog.CanGoBack);

                Button(dialog, 0).onClick.Invoke();
                Assert.AreEqual((npc, (byte)0), picked[1]);
                Assert.IsNotNull(UiWait.Current);
                NpcDialog.Replied(); // Notice hay NpcClose
                Assert.IsNull(UiWait.Current, "Notice, NpcClose tắt hộp chờ");
                Assert.IsFalse(dialog.Open, "không mở lại hộp thoại");

                // Không gửi được (mất kết nối): chỉ đóng, không chờ.
                view.Entities.ChooseOverride = (n, row) => false;
                view.Entities.ShowSay(npc, "Pháp sư", "Xin chào", new[] { new NpcRow(0, "OK") });
                Button(dialog, 0).onClick.Invoke();
                Assert.IsFalse(dialog.Open);
                Assert.IsNull(UiWait.Current);

                // Offline (không có ChooseOverride): bấm nút chỉ đóng hộp thoại.
                view.Entities.ChooseOverride = null;
                view.Entities.ShowSay(npc, "Pháp sư", "Xin chào", new[] { new NpcRow(0, "OK") });
                Button(dialog, 0).onClick.Invoke();
                Assert.IsFalse(dialog.Open);
                Assert.IsNull(UiWait.Current);
                Assert.AreEqual(2, picked.Count);

                // Nhiều hàng hơn phần nhìn thấy: vuốt dọc tới nút cuối.
                var many = new NpcRow[24];
                for (int i = 0; i < many.Length; i++) many[i] = new NpcRow((byte)i, "Nút " + i);
                view.Entities.ShowSay(npc, "Pháp sư", "Xin chào", many);
                var last = (RectTransform)Find(dialog.Root, "Option 23");
                Assert.IsNotNull(last, "nút cuối vẫn được vẽ");
                var scroll = last.parent.GetComponentInParent<UnityEngine.UI.ScrollRect>();
                Assert.IsNotNull(scroll, "các nút nằm trong khung cuộn");
                Assert.AreSame(last.parent, scroll.content);
                Assert.IsTrue(scroll.vertical);
                Assert.IsFalse(scroll.horizontal);
                Assert.GreaterOrEqual(scroll.content.rect.height + 0.01f, -last.anchoredPosition.y + last.rect.height, "nút cuối nằm trong phần cuộn được");
                Assert.Greater(scroll.content.rect.height, scroll.viewport.rect.height);
                dialog.Close();
            });
        }

        [Test]
        public void Npc_back_arrow_asks_the_server_or_redraws_the_client_menu()
        {
            WithView(OfflineMap(), new List<MobInfo>(), view =>
            {
                MapEntityLayer e = view.Entities;
                uint npc = e.Npcs[0].Place.id;
                NpcRow[] root = { new NpcRow(3, "Chế tạo"), new NpcRow(4, "Trang bị") }, types = { new NpcRow(0, "Nón"), new NpcRow(1, "Áo") };
                var back = new List<uint>();
                e.ChooseOverride = (n, row) => true;
                e.BackOverride = n =>
                {
                    back.Add(n);
                    return true;
                };
                e.ShowSay(npc, "Pháp sư", "Chào", root);
                NpcDialog dialog = e.Dialog;
                Button(dialog, 0).onClick.Invoke();
                e.ShowSay(npc, "Pháp sư", "Món gì", types);
                Button(dialog, 1).onClick.Invoke();
                e.ShowSay(npc, "", "Bậc nào", new[] { new NpcRow(60, "Bậc I (Lv 21)") }, local: true);
                Assert.AreEqual("Áo", dialog.Title);

                dialog.GoBack();
                Assert.AreEqual(0, back.Count, "menu app dựng: app tự quay lại, server vẫn ở menu loại đồ");
                CollectionAssert.AreEqual(new[] { "Nón", "Áo" }, dialog.Options);
                Assert.AreEqual("Chế tạo", dialog.Title);

                dialog.GoBack();
                CollectionAssert.AreEqual(new[] { npc }, back);
                Assert.IsFalse(dialog.Open);
                Assert.IsNotNull(UiWait.Current, "chờ server gửi menu cha");
                e.ShowSay(npc, "Pháp sư", "Chào", root);
                Assert.IsNull(dialog.Title);
                Assert.IsFalse(dialog.CanGoBack, "về menu gốc");
                dialog.Close();
            });
        }

        static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name && t.gameObject.activeInHierarchy) return t;
            return null;
        }

        static UnityEngine.UI.Button Button(NpcDialog dialog, int i)
        {
            Transform t = Find(dialog.Root, "Option " + i);
            Assert.IsNotNull(t, "không thấy Option " + i);
            return t.GetComponent<UnityEngine.UI.Button>();
        }
    }
}
