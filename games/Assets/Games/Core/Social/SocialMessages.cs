using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Players;

namespace Games.Core.Social
{
    /// <summary>Lệnh của ChatBlock (C2S 231), dội lại trong ChatBlocks (S2C 231); số như <c>c2s/1284</c> của game gốc.</summary>
    public enum BlockOp
    {
        List = 0,
        Block = 1,
        Unblock = 2,
    }

    /// <summary>Lý do báo cáo (C2S 232); số như <c>c2s/1285</c> (clinit <c>com.g.d.sql</c>).</summary>
    public enum ReportReason
    {
        Other = 0,
        Spam = 1,
        Insult = 2,
        Scam = 3,
    }

    /// <summary>
    /// Xem thông tin mở từ đâu (byte cuối PlayerInfo C2S 230). Game gốc: menu người chơi gửi <c>c2s/9</c> theo tên, chỉ người đang
    /// online; dòng Bảng xếp hạng gửi <c>c2s/1255</c> theo mã, xem được cả người offline (game-server/docs/rules/social.md#xem-thông-tin).
    /// </summary>
    public enum InfoFrom
    {
        Map = 0,
        Ranking = 1,
    }

    /// <summary>Một người trong danh sách chặn chat.</summary>
    public sealed class BlockedPlayer
    {
        public ulong Id;
        public string Name = "";
    }

    /// <summary>Gói ChatBlocks: lệnh dội lại, được hay không, lời server (rỗng khi được), cả danh sách chặn sau lệnh.</summary>
    public sealed class BlockReply
    {
        public BlockOp Op;
        public bool Ok;
        public string Text = "";
        public List<BlockedPlayer> List = new List<BlockedPlayer>();
    }

    /// <summary>Gói ReportResult: được hay không, lời server (rỗng khi được).</summary>
    public sealed class ReportReply
    {
        public bool Ok;
        public string Text = "";
    }

    /// <summary>
    /// Bảng "Thông tin" của một người chơi (gói PlayerInfo S2C 230, như <c>s2c/9</c> byte 0x6b của game gốc). Tiềm năng theo
    /// thứ tự server: Cường Lực, Thân Pháp, Nội Lực, Thể Lực.
    /// </summary>
    public sealed class PlayerSheet
    {
        public const int Potentials = 4;

        public ulong Id;
        /// <summary>false: người đó không trong game, các trường còn lại trống.</summary>
        public bool Found;
        public CharacterBlock Character = new CharacterBlock();
        public uint Hp, MaxHp;
        public ulong Exp, ExpNext;
        /// <summary>Tiềm năng gốc (hệ, điểm đã cộng, Thể Lực theo cấp).</summary>
        public uint[] Base = new uint[Potentials];
        /// <summary>Phần đồ cộng (tổng trừ gốc).</summary>
        public uint[] Gear = new uint[Potentials];
        public uint Attack, Defense, Accuracy, Evasion, Crit;
        public PlayerLook Look = new PlayerLook();
        public List<ItemRow> Equipment = new List<ItemRow>();
        /// <summary>Độ bền của món đang mặc có độ bền tối đa > 0 (ô như <see cref="Equipment"/>, chỗ luôn <see cref="DurabilityRow.Worn"/>).</summary>
        public List<DurabilityRow> Durability = new List<DurabilityRow>();
        /// <summary>Thưởng đúng hệ, bộ cùng hệ của món đang mặc có dòng nào đó, tính theo người được xem (ô như <see cref="Equipment"/>).</summary>
        public List<GearBonusRow> Bonus = new List<GearBonusRow>();
        /// <summary>Danh vọng (giao thức 13, game-server/docs/rules/arena.md#danh-vọng); danh hiệu ở <see cref="PlayerLook.Title"/>.</summary>
        public uint Fame;
        /// <summary>Người đó đang Ẩn Chỉ Số (gói StatsHidden ngay trước PlayerInfo): máu, tiềm năng, chỉ số, danh vọng server gửi là 0.</summary>
        public bool StatsHidden;

        /// <summary>Tiềm năng tổng (gốc + đồ) của ô <paramref name="server"/> theo thứ tự server.</summary>
        public uint Total(int server) => Base[server] + Gear[server];
    }

