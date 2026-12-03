using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Games.Core.Ai;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Chơi thử từ đầu trên server thật (<c>GAME_SERVER_URI</c>): đăng ký, tạo nhân vật, vào game rồi làm các nhiệm vụ chính đầu tiên như
    /// người chơi — đi bằng đúng vật lý client (<see cref="PlatformBody"/>, tìm đường đi/nhảy/leo thang), qua cổng sang bản đồ khác, nói
    /// chuyện NPC, tỷ thí với NPC, mở bảng, cộng điểm, học kỹ năng, đánh quái và boss bằng <see cref="BattleFlow"/> của client tới khi đủ
    /// cấp. Bước nói chuyện, diệt quái, gây sát thương boss, tới bản đồ đọc đích từ gói QuestGoals (loại, mã NPC/quái/bản đồ). Bản đồ của NPC,
    /// quái và đồ thị cổng (client chưa có gói đồ thị bản đồ, docs/app/quest-pathfind.md) đọc từ game-server/data/world.toml
    /// (<c>GAME_DATA</c> hay tìm ngược lên từ thư mục chạy). <c>JOURNEY_QUESTS</c> = nhiệm vụ cuối (mặc định 5).
    /// </summary>
    public class NetJourneyTests
    {
        [Test]
        public void New_character_plays_the_first_quests()
        {
            ServerUri uri = NetKit.LiveUri();
            int last = int.TryParse(Environment.GetEnvironmentVariable("JOURNEY_QUESTS"), out int q) ? q : 5;
            using (var net = new NetClient(uri))
            {
                var j = new Journey(net, WorldHints.Load());
                j.Run(last);
            }
        }
    }

    sealed class Journey
    {
        readonly NetClient _net;
        readonly RemoteWorld _world;
        readonly RemoteCharacter _char;
        readonly RemoteBattle _battle;
        readonly RemoteAuthService _auth;
        readonly RemoteShop _shop;
        readonly Walker _walk;
        readonly WorldHints _hints;
        readonly Stopwatch _clock = Stopwatch.StartNew();
        readonly List<string> _notices = new List<string>();
        readonly List<string> _issues = new List<string>();
        readonly HashSet<uint> _done = new HashSet<uint>();
        readonly Dictionary<string, int> _stepLosses = new Dictionary<string, int>();
        readonly List<string> _timeline = new List<string>();
        BattleStartInfo _offer;
        bool _statDone, _skillDone;
        int _wins, _losses, _fights, _maps;
        // Biên cấp quái khi đánh lấy EXP: thua thì hạ, thắng thì nâng lại (tối đa cấp mình + 1).
        int _slack = 1;

        public Journey(NetClient net, WorldHints hints)
        {
            _net = net;
            _hints = hints;
            _world = new RemoteWorld(net);
            _char = new RemoteCharacter(net);
            _battle = new RemoteBattle(net, () => _char.Info);
            _auth = new RemoteAuthService(net, "s1");
            _shop = new RemoteShop(net);
            _walk = new Walker(net, _world);
            _world.Noticed += t =>
            {
                _notices.Add(t);
                Log("Notice: " + t);
            };
            _world.QuestCompleted += (id, name, rewards) =>
            {
                _done.Add(id);
                Log($"XONG nhiệm vụ {id} {name}: {string.Join(", ", rewards)}");
                _timeline.Add($"{id} lúc {Clock} cấp {Level} ({_fights} trận)");
            };
            _world.NpcSaid += (npc, name, text, rows) => Log($"NPC {name}: {text.Replace("\n", " / ")} [{string.Join(" | ", rows.Select(r => r.Label))}]");
            _world.MapEntered += p =>
            {
                MapData m = MapPacket.Read(p);
                _maps++;
                Log($"Vào bản đồ {m.id} {m.name} ở ({m.x}, {m.y})");
                _walk.Enter(m, Level);
                _badSpawns.Clear();
            };
            _world.PositionCorrected += (x, y) => Log($"Server kéo về ({x}, {y}); client ở ({S(_walk.Body?.X ?? 0)}, {S(_walk.Body?.Y ?? 0)}) trạng thái {_walk.Body?.State}");
            // Quái chết trong gói Mobs: nhớ lúc thấy chết (server chỉ gửi lại Mobs sau trận của chính mình, vào bản đồ, đổi khu).
            _world.MobsChanged += mobs =>
            {
                foreach (MobInfo m in mobs)
                {
                    if (m.State != MobInfo.Dead) _deadSince.Remove(m.Spawn);
                    else if (!_deadSince.ContainsKey(m.Spawn)) _deadSince[m.Spawn] = _clock.Elapsed.TotalSeconds;
                }
            };
            // Tỷ thí NPC: server tự mở trận sau TalkNpc (spawn 0). Không nghe Offered thì RemoteBattle tự bỏ chạy.
            _battle.Offered += s =>
            {
                _offer = s;
                Log($"Server mở trận tỷ thí với {s.Name} lv{s.Level} (spawn {s.Spawn})");
            };
        }

        int Level => _char.Info?.Character.Level ?? 1;
        int MapId => _walk.Map?.id ?? 0;
        static int S(float client) => RemoteWorld.ToServer(client);

        // JOURNEY_LOG: ghi thêm từng dòng ra tệp (dotnet test chỉ in TestContext.Out khi test xong; chạy dài thì theo dõi tệp này).
        static readonly string LogFile = Environment.GetEnvironmentVariable("JOURNEY_LOG");

        string Clock => $"{(int)_clock.Elapsed.TotalMinutes:00}:{_clock.Elapsed.Seconds:00}";

        void Log(string s)
        {
            string line = $"[{Clock}] {s}";
            TestContext.Out.WriteLine(line);
            if (!string.IsNullOrEmpty(LogFile)) File.AppendAllText(LogFile, line + Environment.NewLine);
        }

        void Issue(string s)
        {
            _issues.Add(s);
            Log("VẤN ĐỀ: " + s);
        }

        void Until(Func<bool> done, string what, int seconds = 10) => NetKit.Until(_net, () =>
        {
            _walk.Idle();
            return done();
        }, what, seconds);

        bool TryUntil(Func<bool> done, int seconds)
        {
            DateTime until = DateTime.UtcNow.AddSeconds(seconds);
            bool ok = false;
            NetKit.Until(_net, () =>
            {
                _walk.Idle();
                ok = done();
                return ok || DateTime.UtcNow > until;
            }, "chờ", seconds + 5);
            return ok;
        }

        public void Run(int lastQuest)
        {
            Log($"Dữ liệu bản đồ: {_hints.Source} ({_hints.Portals.Count} cổng, {_hints.NpcMap.Count} NPC, {_hints.MobMaps.Count} loại quái có chỗ đứng)");
            var rec = NetKit.NewCharacterInGame(_net, _auth);
            Log($"Tạo nhân vật {rec.name}, cấp {rec.level}");
            Until(() => _world.MapPayload != null && _char.Info != null && _world.Quests.Count > 0, "Map, CharacterInfo, Quests");
            if (_walk.Body == null) _walk.Enter(MapPacket.Read(_world.MapPayload), Level);
            LogInfo();
            LogQuests();

            int stuck = 0;
            string lastKey = "";
            while (true)
            {
                QuestInfo quest = _world.Quests.Where(x => x.Id <= 62).OrderBy(x => x.Id).FirstOrDefault();
                if (quest == null || quest.Id > lastQuest) break;
                string key = $"{quest.Id}/{quest.Step}/{quest.Progress}/{Level}";
                stuck = key == lastKey ? stuck + 1 : 0;
                lastKey = key;
                if (stuck > 25)
                {
                    Issue($"Kẹt ở nhiệm vụ {quest.Id} bước {quest.Step}");
                    break;
                }
                EquipAll();
                SpendPoints(); // điểm của lần lên cấp nhờ thưởng nhiệm vụ
                Maintain();
                if (!DoStep(quest)) break;
            }
            Log($"KẾT THÚC: cấp {Level}, EXP {_char.Info.Exp}/{_char.Info.ExpNext}, {_fights} trận ({_wins} thắng, {_losses} thua), nhiệm vụ xong: {string.Join(", ", _done.OrderBy(x => x))}");
            Log("Mốc: " + string.Join(" | ", _timeline));
            LogInfo();
            LogQuests();
            LogSkills();
            Log("Túi: " + string.Join(", ", _char.Bag.Select(b => $"{b.Name}×{b.Quantity}")));
            Log("Đang mặc: " + string.Join(", ", _char.Equipment.Select(b => b.Name)));
            Log($"Server kéo về {_walk.Corrections} lần; sửa đồ {_repairs} lần, mua {_hammersBought} búa, uống {_potionsUsed} bình");
            foreach (string s in _issues) TestContext.Out.WriteLine("VẤN ĐỀ: " + s);
            Assert.IsTrue(_done.Contains((uint)lastQuest), $"chưa xong nhiệm vụ {lastQuest}; vấn đề: {string.Join("; ", _issues)}");
            Assert.AreEqual(0, _walk.Corrections, "server kéo nhân vật về (xem các gói đã gửi ở log)");
        }

        void LogInfo()
        {
            CharacterInfo i = _char.Info;
            Log($"Nhân vật: cấp {i.Character.Level}, EXP {i.Exp}/{i.ExpNext}, HP {i.Hp}/{i.MaxHp}, Xu {i.Xu}, Xu khóa {i.XuLock}, tiềm năng {i.Potential}, điểm kỹ năng {i.SkillPoints}, " +
                $"chỉ số [{string.Join(",", i.Attributes)}], công {i.Attack} thủ {i.Defense}, bản đồ {i.Map} ({i.X}, {i.Y})");
        }

        void LogQuests()
        {
            foreach (QuestInfo x in _world.Quests)
                Log($"Nhiệm vụ {x.Id} {x.Name}: bước {x.Step}/{x.Steps.Count} tiến độ {x.Progress} — " +
                    string.Join(" › ", x.Steps.Select((s, k) => (k == x.Step ? "[" : "") + s.Text + (s.Need > 1 ? $" ({s.Need})" : "") + $" <{s.Kind}:{Goal(s)}>" + (k == x.Step ? "]" : ""))));
        }

        static string Goal(QuestStepInfo s) => s.Target == QuestStepInfo.NoPlace ? "-" : s.Target.ToString(CultureInfo.InvariantCulture);

        void LogSkills()
        {
            if (_char.Skills == null) return;
            Log($"Cây kỹ năng (điểm còn {_char.Info.SkillPoints}, cấp {Level}): " + string.Join("; ", _char.Skills.Select(s =>
                $"{s.Id} {s.Name} {s.Level}/{s.MaxLevel} cần cấp {s.NextLevel} {s.NextPoints}đ" + (s.Requires != 0 ? $" sau {s.Requires}" : ""))));
        }

        bool QuestMoved(QuestInfo before) => _done.Contains(before.Id) || !_world.Quests.Any(x => x.Id == before.Id && x.Step == before.Step && x.Progress == before.Progress);

        bool DoStep(QuestInfo quest)
        {
            if (quest.Step >= quest.Steps.Count)
            {
                Issue($"Nhiệm vụ {quest.Id} chờ nhận thưởng (túi đầy?)");
                return false;
            }
            QuestStepInfo step = quest.Steps[quest.Step];
            string text = step.Text;
            uint need = step.Need;
            Log($"— Nhiệm vụ {quest.Id} bước {quest.Step}: {text} ({quest.Progress}/{need}) [loại {step.Kind}, đích {Goal(step)}, chỗ {step.Place}] ở bản đồ {MapId}, cấp {Level}");

            // Bước không có đích (QuestGoals loại 0): theo chữ.
            if (text.StartsWith("Mở bảng"))
            {
                int[] panels = { Panels.Guide, Panels.Character, Panels.Stats, Panels.Skills };
                _char.OpenPanel(panels[Math.Min(quest.Step, 3)]);
                if (!TryUntil(() => QuestMoved(quest), 5)) Issue($"OpenPanel {quest.Step} không làm nhiệm vụ đi tiếp");
                return true;
            }
            if (text.StartsWith("Đạt cấp độ "))
            {
                int want = int.Parse(text.Substring("Đạt cấp độ ".Length), CultureInfo.InvariantCulture);
                while (Level < want)
                {
                    if (FightForExp() == 0) return false;
                }
                if (!TryUntil(() => QuestMoved(quest), 3)) Issue($"Đã cấp {Level} mà bước \"{text}\" không đi tiếp");
                return true;
            }
            if (text.StartsWith("Nâng điểm tiềm năng"))
            {
                if (_char.Info.Potential == 0)
                {
                    Issue("Bước Nâng điểm tiềm năng mà không còn điểm");
                    return FightForExp() != 0;
                }
                _char.AddPoints(0, 1);
                if (!TryUntil(() => QuestMoved(quest), 5)) Issue("AddPoints không làm nhiệm vụ đi tiếp");
                _statDone = true;
                SpendPoints();
                return true;
            }
            if (text.StartsWith("Sử dụng điểm kỹ năng"))
            {
                LogSkills();
                SkillRow s = LearnableSkill();
                if (s == null)
                {
                    Issue($"Không có kỹ năng học được (điểm {_char.Info.SkillPoints}, {_char.Skills?.Count ?? 0} kỹ năng)");
                    return false;
                }
                Log($"Học kỹ năng {s.Id} {s.Name} (cần cấp {s.NextLevel}, {s.NextPoints} điểm)");
                _char.LearnSkill((int)s.Id);
                if (!TryUntil(() => QuestMoved(quest), 5)) Issue("LearnSkill không làm nhiệm vụ đi tiếp");
                _skillDone = true;
                SpendPoints();
                return true;
            }

            switch (step.Kind)
            {
                case 1: // NPC: nói chuyện, giao đồ, tỷ thí
                    return Talk(step.Target, quest);
                case 2: // diệt quái
                case 3: // gây sát thương boss
                    return HuntQuestMob(step.Target, quest, step.Kind == 3);
                case 4: // tới bản đồ
                    if (!Travel((int)step.Target, text)) return false;
                    if (!TryUntil(() => QuestMoved(quest), 5))
                    {
                        Issue($"Đã tới bản đồ {MapId} mà bước \"{text}\" không đi tiếp");
                        return false;
                    }
                    return true;
            }
            Issue($"Không biết làm bước \"{text}\" (QuestGoals loại {step.Kind}, đích {Goal(step)})");
            return false;
        }

        readonly HashSet<string> _tried = new HashSet<string>();

        void EquipAll()
        {
            foreach (ItemRow it in _char.Bag.ToList())
            {
                string key = it.ItemId + "/" + it.Slot;
                if (it.ItemId == Potion || it.ItemId == Hammer || !_tried.Add(key)) continue;
                var worn = string.Join(",", _char.Equipment.Select(e => e.ItemId));
                int n0 = _notices.Count;
                _char.Equip(it.Slot);
                TryUntil(() => string.Join(",", _char.Equipment.Select(e => e.ItemId)) != worn || _notices.Count > n0, 2);
                bool wornNow = _char.Equipment.Any(e => e.ItemId == it.ItemId);
                Log(wornNow ? $"Mặc {it.Name}: công {_char.Info.Attack} thủ {_char.Info.Defense} HP {_char.Info.MaxHp}" : $"Không mặc được {it.Name}" + (_notices.Count > n0 ? $" ({_notices[_notices.Count - 1]})" : ""));
            }
        }

        bool Learned(uint skill) => skill == 0 || (_char.Skills?.Any(x => x.Id == skill && x.Level > 0) ?? false);

        /// <summary>Kỹ năng học hay nâng được ngay: đủ cấp, đủ điểm, kỹ năng đứng trước đã học (như <c>inventory::learn_skill</c>).</summary>
        IEnumerable<SkillRow> Learnable() => _char.Skills?.Where(s => s.Level < s.MaxLevel && s.NextLevel > 0 && s.NextLevel <= Level && s.NextPoints <= _char.Info.SkillPoints && Learned(s.Requires))
            ?? Enumerable.Empty<SkillRow>();

        SkillRow LearnableSkill() => Learnable().OrderBy(s => s.Id).FirstOrDefault();

        readonly HashSet<string> _skillRefused = new HashSet<string>();

        void SpendPoints()
        {
            if (_statDone && _char.Info.Potential > 0)
            {
                uint before = _char.Info.Attack;
                Log($"Cộng {_char.Info.Potential} điểm tiềm năng vào Cường Lực");
                _char.AddPoints(0, (int)_char.Info.Potential);
                TryUntil(() => _char.Info.Potential == 0, 3);
                Log($"Tấn công {before} → {_char.Info.Attack}");
            }
            if (!_skillDone) return;
            // Dùng hết điểm: học kỹ năng mới mở trước (nhánh sau cần kỹ năng gốc), rồi nâng kỹ năng cấp thấp nhất.
            for (int n = 0; n < 12 && _char.Info.SkillPoints > 0; n++)
            {
                SkillRow s = Learnable().Where(x => !_skillRefused.Contains($"{x.Id}/{x.Level}"))
                    .OrderBy(x => x.Level > 0 ? 1 : 0).ThenBy(x => x.Level).ThenBy(x => x.Id).FirstOrDefault();
                if (s == null) break;
                uint pts = _char.Info.SkillPoints;
                int n0 = _notices.Count;
                _char.LearnSkill((int)s.Id);
                bool ok = TryUntil(() => _char.Info.SkillPoints != pts || _notices.Count > n0, 3) && _char.Info.SkillPoints != pts;
                if (!ok)
                {
                    _skillRefused.Add($"{s.Id}/{s.Level}");
                    Issue($"Server không cho học {s.Name} cấp {s.Level + 1} (cần cấp {s.NextLevel}, {s.NextPoints} điểm, có {pts} điểm, cấp {Level}): " + (_notices.Count > n0 ? _notices[_notices.Count - 1] : "không trả lời"));
                    continue;
                }
                Log($"{(s.Level == 0 ? "Học" : "Nâng")} kỹ năng {s.Name} lên cấp {s.Level + 1}: điểm kỹ năng {pts} → {_char.Info.SkillPoints}");
            }
        }

        // ---------- Sửa đồ ----------

        const uint Hammer = 10002, Potion = 0, Merchant = 106;
        const int MedicineShop = 6;
        int _repairs, _hammersBought;

        int Hammers => Count(Hammer);
        int Potions => Count(Potion);
        int Count(uint item) => _char.Bag.Where(b => b.ItemId == item).Sum(b => (int)b.Quantity);
        int _potionsUsed;

        /// <summary>Trước trận: HP dưới nửa thì uống Hoàn Linh Dược (hồi 25% HP tối đa) tới khi quá nửa hay hết bình.</summary>
        void Heal()
        {
            for (int i = 0; i < 4 && _char.Info.Hp * 2 < _char.Info.MaxHp; i++)
            {
                ItemRow pot = _char.Bag.FirstOrDefault(b => b.ItemId == Potion);
                if (pot == null) return;
                uint hp = _char.Info.Hp;
                int n0 = _notices.Count;
                _char.UseItem(pot.Slot);
                if (!TryUntil(() => _char.Info.Hp != hp || _notices.Count > n0, 3) || _char.Info.Hp == hp)
                {
                    Issue("Dùng Hoàn Linh Dược ngoài trận không hồi HP: " + (_notices.Count > n0 ? _notices[_notices.Count - 1] : "không trả lời"));
                    return;
                }
                _potionsUsed++;
                Log($"Uống Hoàn Linh Dược: HP {hp} → {_char.Info.Hp}/{_char.Info.MaxHp}, còn {Potions} bình");
            }
        }

        /// <summary>Đồ đang mặc còn ≤ 20% độ bền (hay hỏng): sửa bằng Búa Sửa Chữa; hết búa thì về Lái Buôn (Dược phẩm) mua như người chơi.</summary>
        void Maintain()
        {
            List<DurabilityRow> worn = _char.Durability.Where(d => d.Place == DurabilityRow.Worn && d.Max > 0 && d.Current * 5 <= d.Max).ToList();
            if (worn.Count == 0) return;
            Log($"Đồ sắp hỏng/hỏng: {string.Join(", ", worn.Select(d => $"ô {d.Slot} {d.Current}/{d.Max}"))}; búa trong túi {Hammers}");
            if (Hammers < worn.Count && !BuyHammers(Math.Max(10, worn.Count))) return;
            foreach (DurabilityRow d in worn)
            {
                if (Hammers == 0) break;
                int n0 = _notices.Count;
                _char.Repair(DurabilityRow.Worn, d.Slot);
                bool ok = TryUntil(() => (_char.DurabilityOf(DurabilityRow.Worn, d.Slot)?.Current ?? 0) > d.Current || _notices.Count > n0, 3);
                uint now = _char.DurabilityOf(DurabilityRow.Worn, d.Slot)?.Current ?? 0;
                if (now > d.Current) _repairs++;
                else Issue($"Sửa ô {d.Slot} không được: " + (_notices.Count > n0 ? _notices[_notices.Count - 1] : "không trả lời"));
                Log($"Sửa ô {d.Slot}: {d.Current} → {now}/{d.Max}, còn {Hammers} búa");
            }
        }

        bool BuyHammers(int n)
        {
            int map = _hints.NpcMap.GetValueOrDefault(Merchant);
            int back = MapId;
            if (map != MapId && !Travel(map, "mua Búa Sửa Chữa")) return false;
            MapPlace npc = _walk.Map.places.FirstOrDefault(p => p.type == MapPlace.Npc && p.id == Merchant);
            if (npc == null || !_walk.GoTo(npc.x, npc.y, 70, Log))
            {
                Issue("Không tới được Lái Buôn để mua búa");
                return false;
            }
            ShopList got = null;
            Action<ShopList> on = l => got = l;
            _shop.Received += on;
            try
            {
                _shop.Open(Merchant);
                if (!TryUntil(() => got != null, 5))
                {
                    Issue("OpenShop Lái Buôn không trả lời");
                    return false;
                }
            }
            finally { _shop.Received -= on; }
            ShopRow row = got.Find(MedicineShop)?.Rows.Where(r => r.ItemId == Hammer)
                .OrderBy(r => r.Currency == 1 && _char.Info.XuLock >= r.Price * (ulong)n ? 0 : r.Currency == 0 && _char.Info.Xu >= r.Price * (ulong)n ? 1 : 2).FirstOrDefault();
            if (row == null)
            {
                Issue($"Cửa hàng Dược phẩm không bán Búa Sửa Chữa ({string.Join(", ", got.Shops.Select(t => t.Id + " " + t.Name))})");
                return false;
            }
            ulong have = row.Currency == 1 ? _char.Info.XuLock : _char.Info.Xu;
            int can = (int)Math.Min((ulong)n, row.Price == 0 ? (ulong)n : have / row.Price);
            if (can == 0)
            {
                Issue($"Không đủ tiền mua búa: giá {row.Price} {(row.Currency == 1 ? "Xu khóa" : "Xu")}, có Xu {_char.Info.Xu}, Xu khóa {_char.Info.XuLock}");
                return false;
            }
            int before = Hammers, n0 = _notices.Count;
            _shop.Buy(Merchant, MedicineShop, row.Slot, can);
            TryUntil(() => Hammers > before || _notices.Count > n0, 5);
            Log($"Mua {can} Búa Sửa Chữa giá {row.Price} {(row.Currency == 1 ? "Xu khóa" : "Xu")}: búa {before} → {Hammers}" + (_notices.Count > n0 ? $" ({_notices[_notices.Count - 1]})" : ""));
            _hammersBought += Hammers - before;
            BuyPotions(got);
            if (back != MapId) Travel(back, "quay lại sau khi mua búa");
            return Hammers > before;
        }

        /// <summary>Đang đứng ở Lái Buôn: còn dưới 5 bình thì mua tới 10 (Xu trước; Xu khóa chỉ khi còn dư cho búa lần sau).</summary>
        void BuyPotions(ShopList shop)
        {
            if (Potions >= 5) return;
            int want = 10 - Potions;
            foreach (ShopRow row in shop.Find(MedicineShop)?.Rows.Where(r => r.ItemId == Potion).OrderBy(r => r.Currency) ?? Enumerable.Empty<ShopRow>())
            {
                ulong have = row.Currency == 1 ? (_char.Info.XuLock > 6000 ? _char.Info.XuLock - 6000 : 0) : _char.Info.Xu;
                int can = row.Price == 0 ? want : (int)Math.Min((ulong)want, have / row.Price);
                if (can <= 0) continue;
                int before = Potions, n0 = _notices.Count;
                _shop.Buy(Merchant, MedicineShop, row.Slot, can);
                TryUntil(() => Potions > before || _notices.Count > n0, 5);
                Log($"Mua {can} Hoàn Linh Dược giá {row.Price} {(row.Currency == 1 ? "Xu khóa" : "Xu")}: bình {before} → {Potions}");
                return;
            }
        }

        // ---------- Bản đồ, cổng ----------

        /// <summary>Đi qua các cổng tới bản đồ <paramref name="target"/> (đồ thị cổng từ world.toml, cấp tối thiểu của cổng).</summary>
        bool Travel(int target, string why)
        {
            for (int hop = 0; hop < 10 && MapId != target; hop++)
            {
                List<WorldHints.Portal> route = _hints.Route(MapId, target, Level);
                if (route == null)
                {
                    List<WorldHints.Portal> any = _hints.Route(MapId, target, int.MaxValue);
                    Issue($"Không có đường từ bản đồ {MapId} tới {target} ở cấp {Level} ({why})" +
                        (any != null ? $"; đường cần cấp {any.Max(p => p.MinLevel)}: {string.Join(" → ", any.Select(p => $"{p.Name}(lv{p.MinLevel})"))}" : ""));
                    return false;
                }
                WorldHints.Portal p0 = route[0];
                MapPlace gate = _walk.Map.places.FirstOrDefault(x => x.type == MapPlace.Portal && x.id == p0.Id);
                if (gate == null)
                {
                    Issue($"Gói Map của bản đồ {MapId} không có cổng {p0.Id} {p0.Name} (có: {string.Join(", ", _walk.Map.places.Where(x => x.type == MapPlace.Portal).Select(x => $"{x.id} {x.name}"))})");
                    return false;
                }
                Log($"Đi tới cổng {gate.name} ({gate.x}, {gate.y}) sang bản đồ {p0.ToMap} — {why}; đường: {string.Join(" → ", route.Select(p => p.Name))}");
                if (!_walk.GoTo(gate.x, gate.y, 40, Log))
                {
                    Issue($"Không đi tới được cổng {gate.name} ({gate.x}, {gate.y}) trên bản đồ {MapId} (đứng {S(_walk.Body.X)},{S(_walk.Body.Y)})");
                    return false;
                }
                int from = MapId, maps0 = _maps, n0 = _notices.Count;
                _world.UsePortal(p0.Id);
                if (!TryUntil(() => _maps > maps0 || _notices.Count > n0, 5))
                {
                    Issue($"UsePortal {p0.Id} không có trả lời (đứng {S(_walk.Body.X)},{S(_walk.Body.Y)}, cổng {gate.x},{gate.y})");
                    return false;
                }
                if (_maps == maps0)
                {
                    Issue($"Qua cổng {gate.name} không được: \"{_notices[_notices.Count - 1]}\" (đứng {S(_walk.Body.X)},{S(_walk.Body.Y)}, cổng {gate.x},{gate.y}, cấp {Level})");
                    return false;
                }
                if (MapId != p0.ToMap) Issue($"Cổng {p0.Id} {gate.name} đưa tới bản đồ {MapId}, dữ liệu ghi {p0.ToMap}");
                // Rơi xuống đất ở bản đồ mới trước khi đi tiếp.
                TryUntil(() => _walk.Body.State == MoveState.Stand, 3);
                Until(() => _world.MapPayload != null, "Map");
                if (from == MapId) break;
            }
            return MapId == target;
        }

        // ---------- NPC ----------

        bool Talk(uint npcId, QuestInfo quest)
        {
            MapPlace npc = _walk.Map.places.FirstOrDefault(p => p.type == MapPlace.Npc && p.id == npcId);
            if (npc == null)
            {
                if (!_hints.NpcMap.TryGetValue(npcId, out int map))
                {
                    Issue($"Không biết NPC {npcId} ở bản đồ nào");
                    return false;
                }
                if (map == MapId)
                {
                    Issue($"Dữ liệu ghi NPC {npcId} ở bản đồ {map} nhưng gói Map không có NPC này");
                    return false;
                }
                if (!Travel(map, $"tìm NPC {_hints.NpcName.GetValueOrDefault(npcId)}")) return false;
                npc = _walk.Map.places.FirstOrDefault(p => p.type == MapPlace.Npc && p.id == npcId);
                if (npc == null)
                {
                    Issue($"Tới bản đồ {MapId} mà không thấy NPC {npcId}");
                    return false;
                }
            }
            if (!_walk.GoTo(npc.x, npc.y, 70, Log)) Issue($"Không đi tới được {npc.name}");
            Heal(); // bước tỷ thí vào trận ngay khi nói chuyện
            _offer = null;
            _world.TalkNpc(npc.id);
            if (!TryUntil(() => QuestMoved(quest) || _offer != null, 5))
            {
                Issue($"Nói chuyện với {npc.name} không làm nhiệm vụ đi tiếp (đứng ở {S(_walk.Body.X)},{S(_walk.Body.Y)}, NPC {npc.x},{npc.y})");
                return false;
            }
            if (_offer == null) return true;
            // Tỷ thí: nhận trận server đã mở.
            BattleStartInfo offer = _offer;
            _offer = null;
            int r = Battle(offer.Spawn, $"{npc.name} (tỷ thí)");
            if (r == 1 && !TryUntil(() => QuestMoved(quest), 3)) Issue($"Thắng tỷ thí {npc.name} mà nhiệm vụ không đi tiếp");
            if (r == -1) return AfterLoss(quest, $"tỷ thí {npc.name}");
            return r != 0;
        }

        /// <summary>Thua bước quái/tỷ thí: thua 3 lần liền ở cùng bước thì đánh quái hợp cấp lấy EXP rồi mới thử lại.</summary>
        bool AfterLoss(QuestInfo quest, string what)
        {
            string key = $"{quest.Id}/{quest.Step}";
            int n = _stepLosses.TryGetValue(key, out int k) ? k + 1 : 1;
            _stepLosses[key] = n;
            if (n % 3 != 0) return true;
            Issue($"Thua {what} {n} lần ở nhiệm vụ {quest.Id} bước {quest.Step} (cấp {Level}, HP {_char.Info.MaxHp}, công {_char.Info.Attack}, thủ {_char.Info.Defense}); đánh quái lấy cấp rồi thử lại");
            int lv = Level;
            for (int i = 0; i < 40 && Level == lv; i++)
            {
                if (FightForExp() == 0) return false;
            }
            return true;
        }

        // ---------- Quái ----------

        bool HuntQuestMob(uint mobId, QuestInfo quest, bool boss)
        {
            string name = _hints.MobName.GetValueOrDefault(mobId) ?? $"quái {mobId}";
            if (!_world.Mobs.Any(m => m.MobId == mobId))
            {
                int map = _hints.MapOfMob(mobId, MapId, Level);
                if (map < 0)
                {
                    Issue($"Không biết {name} ({mobId}) đứng ở bản đồ nào đi tới được ở cấp {Level}");
                    return false;
                }
                if (map != MapId && !Travel(map, $"tìm {name}")) return false;
            }
            int r = Fight(mobId, boss);
            if (r == 0) return false;
            if (r == -1 && !boss) return AfterLoss(quest, name);
            return true;
        }

        readonly HashSet<uint> _badSpawns = new HashSet<uint>();
        readonly Dictionary<uint, double> _deadSince = new Dictionary<uint, double>();
        bool _staleNoted;

        /// <summary>Gói Mobs còn báo chết nhưng đã quá giờ hồi sinh (<c>respawn_secs</c> + 3 s): server không gửi Mobs khi quái hồi
        /// sinh, nên coi như sẵn sàng và thử thách đấu (server từ chối thì bỏ qua).</summary>
        bool Available(MobInfo m)
        {
            if (m.State == MobInfo.Ready) return true;
            if (m.State != MobInfo.Dead || _hints.Bosses.Contains(m.MobId) || !_deadSince.TryGetValue(m.Spawn, out double since)) return false;
            return _clock.Elapsed.TotalSeconds - since > _hints.Respawn.GetValueOrDefault(m.Spawn, 15) + 3;
        }

        /// <summary>Đánh một trận lấy EXP với quái hợp cấp (ưu tiên cấp cao, gần) ở bản đồ đang đứng hay bản đồ hợp hơn.</summary>
        int FightForExp()
        {
            int map = _hints.LevelMap(MapId, Level, _slack);
            if (map >= 0 && map != MapId)
            {
                if (!Travel(map, $"tìm quái hợp cấp {Level}")) return 0;
            }
            return Fight(null, false);
        }

        /// <summary>Đánh một trận với quái mã <paramref name="mobId"/> (null: quái hợp cấp). 1 thắng, -1 thua, 0 không đánh được.</summary>
        int Fight(uint? mobId, bool boss)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float bx = S(_walk.Body.X), by = S(_walk.Body.Y);
                Func<MobInfo, bool> want = mobId != null
                    ? (Func<MobInfo, bool>)(m => m.MobId == mobId.Value)
                    : m => !_hints.Bosses.Contains(m.MobId) && m.Level <= Level + _slack;
                IEnumerable<MobInfo> pool = _world.Mobs.Where(m => Available(m) && !_badSpawns.Contains(m.Spawn) && want(m));
                // Lấy EXP: cấp quái đáng 300 đơn vị đường đi.
                MobInfo mob = (mobId != null
                    ? pool.OrderBy(m => Math.Abs(m.X - bx) + 2 * Math.Abs(m.Y - by))
                    : pool.OrderBy(m => Math.Abs(m.X - bx) + 2 * Math.Abs(m.Y - by) - 300 * m.Level)).FirstOrDefault();
                if (mob == null)
                {
                    int wait = boss ? 90 : 25;
                    if (!TryUntil(() => _world.Mobs.Any(m => Available(m) && !_badSpawns.Contains(m.Spawn) && want(m)), wait))
                    {
                        Issue($"Không có quái {(mobId != null ? _hints.MobName.GetValueOrDefault(mobId.Value) ?? mobId.ToString() : "hợp cấp")} sẵn sàng trên bản đồ {MapId} sau {wait} s: " +
                            string.Join(", ", _world.Mobs.Select(m => $"{m.Name} lv{m.Level} st{m.State}{(_badSpawns.Contains(m.Spawn) ? " (không tới được)" : "")}").Distinct()));
                        if (_badSpawns.Count > 0)
                        {
                            _badSpawns.Clear();
                            continue;
                        }
                        return 0;
                    }
                    continue;
                }
                if (!_walk.GoTo(mob.X, mob.Y, 60, Log))
                {
                    Log($"Không tới được {mob.Name} spawn {mob.Spawn} ({mob.X}, {mob.Y})");
                    _badSpawns.Add(mob.Spawn);
                    continue;
                }
                MobInfo now = _world.Mobs.FirstOrDefault(m => m.Spawn == mob.Spawn);
                if (now == null || !Available(now)) continue;
                if (now.State == MobInfo.Dead && !_staleNoted)
                {
                    _staleNoted = true;
                    Issue($"Gói Mobs vẫn báo {now.Name} spawn {now.Spawn} chết sau {_clock.Elapsed.TotalSeconds - _deadSince[now.Spawn]:0} s (hồi sinh {_hints.Respawn.GetValueOrDefault(now.Spawn, 15)} s): server không gửi Mobs khi quái hồi sinh; thử thách đấu thẳng");
                }
                Heal();
                int r = Battle(now.Spawn, $"{now.Name} spawn {now.Spawn} ({now.X}, {now.Y})");
                if (r == 0) continue; // bị từ chối
                if (mobId == null) _slack = r == 1 ? Math.Min(1, _slack + 1) : Math.Max(-3, _slack - 1);
                return r;
            }
            Issue($"Thách đấu {(mobId != null ? _hints.MobName.GetValueOrDefault(mobId.Value) : "quái hợp cấp")} không được sau 8 lần");
            return 0;
        }

        static readonly MobAiWeights Greedy = new MobAiWeights { piece = new double[] { 3, 1.2, 0.6, 0.6, 0.4, 0.4, 0.3 }, cascade = 1, extraTurn = 5 };

        /// <summary>1 thắng, -1 thua/khác, 0 bị từ chối. Spawn của trận tỷ thí đã mở sẵn thì <see cref="RemoteBattle.Challenge"/> nhận luôn.</summary>
        int Battle(uint spawn, string what)
        {
            BattleStart start = null;
            var rejected = new List<string>();
            BattleEndInfo end = null;
            Action<BattleStart, BattleStartInfo> onStart = (s, _) => start = s;
            Action<string> onReject = t => rejected.Add(t);
            _battle.Started += onStart;
            _battle.Rejected += onReject;
            IDisposable endSub = _net.Router.On(Opcodes.S2C.BattleEnd, f => end = BattleMessages.End(f.Payload));
            try
            {
                if (!_battle.Challenge(spawn)) { Issue("Challenge() trả false"); return 0; }
                Until(() =>
                {
                    _battle.Tick();
                    return start != null || rejected.Count > 0;
                }, "BattleStart");
                if (start == null)
                {
                    Log($"Thách đấu {what} bị từ chối: {string.Join("; ", rejected)} (đứng {S(_walk.Body.X)},{S(_walk.Body.Y)})");
                    if (spawn != 0) _badSpawns.Add(spawn);
                    return 0;
                }
                _fights++;
                var stage = new JourneyStage(_battle);
                var flow = new BattleFlow(stage, start, new Random(_fights));
                Action<bool> onTurn = flow.OnTurn;
                Action<MoveResult> onMoved = flow.OnResult;
                Action<string> onRej = _ => flow.Reject();
                Action onLost = flow.LoseTurn;
                _battle.Turn += onTurn;
                _battle.Moved += onMoved;
                _battle.Rejected += onRej;
                _battle.TurnLost += onLost;
                try
                {
                    ulong expBefore = _char.Info.Exp;
                    int lvBefore = Level;
                    uint hpBefore = _char.Info.Hp;
                    flow.Begin();
                    _battle.Join();
                    int moves = 0;
                    NetKit.Until(_net, () =>
                    {
                        _walk.Idle();
                        _battle.Tick();
                        flow.Tick();
                        if (flow.AcceptsInput)
                        {
                            List<MobOption> opts = MobAi.Options(flow.Board, Greedy);
                            Move m = opts.Count > 0 ? opts.OrderByDescending(o => o.Score).First().Move : Rules.LegalMoves(flow.Board)[0];
                            if (flow.TryMove(m)) moves++;
                        }
                        return flow.State == BattleFlow.Gone && flow.Ended;
                    }, $"hết trận với {what}", 400);
                    TryUntil(() => end != null && (_char.Info.Exp != expBefore || Level != lvBefore || end.Exp == 0 && end.Result != BattleEndInfo.Lost), 3);
                    bool won = flow.Won;
                    if (won) _wins++;
                    else _losses++;
                    Log($"Trận {_fights} với {start.Opponent.Name} lv{start.Opponent.Level} (bản đồ {MapId}): {(won ? "THẮNG" : "THUA")} sau {moves} nước; +{end?.Exp} EXP +{end?.Xu} Xu, {end?.Drops.Count ?? 0} món rơi; " +
                        $"HP trước {hpBefore}, giờ cấp {Level} EXP {_char.Info.Exp}/{_char.Info.ExpNext} HP {_char.Info.Hp}/{_char.Info.MaxHp}");
                    if (end != null && flow.Reward != null && (int)end.Exp != flow.Reward.Exp) Issue($"EXP màn thưởng {flow.Reward.Exp} khác BattleEnd {end.Exp}");
                    if (Level > lvBefore)
                    {
                        Log($"LÊN CẤP {lvBefore} → {Level}: tiềm năng {_char.Info.Potential}, điểm kỹ năng {_char.Info.SkillPoints}");
                        LogSkills();
                    }
                    SpendPoints();
                    _walk.Enter(MapPacket.Read(_world.MapPayload), Level, keepPlace: true);
                    return won ? 1 : -1;
                }
                finally
                {
                    _battle.Turn -= onTurn;
                    _battle.Moved -= onMoved;
                    _battle.Rejected -= onRej;
                    _battle.TurnLost -= onLost;
                }
            }
            finally
            {
                _battle.Started -= onStart;
                _battle.Rejected -= onReject;
                endSub.Dispose();
            }
        }
    }

    /// <summary>
    /// Bản đồ của NPC, chỗ đứng của quái, đồ thị cổng: đọc thẳng game-server/data/world.toml (chỉ các khoá số/chuỗi một dòng của
    /// <c>[[npc]]</c>, <c>[[portal]]</c>, <c>[[spawn]]</c>, <c>[[mob]]</c>). Client chưa có gói đồ thị bản đồ (s2c/1274 của game gốc).
    /// </summary>
    sealed class WorldHints
    {
        public sealed class Portal
        {
            public uint Id;
            public int Map, ToMap, MinLevel;
            public string Name = "";
        }

        public string Source = "";
        public readonly Dictionary<uint, int> NpcMap = new Dictionary<uint, int>();
        public readonly Dictionary<uint, string> NpcName = new Dictionary<uint, string>();
        public readonly List<Portal> Portals = new List<Portal>();
        /// <summary>Mã quái → (bản đồ, số chỗ đứng).</summary>
        public readonly Dictionary<uint, Dictionary<int, int>> MobMaps = new Dictionary<uint, Dictionary<int, int>>();
        public readonly Dictionary<uint, string> MobName = new Dictionary<uint, string>();
        public readonly Dictionary<uint, int> MobLevel = new Dictionary<uint, int>();
        public readonly HashSet<uint> Bosses = new HashSet<uint>();
        /// <summary>Mã spawn → <c>respawn_secs</c>.</summary>
        public readonly Dictionary<uint, int> Respawn = new Dictionary<uint, int>();

        static readonly Regex Kv = new Regex(@"^([A-Za-z_]+)\s*=\s*(-?\d+|""(?:[^""\\]|\\.)*""|true|false)\s*(#.*)?$");

        public static WorldHints Load()
        {
            string path = Find();
            if (path == null) Assert.Ignore("Không thấy game-server/data/world.toml (đặt GAME_DATA)");
            var h = new WorldHints { Source = path };
            string section = null;
            var cur = new Dictionary<string, string>();
            void Commit()
            {
                int I(string k) => cur.TryGetValue(k, out string v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0;
                string Str(string k) => cur.TryGetValue(k, out string v) && v.StartsWith("\"") ? Regex.Unescape(v.Substring(1, v.Length - 2)) : "";
                switch (section)
                {
                    case "[[npc]]":
                        h.NpcMap[(uint)I("id")] = I("map");
                        h.NpcName[(uint)I("id")] = Str("name");
                        break;
                    case "[[portal]]":
                        h.Portals.Add(new Portal { Id = (uint)I("id"), Map = I("map"), ToMap = I("to_map"), MinLevel = I("min_level"), Name = Str("name") });
                        break;
                    case "[[spawn]]":
                        if (cur.ContainsKey("mob") && cur.ContainsKey("map"))
                        {
                            uint mob = (uint)I("mob");
                            if (!h.MobMaps.TryGetValue(mob, out Dictionary<int, int> maps)) h.MobMaps[mob] = maps = new Dictionary<int, int>();
                            maps[I("map")] = maps.GetValueOrDefault(I("map")) + 1;
                            if (cur.ContainsKey("respawn_secs")) h.Respawn[(uint)I("id")] = I("respawn_secs");
                        }
                        break;
                    case "[[mob]]":
                        h.MobName[(uint)I("id")] = Str("name");
                        h.MobLevel[(uint)I("id")] = I("level");
                        if (cur.TryGetValue("boss", out string b) && b == "true") h.Bosses.Add((uint)I("id"));
                        break;
                }
                cur.Clear();
            }
            foreach (string line in File.ReadLines(path))
            {
                if (line.StartsWith("["))
                {
                    Commit();
                    section = line.Trim();
                    continue;
                }
                if (section == null) continue;
                Match m = Kv.Match(line);
                if (m.Success && !cur.ContainsKey(m.Groups[1].Value)) cur[m.Groups[1].Value] = m.Groups[2].Value;
            }
            Commit();
            return h;
        }

        static string Find()
        {
            string env = Environment.GetEnvironmentVariable("GAME_DATA");
            if (!string.IsNullOrEmpty(env) && File.Exists(env)) return env;
            foreach (string start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory, TestContext.CurrentContext.TestDirectory })
            {
                for (DirectoryInfo d = string.IsNullOrEmpty(start) ? null : new DirectoryInfo(start); d != null; d = d.Parent)
                {
                    string p = Path.Combine(d.FullName, "game-server", "data", "world.toml");
                    if (File.Exists(p)) return p;
                }
            }
            return null;
        }

        /// <summary>Đường ít cổng nhất từ <paramref name="from"/> tới <paramref name="to"/>, chỉ qua cổng có cấp tối thiểu ≤ <paramref name="level"/>.</summary>
        public List<Portal> Route(int from, int to, int level)
        {
            if (from == to) return new List<Portal>();
            var prev = new Dictionary<int, Portal> { [from] = null };
            var q = new Queue<int>();
            q.Enqueue(from);
            while (q.Count > 0)
            {
                int m = q.Dequeue();
                foreach (Portal p in Portals.Where(p => p.Map == m && p.MinLevel <= level).OrderBy(p => p.Id))
                {
                    if (prev.ContainsKey(p.ToMap)) continue;
                    prev[p.ToMap] = p;
                    if (p.ToMap == to)
                    {
                        var path = new List<Portal>();
                        for (int at = to; prev[at] != null; at = prev[at].Map) path.Insert(0, prev[at]);
                        return path;
                    }
                    q.Enqueue(p.ToMap);
                }
            }
            return null;
        }

        /// <summary>Bản đồ có quái <paramref name="mob"/> gần nhất (bản đồ đang đứng trước), -1 khi không có hay không đi tới được.</summary>
        public int MapOfMob(uint mob, int current, int level)
        {
            if (!MobMaps.TryGetValue(mob, out Dictionary<int, int> maps)) return -1;
            if (maps.ContainsKey(current)) return current;
            return maps.Keys.Select(m => (m, r: Route(current, m, level))).Where(x => x.r != null).OrderBy(x => x.r.Count).Select(x => x.m).DefaultIfEmpty(-1).First();
        }

        /// <summary>Bản đồ để đánh lấy EXP: quái thường cấp cao nhất ≤ cấp + slack; ở lại bản đồ đang đứng khi quái tốt nhất ở đó kém
        /// không quá 2 cấp. -1 khi không biết.</summary>
        public int LevelMap(int current, int level, int slack)
        {
            int Best(int map) => MobMaps.Where(kv => kv.Value.ContainsKey(map) && !Bosses.Contains(kv.Key) && MobLevel.GetValueOrDefault(kv.Key) <= level + slack)
                .Select(kv => MobLevel.GetValueOrDefault(kv.Key)).DefaultIfEmpty(-1).Max();
            int here = Best(current);
            var maps = MobMaps.Values.SelectMany(v => v.Keys).Distinct().Select(m => (m, best: Best(m), r: Route(current, m, level))).Where(x => x.r != null && x.best > 0).ToList();
            if (maps.Count == 0) return -1;
            int top = maps.Max(x => x.best);
            if (here > 0 && here >= top - 2) return current;
            return maps.Where(x => x.best >= top - 2).OrderBy(x => x.r.Count).ThenByDescending(x => x.best).First().m;
        }
    }

    sealed class JourneyStage : IBattleStage
    {
        readonly RemoteBattle _battle;
        public JourneyStage(RemoteBattle battle) => _battle = battle;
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
        public void ApplyUnits(MoveResult result) { }
        public bool FightersSettled => true;
        public void TakeEnd(bool won) { }
        public void ShowEnd(bool won) { }
        public void ShowNoMoves() { }
        public void Leave() { }
        public void MobGlide(Move move) { }
        public void MobCursor(Move move) { }
        public void Waiting(bool on) { }
        public void Sound(string key) { }
        public void SendSwap(Move move) => _battle.Swap(move);
        public void SendSkill(int skill) => _battle.UseSkill(skill);
        public void SendItem(int slot) => _battle.UseItem(slot);
        public int CastSkill(MoveResult result) => 0;
        public void RequestMobMove() => _battle.RequestMobMove();
    }

    /// <summary>Đi lại bằng vật lý client: tìm đường bằng cách thử các thao tác phím trên bản sao <see cref="PlatformBody"/>, rồi bấm thật theo nhịp 40 ms.</summary>
    sealed class Walker
    {
        readonly NetClient _net;
        readonly RemoteWorld _world;
        readonly Stopwatch _clock = Stopwatch.StartNew();
        long _next;
        public PlatformBody Body;
        public MapData Map;
        public int Corrections;

        public Walker(NetClient net, RemoteWorld world)
        {
            _net = net;
            _world = world;
            world.PositionCorrected += (x, y) =>
            {
                Corrections++;
                Body?.Place(x * MapSpec.ClientPerServer, y * MapSpec.ClientPerServer);
                Sent.Add($"<-Position ({x},{y})");
            };
        }

        public void Enter(MapData m, int level, bool keepPlace = false)
        {
            if (keepPlace && Body != null && Map != null && Map.id == m.id)
            {
                Body.SetLevel(level);
                return;
            }
            Map = m;
            // Như WorldScreen.ShowServerMap: chỗ chân của server đổi về góc trên-trái kiểu game gốc rồi MapSpawn.Feet.
            (int px, int py) = MapSpawn.FromServerFeet(m.x, m.y);
            (float fx, float fy) = MapSpawn.Feet(px, py);
            Body = PlatformBody.Spawn(m.layout, fx, fy, MapSpawn.StartState);
            Body.SetLevel(level);
            _next = _clock.ElapsedMilliseconds;
        }

        /// <summary>Đứng yên mà vẫn chạy vật lý (rơi xuống đất) và báo vị trí, như client đang mở bản đồ.</summary>
        public void Idle()
        {
            if (Body == null) return;
            while (_clock.ElapsedMilliseconds >= _next)
            {
                Body.Step(0, 0, false);
                _next += 40;
                Report();
            }
        }

        public readonly List<string> Sent = new List<string>();
        void Report()
        {
            long ms = _clock.ElapsedMilliseconds;
            if (_world.ReportMove(Body.X, Body.Y, (int)Body.State, Body.FacingRight, ms))
            {
                Sent.Add($"{ms}ms ({RemoteWorld.ToServer(Body.X)},{RemoteWorld.ToServer(Body.Y)}) {Body.State}");
                if (Sent.Count > 12) Sent.RemoveAt(0);
            }
        }

        // Bản đồ đã bị server kéo về vì luật trần: từ đó tìm đường tránh các cú nhảy như vậy (mỗi bản đồ chỉ bị kéo về một lần).
        readonly HashSet<int> _pulledMaps = new HashSet<int>();

        public bool GoTo(int tx, int ty, int range, Action<string> log)
        {
            // Đường xa (bản đồ dài): hết nút thì đi tới chỗ nghỉ gần đích nhất đã thử rồi tìm tiếp; chặng như vậy không tính là lần hỏng.
            int failures = 0;
            bool pulled = _pulledMaps.Contains(Map.id);
            for (int leg = 0; leg < 30 && failures < 4; leg++)
            {
                if (!Body.OnLadder && Dist(Body, tx, ty) <= range) return true;
                List<Input> path = Plan(Body, tx * MapSpec.ClientPerServer, ty * MapSpec.ClientPerServer, range * MapSpec.ClientPerServer, out bool partial, pulled ? Map.layout : null);
                if (path == null)
                {
                    log($"[{LastPlan}] Không tìm được đường từ ({RemoteWorld.ToServer(Body.X)}, {RemoteWorld.ToServer(Body.Y)}) tới ({tx}, {ty})");
                    return false;
                }
                if (!partial) failures++;
                int c0 = Corrections;
                _next = Math.Max(_next, _clock.ElapsedMilliseconds);
                int i = 0;
                NetKit.Until(_net, () =>
                {
                    while (_clock.ElapsedMilliseconds >= _next && i < path.Count && Corrections == c0)
                    {
                        Input k = path[i++];
                        Body.Step(k.Dir, k.Vertical, k.Jump);
                        _next += 40;
                        Report();
                    }
                    return i >= path.Count || Corrections != c0;
                }, "đi theo đường", path.Count / 20 + 20);
                // đứng lại hẳn rồi báo dừng
                float lx = float.NaN, ly = float.NaN;
                int still = 0;
                long lastStep = Body.Steps;
                NetKit.Until(_net, () =>
                {
                    Idle();
                    if (Body.Steps != lastStep)
                    {
                        lastStep = Body.Steps;
                        still = Body.X == lx && Body.Y == ly ? still + 1 : 0;
                        lx = Body.X;
                        ly = Body.Y;
                    }
                    return Body.State == MoveState.Stand || still >= 3 || Corrections != c0;
                }, "đứng lại", 10);
                if (_world.FlushMove(Body.X, Body.Y, (int)Body.State, Body.FacingRight, _clock.ElapsedMilliseconds))
                    Sent.Add($"flush ({RemoteWorld.ToServer(Body.X)},{RemoteWorld.ToServer(Body.Y)}) {Body.State}");
                DateTime t = DateTime.UtcNow.AddMilliseconds(250);
                NetKit.Until(_net, () =>
                {
                    Idle();
                    return DateTime.UtcNow > t;
                }, "chờ server", 5);
                if (Corrections != c0)
                {
                    pulled = true;
                    _pulledMaps.Add(Map.id);
                    log($"Bị kéo về khi đi tới ({tx}, {ty}), thử lại tránh cú nhảy đụng trần. Các gói Move cuối: {string.Join(" | ", Sent)}");
                    int cc = (int)(Body.X / MapSpec.ClientTile), rr = (int)(Body.Y / MapSpec.ClientTile);
                    for (int row = rr - 2; row <= rr + 1; row++)
                        log($"  hàng {row}: " + string.Join(" ", Enumerable.Range(cc - 3, 8).Select(col => $"{col}:{Map.layout.Type(row, col):x2}")));
                    continue;
                }
                if (Dist(Body, tx, ty) <= range) return true;
            }
            return false;
        }

        static double Dist(PlatformBody b, int tx, int ty) =>
            Math.Sqrt(Math.Pow(RemoteWorld.ToServer(b.X) - tx, 2) + Math.Pow(RemoteWorld.ToServer(b.Y) - ty, 2));

        public readonly struct Input
        {
            public readonly int Dir, Vertical;
            public readonly bool Jump;
            public Input(int d, int v, bool j) { Dir = d; Vertical = v; Jump = j; }
        }

        static PlatformBody Clone(PlatformBody b) => b.Clone();

        // Các thao tác thử từ một chỗ nghỉ: chạy ngắn/dài, nhảy chéo, nhảy thẳng, giữ lên (thang), giữ xuống (thang, xuống bục).
        static IEnumerable<List<Input>> Macros(PlatformBody b)
        {
            foreach (int d in new[] { -1, 1 })
            {
                foreach (int n in new[] { 3, 8, 24 }) yield return Enumerable.Repeat(new Input(d, 0, false), n).ToList();
                var jump = new List<Input> { new Input(d, 0, true) };
                jump.AddRange(Enumerable.Repeat(new Input(d, 0, false), 40));
                yield return jump;
                var hop = new List<Input> { new Input(0, 0, true) };
                hop.AddRange(Enumerable.Repeat(new Input(0, 0, false), 6));
                hop.AddRange(Enumerable.Repeat(new Input(d, 0, false), 34));
                yield return hop;
            }
            yield return new List<Input> { new Input(0, 0, true) };
            yield return Enumerable.Repeat(new Input(0, -1, false), b.OnLadder ? 40 : 1).ToList();
            yield return Enumerable.Repeat(new Input(0, 1, false), b.OnLadder ? 40 : 2).ToList();
        }

        static bool Rest(PlatformBody b, int still) => b.State == MoveState.Stand || still >= 3;

        /// <summary>Đường ngắn nhất (theo số tick) tới chỗ đứng cách đích (đơn vị client) tối đa <paramref name="range"/>.</summary>
        public static string LastPlan = "";

        /// <summary>Luật trần của server (<c>movement::check</c> "nhảy xuyên trần"): đang nhảy/rơi mà đi lên thì ô ở chân − 26 (đơn vị
        /// server) phải có bit 0x08. Client đo đầu ở chân − 34 và cho đầu vào ô trần một tick lúc đụng trần, nên có cú nhảy client cho mà
        /// server kéo về; sau lần bị kéo về đầu tiên trên đường đi, bộ tìm đường tránh các cú nhảy như vậy.</summary>
        static bool CeilingRisk(PlatformBody b, float prevY, MapLayout l)
        {
            if ((b.State != MoveState.Jump && b.State != MoveState.Fall) || b.Y >= prevY) return false;
            int sx = RemoteWorld.ToServer(b.X), head = RemoteWorld.ToServer(b.Y) - 26;
            return head >= 0 && (l.Type(head / MapSpec.ServerTile, sx / MapSpec.ServerTile) & 0x08) == 0;
        }

        static List<Input> Plan(PlatformBody start, float tx, float ty, float range, out bool partial, MapLayout safe = null)
        {
            partial = false;
            double D(PlatformBody b) => Math.Sqrt((b.X - tx) * (b.X - tx) + (b.Y - ty) * (b.Y - ty));
            double startD = D(start), bestD = startD;
            List<Input> best = null;
            var seen = new Dictionary<(int, int, bool), int>();
            var queue = new MinHeap<(PlatformBody body, List<Input> path)>();
            queue.Enqueue((Clone(start), new List<Input>()), 0);
            int expanded = 0;
            while (queue.TryDequeue(out var node, out int cost))
            {
                PlatformBody b = node.body;
                if (!b.OnLadder && D(b) <= range) return node.path;
                if (!b.OnLadder && D(b) < bestD) (bestD, best) = (D(b), node.path);
                var key = ((int)(b.X / 10), (int)(b.Y / 10), b.OnLadder);
                if (seen.TryGetValue(key, out int c) && c <= cost) continue;
                seen[key] = cost;
                if (++expanded > 6000) { LastPlan = $"quá 6000 nút, start {start.State} ({start.X},{start.Y})"; return Partial(out partial); }
                foreach (List<Input> macro in Macros(b))
                {
                    PlatformBody t = Clone(b);
                    var path = new List<Input>(node.path);
                    bool risky = false;
                    foreach (Input k in macro)
                    {
                        float py = t.Y;
                        t.Step(k.Dir, k.Vertical, k.Jump);
                        path.Add(k);
                        risky |= safe != null && CeilingRisk(t, py, safe);
                    }
                    int still = 0;
                    for (int n = 0; n < 120 && !Rest(t, still); n++)
                    {
                        float x = t.X, y = t.Y;
                        t.Step(0, 0, false);
                        path.Add(new Input(0, 0, false));
                        still = t.X == x && t.Y == y ? still + 1 : 0;
                        risky |= safe != null && CeilingRisk(t, y, safe);
                    }
                    if (!Rest(t, still) || risky) continue;
                    // heuristic nhẹ: ưu tiên gần đích (A* không chặt)
                    int h = (int)(Math.Abs(t.X - tx) / 13);
                    queue.Enqueue((t, path), path.Count + h);
                }
            }
            LastPlan = $"hết nút sau {expanded}, {seen.Count} chỗ, start {start.State} ({start.X},{start.Y}); xa nhất: {string.Join(" ", seen.Keys.OrderBy(k => Math.Abs(k.Item1 * 10 - tx)).Take(5))}";
            return null;

            // Gần đích hơn chỗ đứng ít nhất 2 ô: đi chặng đó trước.
            List<Input> Partial(out bool p)
            {
                p = best != null && bestD < startD - 2 * MapSpec.ClientTile;
                return p ? best : null;
            }
        }
    }
}
