using System;
using System.Threading.Tasks;
using Games.Core.Net;
using UnityEngine;

namespace Games
{
    /// <summary>
    /// Kết nối của chế độ Online trong Unity: bọc <see cref="NetClient"/> (Core, test được ngoài Unity) và ghi log.
    /// GameApp.Update gọi <see cref="Pump"/> mỗi khung hình nên handler gói và sự kiện <see cref="Closed"/> chạy trên luồng
    /// chính. Các nguồn dữ liệu Online dùng <see cref="Client"/> (docs/remake/client-server-plan.md).
    /// </summary>
    public sealed class NetSession : IDisposable
    {
        public NetSession(ServerUri uri)
        {
            // Đọc trên luồng chính (SystemInfo, PlayerPrefs); kết nối dựng lại khi nối lại dùng chung bản này.
            Games.Core.Device.DeviceHello hello = DeviceIds.Hello;
            Client = new NetClient(uri ?? throw new ArgumentNullException(nameof(uri)), () => new GameConnection { AutoPing = true, Device = hello });
            Client.Router.Unhandled += f => { if (Debug.isDebugBuild) Debug.Log($"Mạng: chưa xử lý {f}"); };
            Client.Router.Failed += (f, e) => Debug.LogError($"Mạng: lỗi khi xử lý {f}: {e}");
            Client.Closed += reason =>
            {
                Debug.LogWarning($"Mạng: mất kết nối {Uri}: {reason}");
                Closed?.Invoke(reason);
            };
        }

        public NetClient Client { get; }
        public PacketRouter Router => Client.Router;
        public ServerUri Uri => Client.Uri;
        public ConnectionState State => Client.State;
        public string ServerName => Client.ServerName;
        public string LastError => Client.LastError;

        /// <summary>Số Ping hiện trên màn (mili giây), -1 khi chưa nối hay chưa đo được.</summary>
        public int Ping => Client.Ping;

        /// <summary>Đang ở trên bản đồ (WorldScreen): Ping mỗi 30 s; ngoài bản đồ mỗi 2 s như game gốc.</summary>
        public bool InWorld
        {
            get => Client.InWorld;
            set => Client.InWorld = value;
        }

        /// <summary>Kết nối đang mở bị đóng (đứt mạng, Error, Kicked); gọi trên luồng chính.</summary>
        public event Action<string> Closed;

        /// <summary>Lần đóng gần nhất là server đóng kèm câu báo (<see cref="NetClient.ByServer"/>).</summary>
        public bool ByServer => Client.ByServer;

        /// <summary>Lần đóng gần nhất là bị đẩy ra (<see cref="NetClient.Kicked"/>).</summary>
        public bool Kicked => Client.Kicked;

        /// <summary>Vì sao lần đóng gần nhất xảy ra (<see cref="NetClient.LastCause"/>): chỉ đứt mạng mới tự nối lại.</summary>
        public CloseCause Cause => Client.LastCause;

        /// <summary>App quay lại: gửi gói thử, socket đã chết thì <see cref="Closed"/> tới sau vài giây (<see cref="NetClient.CheckAlive"/>).</summary>
        public void CheckAlive() => Client.CheckAlive();

        public async Task<bool> ConnectAsync()
        {
            bool ok = await Client.EnsureConnectedAsync();
            if (ok) Debug.Log($"Mạng: đã nối {Uri} ({Client.ServerName}, giao thức {Client.ServerVersion})");
            else Debug.LogWarning($"Mạng: không nối được {Uri}: {Client.LastError}");
            return ok;
        }

        public bool Send(int opcode, byte[] payload) => Client.Send(opcode, payload);

        public void Pump() => Client.Pump();

        public void Disconnect(string reason) => Client.Disconnect(reason);

        public void Dispose() => Client.Dispose();
    }
}
