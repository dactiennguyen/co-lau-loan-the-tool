using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.AutoFarm
{
    /// <summary>AutoStatus đã đọc (như <c>s2c/1276</c>: <c>com.mh.a.sqe</c> + <c>sqg</c>, docs/app/auto-fight-original.md#server-trả-s2c1276).</summary>
    public sealed class AutoStatus
    {
        public int Kind, Code;
        public string Text = "";
        public bool Running;
        public long LeftMs, FreeUsedMs, FreeMaxMs;
        public int Level;
        /// <summary>Còn lại là <see cref="AutoFarmSpec.UnlimitedLeftMs"/>: máy chủ không tính giờ (<see cref="LeftMs"/> = <c>long.MaxValue</c>).</summary>
        public bool Unlimited;
    }

    /// <summary>
    /// Gói Tự động (game-server/docs/rules/auto.md; như <c>c2s/1276</c>, <c>s2c/1276</c> của game gốc). Vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class AutoMessages
    {
        public const int Open = 0, Start = 1, Stop = 2, Push = 100;
        public const int StopPlain = 0, StopNotice = 1, StopBattle = 2;
        public const int Ok = 0;

        /// <summary>Auto (C2S 210) mở cửa sổ: <c>u8 0</c>.</summary>
        public static byte[] OpenWindow() => new PacketWriter().U8(Open).ToArray();

        /// <summary>Auto (C2S 210) bắt đầu: <c>u8 1, u16 n, n × u32 mã loại quái, u8 cờ</c>.</summary>
        public static byte[] Begin(IReadOnlyList<int> mobs, int flags)
        {
            var w = new PacketWriter().U8(Start).U16(mobs.Count);
            foreach (int m in mobs) w.U32((uint)m);
            return w.U8(flags).ToArray();
        }

        /// <summary>Gói dựng bằng <see cref="Begin"/>.</summary>
        public static bool IsBegin(byte[] payload) => payload.Length > 0 && payload[0] == Start;

        /// <summary>Auto (C2S 210) dừng: <c>u8 2, u8 lý do</c>.</summary>
        public static byte[] End(int why) => new PacketWriter().U8(Stop).U8(why).ToArray();

        /// <summary>Đọc lại gói Auto (test): loại, các mã quái, cờ hay lý do.</summary>
        public static (int kind, List<int> mobs, int extra) Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            int kind = r.U8();
            var mobs = new List<int>();
            int extra = 0;
            if (kind == Start)
            {
                int n = r.U16();
                for (int i = 0; i < n; i++) mobs.Add((int)r.U32());
                extra = r.U8();
            }
            else if (kind == Stop) extra = r.U8();
            r.End();
            return (kind, mobs, extra);
        }

        /// <summary>
        /// AutoStatus (S2C 210): <c>u8 loại, u8 mã, str lời, u8 đang chạy, u64 còn lại ms, u64 đã dùng miễn phí ms,
        /// u64 hạn miễn phí ms, u16 cấp mở</c>. Còn lại = <see cref="AutoFarmSpec.UnlimitedLeftMs"/> là không giới hạn giờ.
        /// </summary>
        public static AutoStatus Status(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new AutoStatus { Kind = r.U8(), Code = r.U8(), Text = r.Str(), Running = r.U8() != 0 };
            ulong left = r.U64();
            v.Unlimited = left == AutoFarmSpec.UnlimitedLeftMs;
            v.LeftMs = v.Unlimited ? long.MaxValue : (long)left;
            v.FreeUsedMs = (long)r.U64();
            v.FreeMaxMs = (long)r.U64();
            v.Level = r.U16();
            r.End();
            return v;
        }

        public static byte[] Status(AutoStatus v) =>
            new PacketWriter().U8(v.Kind).U8(v.Code).Str(v.Text ?? "").U8(v.Running ? 1 : 0).U64(v.Unlimited ? AutoFarmSpec.UnlimitedLeftMs : (ulong)v.LeftMs).U64((ulong)v.FreeUsedMs)
                .U64((ulong)v.FreeMaxMs).U16(v.Level).ToArray();
    }
}
