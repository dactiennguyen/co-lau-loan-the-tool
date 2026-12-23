using Games.Core.Net;

namespace Games.Core.Security
{
    /// <summary>Việc của gói Security (game-server/docs/rules/security.md#gói).</summary>
    public enum SecurityOp : byte
    {
        /// <summary>Trạng thái server tự gửi lúc vào game.</summary>
        None = 0,
        /// <summary>Đổi mật khẩu: mật khẩu hiện tại, mật khẩu mới, nhập lại.</summary>
        Password = 1,
        /// <summary>Gửi mã xác minh tới Gmail của tài khoản.</summary>
        SendCode = 2,
        /// <summary>Nhập mã trong thư.</summary>
        Code = 3,
    }

    /// <summary>Trạng thái bảo mật của tài khoản đang chơi, kèm kết quả của việc vừa làm.</summary>
    public sealed class SecurityInfo
    {
        /// <summary>Việc được trả lời; <see cref="SecurityOp.None"/>: chỉ là trạng thái, hay chưa tới được server.</summary>
        public SecurityOp Op;
        public bool Ok;
        public string Text = "";
        /// <summary>Gmail đã che (<c>ng•••@gmail.com</c>); rỗng: tài khoản không có Gmail.</summary>
        public string Email = "";
        public bool Verified;
        /// <summary>Server đang nhận xác minh (quản trị viên bật).</summary>
        public bool VerifyOpen;
        /// <summary>Số chữ số của mã.</summary>
        public int Digits = 6;
        /// <summary>Còn mã đã gửi, nhập được ngay.</summary>
        public bool HasCode;
        /// <summary>Giây phải chờ mới gửi được mã mới.</summary>
        public int Wait;

        public static SecurityInfo Fail(string? text) => new SecurityInfo { Text = text ?? "" };
    }

    public static class SecurityMessages
    {
        /// <param name="texts">chuỗi đi kèm, theo <see cref="SecurityOp"/>.</param>
        public static byte[] Do(SecurityOp op, params string[] texts)
        {
            var w = new PacketWriter().U8((byte)op);
            foreach (string t in texts) w.Str(t ?? "");
            return w.ToArray();
        }

        /// <summary>Byte thêm phía sau (server mới hơn) bỏ qua.</summary>
        public static SecurityInfo Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            return new SecurityInfo
            {
                Op = (SecurityOp)r.U8(), Ok = r.U8() != 0, Text = r.Str(), Email = r.Str(), Verified = r.U8() != 0, VerifyOpen = r.U8() != 0,
                Digits = r.U8(), HasCode = r.U8() != 0, Wait = r.U16(),
            };
        }
    }
}
