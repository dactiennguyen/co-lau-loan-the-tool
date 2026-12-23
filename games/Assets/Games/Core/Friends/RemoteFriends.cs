using System;
using System.Collections.Generic;
using Games.Core.Map;
using Games.Core.Net;

namespace Games.Core.Friends
{
    /// <summary>
    /// Bạn bè và chat riêng của chế độ Online (bước 6 của docs/remake/client-server-plan.md; luật ở
    /// game-server/docs/rules/friends.md): gửi FriendList 170, FriendAdd 171, FriendRemove 172, Whisper 173; nhận Friends 170
    /// (giữ bản mới nhất) và Whisper 171. Kết quả thêm, xoá và lỗi tới bằng Notice (của <see cref="RemoteWorld"/>). Tin chat
    /// riêng tới lúc không ai nghe (trong trận, đang tải) thì giữ lại cho <see cref="TakeBacklog"/>. Event chạy trên luồng gọi
    /// Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteFriends
    {
        readonly Func<int, byte[], bool> _send;
        readonly List<WhisperMessage> _backlog = new List<WhisperMessage>();

        public RemoteFriends(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteFriends(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.Friends, f =>
            {
                Friends = FriendMessages.Friends(f.Payload);
                Received = true;
                Version++;
                FriendsReceived?.Invoke(Friends);
            });
            r.On(Opcodes.S2C.Whisper, f => Hear(FriendMessages.Whisper(f.Payload)));
        }

        /// <summary>Danh sách bạn của gói Friends gần nhất (trống tới khi server gửi).</summary>
        public IReadOnlyList<FriendRow> Friends { get; private set; } = Array.Empty<FriendRow>();

        /// <summary>Đã nhận ít nhất một gói Friends trong phiên này.</summary>
        public bool Received { get; private set; }

        /// <summary>Tăng mỗi lần nhận Friends.</summary>
        public int Version { get; private set; }

        public event Action<IReadOnlyList<FriendRow>>? FriendsReceived;

        /// <summary>Tin chat riêng (tin người khác gửi mình và tin của mình server gửi lại).</summary>
        public event Action<WhisperMessage>? WhisperReceived;

        public const int BacklogMax = 50;

        void Hear(WhisperMessage m)
        {
            if (WhisperReceived != null)
            {
                WhisperReceived(m);
                return;
            }
            _backlog.Add(m);
            if (_backlog.Count > BacklogMax) _backlog.RemoveAt(0);
        }

        /// <summary>Lấy và xoá các tin chat riêng chưa ai nghe.</summary>
        public List<WhisperMessage> TakeBacklog()
        {
            var list = new List<WhisperMessage>(_backlog);
            _backlog.Clear();
            return list;
        }

        /// <summary>Xin danh sách bạn (mở cửa sổ Bạn bè, như <c>c2s/1196</c>); server trả Friends.</summary>
        public bool RequestList() => _send(Opcodes.C2S.FriendList, Array.Empty<byte>());

        /// <summary>Kết bạn một chiều (như <c>c2s/1197</c>): được thì Notice "Đã thêm X vào danh sách bạn bè." rồi Friends.</summary>
        public bool Add(ulong id) => _send(Opcodes.C2S.FriendAdd, FriendMessages.FriendId(id));

        /// <summary>Xoá bạn: Notice rồi Friends.</summary>
        public bool Remove(ulong id) => _send(Opcodes.C2S.FriendRemove, FriendMessages.FriendId(id));

        /// <summary>Chat riêng (như <c>c2s/1199</c>): người nhận và mình cùng nhận Whisper; lỗi bằng Notice.</summary>
        public bool Whisper(ulong to, string text) => _send(Opcodes.C2S.Whisper, FriendMessages.Whisper(to, text));

        /// <summary>Đăng xuất, mất kết nối: quên danh sách và tin của phiên cũ.</summary>
        public void Reset()
        {
            Friends = Array.Empty<FriendRow>();
            Received = false;
            _backlog.Clear();
            Version++;
        }
    }
}
