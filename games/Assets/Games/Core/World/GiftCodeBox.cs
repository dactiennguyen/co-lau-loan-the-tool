using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    /// <summary>
    /// Ô nhập mã của tab Giftcode (Phúc lợi), theo <c>com.g.g.sqn</c> của game gốc 1.1.2 (docs/app/hud-windows.md#giftcode-nhập-mã):
    /// <list type="bullet">
    /// <item>Xác nhận (<c>sqn.f</c>): chuẩn hoá mã; mã trống thì hiện lời đỏ "Bạn chưa nhập mã quà tặng." và không gửi; đang
    /// chờ thì bỏ qua; gửi được thì xoá lời cũ và chờ (<c>m</c>).</item>
    /// <item>Kết quả (<c>sqn.a(Z, String)</c>): hết chờ, khoá nút <see cref="GiftCodeSpec.ResultCooldown"/> giây (<c>n</c>), hiện lời
    /// của server (<c>o</c>), xanh khi được, đỏ khi không (<c>p</c>); được thì xoá ô mã.</item>
    /// <item>Nút mờ khi đang chờ hay còn khoá (<c>sqn.draw</c>).</item>
    /// </list>
    /// </summary>
    public sealed class GiftCodeBox
    {
        /// <summary>Lời đang hiện thay dòng "Phần thưởng sẽ được gửi vào hộp thư."; "" thì hiện dòng đó.</summary>
        public string Message { get; private set; } = "";

        /// <summary>Lời là kết quả được (chữ xanh); không thì chữ đỏ.</summary>
        public bool Ok { get; private set; }

        /// <summary>Đã gửi mã, chưa có kết quả.</summary>
        public bool Waiting { get; private set; }

        /// <summary>Số giây còn khoá nút sau khi có kết quả.</summary>
        public float Cooldown { get; private set; }

        /// <summary>Tăng mỗi lần ô mã phải xoá (nhập được).</summary>
        public int Cleared { get; private set; }

        public bool CanPress => !Waiting && Cooldown <= 0;

        /// <summary>Cắt dấu cách hai đầu, đổi chữ hoa (<c>sqn.a(String)</c>: <c>trim().toUpperCase(Locale.ROOT)</c>).</summary>
        public static string Normalize(string text) => (text ?? "").Trim().ToUpperInvariant();

        /// <summary>Bấm Xác nhận với chữ trong ô. <paramref name="send"/> gửi mã đã chuẩn hoá, trả câu lỗi hay "" khi đã gửi.
        /// Trả true khi đã gửi.</summary>
        public bool Submit(string input, Func<string, string> send)
        {
            string code = Normalize(input);
            if (code.Length == 0)
            {
                (Message, Ok) = (GiftCodeSpec.Empty, false);
                return false;
            }
            if (!CanPress) return false;
            string error = send != null ? send(code) : GiftCodeSpec.NotConnected;
            if (!string.IsNullOrEmpty(error))
            {
                (Message, Ok) = (error, false);
                return false;
            }
            Waiting = true;
            Message = "";
            return true;
        }

        /// <summary>Server trả kết quả.</summary>
        public void Result(bool ok, string text)
        {
            Waiting = false;
            Cooldown = GiftCodeSpec.ResultCooldown;
            (Message, Ok) = (text ?? "", ok);
            if (ok) Cleared++;
        }

        public void Tick(float seconds)
        {
            if (Cooldown > 0) Cooldown = Math.Max(0, Cooldown - seconds);
        }

        /// <summary>Mất kết nối, đăng xuất: hết chờ, xoá lời.</summary>
        public void Reset()
        {
            Waiting = false;
            Cooldown = 0;
            Message = "";
            Ok = false;
        }
    }
}
