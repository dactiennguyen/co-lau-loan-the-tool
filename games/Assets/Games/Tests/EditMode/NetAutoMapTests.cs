using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Games.Core.Ai;
using Games.Core.Auth;
using Games.Core.AutoFarm;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Players;
using Games.Core.Skills;
using NUnit.Framework;
using FarmLoop = Games.Core.AutoFarm.AutoFarmSpec.Loop;

namespace Games.Tests
{
    /// <summary>
    /// Vòng Tự động trên bản đồ với server thật (<c>GAME_SERVER_URI</c> + cổng quản trị), bằng đúng các phần lõi màn bản đồ dùng:
    /// <see cref="AutoFarmController"/> qua <see cref="RemoteAuto"/> (giờ tự động của server), <see cref="AutoSeek"/> tìm đường và bấm phím cho
    /// <see cref="PlatformBody"/> trên lưới bản đồ server gửi (Move gửi như khi chơi, server kiểm từng bước), thách đấu, trận tự chơi
    /// (<see cref="BattleFlow"/> + AutoAi), sau trận nhặt đồ rơi trong tầm (PickUp), rồi tìm con tiếp. Phần nối là bản rút gọn của
    /// <c>WorldScreen.Auto</c> (màn Unity không chạy ngoài Unity): chạm quái thì thách đấu ngay thay cho nhát chém.
    /// docs/app/auto-fight-original.md#mặc-định-của-bản-làm-lại-game-gốc-chưa-đọc-tới
    /// </summary>
    public class NetAutoMapTests
    {
        const int Battles = 3;
        // Hộp quái thử (đơn vị client): cỡ hình quái chỉ ở Unity; server không kiểm hộp chém, chỉ kiểm chỗ đứng.
        const int MobW = 60, MobH = 60;

        static long NowMs(Stopwatch clock) => clock.ElapsedMilliseconds;

