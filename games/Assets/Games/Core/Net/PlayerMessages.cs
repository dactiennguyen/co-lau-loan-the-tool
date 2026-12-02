using System.Collections.Generic;

namespace Games.Core.Net
{
    /// <summary>
    /// Một người chơi khác cùng bản đồ, cùng khu (Players, PlayerEnter). <see cref="X"/>, <see cref="Y"/> là chỗ chân, đơn
    /// vị server (như Move). Ngoại hình theo thứ tự của <see cref="CharacterBlock.Appearance"/>.
    /// </summary>
    public sealed class PlayerInfo
    {
        public ulong Id;
        public string Name = "";
        public int Level;
        public int Element;
        public byte[] Appearance = new byte[CharacterBlock.Choices];
        public int X, Y;
        public bool Battle;
        /// <summary>Trạng thái di chuyển như Move (<c>PlayerTrackSpec</c>).</summary>
        public int State;
        public bool FacingRight;
        /// <summary>Mã hình thú cưng đang mặc (9300…9399), 0 là không có.</summary>
        public int Pet;
    }

    /// <summary>Một tin chat server gửi (S2C 55).</summary>
    public sealed class ChatMessage
    {
        /// <summary>Kênh: 0 bản đồ, 1 thế giới (client gửi được hai kênh này), 2 tin của server.</summary>
        public const int Map = 0, World = 1, Server = 2;

        public int Channel;
        /// <summary>Mã nhân vật gửi; 0 là server.</summary>
        public ulong From;
        public string Name = "", Text = "";
    }

    /// <summary>
    /// Gói nhiều người chơi và chat (bước 5 của docs/remake/client-server-plan.md). Bố cục: game-server/README.md; luật:
    /// game-server/docs/rules/multiplayer.md, chat.md; vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class PlayerMessages
    {
        static PlayerInfo ReadPlayer(PacketReader r)
        {
            var p = new PlayerInfo { Id = r.U64(), Name = r.Str(), Level = r.U16(), Element = r.U8() };
            p.Appearance = r.Raw(CharacterBlock.Choices);
            p.X = r.U16();
            p.Y = r.U16();
            p.Battle = r.U8() == 1;
            p.State = r.U8();
            p.FacingRight = r.U8() == 1;
            p.Pet = r.U16();
            return p;
        }

        static PacketWriter WritePlayer(PacketWriter w, PlayerInfo p) =>
            w.U64(p.Id).Str(p.Name).U16(p.Level).U8(p.Element).Raw(p.Appearance).U16(p.X).U16(p.Y).U8(p.Battle ? 1 : 0).U8(p.State)
                .U8(p.FacingRight ? 1 : 0).U16(p.Pet);

        /// <summary>Players (S2C 50): <c>u16 n</c>, n người (<c>u64 mã, str tên, u16 cấp, u8 hệ, 6 × u8 ngoại hình, u16 x,
        /// u16 y, u8 trong trận, u8 trạng thái, u8 hướng, u16 thú cưng</c>). Cả danh sách người trong khu lúc vào bản đồ, qua cổng, đổi khu
        /// (không có mình).</summary>
        public static List<PlayerInfo> Players(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var list = new List<PlayerInfo>(n);
            for (int i = 0; i < n; i++) list.Add(ReadPlayer(r));
            r.End();
            return list;
        }

        public static byte[] Players(IReadOnlyList<PlayerInfo> list)
        {
            var w = new PacketWriter().U16(list.Count);
            foreach (PlayerInfo p in list) WritePlayer(w, p);
            return w.ToArray();
        }

        /// <summary>PlayerEnter (S2C 51): một người như trong Players.</summary>
        public static PlayerInfo PlayerEnter(byte[] payload)
        {
            var r = new PacketReader(payload);
            PlayerInfo p = ReadPlayer(r);
            r.End();
            return p;
        }

        public static byte[] PlayerEnter(PlayerInfo p) => WritePlayer(new PacketWriter(), p).ToArray();

        /// <summary>PlayerLeave (S2C 52): <c>u64 mã</c>.</summary>
        public static ulong PlayerLeave(byte[] payload)
        {
            var r = new PacketReader(payload);
            ulong id = r.U64();
            r.End();
            return id;
        }

        public static byte[] PlayerLeave(ulong id) => new PacketWriter().U64(id).ToArray();

        /// <summary>PlayerMove (S2C 53): <c>u64 mã, u16 x, u16 y, u8 trạng thái, u8 hướng</c>.</summary>
        public static (ulong id, int x, int y, int state, bool facingRight) PlayerMove(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U64(), r.U16(), r.U16(), r.U8(), r.U8() == 1);
            r.End();
            return v;
        }

        public static byte[] PlayerMove(ulong id, int x, int y, int state, bool facingRight) =>
            new PacketWriter().U64(id).U16(x).U16(y).U8(state).U8(facingRight ? 1 : 0).ToArray();

        /// <summary>PlayerUpdate (S2C 54): <c>u64 mã, u16 cấp, u8 trong trận, u16 thú cưng</c>.</summary>
        public static (ulong id, int level, bool battle, int pet) PlayerUpdate(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U64(), r.U16(), r.U8() == 1, r.U16());
            r.End();
            return v;
        }

        public static byte[] PlayerUpdate(ulong id, int level, bool battle, int pet) =>
            new PacketWriter().U64(id).U16(level).U8(battle ? 1 : 0).U16(pet).ToArray();

        /// <summary>Chat (C2S 50): <c>u8 kênh (0 bản đồ, 1 thế giới), str nội dung</c>.</summary>
        public static byte[] SendChat(int channel, string text) => new PacketWriter().U8(channel).Str(text ?? "").ToArray();

        /// <summary>Chat (S2C 55): <c>u8 kênh, u64 người gửi (0 là server), str tên, str nội dung</c>. Người gửi cũng nhận lại tin
        /// của mình (chữ server đã làm sạch).</summary>
        public static ChatMessage Chat(byte[] payload)
        {
            var r = new PacketReader(payload);
            var m = new ChatMessage { Channel = r.U8(), From = r.U64(), Name = r.Str(), Text = r.Str() };
            r.End();
            return m;
        }

        public static byte[] Chat(ChatMessage m) => new PacketWriter().U8(m.Channel).U64(m.From).Str(m.Name).Str(m.Text).ToArray();
    }
}
