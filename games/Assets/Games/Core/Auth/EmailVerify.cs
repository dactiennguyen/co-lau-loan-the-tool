using Games.Core.Net;

namespace Games.Core.Auth
{
    /// <summary>Server hỏi xác minh Gmail (S2C 263, ngay trước LoginResult; game-server/docs/rules/verify.md#giao-thức).</summary>
    public sealed class EmailVerifyAsk
    {
        /// <summary>Chưa xác minh thì không vào được game; không thì chỉ nhắc, có nút Để sau.</summary>
        public bool Required;
        /// <summary>Gmail lúc đăng ký đã che (<c>ng•••@gmail.com</c>); trống: tài khoản cũ không có Gmail, phải nhờ quản trị viên.</summary>
        public string Email = "";
        /// <summary>Số chữ số của mã.</summary>
        public int Digits = 6;
        /// <summary>Còn mã đã gửi lần trước (mở Gmail làm rớt mạng rồi vào lại): nhập được ngay.</summary>
        public bool HasCode;
        /// <summary>Giây phải chờ mới gửi được mã mới.</summary>
        public int Wait;

        /// <summary><c>u8 bắt buộc, str Gmail, u8 số chữ số, u8 còn mã, u16 giây chờ</c>; byte thêm phía sau (server mới hơn) bỏ qua.</summary>
        public static EmailVerifyAsk Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            return new EmailVerifyAsk { Required = r.U8() != 0, Email = r.Str(), Digits = r.U8(), HasCode = r.U8() != 0, Wait = r.U16() };
        }
    }

    /// <summary>Trả lời một lệnh xác minh (S2C 264).</summary>
    public sealed class EmailVerifyAnswer
    {
        public const int Send = 1, Code = 2;

        /// <summary>0: server chưa trả lời (mất mạng), không phải từ chối.</summary>
        public int Step;
        public bool Ok;
        public string Text = "";
        public int Wait;

        /// <summary><c>u8 việc, u8 được, str câu báo, u16 giây chờ gửi lại</c>.</summary>
        public static EmailVerifyAnswer Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            return new EmailVerifyAnswer { Step = r.U8(), Ok = r.U8() != 0, Text = r.Str(), Wait = r.U16() };
        }

        public static EmailVerifyAnswer Fail(string? text) => new EmailVerifyAnswer { Text = text ?? "" };
    }

    public static class EmailVerifyMessages
    {
        /// <summary>EmailVerifyCode (C2S 264): <c>str mã</c>. EmailVerifySend (C2S 263) không có dữ liệu: Gmail luôn là Gmail lúc đăng ký.</summary>
        public static byte[] Code(string code) => new PacketWriter().Str(code ?? "").ToArray();
    }
}
