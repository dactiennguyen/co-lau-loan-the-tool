using Games.Core.PinLock;

namespace Games.UI.Screens
{
    // Khoá đồ (docs/app/hud-windows.md#khoá-đồ).
    public sealed partial class WorldScreen
    {
        RemotePinLock _pinLock;
        RemotePinLockHandler _pinLockHandler;

        void AttachPinLock(RemotePinLock pinLock)
        {
            if (_pinLock == pinLock) return;
            if (_pinLock != null)
            {
                _pinLock.Changed -= ApplyPinLock;
                _pinLock.Answered -= OnPinLockAnswer;
                _pinLock.Refused -= _hud.PinLockRefused;
                _hud.ClosePinLock();
            }
            _pinLock = pinLock;
            _pinLockHandler = pinLock != null ? new RemotePinLockHandler(pinLock) : null;
            _hud.PinLockHandler = _pinLockHandler;
            if (_pinLock == null) return;
            _pinLock.Changed += ApplyPinLock;
            _pinLock.Answered += OnPinLockAnswer;
            _pinLock.Refused += _hud.PinLockRefused;
            ApplyPinLock();
        }

        void ApplyPinLock()
        {
            _pinLockHandler.Apply(_hud.State);
            _hud.PinLockUpdated();
        }

        void OnPinLockAnswer(PinLockInfo info) => _hud.PinLockAnswered(info.Op, info.Ok, info.Text);
    }
}
