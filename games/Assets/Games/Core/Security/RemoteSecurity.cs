using System;
using System.IO;
using System.Threading.Tasks;
using Games.Core.Net;
using Games.Core.Text;

namespace Games.Core.Security
{
    /// <summary>
    /// Bảo mật tài khoản của chế độ Online (game-server/docs/rules/security.md): giữ trạng thái server gửi lúc vào game, đổi mật khẩu và xác
    /// minh Gmail. Mỗi lệnh có đúng một câu trả lời; cửa sổ gửi từng lệnh một.
    /// </summary>
    public sealed class RemoteSecurity
    {
        readonly Func<byte[], Task<Frame>> _request;
        readonly Action<string> _lost;

        public RemoteSecurity(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router,
            payload => net.Requests.Request(Opcodes.C2S.Security, payload, Opcodes.S2C.Security),
            reason => net.Disconnect(reason, notify: true, CloseCause.Transport))
        { }

        /// <summary>Dựng trên router và hàm hỏi bất kỳ (test).</summary>
        /// <param name="request">Gửi gói Security rồi chờ gói trả lời.</param>
        /// <param name="lost">Server im lặng quá hạn: đóng kết nối, để câu trả lời muộn không thành câu trả lời của lệnh sau.</param>
        public RemoteSecurity(PacketRouter r, Func<byte[], Task<Frame>> request, Action<string> lost)
        {
            _request = request ?? throw new ArgumentNullException(nameof(request));
            _lost = lost ?? throw new ArgumentNullException(nameof(lost));
            r.On(Opcodes.S2C.Security, f =>
            {
                Info = SecurityMessages.Info(f.Payload);
                ReceivedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                Changed?.Invoke();
            });
        }

        /// <summary>Trạng thái gần nhất; null khi server chưa có Bảo mật.</summary>
        public SecurityInfo? Info { get; private set; }

        /// <summary>Lúc nhận <see cref="Info"/> (ms Unix): mốc của <see cref="SecurityInfo.Wait"/>.</summary>
        public long ReceivedAt { get; private set; }

        /// <summary>Có gói Security mới hay vừa <see cref="Reset"/>.</summary>
        public event Action? Changed;

        /// <summary>Gửi một lệnh, chờ kết quả. Không tới được server thì trả <see cref="SecurityInfo.Fail"/>, không ném lỗi. Chưa nhận trạng thái
        /// thì không gửi: server cũ ngắt kết nối khi gặp gói lạ.</summary>
        public async Task<SecurityInfo> Do(SecurityOp op, params string[] texts)
        {
            if (Info == null) return SecurityInfo.Fail(L.T("net.error.not_connected"));
            try
            {
                return SecurityMessages.Info((await _request(SecurityMessages.Do(op, texts))).Payload);
            }
            catch (TimeoutException e)
            {
                _lost(e.Message);
                return SecurityInfo.Fail(e.Message);
            }
            catch (IOException e)
            {
                return SecurityInfo.Fail(e.Message);
            }
        }

        /// <summary>Phiên mới, mất kết nối: quên trạng thái cũ.</summary>
        public void Reset()
        {
            Info = null;
            Changed?.Invoke();
        }
    }
}
