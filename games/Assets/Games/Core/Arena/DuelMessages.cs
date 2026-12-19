using Games.Core.Battle.Net;
using Games.Core.Net;
using Games.Core.Players;

namespace Games.Core.Arena
{
    /// <summary>Hai ô của hộp gửi lời mời: "Cho xem" và "Không dùng kỹ năng".</summary>
    public struct DuelFlags
    {
        public bool Watch, NoSkills;

        public DuelFlags(bool watch, bool noSkills)
        {
            Watch = watch;
            NoSkills = noSkills;
        }
    }

    /// <summary>Lời mời khiêu chiến tới mình (DuelInvited), như <c>s2c/17</c> của game gốc.</summary>
    public sealed class DuelInvitation
    {
        public ulong Id;
        public ulong From;
        public string Name = "";
        public int Level;
        public uint Wins, Losses;
        public DuelFlags Flags;
        /// <summary>Giây còn lại trước khi lời mời hết hạn.</summary>
        public int Seconds;
        /// <summary>Phần thưởng (DuelPrizeInvited); null là khiêu chiến thường.</summary>
        public DuelPrize? Prize;
    }

    /// <summary>Trận khiêu chiến bắt đầu (DuelStart): đối thủ (như một người của Players), hai ô của lời mời và phần BattleStart nhìn từ
    /// phía mình (mình luôn là bên 0).</summary>
    public sealed class DuelStartInfo
    {
        public ulong Id;
        public PlayerInfo Foe = new PlayerInfo();
        public DuelFlags Flags;
        public BattleStartInfo Battle = new BattleStartInfo();
    }

    /// <summary>Câu chat trong trận khiêu chiến (S2C BattleChat): người nói, bên theo phía mình (0 dưới, 1 trên), chữ đã làm sạch.</summary>
    public sealed class BattleChatLine
    {
        public ulong From;
        public int Side;
        public string Text = "";
    }

    /// <summary>
    /// Gói Khiêu chiến ở Đấu Trường (game-server/README.md, bảng giao thức; luật: game-server/docs/rules/arena.md). Vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class DuelMessages
    {
        /// <summary>DuelInvite (C2S 220): <c>str tên, u8 cho xem, u8 không dùng kỹ năng</c>.</summary>
        public static byte[] Invite(string name, DuelFlags flags) =>
            new PacketWriter().Str(name ?? "").U8(flags.Watch ? 1 : 0).U8(flags.NoSkills ? 1 : 0).ToArray();

        /// <summary>DuelInvite có phần thưởng: thêm <c>u8 loại tiền, u64 số mỗi bên góp</c>. Chỉ gửi sau khi nhận DuelPrizeRules: server cũ
        /// coi byte thừa là sai bố cục.</summary>
        public static byte[] Invite(string name, DuelFlags flags, DuelPrize prize) =>
            new PacketWriter().Str(name ?? "").U8(flags.Watch ? 1 : 0).U8(flags.NoSkills ? 1 : 0).U8(prize.Currency).U64(prize.Stake).ToArray();

        /// <summary>DuelAnswer (C2S 221): <c>u64 mã lời mời, u8 đồng ý</c>.</summary>
        public static byte[] Answer(ulong id, bool accept) => new PacketWriter().U64(id).U8(accept ? 1 : 0).ToArray();

        /// <summary>DuelInvited (S2C 220): <c>u64 mã lời mời, u64 mã người mời, str tên, u16 cấp, u32 thắng, u32 thua, u8 cho xem,
        /// u8 không dùng kỹ năng, u16 giây còn lại</c>.</summary>
        public static DuelInvitation Invited(byte[] payload)
        {
            var r = new PacketReader(payload);
            DuelInvitation v = ReadInvited(r);
            r.End();
            return v;
        }

        /// <summary>DuelPrizeInvited (S2C 227): bố cục DuelInvited rồi <c>u8 loại tiền, u64 số mỗi bên góp, u64 người thắng nhận, u8 phí
        /// %</c>.</summary>
        public static DuelInvitation PrizeInvited(byte[] payload)
        {
            var r = new PacketReader(payload);
            DuelInvitation v = ReadInvited(r);
            v.Prize = new DuelPrize { Currency = r.U8(), Stake = r.U64(), Payout = r.U64(), FeePercent = r.U8() };
            r.End();
            return v;
        }

        static DuelInvitation ReadInvited(PacketReader r)
        {
            var v = new DuelInvitation { Id = r.U64(), From = r.U64(), Name = r.Str(), Level = r.U16(), Wins = r.U32(), Losses = r.U32() };
            v.Flags = new DuelFlags(r.U8() == 1, r.U8() == 1);
            v.Seconds = r.U16();
            return v;
        }

        public static byte[] Invited(DuelInvitation v) =>
            new PacketWriter().U64(v.Id).U64(v.From).Str(v.Name).U16(v.Level).U32(v.Wins).U32(v.Losses).U8(v.Flags.Watch ? 1 : 0)
                .U8(v.Flags.NoSkills ? 1 : 0).U16(v.Seconds).ToArray();

        /// <summary>DuelRefused (S2C 221): <c>str tên người từ chối</c>.</summary>
        public static string Refused(byte[] payload)
        {
            var r = new PacketReader(payload);
            string name = r.Str();
            r.End();
            return name;
        }

        public static byte[] Refused(string name) => new PacketWriter().Str(name ?? "").ToArray();

        /// <summary>Mã người nói của BattleChat khi câu của mình bị server từ chối; chữ là lời từ chối (không đi bằng Notice, vì Notice giữa
        /// trận là lời từ chối nước đi).</summary>
        public const ulong ChatRefusedFrom = 0;

        /// <summary>BattleChat (C2S 28): <c>str chữ</c> (game-server/docs/rules/arena.md#chat-trong-trận).</summary>
        public static byte[] Chat(string text) => new PacketWriter().Str(text ?? "").ToArray();

        /// <summary>BattleChat (S2C 33): <c>u64 mã người nói, u8 bên, str chữ</c>.</summary>
        public static BattleChatLine Heard(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new BattleChatLine { From = r.U64(), Side = r.U8(), Text = r.Str() };
            r.End();
            return v;
        }

        public static byte[] Heard(BattleChatLine v) => new PacketWriter().U64(v.From).U8(v.Side).Str(v.Text ?? "").ToArray();

        /// <summary>DuelStart (S2C 222): <c>u64 mã trận</c>, đối thủ như một người của Players, <c>u8 không dùng kỹ năng, u8 cho xem</c>,
        /// rồi đúng bố cục BattleStart (mã spawn 0, mã quái 0, tên và cấp của đối thủ, hình 0).</summary>
        public static DuelStartInfo Start(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new DuelStartInfo { Id = r.U64(), Foe = PlayerMessages.ReadPlayer(r) };
            bool noSkills = r.U8() == 1;
            v.Flags = new DuelFlags(r.U8() == 1, noSkills);
            v.Battle = BattleMessages.Start(r);
            r.End();
            return v;
        }
    }
}
