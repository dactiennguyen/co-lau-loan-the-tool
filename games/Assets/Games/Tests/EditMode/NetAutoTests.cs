using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using Games.Core.Ai;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Core.Skills;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;
using L = Games.Core.Specs.AutoAiSpec.Levels;

namespace Games.Tests
{
    /// <summary>
    /// Tự đánh (AutoAi, best_action) trên server thật (<c>GAME_SERVER_URI</c> + cổng quản trị): nhân vật cấp 30 đã học kỹ năng, túi có
    /// Hoàn Linh Dược và Kim Đan Dược, ô bình máu và bình mana bật. <see cref="BattleFlow"/> tự chơi từ đầu tới hết trận như trong game:
    /// mỗi lượt của mình bàn client phải đúng CRC server gửi, server không từ chối hành động nào (kỹ năng, bình, nước đổi chỗ), trận
    /// không treo. docs/app/auto-fight-levels.md#chọn-hành-động
    /// </summary>
    public class NetAutoTests
    {
        internal const string Pass = "matkhau-12345";

        /// <summary>Sân khấu giả, nhưng áp kết quả vào hai bên và trừ bình như <c>BattleController.ApplyUnits</c> / <c>SpendItem</c>:
        /// tự đánh đọc máu, nội lực, sức mạnh, bình từ <see cref="BattleStart"/>.</summary>
        internal sealed class Stage : IBattleStage
        {
            readonly RemoteBattle _battle;
            readonly BattleStart _start;
            public readonly List<string> Sent = new List<string>();

            public Stage(RemoteBattle battle, BattleStart start)
            {
                _battle = battle;
                _start = start;
            }

            public void FillBoard(Board board) { }
            public void ClearBoard(Board board) { }
            public void SwapPieces(Move move) { }
            public void SwapBack(Move move) { }
            public void ClearWave(Wave wave, int index, int side) { }
            public void DropWave(Wave wave) { }
            public void ShowTurn(int side, bool changed) { }
            public void ShowCount(int side, int count) { }
            public void ClockStarted(int startTick, int turnMs) { }
            public void ClockStopped() { }
            public void ShowHint(Move move) { }
            public void HideHint() { }
            public void ApplyUnits(MoveResult r)
            {
                if (r.Item >= 0 && _start.Items.Find(x => x.Slot == r.Item) is BattleItem it && --it.Quantity <= 0) _start.Items.Remove(it);
                foreach (UnitChange u in r.Units)
                {
                    Fighter f = u.Id == _start.Player.Id ? _start.Player : u.Id == _start.Opponent.Id ? _start.Opponent : null;
                    if (f == null) continue;
                    if (u.Hp != UnitChange.Same) f.Hp = u.Hp;
                    if (u.Mana != UnitChange.Same) f.Mana = u.Mana;
                    if (u.Power != UnitChange.Same) f.Power = u.Power;
                }
            }
            public bool FightersSettled => true;
            public void TakeEnd(bool won) { }
            public void ShowEnd(bool won) { }
            public void ShowNoMoves() { }
            public void Leave() { }
            public void MobGlide(Move move) { }
            public void MobCursor(Move move) { }
            public void Waiting(bool on) { }
            public void Sound(string key) { }

            public void SendSwap(Move move)
            {
                Sent.Add("swap");
                _battle.Swap(move);
            }

            public void SendSkill(int skill)
            {
                Sent.Add("skill " + skill);
                _battle.UseSkill(skill);
            }

            public void SendItem(int slot)
            {
                Sent.Add("item " + slot);
                _battle.UseItem(slot);
            }

            public int CastSkill(MoveResult result) => 0;
            public void RequestMobMove() => _battle.RequestMobMove();
        }

        internal static SkillTree LoadTree()
        {
            string rel = Path.Combine("games", "Assets", "Games", "Resources", "SkillTree.txt");
            foreach (string start in new[] { TestContext.CurrentContext.TestDirectory, Environment.CurrentDirectory })
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    string path = Path.Combine(dir.FullName, rel);
                    if (File.Exists(path)) return SkillTree.Parse(File.ReadAllText(path));
                    string unity = Path.Combine(dir.FullName, "Assets", "Games", "Resources", "SkillTree.txt");
                    if (File.Exists(unity)) return SkillTree.Parse(File.ReadAllText(unity));
                }
            Assert.Fail("Không thấy Resources/SkillTree.txt");
            return null;
        }

