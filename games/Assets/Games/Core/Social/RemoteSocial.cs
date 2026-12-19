using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Net;

namespace Games.Core.Social
{
    /// <summary>
    /// Xem thông tin, Chặn chat, Báo cáo của chế độ Online (game-server/docs/rules/social.md; giao diện ở
    /// docs/app/player-menu-ui.md): gửi PlayerInfo 230, ChatBlock 231, Report 232; nhận PlayerInfo, ChatBlocks, ReportResult.
    /// Danh sách chặn cục bộ đi như <c>com.mh.d.sqb</c> của game gốc: chặn, bỏ chặn sửa ngay trên máy rồi mới gửi; ChatBlocks
    /// được thì thay cả danh sách (người mới có trong đó cũng bị xoá tin), hỏng thì báo lời server và xin lại danh sách. Báo cáo
    /// được thì xin lại danh sách (server tự chặn người bị báo khi danh sách chưa đầy). Event
    /// chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteSocial
    {
        readonly Func<int, byte[], bool> _send;
        readonly List<BlockedPlayer> _blocked = new List<BlockedPlayer>();

        public RemoteSocial(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteSocial(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.StatsHidden, f =>
            {
                (ulong id, bool hidden) = CharacterMessages.StatsHidden(f.Payload);
                _hiddenSheet = hidden ? id : 0;
            });
            r.On(Opcodes.S2C.PlayerInfo, f =>
            {
                PlayerSheet s = SocialMessages.PlayerInfo(f.Payload);
                s.StatsHidden = s.Found && s.Id == _hiddenSheet;
                _hiddenSheet = 0;
                InfoReceived?.Invoke(s);
            });
            r.On(Opcodes.S2C.ChatBlocks, f => Apply(SocialMessages.ChatBlocks(f.Payload)));
            r.On(Opcodes.S2C.ReportResult, f => Answered(SocialMessages.ReportResult(f.Payload)));
        }

        /// <summary>Người đang Ẩn Chỉ Số theo gói StatsHidden vừa tới, cho gói PlayerInfo ngay sau nó; 0 khi không có.</summary>
        ulong _hiddenSheet;

        /// <summary>Danh sách chặn cục bộ.</summary>
        public IReadOnlyList<BlockedPlayer> Blocked => _blocked;

        /// <summary>Tăng mỗi lần danh sách chặn đổi.</summary>
        public int Version { get; private set; }

        /// <summary>Bảng thông tin vừa về (kể cả khi không có người đó: <see cref="PlayerSheet.Found"/> false).</summary>
        public event Action<PlayerSheet>? InfoReceived;

        /// <summary>Danh sách chặn vừa đổi; đối số là những người vừa vào danh sách (để xoá tin của họ).</summary>
        public event Action<IReadOnlyList<BlockedPlayer>>? BlocksChanged;

        /// <summary>Server từ chối chặn, bỏ chặn: lời của server (có thể rỗng).</summary>
        public event Action<string>? BlockRefused;

        /// <summary>Trả lời của Report đang chờ (<see cref="ReportPending"/>); trả lời tới khi không có báo cáo nào chờ thì không báo.</summary>
        public event Action<ReportReply>? ReportAnswered;

        /// <summary>Mã, tên người đang chờ trả lời báo cáo (như <c>sqh.d</c>, <c>sqh.e</c>); 0 khi không chờ.</summary>
        public ulong ReportPending { get; private set; }

        string _reportName = "";

        public bool IsBlocked(ulong id)
        {
            foreach (BlockedPlayer p in _blocked)
                if (p.Id == id) return true;
            return false;
        }

        /// <summary>Xin danh sách chặn (<c>c2s/1284 00</c>).</summary>
        public bool RequestBlocks() => _send(Opcodes.C2S.ChatBlock, SocialMessages.ChatBlock(BlockOp.List));

        bool _listAsked;

        /// <summary>Xin danh sách chặn một lần mỗi phiên (game gốc gửi <c>c2s/1284 00</c> lúc vào game).</summary>
        public void EnsureBlocks()
        {
            if (_listAsked) return;
            _listAsked = RequestBlocks();
        }

        /// <summary>Xin bảng thông tin (như <c>c2s/9</c> byte 0x6b).</summary>
        public bool RequestInfo(ulong id, InfoFrom from = InfoFrom.Map) => _send(Opcodes.C2S.PlayerInfo, SocialMessages.PlayerInfoRequest(id, from));

        /// <summary>Chặn chat (<c>sqh.a(I,String)</c>): thêm vào danh sách cục bộ, báo người vừa vào, rồi gửi.</summary>
        public bool Block(ulong id, string name)
        {
            if (Add(id, name)) Changed(new[] { new BlockedPlayer { Id = id, Name = name ?? "" } });
            return _send(Opcodes.C2S.ChatBlock, SocialMessages.ChatBlock(BlockOp.Block, id));
        }

        /// <summary>Bỏ chặn chat (<c>sqh.b(I,String)</c>): bỏ khỏi danh sách cục bộ rồi gửi.</summary>
        public bool Unblock(ulong id)
        {
            if (_blocked.RemoveAll(p => p.Id == id) > 0) Changed(Array.Empty<BlockedPlayer>());
            return _send(Opcodes.C2S.ChatBlock, SocialMessages.ChatBlock(BlockOp.Unblock, id));
        }

        /// <summary>Gửi báo cáo (<c>sqh.a(stage, id, tên, mã)</c>); trả lời tới bằng <see cref="ReportAnswered"/>.</summary>
        public bool Report(ulong id, string name, ReportReason reason)
        {
            if (!_send(Opcodes.C2S.Report, SocialMessages.Report(id, reason))) return false;
            ReportPending = id;
            _reportName = name ?? "";
            return true;
        }

        /// <summary>Hết giờ chờ trả lời báo cáo (<c>com.g.d.sqj</c>): quên người đang chờ.</summary>
        public void ReportTimedOut()
        {
            ReportPending = 0;
            _reportName = "";
        }

        void Answered(ReportReply v)
        {
            // Được: server đã tự ghi chặn (game gốc sqh.a(sqe) 0x292a1e0 thêm thẳng vào danh sách cục bộ). Danh sách chặn đầy
            // thì server chỉ ghi báo cáo, nên xin lại danh sách thay cho tự thêm: ChatBlocks về thay cả danh sách và báo
            // người bị báo là người mới (xoá tin của họ) khi server có chặn. Trả lời tới sau khi đã hết giờ chờ cũng xin: server vẫn
            // đã chặn, danh sách trên máy phải theo.
            if (v.Ok) RequestBlocks();
            bool pending = ReportPending != 0;
            ReportPending = 0;
            _reportName = "";
            // Không còn báo cáo nào chờ (hết giờ, hộp đã báo): không báo tiếp, kẻo đóng hộp Báo cáo đang mở cho người khác.
            if (pending) ReportAnswered?.Invoke(v);
        }

        void Apply(BlockReply b)
        {
            if (!b.Ok)
            {
                BlockRefused?.Invoke(b.Text);
                RequestBlocks();
                return;
            }
            var fresh = new List<BlockedPlayer>();
            foreach (BlockedPlayer p in b.List)
                if (!IsBlocked(p.Id)) fresh.Add(p);
            _blocked.Clear();
            _blocked.AddRange(b.List);
            Changed(fresh);
        }

        bool Add(ulong id, string name)
        {
            if (id == 0 || IsBlocked(id)) return false;
            _blocked.Add(new BlockedPlayer { Id = id, Name = name ?? "" });
            return true;
        }

        void Changed(IReadOnlyList<BlockedPlayer> fresh)
        {
            Version++;
            BlocksChanged?.Invoke(fresh);
        }

        /// <summary>Đăng xuất, mất kết nối: quên danh sách của phiên cũ.</summary>
        public void Reset()
        {
            _blocked.Clear();
            ReportPending = 0;
            _reportName = "";
            _listAsked = false;
            _hiddenSheet = 0;
            Version++;
        }
    }
}
