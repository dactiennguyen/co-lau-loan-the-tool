using System;
using FarmStatus = Games.Core.AutoFarm.AutoFarmSpec.Status;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#thanh-hud-comgbsqj
    /// <summary>
    /// Giờ tự động phía client (<c>com.mh.a.sqf</c> + <c>sqg</c>): lưu số của <c>s2c/1276</c> cùng giờ máy lúc nhận, rồi tự
    /// đếm lùi khi server nói đang chạy. Chưa nhận gói nào thì <see cref="Known"/> sai.
    /// </summary>
    public sealed class AutoClock
    {
        public bool Known { get; private set; }
        public bool Running { get; private set; }
        /// <summary>Máy chủ không tính giờ (<see cref="AutoFarmSpec.UnlimitedLeftMs"/>): không hết giờ, không hiện giờ còn lại.</summary>
        public bool Unlimited { get; private set; }
        public long LeftMs { get; private set; }
        public long FreeUsedMs { get; private set; }
        public long FreeMaxMs { get; private set; }
        public int Level { get; private set; } = AutoFarmSpec.DefaultLevel;
        public long ReceivedAt { get; private set; }

        /// <summary><c>sqf.a(sqg, J)</c> 0x19e4a24: lưu, kẹp số âm về 0 (<c>max(0, …)</c>).</summary>
        public void Set(bool running, long left, long freeUsed, long freeMax, int level, long now, bool unlimited = false)
        {
            Known = true;
            Running = running;
            Unlimited = unlimited;
            LeftMs = Math.Max(0, left);
            FreeUsedMs = Math.Max(0, freeUsed);
            FreeMaxMs = Math.Max(0, freeMax);
            Level = Math.Max(0, level);
            ReceivedAt = now;
        }

        public void Clear()
        {
            Known = Running = Unlimited = false;
            LeftMs = FreeUsedMs = FreeMaxMs = 0;
            Level = AutoFarmSpec.DefaultLevel;
            ReceivedAt = 0;
        }

        /// <summary><c>sqf.a(now)</c>: <c>max(0, b − (now − h))</c> khi đang chạy, <c>b</c> khi không.</summary>
        public long Left(long now) => Unlimited ? long.MaxValue : Running ? Math.Max(0, LeftMs - (now - ReceivedAt)) : LeftMs;

        /// <summary><c>sqf.b(now)</c>: <c>c + (now − h)</c> khi đang chạy, <c>c</c> khi không.</summary>
        public long Used(long now) => Running ? FreeUsedMs + Math.Max(0, now - ReceivedAt) : FreeUsedMs;

        /// <summary><c>sqf.d(J)</c> 0x19e8154: <c>H:MM:SS</c>, giờ không đệm, giây làm tròn xuống, số âm thành 0:00:00.</summary>
        public static string Format(long ms)
        {
            long s = Math.Max(0, ms) / 1000;
            return $"{s / 3600}:{s % 3600 / 60:00}:{s % 60:00}";
        }

        /// <summary>Dòng một của cửa sổ (<c>sqa.act</c> 0x27b648c).</summary>
        public string Line1(long now) => FarmStatus.TimePrefix + (Known ? Format(Left(now)) : FarmStatus.Unknown);

        /// <summary>Dòng hai (<c>sqf.a(J, J)</c> 0x19e7178): rỗng khi chưa có số.</summary>
        public string Line2(long now) =>
            !Known ? "" : FreeMaxMs > 0 ? string.Format(FarmStatus.FreeFormat, Format(Used(now)), Format(FreeMaxMs)) : FarmStatus.Buy;
    }
}
