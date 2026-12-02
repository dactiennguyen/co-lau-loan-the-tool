using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Games.Core.Auth;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// So gói C# với vector byte server Rust sinh ra (game-server/tests/vectors/protocol.txt, từ
    /// game-server/crates/server/src/packets/vectors.rs): giải mã đúng giá trị mẫu, mã hoá lại ra đúng byte. Server đổi
    /// gói hay thêm vector mà client chưa theo thì test này đỏ.
    /// </summary>
    public class NetVectorTests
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
            "c2s Hello", "s2c Welcome", "c2s Ping", "s2c Pong", "s2c Error", "s2c Kicked", "frame Login",
            "c2s Register", "c2s Login", "c2s EnterGame", "c2s CharacterOptions", "c2s CreateCharacter",
            "s2c RegisterResult(ok)", "s2c LoginResult(fail)", "s2c EnterResult(none)", "s2c EnterResult(yes)",
            "s2c CharacterOptions", "s2c CreateResult(ok)", "s2c CreateResult(fail)", "s2c CharacterInfo",
            "c2s Move", "c2s UsePortal", "c2s TalkNpc", "s2c Position", "s2c Map(layout)", "s2c Map(no layout)", "s2c Mobs",
            "s2c NpcSay", "s2c Quests", "s2c QuestDone", "s2c Notice",
        };

        [Test]
        public void Every_vector_has_a_client_case()
        {
            CollectionAssert.AreEquivalent(Covered, Vectors.Keys.ToArray());
        }

        [Test]
        public void Session_packets()
        {
            Same(V("c2s Hello", Opcodes.C2S.Hello).Bytes, SessionMessages.Hello(), "Hello");
            (int version, string name) = SessionMessages.Welcome(V("s2c Welcome", Opcodes.S2C.Welcome).Bytes);
            Assert.AreEqual(Opcodes.ProtocolVersion, version);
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
        }

        [Test]
        public void Mobs_npc_quests_and_notices()
        {
            byte[] mobsBytes = V("s2c Mobs", Opcodes.S2C.Mobs).Bytes;
            List<MobInfo> mobs = WorldMessages.Mobs(mobsBytes);
            Assert.AreEqual(5, mobs.Count);
            Assert.AreEqual(1u, mobs[0].Spawn);
            Assert.AreEqual("Lợn Rừng", mobs[0].Name);
            Assert.AreEqual(MobInfo.Ready, mobs[0].State);
            Same(mobsBytes, WorldMessages.Mobs(mobs), "Mobs mã hoá lại");

            byte[] say = V("s2c NpcSay", Opcodes.S2C.NpcSay).Bytes;
            Assert.AreEqual((2001u, "Trưởng Làng", "Chào con.\nHãy giúp ta."), WorldMessages.NpcSay(say));
            Same(say, WorldMessages.NpcSay(2001, "Trưởng Làng", "Chào con.\nHãy giúp ta."), "NpcSay mã hoá lại");

            byte[] questBytes = V("s2c Quests", Opcodes.S2C.Quests).Bytes;
            List<QuestInfo> quests = WorldMessages.Quests(questBytes);
            Assert.AreEqual(2, quests.Count);
            Assert.AreEqual(1u, quests[0].Id);
            Assert.AreEqual("Ngày Đầu Ở Làng", quests[0].Name);
            Assert.Greater(quests[0].Steps.Count, 0);
            Same(questBytes, WorldMessages.Quests(quests), "Quests mã hoá lại");

            byte[] done = V("s2c QuestDone", Opcodes.S2C.QuestDone).Bytes;
            (uint id, string name, string[] rewards) = WorldMessages.QuestDone(done);
            Assert.AreEqual(7u, id);
            Assert.AreEqual("Ngày Đầu", name);
            CollectionAssert.AreEqual(new[] { "100 kinh nghiệm", "500 Xu" }, rewards);
            Same(done, WorldMessages.QuestDone(id, name, rewards), "QuestDone mã hoá lại");

            Assert.AreEqual("Chưa lại gần NPC", WorldMessages.Notice(V("s2c Notice", Opcodes.S2C.Notice).Bytes));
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
