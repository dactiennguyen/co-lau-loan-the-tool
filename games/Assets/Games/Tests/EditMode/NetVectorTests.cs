using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Games.Core.Auth;
using Games.Core.AutoFarm;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Daily;
using Games.Core.Friends;
using Games.Core.GiftCode;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Open;
using Games.Core.Players;
using Games.Core.Quest;
using Games.Core.Shop;
using Games.Core.Welfare;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// So gói C# với vector byte server Rust sinh ra (game-server/tests/vectors/protocol.txt, từ
    /// game-server/crates/server/src/packets/vectors.rs): giải mã đúng giá trị mẫu, mã hoá lại ra đúng byte. Server đổi
    /// gói hay thêm vector mà client chưa theo thì test này đỏ.
    /// </summary>
    public partial class NetVectorTests
    {
        // Cùng giá trị mẫu với vectors.rs.
        const string User = "tester01";
        const string Pass = "matkhau-12345";
        const string FullName = "Nguyễn Văn An";
        static readonly DateTime Birth = new DateTime(2000, 1, 31);
        const string Email = "nguyenvanan@gmail.com";
        const string CharName = "Kiếm Khách";
        static readonly byte[] Look = { 1, 4, 2, 3, 14, 2 };

        sealed class Vector
        {
            public string Dir, Name;
            public int Opcode;
            public byte[] Bytes;
            public override string ToString() => $"{Dir} {Name}";
        }

        static Dictionary<string, Vector> _vectors;

        static Dictionary<string, Vector> Vectors => _vectors ?? (_vectors = Load());

        static string FindFile()
        {
            string rel = Path.Combine("game-server", "tests", "vectors", "protocol.txt");
            foreach (string start in new[] { TestContext.CurrentContext.TestDirectory, Environment.CurrentDirectory })
            {
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    string path = Path.Combine(dir.FullName, rel);
                    if (File.Exists(path)) return path;
                }
            }
            return null;
        }

        static Dictionary<string, Vector> Load()
        {
            string path = FindFile();
            if (path == null) Assert.Fail("Không thấy game-server/tests/vectors/protocol.txt (chạy test trong repo)");
            var map = new Dictionary<string, Vector>();
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split(' ');
                Assert.GreaterOrEqual(p.Length, 4, $"Dòng sai: {line}");
                int n = p.Length;
                string hex = p[n - 1];
                var v = new Vector
                {
                    Dir = p[0], Name = string.Join(" ", p, 1, n - 3), Opcode = int.Parse(p[n - 2]), Bytes = hex == "-" ? new byte[0] : Hex(hex),
                };
                map[$"{v.Dir} {v.Name}"] = v;
            }
            return map;
        }

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static Vector V(string key, int opcode)
        {
            Assert.IsTrue(Vectors.TryGetValue(key, out Vector v), $"Thiếu vector {key}");
            Assert.AreEqual(opcode, v.Opcode, $"Mã gói của {key}");
            return v;
        }

        static void Same(byte[] want, byte[] got, string what) =>
            Assert.AreEqual(BitConverter.ToString(want), BitConverter.ToString(got), what);

        /// <summary>Mỗi vector phải có một ca bên dưới: server thêm gói mới thì nhớ thêm cho client.</summary>
        static readonly string[] Covered =
        {
            "c2s Hello", "c2s Hello(machine)", "s2c Welcome", "c2s Ping", "s2c Pong", "s2c Error", "s2c Kicked", "frame Login",
            "c2s Register", "c2s Login", "c2s EnterGame", "c2s CharacterOptions", "c2s CreateCharacter",
            "s2c RegisterResult(ok)", "s2c LoginResult(fail)", "s2c EnterResult(none)", "s2c EnterResult(yes)",
            "s2c CharacterOptions", "s2c CreateResult(ok)", "s2c CreateResult(fail)", "s2c CharacterInfo", "s2c CharacterInfo(hide hat)", "s2c CharacterInfo(title)", "s2c SelfId", "s2c StatsHidden",
            "c2s Move", "c2s UsePortal", "c2s WorldMap", "c2s EnterRegion", "s2c WorldMap", "c2s TalkNpc", "c2s NpcChoose", "s2c Position", "s2c Map(layout)", "s2c Map(no layout)", "s2c Map(M15)", "s2c Mobs", "s2c MobBosses",
            "s2c NpcSay", "s2c NpcClose", "s2c Quests", "s2c QuestGoals", "s2c QuestMaps", "s2c MapGraph", "s2c QuestDone", "s2c Notice", "s2c Refused",
            "c2s Equip", "c2s Unequip", "c2s UseItem", "c2s UseMany", "c2s AddPoints", "c2s Repair", "c2s DropItem", "c2s SortBag", "c2s HideHat", "c2s HideCostume", "c2s HideStats", "c2s EndEffect", "s2c Costume", "s2c Bag", "s2c BagSlots",
            "s2c Equipment", "s2c Durability", "s2c Effects", "c2s LearnSkill", "s2c Skills", "c2s OpenPanel",
            "s2c Players", "s2c PlayerEnter", "s2c PlayerLeave", "s2c PlayerMove", "s2c PlayerUpdate", "s2c PlayerLook", "s2c PlayerHp", "c2s Chat", "s2c Chat", "s2c Chat(server)",
            "c2s ZoneList", "c2s ZoneSwitch", "s2c Zones", "s2c Zone",
            "c2s PickUp", "s2c GroundList", "s2c GroundAdd", "s2c GroundRemove",
            "c2s GiftCode", "s2c GiftCodeResult", "s2c GiftCodeResult(error)", "s2c GiftCodeOpen",
            "s2c DailyQuest(none)", "s2c DailyQuest", "s2c DailyQuest(done)", "s2c DailyQuest(progress)",
            "c2s OpenShop", "c2s Buy", "c2s Sell", "s2c Shop", "s2c ShopWeekly",
            "c2s OpenItem", "c2s OpenFees", "s2c OpenFees", "s2c OpenResult", "s2c OpenResult(item)", "c2s OpenItem(many)", "s2c OpenBatch",
            "s2c OpenChoosers", "c2s OpenChoose", "s2c OpenPickers", "c2s OpenPick",
            "c2s FriendList", "c2s FriendAdd", "c2s FriendRemove", "c2s Whisper", "s2c Friends", "s2c Friends(empty)", "s2c Whisper",
            "c2s LuckyFlip", "s2c LuckyResult", "s2c LuckyResult(refused)", "s2c LuckyResult(milestone)",
            "c2s LuckyMilestones", "s2c LuckyMilestones", "s2c LuckyMilestones(off)",
            "c2s AutoOpen", "c2s AutoStart", "c2s AutoStop", "s2c AutoStatus", "s2c AutoStatus(refused)",
            "c2s SmithUpgrade", "c2s SmithUpgrade(start)", "c2s SmithFuse", "c2s SmithSplit", "c2s SmithTransmute", "c2s SmithReelement", "c2s SmithRingMerge", "c2s SmithSpirit", "c2s SmithSpirit(keep)", "c2s SmithCharm", "c2s SmithGearWash",
            "s2c SmithCharmLimits", "s2c SmithQuote", "s2c SmithQuote(fuse)", "s2c SmithQuote(choices)", "s2c SmithQuote(gem)", "c2s SmithGem(inlay)", "c2s SmithGem(drill)", "c2s SmithGem(craft)", "s2c GemRules", "s2c GemStars", "c2s SmithAutoStones", "s2c SmithAutoStones", "s2c SmithFeatures", "s2c SmithResult", "s2c SmithResult(fail)", "s2c UpgradePreview",
            "c2s Challenge", "c2s BattleMove", "c2s BattleSkill", "c2s UseItem(battle)", "c2s Flee", "s2c BattleStart", "s2c BattleTurn", "s2c BattleTurn(mob)",
            "s2c BattleCast", "s2c BattleItem", "s2c BattleTurn(end)", "s2c BattleTurn(reshuffle)", "s2c BattleTurn(revive)", "s2c BattleSkip", "s2c BattleEnd",
            "s2c BattleEnd(fled)", "s2c BattleBlow", "s2c BattleBlow(end)", "s2c BattleBlow(revive)",
            "c2s CraftList", "c2s Craft", "s2c CraftList", "s2c CraftResult",
            "c2s WelfareOpen", "c2s WelfareCheckIn", "c2s WelfareClaim", "c2s WelfareClaim(all)", "s2c WelfareInfo", "s2c WelfareResult(check-in)",
            "s2c WelfareResult(claim)", "s2c WelfareResult(refused)", "s2c WelfareDots",
            "c2s PlayerInfo", "c2s PlayerInfo(ranking)", "s2c PlayerInfo", "s2c PlayerInfo(missing)", "c2s ChatBlock(list)", "c2s ChatBlock", "c2s ChatBlock(unblock)",
            "s2c ChatBlocks", "s2c ChatBlocks(refused)", "c2s Report", "s2c ReportResult", "s2c ReportResult(refused)",
        };

        [Test]
        public void Every_vector_has_a_client_case()
        {
            CollectionAssert.AreEquivalent(Covered.Concat(MailMarketCovered).Concat(DuelCovered).Concat(WatchCovered).Concat(RankingCovered).Concat(ArenaCovered).Concat(ClanCovered).Concat(ClanInfoCovered).Concat(BossCovered).Concat(DeviceCovered).Concat(DonateCovered).Concat(SpendCovered).Concat(TopupCovered).Concat(ReferralCovered).Concat(StashCovered).Concat(PinLockCovered).Concat(SecurityCovered).Concat(SnowCovered).Concat(EmailVerifyCovered).Concat(ClanWarCovered).Concat(LoginTokenCovered).Concat(ProfileCovered).Concat(LoginNoticeCovered).Concat(PackageGuardCovered).Concat(TrialCovered), Vectors.Keys.ToArray());
        }

        [Test]
        public void Session_packets()
        {
            Same(V("c2s Hello", Opcodes.C2S.Hello).Bytes, SessionMessages.Hello(), "Hello");
            var pixel = new Games.Core.Device.DeviceHello(Games.Core.Device.DevicePlatform.Android,
                new Games.Core.Device.DeviceMachine("Pixel 7", "Android OS 14 / API-34", "0123456789abcdef0123456789abcdef"));
            Same(V("c2s Hello(machine)", Opcodes.C2S.Hello).Bytes, SessionMessages.Hello(Opcodes.ProtocolVersion, pixel), "Hello kèm máy");
            (int version, string name) = SessionMessages.Welcome(V("s2c Welcome", Opcodes.S2C.Welcome).Bytes);
            Assert.AreEqual(Opcodes.ProtocolVersion, version);
            Assert.AreEqual(1, version, "giao thức đặt lại về 1 trước khi mở game (26/12)");
            Assert.AreEqual("game-server", name);
            Same(V("c2s Ping", Opcodes.C2S.Ping).Bytes, SessionMessages.Ping(0xDEADBEEF), "Ping");
            Assert.AreEqual(0xDEADBEEF, SessionMessages.Pong(V("s2c Pong", Opcodes.S2C.Pong).Bytes));
            Assert.AreEqual("Gói Login sai bố cục", SessionMessages.Reason(V("s2c Error", Opcodes.S2C.Error).Bytes));
            Assert.AreEqual("Nhân vật vào game ở nơi khác", SessionMessages.Reason(V("s2c Kicked", Opcodes.S2C.Kicked).Bytes));
        }

        [Test]
        public void A_whole_frame_on_the_wire()
        {
            Vector v = V("frame Login", Opcodes.C2S.Login);
            Same(v.Bytes, FrameCodec.Encode(Opcodes.C2S.Login, AuthMessages.Login(User, Pass)), "khung Login");
            var frames = new List<Frame>();
            new FrameDecoder().Feed(v.Bytes, 0, v.Bytes.Length, frames);
            Assert.AreEqual(1, frames.Count);
            Assert.AreEqual(Opcodes.C2S.Login, frames[0].Opcode);
            Same(AuthMessages.Login(User, Pass), frames[0].Payload, "dữ liệu Login");
        }

        [Test]
        public void Client_account_packets()
        {
            Same(V("c2s Register", Opcodes.C2S.Register).Bytes, AuthMessages.Register(User, Pass, Pass, FullName, Birth, Email), "Register");
            Same(V("c2s Login", Opcodes.C2S.Login).Bytes, AuthMessages.Login(User, Pass), "Login");
            Assert.IsEmpty(V("c2s EnterGame", Opcodes.C2S.EnterGame).Bytes);
            Assert.IsEmpty(V("c2s CharacterOptions", Opcodes.C2S.CharacterOptions).Bytes);
            Same(V("c2s CreateCharacter", Opcodes.C2S.CreateCharacter).Bytes, AuthMessages.CreateCharacter(CharName, Look), "CreateCharacter");
        }

        [Test]
        public void Server_account_replies()
        {
            byte[] ok = V("s2c RegisterResult(ok)", Opcodes.S2C.RegisterResult).Bytes;
            AuthReply r = AuthMessages.AuthResult(ok);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(User, r.Username);
            Assert.AreEqual(FullName, r.FullName);
            Same(ok, AuthMessages.AuthResult(r), "RegisterResult mã hoá lại");

            byte[] fail = V("s2c LoginResult(fail)", Opcodes.S2C.LoginResult).Bytes;
            r = AuthMessages.AuthResult(fail);
            Assert.IsFalse(r.Ok);
            Assert.AreEqual("Sai tên tài khoản hoặc mật khẩu", r.Error);
            Same(fail, AuthMessages.AuthResult(r), "LoginResult mã hoá lại");

            Assert.IsFalse(AuthMessages.EnterResult(V("s2c EnterResult(none)", Opcodes.S2C.EnterResult).Bytes));
            Assert.IsTrue(AuthMessages.EnterResult(V("s2c EnterResult(yes)", Opcodes.S2C.EnterResult).Bytes));
        }

        [Test]
        public void Create_result_and_character_block()
        {
            byte[] ok = V("s2c CreateResult(ok)", Opcodes.S2C.CreateResult).Bytes;
            (CharacterBlock c, string error) = AuthMessages.CreateResult(ok);
            Assert.IsNull(error);
            Assert.AreEqual(CharName, c.Name);
            Assert.AreEqual(4, c.Element);
            Assert.AreEqual(1, c.Level);
            CollectionAssert.AreEqual(Look, c.Appearance);
            Same(ok, AuthMessages.CreateResult(c, null), "CreateResult mã hoá lại");

            CharacterRecord rec = RemoteAuthService.ToRecord(c, "s1");
            CollectionAssert.AreEqual(Look, RemoteAuthService.Choices(rec.appearance));

            byte[] fail = V("s2c CreateResult(fail)", Opcodes.S2C.CreateResult).Bytes;
            (c, error) = AuthMessages.CreateResult(fail);
            Assert.IsNull(c);
            Assert.AreEqual("Tên nhân vật đã có người dùng", error);
            Same(fail, AuthMessages.CreateResult(null, error), "CreateResult lỗi mã hoá lại");

            CharacterBlock head = AuthMessages.CharacterInfoHead(V("s2c CharacterInfo", Opcodes.S2C.CharacterInfo).Bytes);
            Assert.AreEqual("Kiếm Khách", head.Name);
            Assert.AreEqual(1, head.Element);
            Assert.AreEqual(12, head.Level);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5, 1 }, head.Appearance);
        }

        [Test]
        public void Map_step_client_packets()
        {
            Same(V("c2s Move", Opcodes.C2S.Move).Bytes, WorldMessages.Move(1234, 608, 5, true), "Move");
            Same(V("c2s UsePortal", Opcodes.C2S.UsePortal).Bytes, WorldMessages.UsePortal(1015), "UsePortal");
            Same(V("c2s TalkNpc", Opcodes.C2S.TalkNpc).Bytes, WorldMessages.TalkNpc(2001), "TalkNpc");
            Assert.IsEmpty(V("c2s WorldMap", Opcodes.C2S.WorldMap).Bytes);
            Same(V("c2s EnterRegion", Opcodes.C2S.EnterRegion).Bytes, WorldMessages.EnterRegion(14), "EnterRegion");
        }

        // docs/app/map-travel.md: nhân vật mẫu cấp 12 ở bản đồ 1, thế giới thật: 34 dòng (25 + M26–M29 đóng, M30, M31 thêm 10/12,
        // M32 đóng, M33 Vạn Độc Trạch, M34 Bích Hải Đảo),
        // M3 (130) khoá, M4 (20) khoá vì cấp.
        [Test]
        public void World_map_packet()
        {
            byte[] bytes = V("s2c WorldMap", Opcodes.S2C.WorldMap).Bytes;
            WorldMapInfo info = WorldMessages.WorldMap(bytes);
            Assert.IsTrue(info.Open);
            Assert.AreEqual(0, info.Current);
            Assert.AreEqual(34, info.Rows.Count);
            Assert.AreEqual((0, false), (info.Rows[0].Level, info.Rows[0].Locked));
            Assert.AreEqual((10, false), (info.Rows[1].Level, info.Rows[1].Locked));
            Assert.AreEqual((130, true), (info.Rows[2].Level, info.Rows[2].Locked));
            Assert.AreEqual((20, true), (info.Rows[3].Level, info.Rows[3].Locked));
            Assert.AreEqual((150, true), (info.Rows[15].Level, info.Rows[15].Locked)); // M16 Thiên Môn: bản làm lại mở cấp 150
            Assert.AreEqual((170, true), (info.Rows[16].Level, info.Rows[16].Locked)); // M17 Mẫu Sơn: cấp 170
            Assert.AreEqual((0, true), (info.Rows[25].Level, info.Rows[25].Locked)); // M26 Doanh Trại: đóng, không vào từ bản đồ
            Assert.AreEqual((190, true), (info.Rows[29].Level, info.Rows[29].Locked)); // M30 Tuyết Lĩnh: cấp 190
            Assert.AreEqual((210, true), (info.Rows[30].Level, info.Rows[30].Locked)); // M31 Hỏa Diệm Sơn: cấp 210
            Assert.AreEqual((0, true), (info.Rows[31].Level, info.Rows[31].Locked)); // M32 Chiến Trường Tranh Bá: đóng
            Assert.AreEqual((230, true), (info.Rows[32].Level, info.Rows[32].Locked)); // M33 Vạn Độc Trạch: cấp 230
            Assert.AreEqual((250, true), (info.Rows[33].Level, info.Rows[33].Locked)); // M34 Bích Hải Đảo: cấp 250
            Same(bytes, WorldMessages.WorldMap(info), "WorldMap mã hoá lại");
        }

        [Test]
        public void Map_packets()
        {
            byte[] pos = V("s2c Position", Opcodes.S2C.Position).Bytes;
            Assert.AreEqual((300, 200), WorldMessages.Position(pos));
            Same(pos, WorldMessages.Position(300, 200), "Position mã hoá lại");

            byte[] plain = V("s2c Map(no layout)", Opcodes.S2C.Map).Bytes;
            MapData m = MapPacket.Read(plain);
            Assert.AreEqual(999, m.id);
            Assert.AreEqual((300, 200), (m.x, m.y));
            Assert.IsNull(m.layout);
            Same(plain, MapPacket.Write(m), "Map không lưới mã hoá lại");

            byte[] full = V("s2c Map(layout)", Opcodes.S2C.Map).Bytes;
            m = MapPacket.Read(full);
            Assert.AreEqual(1, m.id);
            Assert.AreEqual("Làng Khởi Đầu", m.name);
            Assert.IsNotNull(m.layout);
            Assert.AreEqual(m.layout.rows * m.layout.cols, m.layout.tiles.Length);
            Assert.IsTrue(m.places.Exists(p => p.type == MapPlace.Npc));
            Assert.IsTrue(m.places.Exists(p => p.type == MapPlace.Portal));
            Same(full, MapPacket.Write(m), "Map có lưới mã hoá lại");

            // Gói Map thật của Cổng Luyện Ngục (giao thức 4): bảy cổng vòng xoáy (loại 1 như bản ghi s2c/11 game gốc; 100415,
            // 100515 = Luyện Ngục 5, 6 bản làm lại thêm 12/12), hai biển.
            byte[] m15 = V("s2c Map(M15)", Opcodes.S2C.Map).Bytes;
            m = MapPacket.Read(m15);
            Assert.AreEqual(15, m.id);
            CollectionAssert.AreEquivalent(new uint[] { 100015, 100115, 100215, 100315, 100415, 100515, 100615 },
                m.places.FindAll(p => p.type == MapPlace.Vortex).ConvertAll(p => p.id));
            Assert.AreEqual(2, m.places.FindAll(p => p.type == MapPlace.Portal).Count, "Trở Về, Sơn Vi");
            Same(m15, MapPacket.Write(m), "Map M15 mã hoá lại");
        }

        [Test]
        public void Mob_bosses_mark_the_next_mobs()
        {
            byte[] bossBytes = V("s2c MobBosses", Opcodes.S2C.MobBosses).Bytes;
            uint[] ids = WorldMessages.MobBosses(bossBytes);
            CollectionAssert.AreEqual(new uint[] { 1 }, ids, "con đầu bản đồ 2 của dữ liệu mẫu khai boss");
            Same(bossBytes, WorldMessages.MobBosses(ids), "MobBosses mã hoá lại");

            var mobsBytes = WorldMessages.Mobs(new[]
            {
                new MobInfo { Spawn = 1, MobId = 7, Name = "Boss" },
                new MobInfo { Spawn = 2, MobId = 8, Name = "Quái" },
            });
            var router = new PacketRouter();
            var world = new RemoteWorld(router, (_, __) => true);
            int changed = 0;
            world.MobsChanged += _ => changed++;

            // Server cũ: không có MobBosses, cờ để chưa biết (client đoán theo MapEntities.json).
            router.Dispatch(new Frame(Opcodes.S2C.Mobs, mobsBytes));
            Assert.IsNull(world.Mobs[0].Boss);
            Assert.IsNull(world.Mobs[1].Boss);

            // MobBosses không đụng quái đang có (lúc đổi bản đồ đó còn là quái bản đồ cũ), không báo đổi.
            router.Dispatch(new Frame(Opcodes.S2C.MobBosses, WorldMessages.MobBosses(new uint[] { 7 })));
            Assert.IsNull(world.Mobs[0].Boss);
            Assert.AreEqual(1, changed);

            // Mobs kế tiếp mang cờ.
            router.Dispatch(new Frame(Opcodes.S2C.Mobs, mobsBytes));
            Assert.AreEqual(true, world.Mobs[0].Boss);
            Assert.AreEqual(false, world.Mobs[1].Boss);
            Assert.AreEqual(2, changed);

            // Gói Mobs khác (boss chết, quái vào trận) không kèm MobBosses: giữ bộ mã của khu.
            router.Dispatch(new Frame(Opcodes.S2C.Mobs, mobsBytes));
            Assert.AreEqual(true, world.Mobs[0].Boss);

            router.Dispatch(new Frame(Opcodes.S2C.MobBosses, WorldMessages.MobBosses(Array.Empty<uint>())));
            router.Dispatch(new Frame(Opcodes.S2C.Mobs, mobsBytes));
            Assert.AreEqual(false, world.Mobs[0].Boss);
            Assert.AreEqual(false, world.Mobs[1].Boss);
        }

        [Test]
        public void Mobs_npc_quests_and_notices()
        {
            byte[] mobsBytes = V("s2c Mobs", Opcodes.S2C.Mobs).Bytes;
            List<MobInfo> mobs = WorldMessages.Mobs(mobsBytes);
            Assert.AreEqual(5, mobs.Count);
            Assert.AreEqual(1u, mobs[0].Spawn);
            Assert.AreEqual("Lợn Rừng", mobs[0].Name);
            Assert.AreEqual(MobState.Ready, mobs[0].State);
            Same(mobsBytes, WorldMessages.Mobs(mobs), "Mobs mã hoá lại");

            byte[] say = V("s2c NpcSay", Opcodes.S2C.NpcSay).Bytes;
            (uint npc, string npcName, string text, NpcRow[] rows) = WorldMessages.NpcSay(say);
            Assert.AreEqual((2001u, "Trưởng Làng", "Chào con.\nHãy giúp ta."), (npc, npcName, text));
            CollectionAssert.AreEqual(new[] { new NpcRow(0, "Nón Nam\n[Xu]"), new NpcRow(1, "OK") }, rows);
            Same(say, WorldMessages.NpcSay(2001, "Trưởng Làng", "Chào con.\nHãy giúp ta.", rows), "NpcSay mã hoá lại");
            Same(V("c2s NpcChoose", Opcodes.C2S.NpcChoose).Bytes, WorldMessages.NpcChoose(161, 2), "NpcChoose");
            Assert.IsEmpty(V("s2c NpcClose", Opcodes.S2C.NpcClose).Bytes, "NpcClose rỗng");

            byte[] questBytes = V("s2c Quests", Opcodes.S2C.Quests).Bytes;
            List<QuestInfo> quests = WorldMessages.Quests(questBytes);
            Assert.AreEqual(2, quests.Count);
            Assert.AreEqual(1u, quests[0].Id);
            Assert.AreEqual("Ngày Đầu Ở Làng", quests[0].Name);
            Assert.Greater(quests[0].Steps.Count, 0);
            Same(questBytes, WorldMessages.Quests(quests), "Quests mã hoá lại");
            byte[] goalBytes = V("s2c QuestGoals", Opcodes.S2C.QuestGoals).Bytes;
            WorldMessages.ApplyGoals(quests, WorldMessages.QuestGoals(goalBytes));
            Assert.AreEqual((1L, (byte)1, 1u), (quests[0].Steps[0].Place, quests[0].Steps[0].Kind, quests[0].Steps[0].Target), "Nói chuyện với Trưởng Làng: NPC 1");
            Assert.AreEqual((-1L, (byte)0), (quests[1].Steps[0].Place, quests[1].Steps[0].Kind), "bước không có NPC: ffffffff");
            Same(goalBytes, WorldMessages.QuestGoals(quests), "QuestGoals mã hoá lại");
            Same(questBytes, WorldMessages.Quests(quests), "Quests không đổi sau khi gộp goals");
            byte[] mapBytes = V("s2c QuestMaps", Opcodes.S2C.QuestMaps).Bytes;
            WorldMessages.ApplyMaps(quests, WorldMessages.QuestMaps(mapBytes));
            CollectionAssert.AreEqual(new[] { 1 }, quests[0].Steps[0].Maps, "Trưởng Làng ở M1 (sqpo.h)");
            CollectionAssert.IsEmpty(quests[1].Steps[0].Maps, "bước không có đích: không có bản đồ");
            Same(mapBytes, WorldMessages.QuestMaps(quests), "QuestMaps mã hoá lại");
            byte[] graphBytes = V("s2c MapGraph", Opcodes.S2C.MapGraph).Bytes;
            MapGraph graph = MapGraph.Read(graphBytes);
            CollectionAssert.AreEqual(new[] { new MapEdge(1, 1, 2), new MapEdge(2, 2, 1) }, graph.Edges, "cổng thường của bản đồ mẫu, thứ tự file");
            Same(graphBytes, graph.Write(), "MapGraph mã hoá lại");

            byte[] done = V("s2c QuestDone", Opcodes.S2C.QuestDone).Bytes;
            (uint id, string name, string[] rewards) = WorldMessages.QuestDone(done);
            Assert.AreEqual(7u, id);
            Assert.AreEqual("Ngày Đầu", name);
            CollectionAssert.AreEqual(new[] { "100 kinh nghiệm", "500 Xu" }, rewards);
            Same(done, WorldMessages.QuestDone(id, name, rewards), "QuestDone mã hoá lại");

            Assert.AreEqual("Chưa lại gần NPC", WorldMessages.Notice(V("s2c Notice", Opcodes.S2C.Notice).Bytes));

            // Giao thức 19: Refused đi ngay sau Notice từ chối, mang opcode c2s của gói bị từ chối.
            byte[] refused = V("s2c Refused", Opcodes.S2C.Refused).Bytes;
            Assert.AreEqual(Opcodes.C2S.SmithUpgrade, SessionMessages.Refused(refused));
            Same(refused, SessionMessages.Refused(Opcodes.C2S.SmithUpgrade), "Refused mã hoá lại");
        }

        [Test]
        public void Character_step_client_packets()
        {
            Same(V("c2s Equip", Opcodes.C2S.Equip).Bytes, CharacterMessages.Equip(3), "Equip");
            Same(V("c2s Unequip", Opcodes.C2S.Unequip).Bytes, CharacterMessages.Unequip(0), "Unequip");
            Same(V("c2s UseItem", Opcodes.C2S.UseItem).Bytes, CharacterMessages.UseItem(5), "UseItem");
            Same(V("c2s UseMany", Opcodes.C2S.UseMany).Bytes, CharacterMessages.UseMany(5, 300), "UseMany");
            Same(V("c2s AddPoints", Opcodes.C2S.AddPoints).Bytes, CharacterMessages.AddPoints(2, 7), "AddPoints");
            Same(V("c2s Repair", Opcodes.C2S.Repair).Bytes, CharacterMessages.Repair(1, 3), "Repair");
            Same(V("c2s DropItem", Opcodes.C2S.DropItem).Bytes, CharacterMessages.DropItem(4), "DropItem");
            Assert.IsEmpty(V("c2s SortBag", Opcodes.C2S.SortBag).Bytes);
        }

        [Test]
        public void Skills_and_learn_skill()
        {
            Same(V("c2s LearnSkill", Opcodes.C2S.LearnSkill).Bytes, CharacterMessages.LearnSkill(1001), "LearnSkill");
            Same(V("c2s OpenPanel", Opcodes.C2S.OpenPanel).Bytes, CharacterMessages.OpenPanel(Panels.Character), "OpenPanel");
            byte[] bytes = V("s2c Skills", Opcodes.S2C.Skills).Bytes;
            List<SkillRow> rows = CharacterMessages.Skills(bytes);
            Assert.AreEqual(9, rows.Count, "cây Hỏa: 9 kỹ năng");
            Assert.AreEqual((1000u, 2, 20, 0u), (rows[0].Id, rows[0].Level, rows[0].MaxLevel, rows[0].Requires), "kỹ năng đầu đã học cấp 2");
            Assert.IsNotEmpty(rows[0].Name);
            Assert.IsTrue(rows.TrueForAll(k => k.Id / 1000 == 1), "mã = hệ × 1000 + ô, như cây kỹ năng của client");
            Assert.AreEqual(0, rows[1].Level, "chưa học");
            Same(bytes, CharacterMessages.Skills(rows), "Skills mã hoá lại");
        }

        [Test]
        public void Character_info_bag_equipment_durability_effects()
        {
            byte[] infoBytes = V("s2c CharacterInfo", Opcodes.S2C.CharacterInfo).Bytes;
            CharacterInfo info = CharacterMessages.Info(infoBytes);
            Assert.AreEqual("Kiếm Khách", info.Character.Name);
            Assert.AreEqual(12, info.Character.Level);
            Assert.AreEqual(1234ul, info.Exp);
            Assert.AreEqual(98_765ul, info.Xu);
            Assert.AreEqual(55ul, info.Kim);
            Assert.AreEqual((1, 300, 200), (info.Map, info.X, info.Y));
            Assert.AreEqual(3u, info.Potential);
            CollectionAssert.AreEqual(new[] { 4, 3, 2, 1 }, info.Allocated);
            Assert.AreEqual(2u, info.SkillPoints);
            Assert.AreEqual((0, false), (info.Aura, info.HideHat));
            Assert.AreEqual((8650ul, 10_000ul), (info.GoldBar, info.GoldBarCap), "thanh vàng và mức đầy ở cuối gói (giao thức 15)");
            Same(infoBytes, CharacterMessages.Info(info), "CharacterInfo mã hoá lại");
            byte[] hiddenBytes = V("s2c CharacterInfo(hide hat)", Opcodes.S2C.CharacterInfo).Bytes;
            CharacterInfo hidden = CharacterMessages.Info(hiddenBytes);
            Assert.AreEqual((0, true), (hidden.Aura, hidden.HideHat));
            Assert.AreEqual((8650ul, 10_000ul), (hidden.GoldBar, hidden.GoldBarCap));
            Same(hiddenBytes, CharacterMessages.Info(hidden), "CharacterInfo(hide hat) mã hoá lại");
            Same(V("c2s HideHat", Opcodes.C2S.HideHat).Bytes, CharacterMessages.HideHat(true), "HideHat");
            Same(V("c2s EndEffect", Opcodes.C2S.EndEffect).Bytes, CharacterMessages.EndEffect(2), "EndEffect");
            Same(V("c2s HideCostume", Opcodes.C2S.HideCostume).Bytes, CharacterMessages.HideCostume(true), "HideCostume");
            Same(V("c2s HideStats", Opcodes.C2S.HideStats).Bytes, CharacterMessages.HideStats(true), "HideStats");
            byte[] hiddenStats = V("s2c StatsHidden", Opcodes.S2C.StatsHidden).Bytes;
            Assert.AreEqual((1002ul, true), CharacterMessages.StatsHidden(hiddenStats));
            Same(hiddenStats, CharacterMessages.StatsHidden(1002, true), "StatsHidden mã hoá lại");
            byte[] costumeBytes = V("s2c Costume", Opcodes.S2C.Costume).Bytes;
            CostumeState costume = CharacterMessages.Costume(costumeBytes);
            Assert.IsTrue(costume.Hidden);
            Assert.AreEqual(3, costume.Rows.Count);
            Assert.AreEqual((DurabilityRow.Worn, 8, CostumeTermKind.Until, 1_800_000_000_000L), Row(costume.Rows[0]));
            Assert.AreEqual((DurabilityRow.Bag, 3, CostumeTermKind.Days, 7L), Row(costume.Rows[1]));
            Assert.AreEqual((DurabilityRow.Bag, 4, CostumeTermKind.Ended, 0L), Row(costume.Rows[2]));
            (int, int, CostumeTermKind, long) Row(CostumeRow r) => (r.Place, r.Slot, r.Term.Kind, r.Term.Value);
            Same(costumeBytes, CharacterMessages.Costume(costume), "Costume mã hoá lại");
            // Danh hiệu + danh vọng (giao thức 13): thẻ 726 còn hạn, danh vọng 1234.
            byte[] titledBytes = V("s2c CharacterInfo(title)", Opcodes.S2C.CharacterInfo).Bytes;
            CharacterInfo titled = CharacterMessages.Info(titledBytes);
            Assert.AreEqual((1234u, 726, 1_800_000_000_000L), (titled.Fame, titled.Title, titled.TitleUntil));
            Assert.AreEqual((8650ul, 10_000ul), (titled.GoldBar, titled.GoldBarCap), "thanh vàng đứng sau hạn danh hiệu");
            Assert.AreEqual((0u, 0, 0L), (info.Fame, info.Title, info.TitleUntil), "chưa có danh hiệu");
            Same(titledBytes, CharacterMessages.Info(titled), "CharacterInfo(title) mã hoá lại");

            byte[] selfIdBytes = V("s2c SelfId", Opcodes.S2C.SelfId).Bytes;
            Assert.AreEqual(100_005_131ul, CharacterMessages.SelfId(selfIdBytes), "ID = 100000000 + mã 5131");
            Same(selfIdBytes, CharacterMessages.SelfId(100_005_131ul), "SelfId mã hoá lại");
            var selfRouter = new PacketRouter();
            var selfCharacter = new RemoteCharacter(selfRouter, (op, pl) => true);
            Assert.AreEqual(0ul, selfCharacter.SelfId, "server cũ không gửi: chưa có ID");
            selfRouter.Dispatch(new Frame(Opcodes.S2C.SelfId, selfIdBytes));
            Assert.AreEqual(100_005_131ul, selfCharacter.SelfId);

            byte[] bagBytes = V("s2c Bag", Opcodes.S2C.Bag).Bytes;
            (int cap, List<ItemRow> bag) = CharacterMessages.Bag(bagBytes);
            Assert.AreEqual(42, cap);
            Assert.AreEqual(2, bag.Count);
            Assert.AreEqual((0, 1u, 5), (bag[0].Slot, bag[0].ItemId, bag[0].Quantity));
            Assert.AreEqual((3, 3u, true, 2, 4, 1), (bag[1].Slot, bag[1].ItemId, bag[1].Locked, bag[1].Plus, bag[1].Element, (int)bag[1].Quality));
            Assert.IsEmpty(bag[0].Stats, "món không phải trang bị: n = 0");
            // Kiếm gỗ +2: tấn công (mã it0 5) tổng 4 = gốc 3 + cường hoá 1.
            CollectionAssert.AreEqual(new[] { new KeyValuePair<int, int>(5, 4) }, bag[1].Stats);
            Same(bagBytes, CharacterMessages.Bag(cap, bag), "Bag mã hoá lại");

            byte[] slotBytes = V("s2c BagSlots", Opcodes.S2C.BagSlots).Bytes;
            List<(int slot, ItemRow item)> slots = CharacterMessages.BagSlots(slotBytes);
            Assert.AreEqual(2, slots.Count);
            Assert.AreEqual(1u, slots[0].item.ItemId);
            Assert.AreEqual((1, (ItemRow)null), slots[1]);
            Same(slotBytes, CharacterMessages.BagSlots(slots), "BagSlots mã hoá lại");

            byte[] eqBytes = V("s2c Equipment", Opcodes.S2C.Equipment).Bytes;
            List<ItemRow> eq = CharacterMessages.Equipment(eqBytes);
            Assert.AreEqual(1, eq.Count);
            Assert.AreEqual((0, 3u, 1, 2, 3), (eq[0].Slot, eq[0].ItemId, eq[0].Plus, eq[0].Element, (int)eq[0].Quality));
            CollectionAssert.AreEqual(new[] { new KeyValuePair<int, int>(5, 3) }, eq[0].Stats);
            Same(eqBytes, CharacterMessages.Equipment(eq), "Equipment mã hoá lại");

            byte[] durBytes = V("s2c Durability", Opcodes.S2C.Durability).Bytes;
            List<DurabilityRow> dur = CharacterMessages.Durability(durBytes);
            Assert.AreEqual(2, dur.Count);
            Assert.AreEqual((DurabilityRow.Worn, 0, 55u, 60u), (dur[0].Place, dur[0].Slot, dur[0].Current, dur[0].Max));
            Assert.AreEqual((DurabilityRow.Bag, 3, 40u, 60u), (dur[1].Place, dur[1].Slot, dur[1].Current, dur[1].Max));
            Same(durBytes, CharacterMessages.Durability(dur), "Durability mã hoá lại");

            byte[] fxBytes = V("s2c Effects", Opcodes.S2C.Effects).Bytes;
            List<EffectRow> fx = CharacterMessages.Effects(fxBytes);
            Assert.AreEqual((1, 200, 3_600_000ul), (fx[0].Kind, fx[0].Percent, fx[0].MsLeft));
            Assert.AreEqual((2, 0, 604_800_000ul), (fx[1].Kind, fx[1].Percent, fx[1].MsLeft), "khoá EXP (Ẩn Binh Phù)");
            Same(fxBytes, CharacterMessages.Effects(fx), "Effects mã hoá lại");
        }

        [Test]
        public void Players_and_chat_packets()
        {
            byte[] listBytes = V("s2c Players", Opcodes.S2C.Players).Bytes;
            List<PlayerInfo> list = PlayerMessages.Players(listBytes);
            Assert.AreEqual(2, list.Count);
            PlayerInfo a = list[0];
            Assert.AreEqual((1001ul, CharName, 12, 2), (a.Id, a.Name, a.Level, a.Element));
            CollectionAssert.AreEqual(Look, a.Appearance);
            Assert.AreEqual((1234, 608, false, 5, true, 9301), (a.X, a.Y, a.Battle, a.State, a.FacingRight, a.Look.Pet));
            PlayerLook look = a.Look;
            Assert.AreEqual((91100, 71300, 400700, 130000, 1), (look.Hat, look.Clothing, look.Weapon, look.Wing, look.Aura));
            Assert.AreEqual((12, 4, false), (look.WeaponPlus, look.WeaponElement, look.HideHat));
            Assert.AreEqual(726, look.Title, "danh hiệu đang đeo (giao thức 13)");
            Assert.AreEqual((12_345u, 15_020u), (a.Hp, a.HpMax), "máu cho thẻ mục tiêu (giao thức 16)");
            PlayerInfo b = list[1];
            Assert.AreEqual((1002ul, "Bạn Đồng Hành", true, 0, false), (b.Id, b.Name, b.Battle, b.State, b.FacingRight));
            Same(listBytes, PlayerMessages.Players(list), "Players mã hoá lại");

            byte[] enter = V("s2c PlayerEnter", Opcodes.S2C.PlayerEnter).Bytes;
            Assert.AreEqual(1001ul, PlayerMessages.PlayerEnter(enter).Id);
            Same(enter, PlayerMessages.PlayerEnter(PlayerMessages.PlayerEnter(enter)), "PlayerEnter mã hoá lại");

            Assert.AreEqual(1001ul, PlayerMessages.PlayerLeave(V("s2c PlayerLeave", Opcodes.S2C.PlayerLeave).Bytes));
            Same(V("s2c PlayerLeave", Opcodes.S2C.PlayerLeave).Bytes, PlayerMessages.PlayerLeave(1001), "PlayerLeave");

            byte[] move = V("s2c PlayerMove", Opcodes.S2C.PlayerMove).Bytes;
            Assert.AreEqual((1001ul, 1300, 600, 1, true), PlayerMessages.PlayerMove(move));
            Same(move, PlayerMessages.PlayerMove(1001, 1300, 600, 1, true), "PlayerMove");

            byte[] update = V("s2c PlayerUpdate", Opcodes.S2C.PlayerUpdate).Bytes;
            Assert.AreEqual((1001ul, 13, true), PlayerMessages.PlayerUpdate(update));
            Same(update, PlayerMessages.PlayerUpdate(1001, 13, true), "PlayerUpdate");

            byte[] lookBytes = V("s2c PlayerLook", Opcodes.S2C.PlayerLook).Bytes;
            (ulong lookId, PlayerLook pushed) = PlayerMessages.PlayerLookOf(lookBytes);
            Assert.AreEqual((1001ul, 9301, 400700, 12, 4), (lookId, pushed.Pet, pushed.Weapon, pushed.WeaponPlus, pushed.WeaponElement));
            Same(lookBytes, PlayerMessages.PlayerLookOf(1001, pushed), "PlayerLook");
            byte[] hpBytes = V("s2c PlayerHp", Opcodes.S2C.PlayerHp).Bytes;
            Assert.AreEqual((1001ul, 9_876u, 15_020u), PlayerMessages.PlayerHp(hpBytes));
            Same(hpBytes, PlayerMessages.PlayerHp(1001, 9_876, 15_020), "PlayerHp");

            var unarmed = new PlayerLook();
            Assert.AreEqual(-1, PlayerMessages.PlayerLookOf(PlayerMessages.PlayerLookOf(7, unarmed)).look.WeaponElement, "i8 −1 khi không cầm vũ khí");

            Same(V("c2s Chat", Opcodes.C2S.Chat).Bytes, PlayerMessages.SendChat(ChatMessage.World, "Chào cả nhà"), "Chat gửi");
            byte[] chat = V("s2c Chat", Opcodes.S2C.Chat).Bytes;
            ChatMessage m = PlayerMessages.Chat(chat);
            Assert.AreEqual((ChatMessage.World, 1001ul, CharName, "Chào cả nhà"), (m.Channel, m.From, m.Name, m.Text));
            Same(chat, PlayerMessages.Chat(m), "Chat mã hoá lại");
            ChatMessage server = PlayerMessages.Chat(V("s2c Chat(server)", Opcodes.S2C.Chat).Bytes);
            Assert.AreEqual((ChatMessage.Server, 0ul, "", "Bảo trì lúc 23:00"), (server.Channel, server.From, server.Name, server.Text));
        }

        [Test]
        public void Zone_and_ground_packets()
        {
            Assert.IsEmpty(V("c2s ZoneList", Opcodes.C2S.ZoneList).Bytes);
            Same(V("c2s ZoneSwitch", Opcodes.C2S.ZoneSwitch).Bytes, ZoneMessages.ZoneSwitch(3), "ZoneSwitch");
            byte[] zonesBytes = V("s2c Zones", Opcodes.S2C.Zones).Bytes;
            List<ZoneRow> zones = ZoneMessages.Zones(zonesBytes);
            Assert.AreEqual(3, zones.Count);
            Assert.AreEqual((0, 0, 5, 20), (zones[0].Zone, zones[0].Crowd, zones[0].Count, zones[0].Max));
            Assert.AreEqual((2, 2, 20, 20), (zones[2].Zone, zones[2].Crowd, zones[2].Count, zones[2].Max));
            Same(zonesBytes, ZoneMessages.Zones(zones), "Zones mã hoá lại");
            byte[] zone = V("s2c Zone", Opcodes.S2C.Zone).Bytes;
            Assert.AreEqual((2, 3, 100), ZoneMessages.Zone(zone));
            Same(zone, ZoneMessages.Zone(2, 3, 100), "Zone");

            Same(V("c2s PickUp", Opcodes.C2S.PickUp).Bytes, GroundMessages.PickUp(77), "PickUp");
            byte[] listBytes = V("s2c GroundList", Opcodes.S2C.GroundList).Bytes;
            (int map, List<GroundItemInfo> items) = GroundMessages.Items(listBytes);
            Assert.AreEqual(2, map);
            Assert.AreEqual(2, items.Count);
            GroundItemInfo it = items[0];
            Assert.AreEqual((77ul, 40u, "Xu", 137u), (it.Id, it.ItemId, it.Name, it.Quantity));
            Assert.AreEqual((320, 576, 2, 1, 1001ul, 0u, 0u), (it.X, it.Y, it.Element, (int)it.Quality, it.Owner, it.ProtectMs, it.ExpireMs));
            Assert.IsEmpty(it.Stats);
            CollectionAssert.AreEqual(new[] { new KeyValuePair<int, int>(5, 2) }, items[1].Stats);
            Same(listBytes, GroundMessages.Items(map, items), "GroundList mã hoá lại");
            byte[] add = V("s2c GroundAdd", Opcodes.S2C.GroundAdd).Bytes;
            (int addMap, List<GroundItemInfo> added) = GroundMessages.Items(add);
            Same(add, GroundMessages.Items(addMap, added), "GroundAdd mã hoá lại");
            byte[] remove = V("s2c GroundRemove", Opcodes.S2C.GroundRemove).Bytes;
            Assert.AreEqual((2, 77ul, GroundMessages.Expired), GroundMessages.Remove(remove));
            Same(remove, GroundMessages.Remove(2, 77, GroundMessages.Expired), "GroundRemove");
        }

        [Test]
        public void Gift_code_packets()
        {
            byte[] code = V("c2s GiftCode", Opcodes.C2S.GiftCode).Bytes;
            Assert.AreEqual("TANTHU", GiftMessages.GiftCode(code));
            Same(code, GiftMessages.GiftCode("TANTHU"), "GiftCode");
            byte[] ok = V("s2c GiftCodeResult", Opcodes.S2C.GiftCodeResult).Bytes;
            Assert.AreEqual((true, "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư"), GiftMessages.GiftCodeResult(ok));
            Same(ok, GiftMessages.GiftCodeResult(true, "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư"), "GiftCodeResult");
            byte[] bad = V("s2c GiftCodeResult(error)", Opcodes.S2C.GiftCodeResult).Bytes;
            Assert.AreEqual((false, "Mã không tồn tại"), GiftMessages.GiftCodeResult(bad));
            Same(bad, GiftMessages.GiftCodeResult(false, "Mã không tồn tại"), "GiftCodeResult lỗi");
            byte[] open = V("s2c GiftCodeOpen", Opcodes.S2C.GiftCodeOpen).Bytes;
            Assert.DoesNotThrow(() => GiftMessages.GiftCodeOpen(open));
            Same(open, GiftMessages.GiftCodeOpen(), "GiftCodeOpen rỗng");
        }

        /// <summary>DailyQuest (như s2c/1195): không giữ, đang giữ, vừa trả, tiến độ.</summary>
        [Test]
        public void Daily_quest_packets()
        {
            byte[] none = V("s2c DailyQuest(none)", Opcodes.S2C.DailyQuest).Bytes;
            Assert.AreEqual(DailyNews.KindNone, DailyMessages.Quest(none).Kind);
            Same(none, DailyMessages.Quest(new DailyNews { Kind = DailyNews.KindNone }), "DailyQuest không giữ");

            byte[] held = V("s2c DailyQuest", Opcodes.S2C.DailyQuest).Bytes;
            DailyNews q = DailyMessages.Quest(held);
            Assert.AreEqual((DailyNews.KindQuest, 116u, "Sử dụng vật phẩm", "Sử dụng %d vật phẩm trong trận đấu", 1u, 3u),
                (q.Kind, q.Id, q.Name, q.Text, q.Progress, q.Target));
            Assert.AreEqual("Sử dụng 1/3 vật phẩm trong trận đấu", DailyNews.Goal(q.Text, q.Progress, q.Target));
            Same(held, DailyMessages.Quest(q), "DailyQuest đang giữ");

            byte[] done = V("s2c DailyQuest(done)", Opcodes.S2C.DailyQuest).Bytes;
            DailyNews d = DailyMessages.Quest(done);
            Assert.AreEqual((DailyNews.KindDone, "Nhặt xu"), (d.Kind, d.Name));
            CollectionAssert.AreEqual(new[] { "727 kinh nghiệm", "590 xu" }, d.Rewards);
            Same(done, DailyMessages.Quest(d), "DailyQuest vừa trả");

            byte[] step = V("s2c DailyQuest(progress)", Opcodes.S2C.DailyQuest).Bytes;
            DailyNews p = DailyMessages.Quest(step);
            Assert.AreEqual((DailyNews.KindProgress, 218u, 2100u), (p.Kind, p.Progress, p.Target));
            Same(step, DailyMessages.Quest(p), "DailyQuest tiến độ");
        }

        [Test]
        public void Welfare_packets()
        {
            Assert.IsEmpty(V("c2s WelfareOpen", Opcodes.C2S.WelfareOpen).Bytes);
            Assert.IsEmpty(V("c2s WelfareCheckIn", Opcodes.C2S.WelfareCheckIn).Bytes);
            CollectionAssert.AreEqual(WelfareMessages.Empty(), V("c2s WelfareOpen", Opcodes.C2S.WelfareOpen).Bytes);
            byte[] claim = V("c2s WelfareClaim", Opcodes.C2S.WelfareClaim).Bytes;
            Assert.AreEqual((WelfareMessages.Online, 47u), WelfareMessages.Claim(claim));
            Same(claim, WelfareMessages.Claim(WelfareMessages.Online, 47), "WelfareClaim");
            byte[] all = V("c2s WelfareClaim(all)", Opcodes.C2S.WelfareClaim).Bytes;
            Same(all, WelfareMessages.Claim(WelfareMessages.Level, WelfareMessages.All), "WelfareClaim tất cả");

            byte[] info = V("s2c WelfareInfo", Opcodes.S2C.WelfareInfo).Bytes;
            WelfareInfo w = WelfareMessages.Info(info);
            Assert.AreEqual(("2026-11", true, 20, 30, 0x00080000u, 1795194000000ul), (w.Month, w.CheckedToday, w.Day, w.MonthDays, w.Days, w.ResetAt));
            Assert.AreEqual(2, w.Gifts.Count);
            Assert.AreEqual((1500ul, 0), (w.Gifts[0].Xu, w.Gifts[0].Items.Count));
            Assert.AreEqual((1u, "Bình máu nhỏ", 5), (w.Gifts[1].Items[0].ItemId, w.Gifts[1].Items[0].Name, w.Gifts[1].Items[0].Quantity));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, w.Parts.Select(p => p.Part).ToArray());
            WelfarePart month = w.Part(WelfareMessages.Month), level = w.Part(WelfareMessages.Level), online = w.Part(WelfareMessages.Online);
            Assert.AreEqual(("Điểm danh tháng", "2026-11", 1u), (month.Name, month.Period, month.Progress));
            Assert.AreEqual((299u, 7u, WelfareMessages.NotYet, "Bình nội lực nhỏ"), (month.Rows[0].Id, month.Rows[0].Need, month.Rows[0].Status, month.Rows[0].Gift.Items[0].Name));
            Assert.AreEqual(("Quà thăng cấp", "-", 12u, 2), (level.Name, level.Period, level.Progress, level.Rows.Count));
            Assert.AreEqual((303u, WelfareMessages.Claimed, 25000ul), (level.Rows[0].Id, level.Rows[0].Status, level.Rows[0].Gift.Xu));
            Assert.AreEqual(2, level.Rows[1].Gift.Items.Count);
            Assert.AreEqual(("Online mỗi ngày", "2026-11-20", 45u), (online.Name, online.Period, online.Progress));
            Assert.AreEqual((47u, 30u, WelfareMessages.Ready, 5000ul), (online.Rows[0].Id, online.Rows[0].Need, online.Rows[0].Status, online.Rows[0].Gift.Xu));
            Same(info, WelfareMessages.Info(w), "WelfareInfo");

            byte[] checkIn = V("s2c WelfareResult(check-in)", Opcodes.S2C.WelfareResult).Bytes;
            WelfareResult r = WelfareMessages.Result(checkIn);
            Assert.AreEqual((WelfareMessages.CheckIn, true, "Điểm danh ngày 20: nhận 5 Bình máu nhỏ", 1, 0), (r.What, r.Ok, r.Text, r.Pick, r.Claimed.Count));
            Same(checkIn, WelfareMessages.Result(r), "WelfareResult điểm danh");
            byte[] claimed = V("s2c WelfareResult(claim)", Opcodes.S2C.WelfareResult).Bytes;
            r = WelfareMessages.Result(claimed);
            Assert.AreEqual((WelfareMessages.Online, true, "Đã nhận 1 phần thưởng", WelfareMessages.NoPick), (r.What, r.Ok, r.Text, r.Pick));
            CollectionAssert.AreEqual(new[] { 47u }, r.Claimed);
            Same(claimed, WelfareMessages.Result(r), "WelfareResult nhận");
            byte[] refused = V("s2c WelfareResult(refused)", Opcodes.S2C.WelfareResult).Bytes;
            r = WelfareMessages.Result(refused);
            Assert.AreEqual((WelfareMessages.CheckIn, false, "Hôm nay bạn đã điểm danh", WelfareMessages.NoPick), (r.What, r.Ok, r.Text, r.Pick));
            Same(refused, WelfareMessages.Result(r), "WelfareResult từ chối");

            byte[] dots = V("s2c WelfareDots", Opcodes.S2C.WelfareDots).Bytes;
            Assert.AreEqual(WelfareMessages.DotOnline | WelfareMessages.DotCheckIn, WelfareMessages.Dots(dots));
            Same(dots, WelfareMessages.Dots(9), "WelfareDots");
            Assert.Throws<FormatException>(() => WelfareMessages.Dots(new byte[] { 9, 0 }), "thừa byte: End() báo lỗi");
        }

        [Test]
        public void Shop_packets()
        {
            byte[] open = V("c2s OpenShop", Opcodes.C2S.OpenShop).Bytes;
            Assert.AreEqual(4u, ShopMessages.OpenShop(open));
            Same(open, ShopMessages.OpenShop(4), "OpenShop");
            byte[] buy = V("c2s Buy", Opcodes.C2S.Buy).Bytes;
            Assert.AreEqual((4u, 65535, 2u, 3), ShopMessages.Buy(buy));
            Same(buy, ShopMessages.Buy(4, 65535, 2, 3), "Buy");
            byte[] sell = V("c2s Sell", Opcodes.C2S.Sell).Bytes;
            Assert.AreEqual((4u, 1, 2), ShopMessages.Sell(sell));
            Same(sell, ShopMessages.Sell(4, 1, 2), "Sell");

            byte[] bytes = V("s2c Shop", Opcodes.S2C.Shop).Bytes;
            ShopList list = ShopMessages.Shop(bytes);
            Assert.AreEqual(4u, list.Npc);
            Assert.AreEqual("Bà Bán Thuốc", list.NpcName);
            Assert.AreEqual(1, list.Shops.Count);
            ShopTab tab = list.Shops[0];
            Assert.AreEqual(65535, tab.Id);
            Assert.AreEqual("Cửa hàng", tab.Name);
            Assert.AreEqual((0u, false), (tab.PayItem, tab.Weekly));
            Assert.AreEqual(2, tab.Rows.Count);
            ShopRow row = tab.Rows[0];
            Assert.AreEqual((1u, 1u, "Bình máu nhỏ", ShopCurrency.Xu, 20ul, 5ul), (row.Slot, row.ItemId, row.Name, row.Currency, row.Price, row.SellPrice));
            Assert.AreEqual((0, 0), (row.Left, row.Limit), "không có đuôi giới hạn tuần");
            Assert.AreEqual("Bình nội lực nhỏ", tab.Rows[1].Name);
            Same(bytes, ShopMessages.Shop(list), "Shop mã hoá lại");

            // Cửa hàng trả bằng vật phẩm có giới hạn tuần: u32 vật phẩm trả sau tên, đuôi k = n cặp (còn lại, giới hạn).
            byte[] weekly = V("s2c ShopWeekly", Opcodes.S2C.Shop).Bytes;
            ShopList wl = ShopMessages.Shop(weekly);
            Assert.AreEqual(2, wl.Shops.Count);
            ShopTab ld = wl.Shops[0];
            Assert.AreEqual((14, "Cửa hàng Lôi Đài", 4u, true, 2), (ld.Id, ld.Name, ld.PayItem, ld.Weekly, ld.Rows.Count));
            ShopRow sword = ld.Rows[0], hat = ld.Rows[1];
            Assert.AreEqual((1000000003u, 3u, "Kiếm gỗ", ShopCurrency.Item, 3ul, 25ul, 2, 3),
                (sword.Slot, sword.ItemId, sword.Name, sword.Currency, sword.Price, sword.SellPrice, sword.Left, sword.Limit));
            Assert.AreEqual((1000000008u, 5u, "Nón lá", ShopCurrency.Item, 36ul, 1, 1), (hat.Slot, hat.ItemId, hat.Name, hat.Currency, hat.Price, hat.Left, hat.Limit));
            Assert.AreEqual((65535, 0u, false, 0), (wl.Shops[1].Id, wl.Shops[1].PayItem, wl.Shops[1].Weekly, wl.Shops[1].Rows[0].Limit));
            Same(weekly, ShopMessages.Shop(wl), "ShopWeekly mã hoá lại");

            // Đuôi k khác 0 và khác n là gói sai.
            byte[] bad = (byte[])weekly.Clone();
            int at = Array.IndexOf(bad, (byte)0x28) + 1; // sau u64 giá mua lại 40 của dòng cuối: u16 k = 2
            Assert.AreEqual((0, 2), ((int)bad[at], (int)bad[at + 1]), "chỗ của k");
            bad[at + 1] = 1;
            Assert.Throws<FormatException>(() => ShopMessages.Shop(bad), "k = 1 với 2 dòng");
        }

        [Test]
        public void Open_packets()
        {
            byte[] item = V("c2s OpenItem", Opcodes.C2S.OpenItem).Bytes;
            Assert.AreEqual(5, OpenMessages.OpenItem(item));
            Same(item, OpenMessages.OpenItem(5), "OpenItem");
            Assert.IsEmpty(V("c2s OpenFees", Opcodes.C2S.OpenFees).Bytes);
            byte[] fees = V("s2c OpenFees", Opcodes.S2C.OpenFees).Bytes;
            List<OpenFeeRow> rows = OpenMessages.OpenFees(fees);
            CollectionAssert.AreEqual(new[]
            {
                new OpenFeeRow(10003, 500, OpenFeeRow.Xu),
                new OpenFeeRow(5, 5000, OpenFeeRow.Xu),
            }, rows);
            Same(fees, OpenMessages.OpenFees(rows), "OpenFees");
            byte[] xu = V("s2c OpenResult", Opcodes.S2C.OpenResult).Bytes;
            var gotXu = new OpenResultRow(10003, 40, 326, 500, OpenFeeRow.Xu);
            Assert.AreEqual(gotXu, OpenMessages.OpenResult(xu));
            Same(xu, OpenMessages.OpenResult(gotXu), "OpenResult");
            byte[] stone = V("s2c OpenResult(item)", Opcodes.S2C.OpenResult).Bytes;
            var gotItem = new OpenResultRow(5, 10002, 1, 5000, OpenFeeRow.Xu);
            Assert.AreEqual(gotItem, OpenMessages.OpenResult(stone));
            Same(stone, OpenMessages.OpenResult(gotItem), "OpenResult món");
            byte[] many = V("c2s OpenItem(many)", Opcodes.C2S.OpenItem).Bytes;
            Assert.AreEqual((5, 30), OpenMessages.OpenItemMany(many));
            Same(many, OpenMessages.OpenItem(5, 30), "OpenItem mở nhiều");
            byte[] batch = V("s2c OpenBatch", Opcodes.S2C.OpenBatch).Bytes;
            OpenBatchRow b = OpenMessages.OpenBatch(batch);
            Assert.AreEqual((10003u, 30, 3, 1500ul, OpenFeeRow.Xu), (b.Item, b.Asked, b.Opened, b.Fee, b.Currency));
            CollectionAssert.AreEqual(new[] { new OpenBatchGift(40, 626, 0), new OpenBatchGift(10002, 1, 0) }, b.Gifts);
            Same(batch, OpenMessages.OpenBatch(b), "OpenBatch");
        }

        [Test]
        public void Chooser_packets()
        {
            byte[] boxes = V("s2c OpenChoosers", Opcodes.S2C.OpenChoosers).Bytes;
            List<OpenChooserRow> rows = OpenMessages.OpenChoosers(boxes);
            Assert.AreEqual(837u, rows.Single().Box);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, rows[0].Kinds, "vũ khí, áo, nón");
            Same(boxes, OpenMessages.OpenChoosers(rows), "OpenChoosers");
            Same(V("c2s OpenChoose", Opcodes.C2S.OpenChoose).Bytes, OpenMessages.Choose(5, 837, 1), "OpenChoose");

            byte[] pickers = V("s2c OpenPickers", Opcodes.S2C.OpenPickers).Bytes;
            List<OpenPickerRow> picks = OpenMessages.OpenPickers(pickers);
            Assert.AreEqual(915u, picks.Single().Box);
            CollectionAssert.AreEqual(new uint[] { 423, 424, 220, 799 }, picks[0].Gifts.Select(g => g.Item).ToArray(), "Slime, Chồn nhỏ, Huyết Thạch, cải trang");
            Assert.AreEqual((2, 3, 0), (picks[0].Gifts[2].Min, picks[0].Gifts[2].Max, picks[0].Gifts[2].Days), "2–3 Huyết Thạch");
            Assert.AreEqual((1, 1, 7), (picks[0].Gifts[3].Min, picks[0].Gifts[3].Max, picks[0].Gifts[3].Days), "cải trang 7 ngày");
            Same(pickers, OpenMessages.OpenPickers(picks), "OpenPickers");
            Same(V("c2s OpenPick", Opcodes.C2S.OpenPick).Bytes, OpenMessages.Pick(5, 915, 424), "OpenPick");
        }

        [Test]
        public void Friend_packets()
        {
            Assert.IsEmpty(V("c2s FriendList", Opcodes.C2S.FriendList).Bytes);
            byte[] add = V("c2s FriendAdd", Opcodes.C2S.FriendAdd).Bytes;
            Assert.AreEqual(1001UL, FriendMessages.FriendId(add));
            Same(add, FriendMessages.FriendId(1001), "FriendAdd");
            Same(V("c2s FriendRemove", Opcodes.C2S.FriendRemove).Bytes, FriendMessages.FriendId(1001), "FriendRemove");
            byte[] send = V("c2s Whisper", Opcodes.C2S.Whisper).Bytes;
            Assert.AreEqual((1001UL, "Chào cả nhà"), FriendMessages.WhisperSend(send));
            Same(send, FriendMessages.Whisper(1001, "Chào cả nhà"), "Whisper gửi");

            byte[] list = V("s2c Friends", Opcodes.S2C.Friends).Bytes;
            List<FriendRow> rows = FriendMessages.Friends(list);
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual((1001UL, CharName, 12, true), (rows[0].Id, rows[0].Name, rows[0].Level, rows[0].Online));
            Assert.AreEqual((1002UL, "Tiểu Long", 7, false), (rows[1].Id, rows[1].Name, rows[1].Level, rows[1].Online));
            Same(list, FriendMessages.Friends(rows), "Friends");
            byte[] none = V("s2c Friends(empty)", Opcodes.S2C.Friends).Bytes;
            Assert.IsEmpty(FriendMessages.Friends(none));
            Same(none, FriendMessages.Friends(new List<FriendRow>()), "Friends trống");

            byte[] heard = V("s2c Whisper", Opcodes.S2C.Whisper).Bytes;
            WhisperMessage m = FriendMessages.Whisper(heard);
            Assert.AreEqual((1002UL, "Tiểu Long", 1001UL, CharName, "Chào cả nhà"), (m.From, m.FromName, m.To, m.ToName, m.Text));
            Same(heard, FriendMessages.Whisper(m), "Whisper nhận");
        }

        [Test]
        public void Lucky_flip_packets()
        {
            byte[] flip = V("c2s LuckyFlip", Opcodes.C2S.LuckyFlip).Bytes;
            Assert.AreEqual((LuckyMessages.Single, 4), LuckyMessages.Flip(flip));
            Same(flip, LuckyMessages.Flip(LuckyMessages.Single, 4), "LuckyFlip");

            byte[] ok = V("s2c LuckyResult", Opcodes.S2C.LuckyResult).Bytes;
            LuckyResult r = LuckyMessages.Result(ok);
            Assert.AreEqual((true, LuckyMessages.Single, 4), (r.Ok, r.Mode, r.Cell));
            Assert.AreEqual(9, r.Board.Count);
            Assert.AreEqual((1u, 2u, true), (r.Board[0].ItemId, r.Board[0].Quantity, r.Board[0].Locked));
            Assert.AreEqual((2u, 1u, false), (r.Board[4].ItemId, r.Board[4].Quantity, r.Board[4].Locked));
            Assert.AreEqual((40u, "Xu", 1500u), (r.Board[2].ItemId, r.Board[2].Name, r.Board[2].Quantity));
            Assert.AreEqual(1, r.Rewards.Count);
            Assert.AreEqual(r.Board[4].Name, r.Rewards[0].Name);
            Assert.AreEqual("Bạn nhận được: " + r.Board[4].Name + " x1", r.Text);
            Assert.AreEqual(r.Text, LuckyBoard.ReceivedText(new[] { new LuckyBoard.Card(2, r.Rewards[0].Name, 1, false) }), "client ghép chữ như server");
            Same(ok, LuckyMessages.Result(r), "LuckyResult");

            byte[] refused = V("s2c LuckyResult(refused)", Opcodes.S2C.LuckyResult).Bytes;
            LuckyResult no = LuckyMessages.Result(refused);
            Assert.AreEqual((false, LuckyMessages.Batch, 8, 0, 0), (no.Ok, no.Mode, no.Cell, no.Board.Count, no.Rewards.Count));
            Assert.AreEqual("Cần ít nhất 10 Vé may mắn để lật x10", no.Text);
            Same(refused, LuckyMessages.Result(no), "LuckyResult không được");

            byte[] reached = V("s2c LuckyResult(milestone)", Opcodes.S2C.LuckyResult).Bytes;
            LuckyResult m = LuckyMessages.Result(reached);
            Assert.AreEqual(r.Text + "\nĐạt mốc 20 lượt: quà đã gửi vào Hòm thư", m.Text, "dòng mốc sau \\n");
            Assert.AreEqual(m.Text, r.Text + "\n" + LuckyBoard.MailedLine(20), "client ghép dòng mốc như server (nguồn giả)");
            Same(reached, LuckyMessages.Result(m), "LuckyResult vượt mốc");
        }

        [Test]
        public void Lucky_milestone_packets()
        {
            byte[] ask = V("c2s LuckyMilestones", Opcodes.C2S.LuckyMilestones).Bytes;
            Same(ask, LuckyMessages.MilestonesRequest(), "LuckyMilestones (C2S, rỗng)");

            byte[] on = V("s2c LuckyMilestones", Opcodes.S2C.LuckyMilestones).Bytes;
            LuckyEventInfo e = LuckyMessages.Milestones(on);
            const ulong start = 1_796_180_400_000;
            Assert.AreEqual((LuckyEventState.Running, start, start + 7 * 86_400_000UL, 23u), (e.State, e.StartMs, e.EndMs, e.Flips));
            Assert.AreEqual(2, e.Milestones.Count);
            LuckyMilestone first = e.Milestones[0], second = e.Milestones[1];
            Assert.AreEqual((1u, 20u, true, 2), (first.Id, first.Need, first.Sent, first.Items.Count), "mốc theo số lượt tăng dần");
            Assert.AreEqual((40u, "Xu", 5000u, false), (first.Items[0].ItemId, first.Items[0].Name, first.Items[0].Quantity, first.Items[0].Locked),
                "tiền luôn khoá 0");
            Assert.AreEqual((415u, 2u, true), (first.Items[1].ItemId, first.Items[1].Quantity, first.Items[1].Locked));
            Assert.AreEqual((2u, 50u, false), (second.Id, second.Need, second.Sent));
            Assert.AreEqual((2u, 3u, false), (second.Items[0].ItemId, second.Items[0].Quantity, second.Items[0].Locked));
            Assert.AreEqual((42u, 10u, false), (second.Items[1].ItemId, second.Items[1].Quantity, second.Items[1].Locked));
            Same(on, LuckyMessages.Milestones(e), "LuckyMilestones");

            byte[] off = V("s2c LuckyMilestones(off)", Opcodes.S2C.LuckyMilestones).Bytes;
            LuckyEventInfo none = LuckyMessages.Milestones(off);
            Assert.AreEqual((LuckyEventState.Off, 0ul, 0ul, 0u, 0), (none.State, none.StartMs, none.EndMs, none.Flips, none.Milestones.Count));
            Same(off, LuckyMessages.Milestones(LuckyEventInfo.Off), "LuckyMilestones tắt");
        }

        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        [Test]
        public void Auto_packets()
        {
            Same(V("c2s AutoOpen", Opcodes.C2S.Auto).Bytes, AutoMessages.OpenWindow(), "AutoOpen");
            byte[] start = V("c2s AutoStart", Opcodes.C2S.Auto).Bytes;
            Same(start, AutoMessages.Begin(new[] { 101, 102 }, 3), "AutoStart: ví dụ 01 0002 00000065 00000066 03 của game gốc");
            (int kind, List<int> mobs, int flags) = AutoMessages.Read(start);
            Assert.AreEqual((AutoMessages.Start, 3), (kind, flags));
            CollectionAssert.AreEqual(new[] { 101, 102 }, mobs);
            Same(V("c2s AutoStop", Opcodes.C2S.Auto).Bytes, AutoMessages.End(AutoMessages.StopNotice), "AutoStop");

            byte[] ok = V("s2c AutoStatus", Opcodes.S2C.AutoStatus).Bytes;
            AutoStatus st = AutoMessages.Status(ok);
            Assert.AreEqual((AutoMessages.Start, 0, "", true), (st.Kind, st.Code, st.Text, st.Running));
            Assert.AreEqual((3_723_000L, 1_800_000L, 3_600_000L, 10), (st.LeftMs, st.FreeUsedMs, st.FreeMaxMs, st.Level));
            Same(ok, AutoMessages.Status(st), "AutoStatus");

            byte[] refused = V("s2c AutoStatus(refused)", Opcodes.S2C.AutoStatus).Bytes;
            AutoStatus no = AutoMessages.Status(refused);
            Assert.AreEqual((2, "Đạt cấp 10 để dùng tự động.", false), (no.Code, no.Text, no.Running));
            Same(refused, AutoMessages.Status(no), "AutoStatus không được");
        }

        /// <summary>Client gửi chỉ số trong bảng lựa chọn của nó nên số lựa chọn mỗi hàng phải khớp bảng của server.</summary>
        [Test]
        public void Character_options_match_the_client_table()
        {
            byte[] bytes = V("s2c CharacterOptions", Opcodes.S2C.CharacterOptions).Bytes;
            List<OptionRow> rows = AuthMessages.CharacterOptions(bytes);
            Same(bytes, AuthMessages.CharacterOptions(rows), "CharacterOptions mã hoá lại");
            CharacterOptionSet local = CharacterOptionSet.Default();
            Assert.AreEqual(CharacterOptionSet.Rows, rows.Count);
            for (int row = 0; row < rows.Count; row++)
            {
                Assert.AreEqual(CharacterOptionSpec.Titles[row], rows[row].Title);
                Assert.AreEqual(local.Count(row, CharacterChoice.Male), rows[row].Choices.Count, $"Số lựa chọn {rows[row].Title} (nam)");
                Assert.AreEqual(local.Count(row, CharacterChoice.Female), rows[row].Choices.Count, $"Số lựa chọn {rows[row].Title} (nữ)");
            }
            CollectionAssert.AreEqual(CharacterOptionSpec.ElementNames, rows[CharacterOptionSet.Element].Choices.Select(c => c.name).ToArray());
        }
    }
}
