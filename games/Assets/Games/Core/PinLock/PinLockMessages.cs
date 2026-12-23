using Games.Core.Net;

namespace Games.Core.PinLock
{
    public enum PinLockKind
    {
        /// <summary>Chưa đặt mã: đồ dùng tự do.</summary>
        Unset = 0,
        Locked = 1,
        /// <summary>Đã nhập đúng mã trên máy này, tự khoá khi hết giờ.</summary>
        Open = 2,
    }

    /// <summary>Việc của gói PinLock, cùng số ở hai chiều.</summary>
    public enum PinLockOp
    {
        /// <summary>Server chỉ báo trạng thái; kèm <see cref="PinLockInfo.Ok"/> = false khi vừa chặn một việc vì đồ đang khoá.</summary>
        None = 0,
        Unlock = 1,
        Close = 2,
        Set = 3,
        Change = 4,
        Remove = 5,
        SendCode = 6,
        Reset = 7,
        /// <summary>Chọn giờ tự khoá.</summary>
        Auto = 8,
    }

    /// <summary>Gói PinLock đã đọc.</summary>
    public sealed class PinLockInfo
    {
        public readonly PinLockOp Op;
        public readonly bool Ok;
        public readonly string Text;
        public readonly PinLockKind Kind;
        /// <summary>Giây tới lúc tự khoá (chỉ khi đang mở; 0: không tự khoá).</summary>
        public readonly uint OpenSeconds;
        /// <summary>Số lần còn được nhập sai trước khi bị chặn.</summary>
        public readonly int Tries;
        /// <summary>Giây còn bị chặn nhập mã.</summary>
        public readonly uint BlockedSeconds;
        /// <summary>Gmail nhận mã đặt lại, đã che; rỗng khi không xin mã được.</summary>
        public readonly string Email;
        /// <summary>Giây tới lúc xin mã mới được.</summary>
        public readonly int ResendSeconds;
        /// <summary>Nhập đúng thì đồ mở khoá chừng này phút; 0: không tự khoá.</summary>
        public readonly int AutoMinutes;

        /// <summary>Server vừa chặn một việc vì đồ đang khoá: hỏi mã.</summary>
        public bool Refused => Op == PinLockOp.None && !Ok;

        internal PinLockInfo(PacketReader r)
        {
            Op = (PinLockOp)r.U8();
            Ok = r.U8() == 1;
            Text = r.Str();
            Kind = (PinLockKind)r.U8();
            OpenSeconds = r.U32();
            Tries = r.U8();
            BlockedSeconds = r.U32();
            Email = r.Str();
            ResendSeconds = r.U16();
            AutoMinutes = r.U16();
            r.End();
        }
    }

    /// <summary>Gói Khoá đồ (game-server/docs/rules/pin-lock.md#gói). Vector byte: game-server/tests/vectors/protocol.txt.</summary>
    public static class PinLockMessages
    {
        /// <summary>
        /// PinLock (C2S 281): <c>u8 việc</c> rồi các chữ của việc đó: mở khoá, đặt, bỏ là mã đồ; đổi là mã cũ, mã mới; đặt lại là mã
        /// trong thư, mã đồ mới; chọn giờ tự khoá là mã đồ và số phút (gửi bằng <c>u16</c>); khoá ngay và gửi mã không có gì.
        /// </summary>
        public static byte[] Do(PinLockOp op, params string[] texts)
        {
            var w = new PacketWriter().U8((int)op);
            if (op == PinLockOp.Auto) return w.Str(texts[0]).U16(int.Parse(texts[1])).ToArray();
            foreach (string t in texts) w.Str(t);
            return w.ToArray();
        }

        /// <summary>
        /// PinLock (S2C 281): <c>u8 việc vừa làm, u8 được, str lời, u8 trạng thái, u32 giây còn mở, u8 lần thử còn, u32 giây còn bị chặn,
        /// str Gmail đã che, u16 giây chờ gửi lại, u16 phút tự khoá</c>.
        /// </summary>
        public static PinLockInfo Info(byte[] payload) => new PinLockInfo(new PacketReader(payload));
    }

    public static class PinRules
    {
        public const int Digits = 4, CodeDigits = 6;
        /// <summary>Số phút tự khoá người chơi chọn được; 0 là tắt. Server nhận mọi số từ 5 phút tới 7 ngày.</summary>
        public static readonly int[] AutoChoices = { 0, 15, 30, 60, 120, 240, 480, 720, 1440 };

        /// <summary>Mã dễ đoán: bốn số giống nhau hay liền nhau (0123, 9876). Cùng luật với server, hỏi sớm để khỏi phải nhập hai lần.</summary>
        public static bool Weak(string pin)
        {
            if (pin == null || pin.Length < 2) return false;
            int step = pin[1] - pin[0];
            if (step < -1 || step > 1) return false;
            for (int i = 2; i < pin.Length; i++)
                if (pin[i] - pin[i - 1] != step)
                    return false;
            return true;
        }
    }
}
