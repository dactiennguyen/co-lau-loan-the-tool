using System;
using Games.Core.PinLock;

namespace Games.UI.Screens
{
    /// <summary>Lệnh Khoá đồ; kết quả về bằng <see cref="WorldHud.PinLockAnswered"/>.</summary>
    public interface IPinLockHandler
    {
        /// <summary>Đã gửi lệnh, server chưa trả lời.</summary>
        bool Waiting { get; }

        /// <param name="texts">mã đi kèm, theo <see cref="PinLockMessages.Do"/>.</param>
        /// <returns>câu lỗi, hay "" khi đã gửi.</returns>
        string Do(PinLockOp op, params string[] texts);
    }

    // Khoá đồ (docs/app/hud-windows.md#khoá-đồ): hộp nhập mã phủ lên mọi cửa sổ, vì việc nào làm mất đồ hay tiền cũng có thể bị chặn.
    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: gửi lệnh Khoá đồ; null: Offline.</summary>
        public IPinLockHandler PinLockHandler;

        internal PinLockBox _pinLock;
        /// <summary>Việc đang đợi mở khoá.</summary>
        Action _afterUnlock;

        /// <summary><see cref="HudState.PinLock"/> vừa đổi. Phiên đã mất, hay quản trị viên vừa gỡ mã đang hỏi, thì đóng hộp.</summary>
        public void PinLockUpdated()
        {
            if (State.PinLock == null || State.PinLock.Kind == PinLockKind.Unset && _pinLock != null && !_pinLock.Setting) ClosePinLock();
        }

        /// <summary>Mở hộp Khoá đồ: hỏi mã, đặt mã hay các nút, tuỳ trạng thái.</summary>
        internal void OpenPinLock()
        {
            ClosePinLock();
            if (State.PinLock == null) return;
            _pinLock = PinLockBox.Open(_windows.HudRoot, () => State.PinLock ?? new PinLockState(), SendPinLock);
        }

        public void ClosePinLock()
        {
            _afterUnlock = null;
            if (_pinLock != null) _pinLock.Close();
            _pinLock = null;
        }

        /// <summary>Chạy <paramref name="act"/> khi đồ không khoá; đang khoá thì hỏi mã, mở được thì chạy tiếp.</summary>
        internal void Unlocked(Action act)
        {
            if (!PinLocked)
            {
                act();
                return;
            }
            OpenPinLock();
            _afterUnlock = act;
        }

        bool PinLocked => State.PinLock != null && State.PinLock.At(GameClock.UtcNowMs) == PinLockKind.Locked;

        /// <summary>Server vừa chặn một việc vì đồ đang khoá: hỏi mã ngay, trừ khi hộp đang mở. Đang có Chi tiết món thì hộp nằm trên.</summary>
        public void PinLockRefused()
        {
            if (_pinLock == null) OpenPinLock();
        }

        /// <summary>Server trả lời một lệnh (<see cref="HudState.PinLock"/> đã cập nhật).</summary>
        public void PinLockAnswered(PinLockOp op, bool ok, string text)
        {
            if (_pinLock == null)
            {
                _windows.HudToast(text);
                return;
            }
            if (!_pinLock.Answered(op, ok, text)) return;
            _windows.HudToast(text);
            Action next = _afterUnlock;
            (_pinLock, _afterUnlock) = (null, null);
            if (!PinLocked) next?.Invoke();
        }

        string SendPinLock(PinLockOp op, string[] texts)
        {
            if (PinLockHandler == null) return NotConnected;
            string error = PinLockHandler.Do(op, texts);
            if (string.IsNullOrEmpty(error) && PinLockHandler.Waiting)
                UiTimedWait.Show(_windows.HudRoot, () => PinLockHandler == null || !PinLockHandler.Waiting, () =>
                {
                    if (_pinLock != null) _pinLock.Failed(Specs.TimedWaitSpec.TimeoutText);
                });
            return error;
        }
    }
}
