using System;
using System.Diagnostics.CodeAnalysis;
using Games.Core.Text;

namespace Games.Core.Net
{
    /// <summary>
    /// Địa chỉ server dạng URI: <c>tcp://host:port</c> (mặc định cổng 7777). Mỗi bản build đặt một URI (Local, Dev,
    /// Production; games/README.md mục "Kết nối server"). Sau này thêm <c>tls://</c> hay <c>wss://</c> khi có TLS.
    /// </summary>
    public sealed class ServerUri
    {
        public const int DefaultPort = 7777;
        public const string Local = "tcp://127.0.0.1:7777";

        public string Scheme { get; }
        public string Host { get; }
        public int Port { get; }

        ServerUri(string scheme, string host, int port)
        {
            Scheme = scheme;
            Host = host;
            Port = port;
        }

        public static ServerUri Parse(string text)
        {
            if (!TryParse(text, out ServerUri? uri, out string? error)) throw new FormatException(error);
            return uri;
        }

        public static bool TryParse(string text, [NotNullWhen(true)] out ServerUri? uri, [NotNullWhen(false)] out string? error)
        {
            uri = null;
            error = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = L.T("net.uri.empty");
                return false;
            }
            text = text.Trim();
            if (!text.Contains("://")) text = "tcp://" + text;
            if (!Uri.TryCreate(text, UriKind.Absolute, out Uri u) || string.IsNullOrEmpty(u.Host))
            {
                error = L.F("net.uri.invalid", ("text", text));
                return false;
            }
            string scheme = u.Scheme.ToLowerInvariant();
            if (scheme != "tcp")
            {
                error = L.F("net.uri.scheme", ("scheme", scheme));
                return false;
            }
            if (u.AbsolutePath != "/" && u.AbsolutePath != "")
            {
                error = L.F("net.uri.path", ("text", text));
                return false;
            }
            uri = new ServerUri(scheme, u.Host, u.IsDefaultPort || u.Port <= 0 ? DefaultPort : u.Port);
            return true;
        }

        public override string ToString() => $"{Scheme}://{Host}:{Port}";
    }
}
