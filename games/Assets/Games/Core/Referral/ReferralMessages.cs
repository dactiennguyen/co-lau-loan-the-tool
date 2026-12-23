using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Referral
{
    /// <summary>Một người đã nhập mã của mình và số Kim mình đã nhận từ người đó.</summary>
    public readonly struct ReferralFriend
    {
        public readonly string Name;
        public readonly int Level;
        public readonly ulong Kim;

        public ReferralFriend(string name, int level, ulong kim) => (Name, Level, Kim) = (name, level, kim);
    }

    /// <summary>ReferralInfo đã đọc (S2C 301).</summary>
    public sealed class ReferralInfo
    {
        /// <summary>% Kim gốc mình nhận mỗi lần người nhập mã donate, và % người nhập mã nhận thêm.</summary>
        public int Percent, InviteePercent;
        /// <summary>Thưởng trong bao nhiêu ngày từ lúc nhập mã; 0: mãi.</summary>
        public uint Days;
        /// <summary>Mình đã nhập mã và <see cref="Days"/> khác 0: số ngày còn được tặng thêm; 0: đã hết.</summary>
        public uint DaysLeft;
        /// <summary>Mã của mình: 6 chữ in hoa.</summary>
        public string Code = "";
        /// <summary>Người mình đã nhập mã; trống khi chưa nhập.</summary>
        public string Inviter = "";
        /// <summary>Vì sao không nhập mã được (câu của server); trống khi nhập được.</summary>
        public string Refused = "";
        public uint Invited;
        public ulong Kim;
        /// <summary>Nhập mã gần nhất trước; server gửi tối đa 50 người.</summary>
        public IReadOnlyList<ReferralFriend> Friends = new ReferralFriend[0];

        public bool CanEnter => Inviter.Length == 0 && Refused.Length == 0;
    }

    /// <summary>Gói Mã giới thiệu (game-server/docs/rules/referral.md#gói). Vector byte: game-server/tests/vectors/protocol.txt.</summary>
    public static class ReferralMessages
    {
        /// <summary>Referral (C2S 300) việc 0: hỏi lại.</summary>
        public static byte[] Ask() => new PacketWriter().U8(0).ToArray();

        /// <summary>Referral (C2S 300) việc 1: nhập mã.</summary>
        public static byte[] Enter(string code) => new PacketWriter().U8(1).Str(code).ToArray();

        /// <summary>ReferralState (S2C 300): <c>u8 đang mở</c>; byte thêm phía sau (server mới hơn) bỏ qua.</summary>
        public static bool State(byte[] payload) => new PacketReader(payload).U8() != 0;

        /// <summary>
        /// ReferralInfo (S2C 301): <c>u8 đang mở</c> (0: hết gói, trả null), <c>u16 % người giới thiệu, u16 % người nhập, u32 ngày, u32 ngày còn lại, str mã,
        /// str người giới thiệu, str lý do không nhập được, u32 số người, u64 Kim đã nhận, u8 n, n × {str tên, u16 cấp, u64 Kim}</c>.
        /// </summary>
        public static ReferralInfo? Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            if (r.U8() == 0) return null;
            var info = new ReferralInfo
            {
                Percent = r.U16(), InviteePercent = r.U16(), Days = r.U32(), DaysLeft = r.U32(), Code = r.Str(), Inviter = r.Str(), Refused = r.Str(),
                Invited = r.U32(), Kim = r.U64(),
            };
            var friends = new ReferralFriend[r.U8()];
            for (int i = 0; i < friends.Length; i++) friends[i] = new ReferralFriend(r.Str(), r.U16(), r.U64());
            info.Friends = friends;
            return info;
        }
    }
}
