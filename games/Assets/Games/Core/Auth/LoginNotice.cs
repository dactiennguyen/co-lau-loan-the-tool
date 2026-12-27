using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;

namespace Games.Core.Auth
{
    /// <summary>Một thông báo ở màn Đăng nhập: tiêu đề (rỗng: hộp ghi "Thông báo") và lời, có thể nhiều dòng.</summary>
    public sealed class LoginNoticeText
    {
        public LoginNoticeText(string title, string text)
        {
            Title = title ?? "";
            Text = text ?? "";
        }

        public string Title { get; }
        public string Text { get; }

        /// <summary>Cùng tiêu đề và lời: coi là một thông báo (đã hiện thì không hiện lại).</summary>
        public bool SameAs(LoginNoticeText? other) => other != null && other.Title == Title && other.Text == Text;
    }

    /// <summary>
    /// Gói LoginNotice (S2C 350, game-server/docs/rules/login-notice.md#gói): <c>str tiêu đề, str lời</c>. Server gửi ngay sau Welcome
    /// khi trang quản trị bật thông báo; không có gói là không có thông báo. Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class LoginNoticeMessages
    {
        public static LoginNoticeText Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            string title = r.Str();
            string text = r.Str();
            r.End();
            return new LoginNoticeText(title, text);
        }

