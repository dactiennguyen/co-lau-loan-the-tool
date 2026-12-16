using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Net;

namespace Games.Core.Players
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
        /// <summary>Máu và máu tối đa (sau đồ, chỉ số) cho thẻ mục tiêu "tên lv cấp: máu/máu tối đa", như <c>sqcc.t</c>,
        /// <c>sqcc.s</c> của bản ghi <c>s2c/1167</c> game gốc (giao thức 16; đổi bằng PlayerHp).</summary>
        public uint Hp, HpMax;
        public PlayerLook Look = new PlayerLook();
    }

    /// <summary>
    /// Thú cưng và đồ đang mặc của người chơi khác (đuôi của Players, PlayerEnter và gói PlayerLook), như bản ghi
    /// <c>s2c/1167</c> của game gốc (docs/app/map-players.md#đồ-người-khác).
    /// </summary>
    public sealed class PlayerLook
    {
        /// <summary>Mã hình thú cưng (9300…9399), 0 là không có.</summary>
        public int Pet;
        /// <summary>Mã tấm hình nón, áo, vũ khí, cánh (<c>graphic</c>); ≤ 0 là không mặc.</summary>
        public int Hat, Clothing, Weapon, Wing;
        /// <summary>Loại hào quang 0…4.</summary>
        public int Aura;
        public int WeaponPlus;
        /// <summary>Hệ của vũ khí (1, 2, 4; 0 không hệ), −1 khi không cầm vũ khí.</summary>
        public int WeaponElement = -1;
        public bool HideHat;
        /// <summary>Danh hiệu còn hạn: mã vật phẩm danh hiệu (723…726, 804…815), 0 là không có (giao thức 13,
        /// game-server/docs/rules/arena.md#danh-hiệu).</summary>
        public int Title;
    }

    /// <summary>Một tin chat server gửi (S2C 55).</summary>
    public sealed class ChatMessage
    {
        /// <summary>Kênh: 0 bản đồ, 1 thế giới, 3 sứ quân (client gửi được ba kênh này), 2 tin của server. Kênh sứ quân: người gửi
        /// mã 0, tên rỗng là dòng hệ thống của sứ quân (game-server/docs/rules/clan.md#chat-sứ-quân).</summary>
        public const int Map = 0, World = 1, Server = 2, Clan = 3;

        /// <summary>Tên người gửi của tin server chỉ vào khung chat, không lên thanh tin chạy (tin boss bản đồ). Server gửi tin
        /// thường với tên trống.</summary>
        public const string ChatOnly = "chat";

        public int Channel;
        /// <summary>Mã nhân vật gửi; 0 là server.</summary>
        public ulong From;
        public string Name = "", Text = "";

        /// <summary>Mã người nói của chính mình cho bóng chat.</summary>
        public const int HeroSpeaker = -1;

        /// <summary>Người nói của một tin server cho bóng chat (docs/app/map-players.md#bóng-chat-trên-bản-đồ): chỉ kênh bản đồ
        /// (Lân cận); mã có trong người khác thì là người đó, không có mà tên trùng tên mình thì là mình (server gửi lại cho người
        /// gửi, gói Players không có chính mình); null: không bóng.</summary>
        public static int? Speaker(ChatMessage m, IReadOnlyDictionary<ulong, PlayerInfo> others, string heroName)
        {
            if (m == null || m.Channel != Map || m.From == 0) return null;
            if (others != null && others.ContainsKey(m.From)) return (int)m.From;
            if (!string.IsNullOrEmpty(heroName) && m.Name == heroName) return HeroSpeaker;
            return (int)m.From;
        }
    }

    /// <summary>
    /// Gói nhiều người chơi và chat (bước 5 của docs/remake/client-server-plan.md). Bố cục: game-server/README.md; luật:
    /// game-server/docs/rules/multiplayer.md, chat.md; vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class PlayerMessages
    {
        internal static PlayerInfo ReadPlayer(PacketReader r)
        {
            var p = new PlayerInfo { Id = r.U64(), Name = r.Str(), Level = r.U16(), Element = r.U8() };
            p.Appearance = r.Raw(CharacterBlock.Choices);
            p.X = r.U16();
            p.Y = r.U16();
            p.Battle = r.U8() == 1;
            p.State = r.U8();
            p.FacingRight = r.U8() == 1;
            p.Hp = r.U32();
            p.HpMax = r.U32();
            p.Look = ReadLook(r);
            return p;
        }

        internal static PlayerLook ReadLook(PacketReader r) => new PlayerLook
        {
            Pet = r.U16(), Hat = (int)r.U32(), Clothing = (int)r.U32(), Weapon = (int)r.U32(), Wing = (int)r.U32(), Aura = (int)r.U32(),
            WeaponPlus = r.U8(), WeaponElement = (sbyte)r.U8(), HideHat = r.U8() == 1, Title = r.U16(),
        };

        internal static PacketWriter WriteLook(PacketWriter w, PlayerLook l) =>
            w.U16(l.Pet).U32((uint)l.Hat).U32((uint)l.Clothing).U32((uint)l.Weapon).U32((uint)l.Wing).U32((uint)l.Aura).U8(l.WeaponPlus)
                .U8(l.WeaponElement).U8(l.HideHat ? 1 : 0).U16(l.Title);

        internal static PacketWriter WritePlayer(PacketWriter w, PlayerInfo p) =>
            WriteLook(w.U64(p.Id).Str(p.Name).U16(p.Level).U8(p.Element).Raw(p.Appearance).U16(p.X).U16(p.Y).U8(p.Battle ? 1 : 0).U8(p.State)
                .U8(p.FacingRight ? 1 : 0).U32(p.Hp).U32(p.HpMax), p.Look ?? new PlayerLook());

        /// <summary>Players (S2C 50): <c>u16 n</c>, n người (<c>u64 mã, str tên, u16 cấp, u8 hệ, 6 × u8 ngoại hình, u16 x,
        /// u16 y, u8 trong trận, u8 trạng thái, u8 hướng, u32 máu, u32 máu tối đa</c>, rồi đồ như PlayerLook: <c>u16 thú cưng, i32 nón, i32 áo, i32 vũ khí,
        /// i32 cánh, i32 hào quang, u8 cường hoá vũ khí, i8 hệ vũ khí, u8 Ẩn Nón, u16 danh hiệu</c>). Cả danh sách người trong khu lúc vào bản đồ,
        /// qua cổng, đổi khu (không có mình).</summary>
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

        /// <summary>PlayerUpdate (S2C 54): <c>u64 mã, u16 cấp, u8 trong trận</c>.</summary>
        public static (ulong id, int level, bool battle) PlayerUpdate(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U64(), r.U16(), r.U8() == 1);
            r.End();
            return v;
        }

        public static byte[] PlayerUpdate(ulong id, int level, bool battle) => new PacketWriter().U64(id).U16(level).U8(battle ? 1 : 0).ToArray();

        /// <summary>PlayerHp (S2C 58): <c>u64 mã, u32 máu, u32 máu tối đa</c>. Khi máu hay máu tối đa của người đó đổi (hết trận,
        /// uống bình, lên cấp, đổi đồ, cộng điểm…).</summary>
        public static (ulong id, uint hp, uint hpMax) PlayerHp(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U64(), r.U32(), r.U32());
            r.End();
            return v;
        }

        public static byte[] PlayerHp(ulong id, uint hp, uint hpMax) => new PacketWriter().U64(id).U32(hp).U32(hpMax).ToArray();

        /// <summary>PlayerLook (S2C 57): <c>u64 mã</c> rồi đồ như đuôi của Players. Khi người đó mặc, cởi đồ hay thú cưng,
        /// cường hoá vũ khí.</summary>
        public static (ulong id, PlayerLook look) PlayerLookOf(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U64(), ReadLook(r));
            r.End();
            return v;
        }

        public static byte[] PlayerLookOf(ulong id, PlayerLook look) => WriteLook(new PacketWriter().U64(id), look).ToArray();

        /// <summary>Chat (C2S 50): <c>u8 kênh (0 bản đồ, 1 thế giới, 3 sứ quân), str nội dung</c>.</summary>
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