    /// <summary>
    /// Gói Xem thông tin, Chặn chat, Báo cáo (game-server/docs/rules/social.md; bố cục ở game-server/README.md). Vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class SocialMessages
    {
        /// <summary>PlayerInfo (C2S 230): <c>u64 mã nhân vật, u8 nguồn</c> (<see cref="InfoFrom"/>).</summary>
        public static byte[] PlayerInfoRequest(ulong id, InfoFrom from) => new PacketWriter().U64(id).U8((int)from).ToArray();

        public static (ulong id, InfoFrom from) PlayerInfoRequest(byte[] payload)
        {
            var r = new PacketReader(payload);
            ulong id = r.U64();
            var from = (InfoFrom)r.U8();
            r.End();
            return (id, from);
        }

        /// <summary>
        /// PlayerInfo (S2C 230): <c>u64 mã, u8 có</c>; có = 1 thì nhân vật (<c>str tên, u8 hệ, u16 cấp, 6 × u8 ngoại hình</c>),
        /// <c>u32 máu, u32 máu tối đa, u64 kinh nghiệm, u64 kinh nghiệm lên cấp, 4 × u32 tiềm năng gốc, 4 × u32 phần đồ cộng,
        /// u32 tấn công, u32 phòng thủ, u32 chính xác, u32 né tránh, u32 chí mạng</c>, đuôi đồ như PlayerLook, đồ đang mặc như
        /// Equipment, rồi <c>u8 n, n × {u8 ô, u32 độ bền, u32 độ bền tối đa}</c>, rồi <c>u8 n, n ×</c> GearBonus của đồ đang mặc
        /// (từ giao thức 6), rồi <c>u32 danh vọng</c> (giao thức 13; danh hiệu ở đuôi đồ).
        /// </summary>
        public static PlayerSheet PlayerInfo(byte[] payload)
        {
            var r = new PacketReader(payload);
            var s = new PlayerSheet { Id = r.U64(), Found = r.U8() == 1 };
            if (s.Found)
            {
                s.Character = CharacterBlock.Read(r);
                s.Hp = r.U32();
                s.MaxHp = r.U32();
                s.Exp = r.U64();
                s.ExpNext = r.U64();
                for (int i = 0; i < PlayerSheet.Potentials; i++) s.Base[i] = r.U32();
                for (int i = 0; i < PlayerSheet.Potentials; i++) s.Gear[i] = r.U32();
                s.Attack = r.U32();
                s.Defense = r.U32();
                s.Accuracy = r.U32();
                s.Evasion = r.U32();
                s.Crit = r.U32();
                s.Look = PlayerMessages.ReadLook(r);
                s.Equipment = CharacterMessages.ReadEquipment(r);
                int n = r.U8();
                for (int i = 0; i < n; i++) s.Durability.Add(new DurabilityRow(DurabilityRow.Worn, r.U8(), r.U32(), r.U32()));
                n = r.U8();
                for (int i = 0; i < n; i++) s.Bonus.Add(CharacterMessages.ReadGearBonus(r));
                s.Fame = r.U32();
            }
            r.End();
            return s;
        }

        public static byte[] PlayerInfo(PlayerSheet s)
        {
            var w = new PacketWriter().U64(s.Id).U8(s.Found ? 1 : 0);
            if (!s.Found) return w.ToArray();
            s.Character.Write(w).U32(s.Hp).U32(s.MaxHp).U64(s.Exp).U64(s.ExpNext);
            foreach (uint v in s.Base) w.U32(v);
            foreach (uint v in s.Gear) w.U32(v);
            w.U32(s.Attack).U32(s.Defense).U32(s.Accuracy).U32(s.Evasion).U32(s.Crit);
            PlayerMessages.WriteLook(w, s.Look);
            CharacterMessages.WriteEquipment(w, s.Equipment).U8(s.Durability.Count);
            foreach (DurabilityRow d in s.Durability) w.U8(d.Slot).U32(d.Current).U32(d.Max);
            w.U8(s.Bonus.Count);
            foreach (GearBonusRow b in s.Bonus) CharacterMessages.WriteGearBonus(w, b);
            return w.U32(s.Fame).ToArray();
        }

        /// <summary>ChatBlock (C2S 231): <c>u8 lệnh</c>; chặn, bỏ chặn thêm <c>u64 mã nhân vật</c>.</summary>
        public static byte[] ChatBlock(BlockOp op, ulong id = 0)
        {
            var w = new PacketWriter().U8((int)op);
            if (op != BlockOp.List) w.U64(id);
            return w.ToArray();
        }

        public static (BlockOp op, ulong id) ChatBlock(byte[] payload)
        {
            var r = new PacketReader(payload);
            var op = (BlockOp)r.U8();
            ulong id = op == BlockOp.List ? 0 : r.U64();
            r.End();
            return (op, id);
        }

        /// <summary>ChatBlocks (S2C 231): <c>u8 lệnh, u8 kết quả (0 được), str lời, u16 n, n × {u64 mã, str tên}</c>.</summary>
        public static BlockReply ChatBlocks(byte[] payload)
        {
            var r = new PacketReader(payload);
            var b = new BlockReply { Op = (BlockOp)r.U8(), Ok = r.U8() == 0, Text = r.Str() };
            int n = r.U16();
            for (int i = 0; i < n; i++) b.List.Add(new BlockedPlayer { Id = r.U64(), Name = r.Str() });
            r.End();
            return b;
        }

        public static byte[] ChatBlocks(BlockReply b)
        {
            var w = new PacketWriter().U8((int)b.Op).U8(b.Ok ? 0 : 1).Str(b.Text).U16(b.List.Count);
            foreach (BlockedPlayer p in b.List) w.U64(p.Id).Str(p.Name);
            return w.ToArray();
        }

        /// <summary>Report (C2S 232): <c>u64 mã nhân vật, u8 lý do</c>.</summary>
        public static byte[] Report(ulong id, ReportReason reason) => new PacketWriter().U64(id).U8((int)reason).ToArray();

        public static (ulong id, ReportReason reason) Report(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U64(), (ReportReason)r.U8());
            r.End();
            return v;
        }

        /// <summary>ReportResult (S2C 232): <c>u8 kết quả (0 được), str lời</c>.</summary>
        public static ReportReply ReportResult(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new ReportReply { Ok = r.U8() == 0, Text = r.Str() };
            r.End();
            return v;
        }

        public static byte[] ReportResult(ReportReply v) => new PacketWriter().U8(v.Ok ? 0 : 1).Str(v.Text ?? "").ToArray();

        /// <summary>Thứ tự bốn ô của hộp Báo cáo (clinit <c>com.g.d.sql</c> 0x293f994): Spam, Xúc phạm, Lừa đảo, Khác.</summary>
        public static readonly IReadOnlyList<ReportReason> DialogOrder =
            Array.AsReadOnly(new[] { ReportReason.Spam, ReportReason.Insult, ReportReason.Scam, ReportReason.Other });
    }
}