        public static byte[] Write(LoginNoticeText notice) =>
            new PacketWriter().Str(notice.Title).Str(notice.Text).ToArray();
    }

    /// <summary>
    /// Thông báo ở màn Đăng nhập (game-server/docs/rules/login-notice.md): giữ thông báo server gửi tới khi màn Đăng nhập lấy ra để
    /// hiện. Mỗi nội dung hiện một lần mỗi lần mở app: nối lại, đăng xuất về màn Đăng nhập mà server vẫn gửi đúng thông báo đó thì
    /// không hiện nữa; trang quản trị đổi lời thì lần tới màn Đăng nhập mở (hay đang mở) hiện bản mới.
    /// </summary>
    public sealed class LoginNoticeBoard
    {
        LoginNoticeText? _pending;
        LoginNoticeText? _shown;

        /// <summary>Không có <paramref name="net"/> (test, chơi thử): chỉ nhận qua <see cref="Receive"/>.</summary>
        public LoginNoticeBoard(NetClient? net = null)
        {
            net?.Router.On(Opcodes.S2C.LoginNotice, f => Receive(LoginNoticeMessages.Read(f.Payload)));
        }

        /// <summary>Có thông báo mới chờ hiện (màn Đăng nhập đang mở thì lấy ra hiện ngay).</summary>
        public event Action? Arrived;

        /// <summary>Đang có thông báo chưa hiện.</summary>
        public bool HasPending => _pending != null;

        /// <summary>Server vừa gửi một thông báo; lời trống hay đúng thông báo đã hiện thì bỏ qua.</summary>
        public void Receive(LoginNoticeText notice)
        {
            if (notice == null || string.IsNullOrWhiteSpace(notice.Text) || notice.SameAs(_shown) || notice.SameAs(_pending)) return;
            _pending = notice;
            Arrived?.Invoke();
        }

        /// <summary>Lấy thông báo chờ hiện (null khi không có) và ghi là đã hiện.</summary>
        public LoginNoticeText? Take()
        {
            LoginNoticeText? n = _pending;
            _pending = null;
            if (n != null) _shown = n;
            return n;
        }
    }

    /// <summary>Một nhóm App nguy hiểm của gói PackageCheck: lời nhắn, cho vào game hay không, các gói (Android: tên gói; iOS: tên đường
    /// dẫn, không có <c>://</c>).</summary>
    public sealed class PackageGroup
    {
        public PackageGroup(string message, bool allow, IReadOnlyList<string> packages)
        {
            Message = message ?? "";
            Allow = allow;
            Packages = packages ?? Array.Empty<string>();
        }

        public string Message { get; }
        public bool Allow { get; }
        public IReadOnlyList<string> Packages { get; }
    }

    /// <summary>Giới hạn và danh sách cố định của App nguy hiểm (game-server/docs/rules/package-guard.md).</summary>
    public static class PackageGuardSpec
    {
        /// <summary>Số tên gói nhiều nhất trong một PackageReport (server: <c>package_guard::REPORT_MAX</c>, quá là gói sai).</summary>
        public const int ReportMax = 64;

        /// <summary>
        /// Tên đường dẫn iOS game được hỏi (Info.plist <c>LSApplicationQueriesSchemes</c>, tối đa 50): iOS chỉ trả lời
        /// <c>canOpenURL</c> cho đường dẫn khai ở đây, đường dẫn khác luôn là không có. Trang quản trị giữ cùng danh sách để cảnh báo
        /// (admin/src/lib/packageGuard.ts <c>IOS_SCHEMES</c>); thêm bớt thì sửa cả hai và cần bản game mới.
        /// </summary>
        public static readonly string[] IosSchemes =
        {
            "cydia", "sileo", "zbra", "filza", "undecimus", "activator", "apple-magnifier", "santander", "icleaner", "newterm",
            "ifile", "igameguardian", "iosgods", "appvalley", "tutuapp", "panda", "tweakbox", "ignition", "scarlet", "esign",
        };
    }

    /// <summary>
    /// Gói App nguy hiểm (game-server/docs/rules/package-guard.md#gói): PackageCheck (S2C 360) <c>u8 n, n × (str lời nhắn, u8 cho vào
    /// game, u8 m, m × str gói)</c>; PackageReport (C2S 360) <c>u8 n, n × str gói</c>. Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class PackageGuardMessages
    {
        public static List<PackageGroup> ReadCheck(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U8();
            var groups = new List<PackageGroup>(n);
            for (int i = 0; i < n; i++)
            {
                string message = r.Str();
                bool allow = r.U8() != 0;
                int m = r.U8();
                var packages = new string[m];
                for (int k = 0; k < m; k++) packages[k] = r.Str();
                groups.Add(new PackageGroup(message, allow, packages));
            }
            r.End();
            return groups;
        }

        public static byte[] WriteCheck(IReadOnlyList<PackageGroup> groups)
        {
            var w = new PacketWriter().U8(groups.Count);
            foreach (PackageGroup g in groups)
            {
                w.Str(g.Message).U8(g.Allow ? 1 : 0).U8(g.Packages.Count);
                foreach (string p in g.Packages) w.Str(p);
            }
            return w.ToArray();
        }

        public static byte[] WriteReport(IReadOnlyList<string> found)
        {
            var w = new PacketWriter().U8(found.Count);
            foreach (string p in found) w.Str(p);
            return w.ToArray();
        }

        public static List<string> ReadReport(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U8();
            var found = new List<string>(n);
            for (int i = 0; i < n; i++) found.Add(r.Str());
            r.End();
            return found;
        }
    }

    /// <summary>Cảnh báo đang có: lời nhắn của các nhóm khớp (không trùng, theo thứ tự nhóm) và có nhóm không cho vào game.</summary>
    public sealed class PackageWarning
    {
        public PackageWarning(IReadOnlyList<string> messages, bool blocked)
        {
            Messages = messages;
            Blocked = blocked;
        }

        public IReadOnlyList<string> Messages { get; }

        /// <summary>Có nhóm không cho vào: hộp không có nút OK, không đăng nhập được.</summary>
        public bool Blocked { get; }

        /// <summary>Lời trong hộp: các lời nhắn cách nhau một dòng trống.</summary>
        public string Text => string.Join("\n\n", Messages);

        public bool SameAs(PackageWarning? other) => other != null && other.Blocked == Blocked && other.Messages.SequenceEqual(Messages);
    }

    /// <summary>
    /// App nguy hiểm (game-server/docs/rules/package-guard.md): nhận danh sách nhóm (PackageCheck, ngay sau Welcome, trước LoginNotice),
    /// hỏi máy từng gói (<c>installed</c>, trên luồng chính), gửi các gói máy có (PackageReport, cả khi không có gói nào) và giữ cảnh
    /// báo cho màn Đăng nhập. Quét lại khi app quay lại (<see cref="Rescan"/>): gỡ app xong thì cảnh báo mất, cài thêm thì có. Không nhận
    /// PackageCheck (trang quản trị tắt, server cũ, nền tảng không có nhóm): không quét, không gửi gì.
    /// </summary>
    public sealed class PackageGuard
    {
        readonly Func<string, bool> _installed;
        readonly Func<int, byte[], bool>? _send;
        IReadOnlyList<PackageGroup>? _groups;

        /// <param name="net">Null (test, ảnh mẫu): chỉ nhận qua <see cref="Receive"/>, không gửi gì.</param>
        /// <param name="installed">Máy có gói (tên đường dẫn trên iOS) này không; lỗi coi như không.</param>
        public PackageGuard(NetClient? net, Func<string, bool> installed)
        {
            _installed = installed ?? (_ => false);
            if (net == null) return;
            _send = net.Send;
            net.Router.On(Opcodes.S2C.PackageCheck, f => Receive(PackageGuardMessages.ReadCheck(f.Payload)));
            // Kết nối mới chỉ theo PackageCheck của nó: trang quản trị tắt hay bỏ nhóm thì server không gửi gì, đừng giữ hộp cũ.
            net.Closed += _ => Reset();
        }

        /// <summary>Cảnh báo hiện tại; null khi máy không có gói nào của danh sách (hay chưa nhận danh sách).</summary>
        public PackageWarning? Current { get; private set; }

        /// <summary>Cảnh báo vừa đổi (có, mất, đổi lời hay đổi sang chặn).</summary>
        public event Action? Changed;

        /// <summary>Có nhóm không cho vào game khớp máy.</summary>
        public bool Blocked => Current?.Blocked == true;

        /// <summary>Server vừa gửi danh sách: quét ngay.</summary>
        public void Receive(IReadOnlyList<PackageGroup> groups)
        {
            _groups = groups;
            Scan();
        }

        /// <summary>Kết nối đóng: bỏ danh sách và cảnh báo của nó (không gửi gì).</summary>
        public void Reset()
        {
            _groups = null;
            if (Current == null) return;
            Current = null;
            Changed?.Invoke();
        }

        /// <summary>App quay lại (người chơi có thể vừa gỡ hay cài app): quét lại khi đã có danh sách.</summary>
        public void Rescan()
        {
            if (_groups != null) Scan();
        }

        void Scan()
        {
            IReadOnlyList<PackageGroup> groups = _groups!;
            var asked = new Dictionary<string, bool>();
            bool Has(string p)
            {
                if (string.IsNullOrEmpty(p)) return false;
                if (asked.TryGetValue(p, out bool yes)) return yes;
                try
                {
                    yes = _installed(p);
                }
                catch (Exception)
                {
                    yes = false;
                }
                asked[p] = yes;
                return yes;
            }
            var found = new List<string>();
            var messages = new List<string>();
            bool blocked = false;
            foreach (PackageGroup g in groups)
            {
                bool hit = false;
                foreach (string p in g.Packages)
                {
                    if (!Has(p)) continue;
                    hit = true;
                    if (!found.Contains(p) && found.Count < PackageGuardSpec.ReportMax) found.Add(p);
                }
                if (!hit) continue;
                if (!g.Allow) blocked = true;
                string m = g.Message.Trim();
                if (m.Length > 0 && !messages.Contains(m)) messages.Add(m);
            }
            _send?.Invoke(Opcodes.C2S.PackageReport, PackageGuardMessages.WriteReport(found));
            PackageWarning? next = found.Count > 0 || blocked ? new PackageWarning(messages, blocked) : null;
            if (next == null ? Current == null : next.SameAs(Current)) return;
            Current = next;
            Changed?.Invoke();
        }
    }
}