        [Test]
        public void Auto_walks_to_the_chosen_mobs_fights_picks_up_and_goes_on()
        {
            // Nhân vật mới xuất hiện ở Làng Thanh Khê, cùng nền với các con Gà Điên (x 480, 608, ...). Cấp 15: học được kỹ năng, và
            // Gà Điên (cấp 1) không thấp hơn quá 20 cấp nên còn rơi đồ (game-server/docs/rules/drops.md).
            string user = NetAutoTests.Prepare(15, null, (0, 5));
            SkillTree tree = NetAutoTests.LoadTree();
            var memory = new AiMemory();
            var settings = new AutoPlayConfig { Potion = true, PotionPct = 50 };
            var io = new FakeAutoTransport { Connected = false };
            var farm = new AutoFarmController(io, settings);
            var clock = Stopwatch.StartNew();
            try
            {
                using (var net = new NetClient(NetKit.LiveUri()))
                {
                    var world = new RemoteWorld(net);
                    var ch = new RemoteCharacter(net);
                    var players = new RemotePlayers(net);
                    var battle = new RemoteBattleSession(net, () => ch.Info);
                    var auto = new RemoteAuto(net);
                    var auth = new RemoteAuthService(net, "s1");
                    var notices = new List<string>();
                    world.Noticed += t => notices.Add(t);
                    int groundAdds = 0, endDrops = 0;
                    net.Router.On(Opcodes.S2C.GroundAdd, f => groundAdds++);
                    net.Router.On(Opcodes.S2C.BattleEnd, f => endDrops += BattleMessages.End(f.Payload).Drops.Count);
                    int corrected = 0;
                    world.PositionCorrected += (_, __) => corrected++;
                    AuthResult login = NetKit.Run(net, () => auth.Login(user, NetAutoTests.Pass));
                    Assert.IsTrue(login.Ok, login.Error);
                    NetKit.Run(net, () => auth.Characters(login.Session));
                    NetKit.Until(net, () => world.MapPayload != null && world.Mobs.Count > 0 && ch.Info != null && ch.Skills != null, "vào game");
                    NetAutoTests.LearnAll(net, ch);

                    MapData map = MapPacket.Read(world.MapPayload);
                    Assert.IsNotNull(map.layout, "server gửi lưới bản đồ");
                    // Như WorldScreen khi nhận gói Map: server gửi chỗ chân (đơn vị server), đổi sang tọa độ gói của client.
                    (map.x, map.y) = MapSpawn.FromServerFeet(map.x, map.y);
                    (float fx, float fy) = MapSpawn.Feet(map.x, map.y);
                    PlatformBody body = PlatformBody.Spawn(map.layout, fx, fy, new ReturnPose().StartState);
                    var keys = new KeyFeed();
                    keys.Down = code =>
                    {
                        body.KeyDown(code);
                        return false;
                    };
                    keys.Up = code => body.KeyUp(code);
                    body.KeyTableCleared = keys.Clear;
                    for (int i = 0; i < 30; i++) body.Step();
                    TestContext.Out.WriteLine($"gói Map ({map.x}, {map.y}) → chân ({fx}, {fy}); lưới {map.layout.cols} × {map.layout.rows} ô " +
                        $"({map.layout.cols * MapSpec.ClientTile} × {map.layout.rows * MapSpec.ClientTile}); sau 30 bước ({body.X}, {body.Y}) {body.State}");

                    // Bắt đầu như cửa sổ Tự động: mở cửa sổ (giờ), chọn Gà Điên, Bắt đầu; chờ server cho chạy (C = 2).
                    io.Connected = true;
                    io.OnSend = auto.Send;
                    auto.Status += st => farm.OnStatus(st, NowMs(clock));
                    io.OnToast = t => notices.Add("toast: " + t);
                    io.Send(AutoMessages.OpenWindow());
                    NetKit.Until(net, () => farm.Clock.Known, "AutoStatus mở cửa sổ");
                    MobInfo kind = world.Mobs.FirstOrDefault(m => m.Name == "Gà Điên");
                    Assert.IsNotNull(kind, "có Gà Điên trên bản đồ");
                    var run = new AutoSettings { Mobs = new List<int> { (int)kind.MobId } };
                    Assert.AreEqual(AutoFarmError.None, farm.StartPressed(run, ch.Info.Character.Level, map.id, players.Zone, NowMs(clock)));
                    farm.Begin(run, map.id, players.Zone);
                    NetKit.Until(net, () => farm.Phase == AutoFarmPhase.Seeking || !farm.Active, "server cho chạy tự động");
                    Assert.AreEqual(AutoFarmPhase.Seeking, farm.Phase, string.Join("; ", notices));
                    long startLeft = farm.Clock.Left(NowMs(clock));

                    var seek = new AutoSeek();
                    long target = -1;
                    int won = 0, fought = 0, walkTicks = 0, picked = 0, dropped = 0;
                    var mine = new HashSet<ulong>();
                    var seen = new Dictionary<ulong, (long at, uint protectMs)>();
                    var asked = new HashSet<ulong>();
                    HashSet<ulong> before = null;
                    BattleFlow flow = null;
                    BattleStart start = null;
                    NetAutoTests.Stage stage = null;
                    var rejected = new List<string>();
                    battle.Started += (s, _) => start = s;
                    battle.Rejected += t =>
                    {
                        rejected.Add(t);
                        flow?.Reject();
                    };
                    battle.Turn += mineTurn => flow?.OnTurn(mineTurn);
                    battle.Moved += r => flow?.OnResult(r);
                    battle.TurnLost += () => flow?.LoseTurn();
                    long afterAt = -1;
                    double next = 0;
                    var log = new List<string>();
                    AutoFarmPhase? lastPhase = null;
                    long lastReport = 0;

                    void Dump()
                    {
                        foreach (string line in log) TestContext.Out.WriteLine("  " + line);
                        foreach (string n in notices) TestContext.Out.WriteLine("  thông báo: " + n);
                    }
                    try
                    {
                    NetKit.Until(net, () =>
                    {
                        long now = NowMs(clock);
                        battle.Tick();
                        // Nhịp logic của game: một bước mỗi PhysicsSpec.Tick giây.
                        if (clock.Elapsed.TotalSeconds < next) return false;
                        next = clock.Elapsed.TotalSeconds + PhysicsSpec.Tick;
                        if (!farm.Active) return true;
                        if (farm.Phase != lastPhase || now - lastReport > 5000)
                        {
                            lastPhase = farm.Phase;
                            lastReport = now;
                            MobInfo near = world.Mobs.Where(m => m.MobId == kind.MobId)
                                .OrderBy(m => Math.Abs(m.X * MapSpec.ClientPerServer - body.X)).FirstOrDefault();
                            log.Add($"{now / 1000.0:F1}s C={farm.Phase} thân ({body.X:F0},{body.Y:F0}) {body.State}; " +
                                $"Gà gần nhất {near?.Spawn} ({near?.X * MapSpec.ClientPerServer:F0},{near?.Y * MapSpec.ClientPerServer:F0}) trạng thái {near?.State}; " +
                                $"kéo về {corrected}; đất {players.Ground.Count}");
                        }
                        farm.CheckPlace(map.id, players.Zone, now);
                        switch (farm.Phase)
                        {
                            case AutoFarmPhase.Seeking:
                            {
                                MobInfo mob = world.Mobs
                                    .Where(m => m.MobId == kind.MobId && m.State == MobState.Ready && !farm.Skipped(m.Spawn, now))
                                    .OrderBy(m => Math.Abs(m.X * MapSpec.ClientPerServer - body.X) + Math.Abs(m.Y * MapSpec.ClientPerServer - body.Y))
                                    .FirstOrDefault();
                                if (mob == null)
                                {
                                    keys.Stick(0);
                                    break;
                                }
                                int col = (int)Math.Floor(mob.X * MapSpec.ClientPerServer / MapSpec.ClientTile);
                                int row = (int)Math.Floor(mob.Y * MapSpec.ClientPerServer / MapSpec.ClientTile) - 1;
                                MobWalker w = MobWalker.AtTile(col, row, MobW, MobH, 0, MobSpec.Walker.DirLeft);
                                switch (seek.Tick(body, keys, w, mob.Spawn, out int mask))
                                {
                                    case AutoSeek.Outcome.Walking:
                                        keys.Stick(mask);
                                        walkTicks++;
                                        break;
                                    case AutoSeek.Outcome.InRange:
                                        keys.Stick(0);
                                        world.FlushMove(body.X, body.Y, (int)body.State, body.FacingRight, now);
                                        before = new HashSet<ulong>(players.Ground.Keys);
                                        start = null;
                                        rejected.Clear();
                                        if (battle.Challenge(mob.Spawn))
                                        {
                                            target = mob.Spawn;
                                            farm.Phase = AutoFarmPhase.Challenging;
                                        }
                                        break;
                                    default:
                                        keys.Stick(0);
                                        farm.Skip(mob.Spawn, now + FarmLoop.UnreachableMs);
                                        log.Add($"không tới được con {mob.Spawn}");
                                        break;
                                }
                                break;
                            }
                            case AutoFarmPhase.Challenging:
                                if (start != null && farm.EnteredBattle())
                                {
                                    fought++;
                                    NetAutoTests.Fill(start, ch);
                                    stage = new NetAutoTests.Stage(battle, start);
                                    var ai = new AutoAi();
                                    flow = new BattleFlow(stage, start, ai, new Random(fought), autoPlay: settings);
                                    ai.Tree = tree;
                                    ai.Meet(start.Player, start.Opponent, memory);
                                    flow.Begin();
                                    battle.Join();
                                    flow.SetAuto(true);
                                }
                                else if (start == null && rejected.Count > 0)
                                {
                                    log.Add("thách đấu bị từ chối: " + string.Join("; ", rejected));
                                    farm.ChallengeFailed(target, now);
                                    seek.Reset();
                                }
                                break;
                            case AutoFarmPhase.Battle:
                                flow.Tick();
                                if (flow.State == BattleState.Gone && flow.Ended)
                                {
                                    bool battleWon = flow.Won;
                                    if (battleWon) won++;
                                    log.Add($"trận {fought}: {(flow.Won ? "thắng" : "thua")}, " +
                                        string.Join(" ", stage.Sent.GroupBy(x => x.Split(' ')[0]).Select(g => $"{g.Key} {g.Count()}")));
                                    flow = null;
                                    farm.LeftBattle(!battleWon, now);
                                    afterAt = now;
                                }
                                break;
                            case AutoFarmPhase.AfterBattle:
                                // Như WorldScreen.AfterBattle: chờ hộp kết quả, nhặt từng món trong tầm (món của trận mình), rồi tìm tiếp.
                                if (now - afterAt < FarmLoop.ResultCloseMs) break;
                                // Như WorldPickup: hòm (ServerGround.Record, đã rơi xuống đất: đáy ở y) trong ±PickRange quanh chân,
                                // ServerGround.MayAutoPick cho món còn giữ riêng.
                                foreach (KeyValuePair<ulong, GroundItemInfo> e in players.Ground)
                                {
                                    if (!seen.ContainsKey(e.Key)) seen[e.Key] = (now, e.Value.ProtectMs);
                                    if ((before == null || !before.Contains(e.Key)) && mine.Add(e.Key)) dropped++;
                                }
                                ulong? pick = players.Ground
                                    .Where(e =>
                                    {
                                        GroundDropRecord r = ServerGround.Record(e.Key, e.Value);
                                        return !asked.Contains(e.Key) && Math.Abs(r.X - body.X) <= FarmLoop.PickRangeX
                                            && Math.Abs(r.Y - DropSpec.Height - body.Y) <= FarmLoop.PickRangeY
                                            && ServerGround.MayAutoPick(seen[e.Key].protectMs, seen[e.Key].at, now, ServerGround.DroppedBy(e.Value.Owner, ch.SelfId));
                                    })
                                    .Select(e => (ulong?)e.Key).FirstOrDefault();
                                if (pick is ulong id)
                                {
                                    asked.Add(id);
                                    players.PickUp(id);
                                    break;
                                }
                                if (asked.Any(id2 => players.Ground.ContainsKey(id2))) break; // chờ GroundRemove
                                picked = asked.Count(id2 => mine.Contains(id2));
                                seek.Reset();
                                farm.Phase = AutoFarmPhase.Seeking;
                                break;
                        }
                        if (farm.Phase == AutoFarmPhase.Seeking || farm.Phase == AutoFarmPhase.Challenging)
                        {
                            body.Step();
                            world.ReportMove(body.X, body.Y, (int)body.State, body.FacingRight, now);
                        }
                        // Đủ trận thắng và đã qua bước sau trận (nhặt xong, về tìm quái).
                        return (won >= Battles && farm.Phase == AutoFarmPhase.Seeking) || fought >= Battles + 2;
                    // Mỗi lượt đổi ô mất khoảng 6 giây trên CI 2 nhân; số lượt một trận tuỳ bàn cờ (đã gặp 22 lượt một trận),
                    // nên 240 giây hỏng khi gặp bàn xấu.
                    }, "vòng tự động", 600);
                    }
                    catch (Exception)
                    {
                        Dump();
                        throw;
                    }

                    long now2 = NowMs(clock);
                    TestContext.Out.WriteLine($"{fought} trận, thắng {won}; đi {walkTicks} tick; BattleEnd báo {endDrops} món, GroundAdd {groundAdds} gói; rơi {dropped} món, nhặt {picked}; bị kéo về {corrected} lần; " +
                        $"giờ tự động {startLeft / 1000} s → {farm.Clock.Left(now2) / 1000} s");
                    Dump();
                    Assert.IsTrue(farm.Active, "tự động vẫn chạy");
                    Assert.GreaterOrEqual(won, Battles, "đánh liền các con Gà Điên");
                    Assert.AreEqual(0, corrected, "server không kéo nhân vật về: bước đi hợp lệ");
                    Assert.Greater(walkTicks, 0, "tự đi tới quái");
                    Assert.AreEqual(endDrops, dropped, "mọi món BattleEnd báo đều hiện trên đất (GroundAdd)");
                    Assert.AreEqual(dropped, picked, "nhặt hết đồ trận mình rơi");
                    Assert.IsFalse(notices.Any(n => n.Contains("người khác") || n.Contains("Không thể")), "không bị từ chối khi nhặt");
                    // Tự động không giới hạn giờ (AutoFarmSpec.UnlimitedLeftMs) thì server không trừ giờ; có giới hạn thì phải trừ.
                    if (farm.Clock.Unlimited) Assert.AreEqual(long.MaxValue, farm.Clock.Left(now2), "không giới hạn giờ tự động");
                    else Assert.Less(farm.Clock.Left(now2), startLeft, "server trừ giờ tự động");

                    // Dừng: server chốt giờ, trả đang chạy 0.
                    farm.UserStop(now2);
                    NetKit.Until(net, () => !farm.Clock.Running, "AutoStatus dừng");
                    Assert.IsFalse(farm.Active);
                }
            }
            finally
            {
                farm.Reset(0);
            }
        }
    }
}
