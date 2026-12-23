using System;
using Games.Core.PinLock;
using Games.UI.Screens;

namespace Games
{
    /// <summary>Khoá đồ ở chế độ Online: lệnh gửi qua <see cref="RemotePinLock"/>, gói PinLock đổ vào <see cref="HudState.PinLock"/>.</summary>
    public sealed class RemotePinLockHandler : IPinLockHandler
    {
        readonly RemotePinLock _lock;

        public RemotePinLockHandler(RemotePinLock pinLock) => _lock = pinLock ?? throw new ArgumentNullException(nameof(pinLock));

        public bool Waiting => _lock.Waiting;

        public string Do(PinLockOp op, params string[] texts) => _lock.Do(op, texts) ? "" : RemoteWorldSource.Lost;

        public void Apply(HudState s) => s.PinLock = _lock.Info != null ? PinLockState.From(_lock.Info, _lock.ReceivedAt) : null;
    }
}
