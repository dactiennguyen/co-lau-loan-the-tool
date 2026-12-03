using System;
using System.Collections.Generic;
using System.Diagnostics;
using Games.Controls;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>Dấu hỏi Online và "Ấn để tìm đường" (docs/app/quest-pathfind.md).</summary>
    public class QuestPathTests
    {
        const uint HuongLao = 102;
        const int QuestId = 5, StepIndex = 1;

        // Hương Lão Trần Bá M1: world.toml (336, 576) → chân (352, 608); bản ghi jn = (480, 840) như Frida 30/11.
        static MapPlace HuongLaoPlace() => new MapPlace { type = MapPlace.Npc, id = HuongLao, name = "Hương Lão Trần Bá", x = 352, y = 608 };

        static MapLayout M1()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            Assume.That(map.layout, Is.Not.Null);
            return map.layout;
        }

        static List<QuestInfo> Quest(byte kind, uint target, long place) => new List<QuestInfo>
        {
            new QuestInfo
            {
                Id = QuestId, Name = "Trở về Thanh Khê", Description = "", Step = StepIndex, Progress = 0,
                Steps =
                {
                    new QuestStepInfo { Text = "Đạt cấp độ 2", Need = 1 },
                    new QuestStepInfo { Text = "Nói chuyện với Hương Lão Trần Bá", Need = 1, Place = place, Kind = kind, Target = target },
                },
            },
        };

        sealed class Rig
        {
            public PlatformBody Body;
            public KeyFeed Keys;
            public HudState State = new HudState();
            public List<MapPlace> Places = new List<MapPlace> { HuongLaoPlace() };
            public QuestPathDriver Driver;
            public readonly List<string> Toasts = new List<string>();
            public readonly List<MapPlace> Talked = new List<MapPlace>();
            public readonly List<bool> Labels = new List<bool>();
            public readonly List<int> Pressed = new List<int>();

            public Rig(MapLayout layout, int serverX, int serverY, byte kind = QuestPathSpec.KindNpc, uint target = HuongLao)
            {
                MapSpawn.Reset();
                (int px, int py) = MapSpawn.FromServerFeet(serverX, serverY);
                (float fx, float fy) = MapSpawn.Feet(px, py);
                Body = PlatformBody.Spawn(layout, fx, fy, MapSpawn.StartState);
                Keys = new KeyFeed();
                Keys.Down = code =>
                {
                    Pressed.Add(code);
                    Body.KeyDown(code);
                    return false;
                };
                Keys.Up = code => Body.KeyUp(code);
                Body.KeyTableCleared = Keys.Clear;
                for (int i = 0; i < 60; i++) Body.Step();
                WorldScreen.ApplyQuests(State, Quest(kind, target, HuongLao));
                Driver = new QuestPathDriver
                {
                    Keys = Keys, Body = () => Body, Places = () => Places, State = () => State,
                    Toast = Toasts.Add, Talk = Talked.Add, Label = on =>
                    {
                        State.PathFinding = on;
                        Labels.Add(on);
                    },
                };
            }

            /// <summary>Như WorldScreen: pha Input (Frame) rồi một tick (Tick + bước nhân vật).</summary>
            public bool Run(int maxTicks, Action<int> each = null)
            {
                for (int t = 0; t < maxTicks; t++)
                {
                    if (!Driver.Frame() && !Driver.Path.Active) return true;
                    Driver.Tick();
                    if (!Driver.Path.Active) return true;
                    Body.Step();
                    each?.Invoke(t);
                }
                return false;
            }
        }

        /// <summary>Quests kiểu cũ (mỗi bước <c>str nội dung, u32 cần</c>), viết tay như server trước 03/12.</summary>
        static byte[] OldQuestsPayload() => new PacketWriter().U16(1)
            .U32(QuestId).Str("Trở về Thanh Khê").Str("").U8(StepIndex).U32(0).U8(2)
            .Str("Đạt cấp độ 2").U32(1)
            .Str("Nói chuyện với Hương Lão Trần Bá").U32(1)
            .ToArray();

        [Test]
        public void Quests_keeps_the_old_layout_and_QuestGoals_carries_place_kind_and_target()
        {
            byte[] old = OldQuestsPayload();
            List<QuestInfo> got = WorldMessages.Quests(old);
            CollectionAssert.AreEqual(old, WorldMessages.Quests(got), "Quests giữ nguyên bố cục cũ (client cũ đọc được)");
            Assert.AreEqual((-1L, (byte)0), (got[0].Steps[1].Place, got[0].Steps[1].Kind), "chưa có QuestGoals: không dấu hỏi");

            byte[] goals = WorldMessages.QuestGoals(Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao));
            Dictionary<uint, QuestStepInfo[]> map = WorldMessages.QuestGoals(goals);
            CollectionAssert.AreEqual(goals, WorldMessages.QuestGoals(Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao)));
            WorldMessages.ApplyGoals(got, map);
            QuestStepInfo talk = got[0].Steps[1], level = got[0].Steps[0];
            Assert.AreEqual((102L, (byte)1, 102u), (talk.Place, talk.Kind, talk.Target), "bước nói chuyện");
            Assert.AreEqual((-1L, (byte)0, QuestStepInfo.NoPlace), (level.Place, level.Kind, level.Target), "bước không có NPC: ffffffff như npcId −1 của s2c/39");

            WorldMessages.ApplyGoals(got, new Dictionary<uint, QuestStepInfo[]>());
            Assert.AreEqual((-1L, (byte)0), (talk.Place, talk.Kind), "nhiệm vụ không có trong goals: về −1 / 0");
        }

        [Test]
        public void An_old_client_ignores_QuestGoals_without_breaking_the_quest_panel()
        {
            // Client cũ chỉ đăng ký Quests (bố cục cũ): QuestGoals vào Unhandled, không lỗi, Quests vẫn đọc tới End().
            var router = new PacketRouter();
            var unhandled = new List<int>();
            var failed = new List<Exception>();
            List<QuestInfo> read = null;
            router.Unhandled += f => unhandled.Add(f.Opcode);
            router.Failed += (f, e) => failed.Add(e);
            router.On(Opcodes.S2C.Quests, f => read = WorldMessages.Quests(f.Payload));
            router.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            router.Dispatch(new Frame(Opcodes.S2C.QuestGoals, WorldMessages.QuestGoals(Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao))));
            CollectionAssert.AreEqual(new[] { Opcodes.S2C.QuestGoals }, unhandled);
            CollectionAssert.IsEmpty(failed);
            Assert.AreEqual(2, read[0].Steps.Count);
        }

        [Test]
        public void Remote_world_merges_QuestGoals_sent_after_or_before_Quests()
        {
            byte[] goals = WorldMessages.QuestGoals(Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao));

            // Thứ tự của server: Quests rồi QuestGoals.
            var router = new PacketRouter();
            var world = new RemoteWorld(router, (op, payload) => true);
            int changed = 0;
            world.QuestsChanged += _ => changed++;
            router.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            Assert.AreEqual(-1, world.Quests[0].Steps[1].Place, "chưa có goals");
            router.Dispatch(new Frame(Opcodes.S2C.QuestGoals, goals));
            Assert.AreEqual((102L, (byte)1, 102u), (world.Quests[0].Steps[1].Place, world.Quests[0].Steps[1].Kind, world.Quests[0].Steps[1].Target));
            Assert.AreEqual(2, changed, "goals tới sau thì báo lại để HUD vẽ dấu hỏi");
            var s = new HudState();
            WorldScreen.ApplyQuests(s, world.Quests);
            Assert.AreEqual(102, s.QuestTarget);

            // Quests mới (tiến độ đổi) vẫn giữ goals đã có.
            router.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            Assert.AreEqual(102, world.Quests[0].Steps[1].Place);

            // Goals tới trước Quests.
            var router2 = new PacketRouter();
            var world2 = new RemoteWorld(router2, (op, payload) => true);
            router2.Dispatch(new Frame(Opcodes.S2C.QuestGoals, goals));
            router2.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            Assert.AreEqual(102, world2.Quests[0].Steps[1].Place);

            // Mất kết nối: quên goals.
            world2.Reset();
            router2.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            Assert.AreEqual(-1, world2.Quests[0].Steps[1].Place);
        }

        [Test]
        public void Online_quest_step_place_becomes_the_question_mark_target()
        {
            var s = new HudState();
            WorldScreen.ApplyQuests(s, Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao));
            Assert.AreEqual(102, s.QuestTarget, "sqmj.a() = f[h].e = mã chỗ của NPC trong bước đang làm");
            Assert.AreEqual((QuestPathSpec.KindNpc, 102L), (s.CurrentStep.Kind, s.CurrentStep.Target));
            WorldScreen.ApplyQuests(s, new List<QuestInfo>());
            Assert.AreEqual(-1, s.QuestTarget, "không có nhiệm vụ");
        }

        [Test]
        public void Walks_from_the_spawn_to_Huong_Lao_on_M1_through_the_key_feed_and_talks()
        {
            var r = new Rig(M1(), 90, 672);
            r.Driver.Toggle();
            Assert.IsTrue(r.Driver.Path.Active);
            Assert.AreEqual(new[] { true }, r.Labels.ToArray(), "\"Đang tìm đường...\"");
            CollectionAssert.IsEmpty(r.Toasts);

            // Server (movement::Budget, gói Move mỗi tick 40 ms): ngang 217 đơn vị/s, dọc max(217, 400), trần 1 s + 32.
            double bx = 32, by = 32;
            int lx = RemoteWorld.ToServer(r.Body.X), ly = RemoteWorld.ToServer(r.Body.Y);
            bool done = r.Run(3000, t =>
            {
                bx = Math.Min(bx + 217 * 0.04, 217 + 32);
                by = Math.Min(by + 400 * 0.04, 400 + 32);
                int x = RemoteWorld.ToServer(r.Body.X), y = RemoteWorld.ToServer(r.Body.Y);
                int dx = Math.Abs(x - lx), dy = Math.Abs(y - ly);
                Assert.LessOrEqual(dx, bx, $"tick {t}: ngang quá nhanh, server sẽ kéo về");
                Assert.LessOrEqual(dy, by, $"tick {t}: dọc quá nhanh, server sẽ kéo về");
                bx -= dx;
                by -= dy;
                lx = x;
                ly = y;
            });
            Assert.IsTrue(done, "tới nơi trong 3000 tick; planner: " + PathPlanner.LastFailure);
            Assert.AreEqual(1, r.Talked.Count, "tới nơi thì chọn NPC và nói chuyện (sqir.R())");
            Assert.AreEqual(HuongLao, r.Talked[0].id);
            Assert.IsTrue(QuestPath.Arrived(r.Body, 480, 840), "|trái − jn.d| < 60, |đỉnh − jn.e| < 40");
            Assert.IsFalse(r.Driver.Path.Active);
            Assert.IsFalse(r.State.PathFinding, "chữ về \"Ấn để tìm đường\"");
            CollectionAssert.IsNotEmpty(r.Pressed, "phím đi qua KeyFeed như cần ảo");
            Assert.AreEqual(0, r.Keys.Bits, "nhả hết phím ảo khi tới");
            CollectionAssert.IsEmpty(r.Toasts);
        }

        [Test]
        public void Touching_the_stick_stops_the_path()
        {
            var r = new Rig(M1(), 90, 672);
            r.Driver.Toggle();
            r.Run(10);
            Assume.That(r.Driver.Path.Active);
            try
            {
                GameInput.SetStick(new Vector2(-1, 0));
                Assert.IsFalse(r.Driver.Frame(), "com.mh.b.sqd: người chơi chạm thì sqa.g()");
            }
            finally
            {
                GameInput.Release();
            }
            Assert.IsFalse(r.Driver.Path.Active);
            Assert.IsFalse(r.State.PathFinding);
            Assert.AreEqual(0, r.Keys.Bits, "phím ảo đã nhả");
            CollectionAssert.IsEmpty(r.Toasts, "dừng im");
        }

        [Test]
        public void Tapping_the_panel_again_stops_without_a_message()
        {
            var r = new Rig(M1(), 90, 672);
            r.Driver.Toggle();
            r.Run(5);
            r.Driver.Toggle();
            Assert.IsFalse(r.Driver.Path.Active, "sqeb.j(): đang tìm thì sqa.e()");
            Assert.IsFalse(r.State.PathFinding);
            CollectionAssert.IsEmpty(r.Toasts);
        }

        [Test]
        public void A_step_without_a_goal_is_not_routable()
        {
            var r = new Rig(M1(), 90, 672, QuestPathSpec.KindNone, QuestStepInfo.NoPlace);
            r.Driver.Toggle();
            Assert.IsFalse(r.Driver.Path.Active);
            Assert.AreEqual(new[] { QuestPathSpec.NotRoutable }, r.Toasts.ToArray(), "sqz.a sai → sqe.a(ZZ, sqj)");
        }

        [Test]
        public void An_npc_not_on_this_map_has_no_route()
        {
            var r = new Rig(M1(), 90, 672);
            r.Places.Clear();
            r.Driver.Toggle();
            r.Run(3);
            Assert.IsFalse(r.Driver.Path.Active);
            Assert.AreEqual(new[] { QuestPathSpec.NoRoute }, r.Toasts.ToArray());
            Assert.IsFalse(r.State.PathFinding);
        }

        [Test]
        public void A_new_quest_step_stops_silently()
        {
            var r = new Rig(M1(), 90, 672);
            r.Driver.Toggle();
            r.Run(5);
            r.State.QuestStepIndex = 0;
            r.Run(2);
            Assert.IsFalse(r.Driver.Path.Active, "sqe.a(l, m, sqmj.a, sqmj.h): bước đổi thì sqa.e()");
            CollectionAssert.IsEmpty(r.Toasts);
        }

        [Test]
        public void A_modal_window_stops_the_path()
        {
            var r = new Rig(M1(), 90, 672);
            bool modal = false;
            r.Driver.Modal = () => modal;
            r.Driver.Toggle();
            r.Run(5);
            modal = true;
            r.Run(1);
            Assert.IsFalse(r.Driver.Path.Active, "com.g.e.sqex.a(Stage): có Window modal thì sqa.e()");
            CollectionAssert.IsEmpty(r.Toasts);
        }

        [Test]
        public void Goal_and_arrival_boxes_follow_the_binary()
        {
            var layout = new MapLayout { rows = 40, cols = 40, tiles = new byte[1600], types = new byte[1600], extra = new byte[1600] };
            // Hộp nhân vật 25 × 48: trái = X − 12,5, đỉnh = Y − 48.
            PlatformBody At(float left, float top) => new PlatformBody(layout, left + PhysicsSpec.Width / 2, top + PhysicsSpec.Height);
            Assert.IsTrue(QuestPath.InGoal(At(480, 840), 480, 840));
            Assert.IsTrue(QuestPath.InGoal(At(480 + 48, 840 + 34), 480, 840), "≤ 48 / ≤ 34 (sqe.a(IIIIII))");
            Assert.IsFalse(QuestPath.InGoal(At(480 + 49, 840), 480, 840));
            Assert.IsFalse(QuestPath.InGoal(At(480, 840 + 35), 480, 840));
            Assert.IsTrue(QuestPath.Arrived(At(480 + 59, 840 + 39), 480, 840), "< 60 / < 40 (sqe.b(IIII))");
            Assert.IsFalse(QuestPath.Arrived(At(480 + 60, 840), 480, 840));
            Assert.IsFalse(QuestPath.Arrived(At(480, 840 + 40), 480, 840));
        }
        [Test]
        public void An_unreachable_npc_ends_with_a_message_and_no_tick_freezes()
        {
            var r = new Rig(M1(), 90, 672);
            // NPC giả giữa trời (không có chỗ đứng nào tới được hộp đích).
            r.Places[0] = new MapPlace { type = MapPlace.Npc, id = HuongLao, name = "Hương Lão Trần Bá", x = 352, y = -1400 };
            r.Driver.Toggle();
            Assert.IsTrue(r.Driver.Path.Active);
            double worst = 0;
            int ticks = 0;
            float x0 = r.Body.X;
            while (r.Driver.Path.Active && ticks < 20000)
            {
                r.Driver.Frame();
                var sw = Stopwatch.StartNew();
                r.Driver.Tick();
                worst = Math.Max(worst, sw.Elapsed.TotalMilliseconds);
                r.Body.Step();
                ticks++;
            }
            TestContext.WriteLine($"không tới được: {ticks} tick, tick nặng nhất {worst:F2} ms");
            Assert.IsFalse(r.Driver.Path.Active, "kết thúc, không treo");
            Assert.AreEqual(new[] { QuestPathSpec.NoRoute }, r.Toasts.ToArray(), "báo không tìm được đường");
            Assert.AreEqual(x0, r.Body.X, 0.01f, "đứng yên trong lúc tìm");
            Assert.Less(worst, QuestPathSpec.SearchBudgetMs * 4 + 20, "mỗi tick chỉ tìm tới ngân sách (cộng một thao tác thử)");
        }
    }
}
