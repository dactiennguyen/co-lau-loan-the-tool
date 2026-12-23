using System;
using Games.Core.Net;

namespace Games.Core.Auth
{
    /// <summary>Ảnh mã xác nhận dùng cho việc gì: đăng ký hay đăng nhập (byte của C2S Captcha, đuôi của S2C Captcha).</summary>
    public enum CaptchaPurpose
    {
        Register = 0,
        Login = 1,
    }

    /// <summary>Ảnh mã xác nhận (S2C Captcha 321). <see cref="Id"/> 0: lúc này không cần nhập, ẩn ô mã.</summary>
    public sealed class CaptchaImage
    {
        public uint Id;
        /// <summary>Số ký tự của mã (ô nhập không cho gõ quá).</summary>
        public int Length;
        /// <summary>Ảnh PNG cao 60, rộng 28 + 28 × số ký tự; rỗng khi <see cref="Id"/> 0.</summary>
        public byte[] Png = Array.Empty<byte>();
        /// <summary>Ảnh cho màn nào: gói có <c>u8 1</c> ở cuối là cho đăng nhập, không có là cho đăng ký.</summary>
        public CaptchaPurpose Purpose;

        public bool Shown => Id != 0;
    }

    /// <summary>RegisterGuard (S2C 320): server đang hỏi mã khi đăng ký, khi đăng nhập hay không.</summary>
    public readonly struct CaptchaGuard
    {
        public readonly bool Register, Login;

        public CaptchaGuard(bool register, bool login)
        {
            Register = register;
            Login = login;
        }

        public bool For(CaptchaPurpose purpose) => purpose == CaptchaPurpose.Login ? Login : Register;
    }

    /// <summary>
    /// Gói captcha (game-server/docs/rules/register-guard.md, không tăng giao thức). Đăng ký: S2C RegisterGuard 320 <c>u8 bật</c> ngay sau
    /// Welcome; C2S Captcha 320 rỗng (xin ảnh, chỉ gửi khi kết nối đã nhận RegisterGuard bật); S2C Captcha 321 <c>u32 mã, u8 số ký tự,
    /// u32 n, n byte PNG</c>; C2S Register thêm <c>u32 mã, str đáp án</c> ở cuối khi có mã (<see cref="AuthMessages.Register"/>). Đăng nhập:
    /// RegisterGuard thêm <c>u8 mã khi đăng nhập</c>; C2S Captcha <c>u8 1</c> xin ảnh cho đăng nhập; S2C Captcha thêm <c>u8 1</c> ở cuối;
    /// C2S Login thêm <c>u32 mã, str đáp án</c> (<see cref="AuthMessages.Login"/>); S2C LoginTicket 322 <c>str vé</c>.
    /// </summary>
    public static class CaptchaMessages
    {
        /// <summary>RegisterGuard (S2C 320), byte đầu: captcha khi đăng ký có bật không.</summary>
        public static bool Guard(byte[] payload) => ReadGuard(payload).Register;

        /// <summary>RegisterGuard (S2C 320): <c>u8 mã khi đăng ký, u8 mã khi đăng nhập</c>; thiếu byte hai (server chưa có mã đăng nhập) coi là 0, byte thêm
        /// phía sau (server mới hơn) bỏ qua.</summary>
        public static CaptchaGuard ReadGuard(byte[] payload)
        {
            var r = new PacketReader(payload);
            bool register = r.U8() != 0;
            return new CaptchaGuard(register, r.Remaining > 0 && r.U8() != 0);
        }

        public static byte[] Guard(bool on) => new PacketWriter().U8(on ? 1 : 0).ToArray();

        public static byte[] Guard(bool register, bool login) => new PacketWriter().U8(register ? 1 : 0).U8(login ? 1 : 0).ToArray();

        /// <summary>Captcha (C2S 320) xin ảnh cho đăng ký: rỗng.</summary>
        public static byte[] Request() => Array.Empty<byte>();

        /// <summary>Captcha (C2S 320): rỗng là ảnh cho đăng ký, <c>u8 1</c> là ảnh cho đăng nhập.</summary>
        public static byte[] Request(CaptchaPurpose purpose) => purpose == CaptchaPurpose.Login ? new byte[] { 1 } : Request();

        /// <summary>Captcha (S2C 321): <c>u32 mã, u8 số ký tự, u32 n, n byte PNG</c>; ảnh cho đăng nhập thêm <c>u8 1</c> ở cuối.</summary>
        public static CaptchaImage Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            var c = new CaptchaImage { Id = r.U32(), Length = r.U8() };
            c.Png = r.Raw((int)Math.Min(r.U32(), int.MaxValue));
            c.Purpose = r.Remaining > 0 && r.U8() == 1 ? CaptchaPurpose.Login : CaptchaPurpose.Register;
            return c;
        }

        public static byte[] Write(CaptchaImage c)
        {
            byte[] png = c.Png ?? Array.Empty<byte>();
            PacketWriter w = new PacketWriter().U32(c.Id).U8(c.Length).U32((uint)png.Length).Raw(png);
            if (c.Purpose == CaptchaPurpose.Login) w.U8(1);
            return w.ToArray();
        }

        /// <summary>LoginTicket (S2C 322): <c>str vé</c>.</summary>
        public static string Ticket(byte[] payload) => new PacketReader(payload).Str();

        public static byte[] Ticket(string ticket) => new PacketWriter().Str(ticket ?? "").ToArray();
    }
}