        /// <summary>Đăng ký, tạo nhân vật, rồi qua cổng quản trị: lên cấp (có điểm kỹ năng) và bỏ bình vào túi.</summary>
        internal static string Prepare(int level, (int map, int x, int y)? at, params (int item, int qty)[] items)
        {
            NetKit.LiveUri();
            HttpClient http = NetSmithTests.Admin();
            string user = NetKit.NewUser();
            using (var net = new NetClient(NetKit.LiveUri()))
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult reg = NetKit.Run(net, () => auth.Register(new RegisterForm
                {
                    Username = user, Password = Pass, Confirm = Pass, FullName = "Nguyễn Văn An", BirthDate = new DateTime(2000, 1, 31),
                    Email = user + "@gmail.com",
                }));
                Assert.IsTrue(reg.Ok, reg.Error);
                var c = new CharacterRecord
                {
                    name = "Tự " + user.Substring(1, 6).ToUpperInvariant(), serverId = "s1",
                    appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
                };
                Assert.IsNull(NetKit.Run(net, () => auth.CreateCharacter(reg.Session, c)));
            }
            Match m = Regex.Match(NetSmithTests.Send(http, HttpMethod.Get, "players?q=" + user), "\"id\"\\s*:\\s*(\\d+)");
            Assert.IsTrue(m.Success, "không thấy nhân vật vừa tạo");
            string id = m.Groups[1].Value;
            string place = at is (int map, int x, int y) p ? $",\"map\":{p.map},\"x\":{p.x},\"y\":{p.y}" : "";
            NetSmithTests.Send(http, new HttpMethod("PATCH"), $"players/{id}", $"{{\"level\":{level}{place},\"kick\":true}}");
            foreach ((int item, int qty) in items)
                NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{item},\"qty\":{qty},\"kick\":true}}");
            return user;
        }

        /// <summary>Học kỹ năng bằng hết điểm: mỗi vòng thử lên một cấp mọi kỹ năng chưa tối đa (server từ chối cái chưa học được).</summary>
        internal static void LearnAll(NetClient net, RemoteCharacter ch)
        {
            for (int round = 0; round < 12; round++)
            {
                int before = ch.Skills.Sum(s => s.Level);
                foreach (SkillRow s in ch.Skills.ToList())
                    if (s.Level < s.MaxLevel) ch.LearnSkill((int)s.Id);
                DateTime until = DateTime.UtcNow.AddMilliseconds(600);
                while (DateTime.UtcNow < until)
                {
                    net.Pump();
                    System.Threading.Thread.Sleep(5);
                }
                if (ch.Skills.Sum(s => s.Level) == before) break;
            }
        }

        internal static void Fill(BattleStart start, RemoteCharacter ch)
        {
            var ids = new List<int>();
            var levels = new List<int>();
            foreach (SkillRow s in ch.Skills)
                if (s.Level > 0 && s.Usable)
                {
                    ids.Add((int)s.Id);
                    levels.Add(s.Level);
                }
            start.Player.Name = ch.Info?.Character?.Name ?? "";
            start.Player.Skills = ids.ToArray();
            start.Player.SkillLevels = levels.ToArray();
            // Như RemoteBattleSource.OnStarted: bình máu, bình nội lực của túi (mã client: Kim Đan Dược 10001 → 1).
            foreach (ItemRow it in ch.Bag)
            {
                bool hp = Array.IndexOf(RemoteBattleSpec.HpPotions, it.ItemId) >= 0, mp = Array.IndexOf(RemoteBattleSpec.MpPotions, it.ItemId) >= 0;
                if (!hp && !mp) continue;
                int client = it.ItemId >= 10001 && it.ItemId <= 10004 ? (int)(it.ItemId - 10000) : (int)it.ItemId;
                start.Items.Add(new BattleItem { Slot = it.Slot, ItemId = client, Quantity = it.Quantity, Potion = hp });
            }
        }

        // Kẻ Quấy Phá (cấp 20, 526 HP) ở bản đồ 2, spawn 61 (2112, 576): nhân vật cấp 30 đứng cách hai ô. Hai trận liền mỗi mức:
        // cờ một bình máu mỗi trận, bình đã uống, buff phải về đầu ở trận sau.
        const int Battles = 2;

        [TestCase(L.Normal)]
        [TestCase(L.Smart)]
        public void Auto_play_fights_server_battles_with_skills_and_potions(int level)
        {
            string user = Prepare(30, (2, 2048, 576), (0, 5), (10001, 5));
            SkillTree aiTree = AutoAi.Tree;
            AutoPlayConfig settings = AutoPlay.Settings;
            AutoAi.Tree = LoadTree();
            AutoAi.Forget();
            AutoPlay.Settings = new AutoPlayConfig { Level = level, Potion = true, PotionPct = 60, MpPotion = true, MpPotionPct = 60 };
            try
            {
                using (var net = new NetClient(NetKit.LiveUri()))
                {
                    var world = new RemoteWorld(net);
                    var ch = new RemoteCharacter(net);
                    var battle = new RemoteBattle(net, () => ch.Info);
                    var auth = new RemoteAuthService(net, "s1");
                    // CRC của bàn server theo từng kết quả (Moved): BattleItem không mang CRC.
                    var crcs = new List<uint?>();
                    BattleEndInfo end = null;
                    net.Router.On(Opcodes.S2C.BattleTurn, f => crcs.Add(BattleMessages.Turn(f.Payload).Crc));
                    net.Router.On(Opcodes.S2C.BattleCast, f => crcs.Add(BattleMessages.Cast(f.Payload).Crc));
                    net.Router.On(Opcodes.S2C.BattleItem, f => crcs.Add(null));
                    net.Router.On(Opcodes.S2C.BattleEnd, f => end = BattleMessages.End(f.Payload));
                    AuthResult login = NetKit.Run(net, () => auth.Login(user, Pass));
                    Assert.IsTrue(login.Ok, login.Error);
                    NetKit.Run(net, () => auth.Characters(login.Session));
                    NetKit.Until(net, () => world.MapPayload != null && world.Mobs.Count > 0 && ch.Info != null && ch.Capacity > 0 && ch.Skills != null,
                        "vào game");
                    LearnAll(net, ch);
                    Assert.Greater(ch.Skills.Count(s => s.Level > 0), 0, "học được kỹ năng");
                    var all = new List<string>();
                    for (int n = 0; n < Battles; n++)
                    {
                        crcs.Clear();
                        end = null;
                        MobInfo mob = NetBattleTests.WalkToNearestMob(net, world);
                        BattleStart start = null;
                        var rejected = new List<string>();
                        Action<BattleStart, BattleStartInfo> started = (s, _) => start = s;
                        Action<string> refused = t => rejected.Add(t);
                        battle.Started += started;
                        battle.Rejected += refused;
                        Assert.IsTrue(battle.Challenge(mob.Spawn));
                        NetKit.Until(net, () =>
                        {
                            battle.Tick();
                            return start != null || rejected.Count > 0;
                        }, "BattleStart");
                        Assert.IsNotNull(start, "server từ chối: " + string.Join("; ", rejected));
                        Fill(start, ch);
                        TestContext.Out.WriteLine($"{L.Names[level]}, trận {n + 1}: {start.Opponent.Name} cấp {start.Opponent.Level}, HP {start.Player.Hp}/{start.Opponent.Hp}; " +
                            $"kỹ năng {string.Join(", ", start.Player.Skills.Select((k, i) => $"{k} cấp {start.Player.SkillLevels[i]}"))}; " +
                            $"bình {string.Join(", ", start.Items.Select(i => $"ô {i.Slot} mã {i.ItemId} × {i.Quantity}"))}");

                        var stage = new Stage(battle, start);
                        var flow = new BattleFlow(stage, start, new Random(3 + n));
                        flow.Ai.Meet(start.Player, start.Opponent);
                        int moved = 0, checks = 0, lastChecked = 0;
                        var mismatches = new List<string>();
                        Action<bool> turn = flow.OnTurn;
                        Action<MoveResult> result = r =>
                        {
                            moved++;
                            flow.OnResult(r);
                        };
                        Action<string> reject = _ => flow.Reject();
                        Action lost = flow.LoseTurn;
                        battle.Turn += turn;
                        battle.Moved += result;
                        battle.Rejected += reject;
                        battle.TurnLost += lost;
                        flow.Begin();
                        battle.Join();
                        flow.SetAuto(true);
                        NetKit.Until(net, () =>
                        {
                            battle.Tick();
                            flow.Tick();
                            if (flow.AcceptsInput && moved > lastChecked && moved <= crcs.Count)
                            {
                                lastChecked = moved;
                                if (crcs[moved - 1] is uint server)
                                {
                                    uint mine = BoardHash.Crc32(flow.Board);
                                    if (server != mine) mismatches.Add($"kết quả {moved}: server {server:x8}, client {mine:x8}");
                                    checks++;
                                }
                            }
                            return flow.State == BattleFlow.Gone && flow.Ended;
                        }, "hết trận", 300);
                        battle.Started -= started;
                        battle.Rejected -= refused;
                        battle.Turn -= turn;
                        battle.Moved -= result;
                        battle.Rejected -= reject;
                        battle.TurnLost -= lost;

                        string acts = string.Join(", ", stage.Sent.GroupBy(x => x.Split(' ')[0]).Select(g => $"{g.Key} {g.Count()}"));
                        TestContext.Out.WriteLine($"  {(flow.Won ? "Thắng" : "Thua")}; hành động: {acts} ({string.Join(" ", stage.Sent.Where(x => x != "swap"))}); " +
                            $"{moved} kết quả, {checks} lần so CRC; từ chối: {(rejected.Count == 0 ? "không" : string.Join("; ", rejected))}");
                        all.AddRange(stage.Sent);
                        Assert.IsNotNull(end, "BattleEnd");
                        Assert.IsEmpty(mismatches, "bàn client lệch server");
                        Assert.IsEmpty(rejected, "server từ chối hành động của tự đánh");
                        Assert.Greater(checks, 0);
                        Assert.IsTrue(net.Connected);
                        // Thua thì về làng, máu thấp: thôi trận sau.
                        if (!flow.Won) break;
                        NetKit.Until(net, () => ch.Info != null, "CharacterInfo sau trận");
                    }
                    Assert.IsTrue(all.Any(x => x.StartsWith("skill")), "tự đánh có dùng kỹ năng: " + string.Join(" ", all));
                }
            }
            finally
            {
                AutoAi.Tree = aiTree;
                AutoPlay.Settings = settings;
                AutoAi.Forget();
            }
        }
    }
}
