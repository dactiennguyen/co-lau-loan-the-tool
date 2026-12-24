using System;
using System.Collections.Generic;
using Games.Core.Lucky;
using Games.Core.Text;

namespace Games.Core.Welfare
{
    /// <summary>
    /// Nút Điểm danh và Nhận quà của Phúc lợi ở chế độ Online, theo game gốc 1.1.2 (docs/app/hud-windows.md#phúc-lợi-nối-máy-chủ):
    /// <list type="bullet">
    /// <item>Điểm danh (<c>com.g.g.sql.a(FF)Z</c> 0x2f51244): đã có tiến độ và hôm nay đã điểm danh thì bỏ qua; đang chờ thì bỏ qua;
    /// không thì chờ và gửi (<c>c2s/1232 (64, 0)</c>).</item>
    /// <item>Nhận quà (<c>com.g.g.sqy.f()</c> 0x2fcdd4c): đang chờ hay chưa có tiến độ thì bỏ qua; không mốc nào nhận được thì báo
    /// <see cref="NothingReady"/>; đúng một mốc thì nhận mốc đó (<c>sqy.b(I)</c>, <c>c2s/1232 (sựKiện, mãMốc)</c>); từ hai mốc thì nhận
    /// tất cả (<c>c2s/1233 (sựKiện)</c>).</item>
    /// <item>Hết chờ khi có kết quả hay tiến độ mới (<c>sqy.a(JZ…)</c> 0x2fcf1ec, <c>sqy.a(sqbe)</c> 0x2fc50ec đặt <c>g</c> = 0).</item>
    /// </list>
    /// Mỗi phần chờ riêng như mỗi <c>sqy</c> có cờ <c>g</c> riêng. Game gốc chờ không hạn; ở đây thôi chờ sau <see cref="WaitLimit"/> và khi
    /// có Notice (server từ chối không gửi WelfareInfo), để nút không kẹt cả phiên.
    /// </summary>
    public sealed class WelfareBox
    {
        /// <summary>Lời khi bấm Nhận quà mà không mốc nào nhận được (<c>sqy.f()</c> → <c>com.g.o.sqr.a</c>, toast).</summary>
        public static string NothingReady => L.T("welfare.error.nothing_ready");

        /// <summary>Phần điểm danh (như WelfareMessages.CheckIn); 1–3 là phần của WelfareClaim.</summary>
        public const int CheckInPart = 0;

        /// <summary>Phần Mốc tiêu (gói riêng, không phải phần của WelfareClaim).</summary>
        public const int SpendPart = 4;

        /// <summary>Phần Mốc nạp (gói riêng, không phải phần của WelfareClaim).</summary>
        public const int TopupPart = 5;

        public const int Ready = 1;

        /// <summary>Chờ trả lời tối đa bao lâu (như <see cref="LuckyBoard.WaitLimit"/>).</summary>
        public static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(15);

        readonly DateTime[] _since = new DateTime[TopupPart + 1];
        readonly bool[] _waiting = new bool[TopupPart + 1];

        /// <summary>Phần <paramref name="part"/> (0 điểm danh, 1–3, 4 Mốc tiêu, 5 Mốc nạp) đã gửi, chưa có trả lời.</summary>
        public bool Waiting(int part) => part >= 0 && part < _waiting.Length && _waiting[part] && DateTime.UtcNow - _since[part] < WaitLimit;

        public bool Any
        {
            get
            {
                for (int i = 0; i < _waiting.Length; i++)
                    if (Waiting(i)) return true;
                return false;
            }
        }

        void Wait(int part)
        {
            _waiting[part] = true;
            _since[part] = DateTime.UtcNow;
        }

        /// <summary>Bấm Điểm danh. <paramref name="loaded"/>: đã có tiến độ của server. <paramref name="send"/> trả câu lỗi hay "" khi đã
        /// gửi. Trả lời để báo người chơi ("" khi không có gì).</summary>
        public string CheckIn(bool loaded, bool checkedToday, Func<string> send)
        {
            if (loaded && checkedToday) return "";
            if (Waiting(CheckInPart)) return "";
            string error = send != null ? send() : "";
            if (!string.IsNullOrEmpty(error)) return error;
            Wait(CheckInPart);
            return "";
        }

        /// <summary>
        /// Bấm Nhận quà của phần <paramref name="part"/> (1–3, 4 Mốc tiêu, 5 Mốc nạp). <paramref name="rows"/>: (mã mốc, trạng thái) theo thứ tự của server.
        /// <paramref name="send"/> gửi <c>(phần, mã mốc)</c> (0 = tất cả), trả câu lỗi hay "" khi đã gửi.
        /// </summary>
        public string Claim(int part, bool loaded, IReadOnlyList<(long id, int state)> rows, Func<int, uint, string> send)
        {
            if (part <= CheckInPart || part >= _waiting.Length) return "";
            if (Waiting(part) || !loaded) return "";
            int ready = 0;
            long one = 0;
            foreach ((long id, int state) in rows)
                if (state == Ready)
                {
                    ready++;
                    one = id;
                }
            return ready == 0 ? NothingReady : Send(part, ready == 1 ? (uint)one : 0u, send);
        }

        /// <summary>Bấm Nhận trên thẻ của một mốc đang nhận được.</summary>
        public string ClaimOne(int part, uint id, Func<int, uint, string> send)
        {
            if (part <= CheckInPart || part >= _waiting.Length || Waiting(part)) return "";
            return Send(part, id, send);
        }

        string Send(int part, uint id, Func<int, uint, string> send)
        {
            string error = send != null ? send(part, id) : "";
            if (!string.IsNullOrEmpty(error)) return error;
            Wait(part);
            return "";
        }

        /// <summary>Có trả lời của riêng phần <paramref name="part"/> (SpendInfo, TopupInfo).</summary>
        public void Answered(int part) => _waiting[part] = false;

        /// <summary>Có WelfareResult, WelfareInfo hay Notice: hết chờ mọi phần.</summary>
        public void Answered() => Array.Clear(_waiting, 0, _waiting.Length);
    }
}
