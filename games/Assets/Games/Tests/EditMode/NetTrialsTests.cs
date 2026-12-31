using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using Games.Core.Ai;
using Games.Core.Auth;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Map;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Core.Trials;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Thập Nhị Ải trên server thật (<c>GAME_SERVER_URI</c>, cổng quản trị, <c>[trials] enabled = true</c>): mở từ NPC 111, máy đánh hộ hết
    /// lượt bằng đúng <see cref="BattleFlow"/> và <see cref="AutoAi"/> của client. Kiểm bàn hai bên trùng nhau,
    /// server không từ chối việc nào của máy; thua thì kết thúc rồi nhận quà.
    /// </summary>
    public class NetTrialsTests
    {
        const int Npc = 111, Row = 3, Level = 124;

        /// <summary>Bộ cấp 101 của nam: nón, áo, kiếm, nhẫn, giày, dây chuyền.</summary>
        static readonly int[] Gear = { 93, 192, 303, 390, 695, 715 };

        [Test]
        public void A_whole_run_on_a_real_server()
        {
            string user = NetAutoTests.Prepare(Level, (1, 1167, 672));
            GiveGear(user);
            using (var net = new NetClient(NetKit.LiveUri()))
            {
                var world = new RemoteWorld(net);
                var ch = new RemoteCharacter(net);
                var battle = new RemoteBattleSession(net, () => ch.Info);
                var trials = new RemoteTrials(net, () => DateTime.UtcNow.TimeOfDay.TotalSeconds);
                var auth = new RemoteAuthService(net, "s1");
                var notices = new List<string>();
                world.Noticed += notices.Add;
                AuthResult login = NetKit.Run(net, () => auth.Login(user, NetAutoTests.Pass));
                Assert.IsTrue(login.Ok, login.Error);
                NetKit.Run(net, () => auth.Characters(login.Session));
                NetKit.Until(net, () => world.MapPayload != null && ch.Info != null && ch.Capacity > 0 && ch.Skills != null, "vào game");
                NetAutoTests.LearnAll(net, ch);
                // Chia điểm như người chơi mẫu của mô phỏng server (trials::balance): nửa vào sức mạnh, còn lại nhanh nhẹn và nội lực.
                int points = (int)ch.Info.Potential;
                ch.AddPoints(0, points / 2);
                ch.AddPoints(1, points / 8);
                ch.AddPoints(3, points * 3 / 8);
                foreach (int item in Gear) Assert.IsTrue(ch.Equip(ch.Bag.First(r => r.ItemId == item).Slot));
                NetKit.Until(net, () => ch.Equipment.Count >= Gear.Length, "mặc đồ");

                notices.Clear();
                Assert.IsTrue(world.TalkNpc(Npc));
                Assert.IsTrue(world.ChooseNpc(Npc, Row));
                NetKit.Until(net, () => trials.Info != null || notices.Count > 0, "TrialInfo");
                if (trials.Info == null) Assert.Ignore("Server này chưa mở Thập Nhị Ải: " + string.Join("; ", notices));
                Assert.IsTrue(trials.TakeOpen());
                Assert.IsTrue(trials.Send(TrialMessages.Start()));
                NetKit.Until(net, () => trials.Info.State == TrialState.Ready, "xuất trận");

                BattleStart start = null;
                battle.Offered += s => battle.Challenge(s.Spawn);
                battle.Started += (s, _) => start = s;
                var memory = new AiMemory();
                int fights = 0;
                while (!trials.Info.Done && trials.Info.State != TrialState.Fallen)
                {
                    TrialInfo at = trials.Info;
                    start = null;
                    Assert.IsTrue(trials.Send(Next(at)), at.State.ToString());
                    NetKit.Until(net, () =>
                    {
                        battle.Tick();
                        return start != null || !ReferenceEquals(trials.Info, at);
                    }, "trả lời ở " + at.State);
                    if (start == null) continue;
                    fights++;
                    Fight(net, battle, ch, start, memory, fights, at);
                    NetKit.Until(net, () => !ReferenceEquals(trials.Info, at), "TrialInfo sau trận");
                    Assert.IsTrue(trials.TakeOpen(), "xong trận thì mở lại cửa sổ");
                }
                TestContext.Out.WriteLine($"Xong: {trials.Info.State}, qua {trials.Info.Cleared}/{trials.Info.Gates.Count} ải");
                bool won = trials.Info.State == TrialState.Won;
                Assert.IsTrue(won || trials.Info.State == TrialState.Fallen, trials.Info.State + "; " + string.Join("; ", notices));
                Assert.AreEqual(won ? fights : fights - 1, trials.Info.Cleared);
                Assert.AreEqual(trials.Info.Cleared, trials.Info.Got.Count, "mỗi ải đã qua một món");
                if (!won)
                {
                    int kept = Math.Max(trials.Info.Cleared - 1, Math.Min(trials.Info.Cleared, 1));
                    Assert.IsTrue(trials.Send(TrialMessages.GiveUp()));
                    NetKit.Until(net, () => trials.Info.Done, "kết thúc");
                    Assert.AreEqual(kept, trials.Info.Got.Count, "mất quà của ải vừa qua, trừ ải 1");
                }
                if (!trials.Info.Claimable) return;
                Assert.IsTrue(trials.Send(TrialMessages.Claim()));
                NetKit.Until(net, () => trials.Info.Claimed, "nhận quà");
                foreach (TrialGot g in trials.Info.Got) Assert.IsTrue(ch.Bag.Any(r => r.ItemId == g.Item.ItemId), g.Item.Name);
            }
        }

        /// <summary>Việc kế của người chơi: vào ải, lấy thẻ đầu tiên lấy được, nghỉ quân.</summary>
        static byte[] Next(TrialInfo i) => i.State switch
        {
            TrialState.Ready => TrialMessages.Enter(),
            TrialState.Camp => TrialMessages.Camp(false),
            _ => TrialMessages.Pick(i.Offer.ToList().FindIndex(c => !i.HandFull || i.Holds(c.Id)), -1),
        };

        static void GiveGear(string user)
        {
            HttpClient http = NetSmithTests.Admin();
            string id = Regex.Match(NetSmithTests.Send(http, HttpMethod.Get, "players?q=" + user), "\"id\"\\s*:\\s*(\\d+)").Groups[1].Value;
            foreach (int item in Gear)
                NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{item},\"qty\":1,\"plus\":7,\"quality\":1,\"kick\":true}}");
        }

        static void Fight(NetClient net, RemoteBattleSession battle, RemoteCharacter ch, BattleStart start, AiMemory memory, int fight, TrialInfo info)
        {
            Assert.IsNotNull(start.Trial, "TrialCharge trước BattleStart");
            NetAutoTests.Fill(start, ch);
            start.Items.Clear();
            var stage = new TrialStage(battle, start);
            var ai = new AutoAi { Tree = NetAutoTests.LoadTree() };
            var flow = new BattleFlow(stage, start, ai, new Random(fight), autoPlay: new AutoPlayConfig());
            ai.Meet(start.Player, start.Opponent, memory);
            var crcs = new List<uint?>();
            var rejected = new List<string>();
            var mismatches = new List<string>();
            var events = new Dictionary<TrialEvent, int>();
            int moved = 0, last = 0, checks = 0, mine = 0;
            double hp = start.Player.Hp;
            Action<bool> turn = flow.OnTurn;
            Action<MoveResult> result = r =>
            {
                moved++;
                if (r.Side == 0) mine++;
                if (r.Trial != null && r.Trial.Event != TrialEvent.None) events[r.Trial.Event] = events.TryGetValue(r.Trial.Event, out int n) ? n + 1 : 1;
                flow.OnResult(r);
            };
            Action<string> reject = t =>
            {
                rejected.Add(t);
                flow.Reject();
            };
            Action lost = flow.LoseTurn;
            battle.Turn += turn;
            battle.Moved += result;
            battle.Rejected += reject;
            battle.TurnLost += lost;
            using (net.Router.On(Opcodes.S2C.BattleTurn, f => crcs.Add(BattleMessages.Turn(f.Payload).Crc)))
            using (net.Router.On(Opcodes.S2C.BattleCast, f => crcs.Add(BattleMessages.Cast(f.Payload).Crc)))
            {
                flow.Begin();
                battle.Join();
                flow.SetAuto(true);
                NetKit.Until(net, () =>
                {
                    battle.Tick();
                    flow.Tick();
                    if (flow.AcceptsInput && moved > last && moved == crcs.Count)
                    {
                        last = moved;
                        checks++;
                        uint now = BoardHash.Crc32(flow.Board);
                        if (crcs[moved - 1] is uint server && server != now) mismatches.Add($"kết quả {moved}: server {server:x8}, client {now:x8}");
                    }
                    return flow.State == BattleState.Gone && flow.Ended;
                }, "hết trận", 600);
            }
            battle.Turn -= turn;
            battle.Moved -= result;
            battle.Rejected -= reject;
            battle.TurnLost -= lost;
            TestContext.Out.WriteLine($"Ải {fight} {start.Opponent.Name}: {(flow.Won ? "thắng" : "thua")}, HP {hp} → {start.Player.Hp}/{start.Player.HpMax}, " +
                $"quái {start.Opponent.Hp}/{start.Opponent.HpMax}, {mine} nước; {string.Join(", ", events.Select(e => $"{e.Key} {e.Value}"))}; " +
                $"thẻ {string.Join(" ", info.Hand.Select(c => $"{c.Id}·{c.Level}"))}; kỹ năng {stage.Skills}; so bàn {checks}");
            Assert.IsEmpty(mismatches, "bàn client lệch server");
            Assert.IsEmpty(rejected, "server từ chối việc của máy");
            Assert.Greater(checks, 0);
        }

        /// <summary>Như màn trận: áp máu, nội lực và tuyệt chiêu của từng kết quả vào <see cref="BattleStart"/> cho máy đánh đọc.</summary>
        sealed class TrialStage : RemoteFakeStage
        {
            readonly BattleStart _start;
            public int Skills;

            public TrialStage(RemoteBattleSession battle, BattleStart start) : base(battle) => _start = start;

            public override void ApplyUnits(MoveResult r)
            {
                if (r.Trial != null) _start.Trial = r.Trial;
                foreach (UnitChange u in r.Units)
                {
                    Fighter f = u.Id == _start.Player.Id ? _start.Player : u.Id == _start.Opponent.Id ? _start.Opponent : null;
                    if (f == null) continue;
                    if (u.Hp != UnitChange.Same) f.Hp = u.Hp;
                    if (u.Mana != UnitChange.Same) f.Mana = u.Mana;
                    if (u.Power != UnitChange.Same) f.Power = u.Power;
                }
            }

            public override bool SendSkill(int skill)
            {
                Skills++;
                return base.SendSkill(skill);
            }
        }
    }
}
