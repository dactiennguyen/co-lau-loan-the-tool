using System;
using Games.Core.Net;

namespace Games.Core.Arena
{
    /// <summary>Lời mời khiêu chiến (gửi, trả lời, nhận). Trận khiêu chiến đi qua <c>RemoteBattleSession</c> (gói DuelStart).</summary>
    public interface IDuelService
    {
        /// <summary>Có người mời mình (DuelInvited).</summary>
        event Action<DuelInvitation>? Invited;
        /// <summary>Người mình mời từ chối (DuelRefused): tên người đó.</summary>
        event Action<string>? Refused;

        /// <summary>Gửi lời mời; false khi không gửi được (mất kết nối). Lỗi của server tới bằng Notice.</summary>
        bool Invite(string name, DuelFlags flags);

        bool Answer(ulong id, bool accept);
    }

    /// <summary>
    /// Khiêu chiến của chế độ Online (game-server/docs/rules/arena.md): DuelInvite (C2S 220), DuelAnswer (C2S 221), DuelInvited
    /// (S2C 220), DuelRefused (S2C 221). Lời mời tới khi không ai nghe (màn bản đồ đang ẩn) thì bỏ: server tự hết hạn sau 20 giây.
    /// </summary>
    public sealed class RemoteDuel : IDuelService
    {
        readonly Func<int, byte[], bool> _send;

        public RemoteDuel(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteDuel(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.DuelInvited, f => Invited?.Invoke(DuelMessages.Invited(f.Payload)));
            r.On(Opcodes.S2C.DuelRefused, f => Refused?.Invoke(DuelMessages.Refused(f.Payload)));
        }

        public event Action<DuelInvitation>? Invited;
        public event Action<string>? Refused;

        public bool Invite(string name, DuelFlags flags) => _send(Opcodes.C2S.DuelInvite, DuelMessages.Invite(name, flags));

        public bool Answer(ulong id, bool accept) => _send(Opcodes.C2S.DuelAnswer, DuelMessages.Answer(id, accept));
    }
}
