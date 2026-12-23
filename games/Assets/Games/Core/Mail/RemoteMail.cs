using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Mail
{
    /// <summary>
    /// Hòm thư của chế độ Online (bước 6 của docs/remake/client-server-plan.md; game-server/docs/rules/mail.md): giữ danh
    /// sách thư, nội dung các thư đã mở, chấm đỏ, Thư đã gửi; gửi gói 80–87. Server trả kết quả bằng gói của nó (lỗi bằng
    /// Notice, client đã hiện toast), nên các lệnh không chờ trả lời. Đăng ký gói ngay khi dựng (trước EnterGame: MailUnread tới
    /// sau các gói vào game). Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteMail
    {
        /// <summary>Server chỉ gửi 50 thư mới nhất (luật Danh sách).</summary>
        public const int ListMax = 50;

        readonly Func<int, byte[], bool> _send;
        readonly List<MailHeader> _mails = new List<MailHeader>();
        readonly Dictionary<ulong, MailContent> _contents = new Dictionary<ulong, MailContent>();
        readonly List<(bool sent, string text)> _sendResults = new List<(bool, string)>();
        readonly List<MailHeader> _arrived = new List<MailHeader>();
        // Trả khi không có gì chờ (màn gọi Take… mỗi khung hình): không cấp danh sách mới. Người gọi chỉ đọc, không sửa.
        readonly List<(bool sent, string text)> _noSendResults = new List<(bool, string)>();
        readonly List<MailHeader> _noArrived = new List<MailHeader>();

        public RemoteMail(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteMail(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.MailList, f =>
            {
                List<MailHeader> list = MailMessages.MailList(f.Payload); // đọc hết gói rồi mới thay: gói sai bố cục thì giữ danh sách cũ
                _mails.Clear();
                _mails.AddRange(list);
                // Nhận hết, Xóa hết trả cả danh sách: bỏ nội dung của thư không còn, cập nhật cờ của thư còn.
                var keep = new HashSet<ulong>();
                foreach (MailHeader h in _mails)
                {
                    keep.Add(h.Id);
                    if (_contents.TryGetValue(h.Id, out MailContent c))
                    {
                        c.Claimed = h.Claimed;
                        c.Expired = h.Expired;
                    }
                }
                foreach (ulong id in new List<ulong>(_contents.Keys))
                    if (!keep.Contains(id)) _contents.Remove(id);
                Listed = true;
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MailContent, f =>
            {
                MailContent c = MailMessages.MailContent(f.Payload);
                _contents[c.Id] = c;
                if (Find(c.Id) is MailHeader h)
                {
                    h.Read = true;
                    h.Claimed = c.Claimed;
                    h.Expired = c.Expired;
                }
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MailClaimed, f =>
            {
                (ulong id, bool ok) = MailMessages.Result(f.Payload);
                if (ok)
                {
                    if (Find(id) is MailHeader h) h.Claimed = true;
                    if (_contents.TryGetValue(id, out MailContent c)) c.Claimed = true;
                }
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MailNew, f =>
            {
                MailHeader h = MailMessages.MailNew(f.Payload);
                _mails.RemoveAll(m => m.Id == h.Id);
                _mails.Insert(0, h);
                while (_mails.Count > ListMax) _mails.RemoveAt(_mails.Count - 1);
                _arrived.Add(h);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MailDeleted, f =>
            {
                (ulong id, bool ok) = MailMessages.Result(f.Payload);
                if (ok)
                {
                    _mails.RemoveAll(m => m.Id == id);
                    _contents.Remove(id);
                }
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MailUnread, f =>
            {
                Unread = MailMessages.Unread(f.Payload);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MailSendResult, f =>
            {
                _sendResults.Add(MailMessages.SendResult(f.Payload));
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.MailSentList, f =>
            {
                Sent = MailMessages.SentList(f.Payload);
                Changed?.Invoke();
            });
        }

        /// <summary>Thư mới trước, như server gửi.</summary>
        public IReadOnlyList<MailHeader> Mails => _mails;

        /// <summary>Đã nhận MailList ít nhất một lần trong phiên.</summary>
        public bool Listed { get; private set; }

        /// <summary>Còn thư chưa đọc (MailUnread): chấm đỏ của nút Thư.</summary>
        public bool Unread { get; private set; }

        /// <summary>Thư đã gửi (MailSentList gần nhất); null khi chưa xin.</summary>
        public IReadOnlyList<SentMail>? Sent { get; private set; }

        public MailHeader Find(ulong id) => _mails.Find(m => m.Id == id);

        /// <summary>Nội dung thư đã mở (MailContent); null khi chưa nhận.</summary>
        public MailContent? Content(ulong id) => _contents.TryGetValue(id, out MailContent c) ? c : null;

        /// <summary>Có gói thư vừa tới.</summary>
        public event Action? Changed;

        /// <summary>Lấy và xoá các kết quả gửi thư (MailSendResult) chưa ai xử lý. Không có thì trả một danh sách rỗng dùng chung
        /// (chỉ đọc).</summary>
        public List<(bool sent, string text)> TakeSendResults()
        {
            if (_sendResults.Count == 0) return _noSendResults;
            var v = new List<(bool, string)>(_sendResults);
            _sendResults.Clear();
            return v;
        }

        /// <summary>Lấy và xoá các thư mới (MailNew) chưa báo người chơi. Không có thì trả một danh sách rỗng dùng chung (chỉ đọc).</summary>
        public List<MailHeader> TakeArrived()
        {
            if (_arrived.Count == 0) return _noArrived;
            var v = new List<MailHeader>(_arrived);
            _arrived.Clear();
            return v;
        }

        public bool RequestList() => _send(Opcodes.C2S.MailList, Array.Empty<byte>());
        public bool Open(ulong id) => _send(Opcodes.C2S.MailOpen, MailMessages.MailId(id));
        public bool Claim(ulong id) => _send(Opcodes.C2S.MailClaim, MailMessages.MailId(id));
        public bool ClaimAll() => _send(Opcodes.C2S.MailClaimAll, Array.Empty<byte>());
        public bool Delete(ulong id) => _send(Opcodes.C2S.MailDelete, MailMessages.MailId(id));

        /// <summary>Xóa hết: server chỉ xoá thư không còn gì để nhận (khác <c>c2s/1221</c> của game gốc, không mất quà).</summary>
        public bool DeleteSpent() => _send(Opcodes.C2S.MailDeleteSpent, Array.Empty<byte>());

        public bool Send(string to, string title, string body, IReadOnlyList<(int slot, int quantity)> items) =>
            _send(Opcodes.C2S.MailSend, MailMessages.MailSend(to, title, body, items));

        public bool RequestSent() => _send(Opcodes.C2S.MailSentList, Array.Empty<byte>());

        /// <summary>Đăng xuất, mất kết nối: quên thư của phiên cũ.</summary>
        public void Reset()
        {
            _mails.Clear();
            _contents.Clear();
            _sendResults.Clear();
            _arrived.Clear();
            Listed = false;
            Unread = false;
            Sent = null;
        }
    }
}
