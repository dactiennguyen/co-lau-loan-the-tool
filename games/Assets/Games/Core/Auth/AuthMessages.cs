using System;
using System.Collections.Generic;
using System.Globalization;
using Games.Core.Net;

namespace Games.Core.Auth
{
    /// <summary>Kết quả RegisterResult / LoginResult (S2C 2, 3).</summary>
    public readonly struct AuthReply
    {
        public readonly bool Ok;
        public readonly string? Username;
        public readonly string? FullName;
        public readonly string? Error;

        public AuthReply(bool ok, string? username, string? fullName, string? error)
        {
            Ok = ok;
            Username = username;
            FullName = fullName;
            Error = error;
        }
    }

    /// <summary>
    /// Khối nhân vật (game-server/README.md): <c>str tên, u8 mã hệ (1 Hỏa, 2 Lôi, 4 Thủy), u16 cấp, u8×6 lựa chọn
    /// (giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ)</c>. Dùng trong CreateResult và đầu CharacterInfo.
    /// </summary>
    public sealed class CharacterBlock
    {
        public const int Choices = 6;

        public string Name = "";
        public int Element;
        public int Level;
        public byte[] Appearance = new byte[Choices];

        public static CharacterBlock Read(PacketReader r)
        {
            var c = new CharacterBlock { Name = r.Str(), Element = r.U8(), Level = r.U16() };
            c.Appearance = r.Raw(Choices);
            return c;
        }

        public PacketWriter Write(PacketWriter w) => w.Str(Name).U8(Element).U16(Level).Raw(Appearance);
    }

    /// <summary>Một hàng của CharacterOptions (S2C 6): tiêu đề và các lựa chọn (tên, bảng màu ARGB).</summary>
    public sealed class OptionRow
    {
        public string Title = "";
        public List<(string name, uint[] palette)> Choices = new List<(string name, uint[] palette)>();
    }

    /// <summary>
    /// Gói tài khoản và nhân vật trước khi vào game (bước 1 của docs/remake/client-server-plan.md). Bố cục:
    /// game-server/README.md; vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class AuthMessages
    {
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>Register (C2S 2): <c>str tên đăng nhập, str mật khẩu, str nhập lại, str họ và tên, str ngày sinh
        /// (yyyy-MM-dd), str email</c>; có ô mã xác nhận (<paramref name="captchaId"/> khác 0) thì thêm <c>u32 mã, str đáp án</c> ở cuối
        /// (<see cref="CaptchaMessages"/>), không thì như cũ.</summary>
        public static byte[] Register(string username, string password, string confirm, string fullName, DateTime? birthDate, string email,
            uint captchaId = 0, string? captcha = null)
        {
            PacketWriter w = new PacketWriter()
                .Str(username ?? "")
                .Str(password ?? "")
                .Str(confirm ?? "")
                .Str(fullName ?? "")
                .Str(birthDate?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? "")
                .Str(email ?? "");
            if (captchaId != 0) w.U32(captchaId).Str(captcha ?? "");
            return w.ToArray();
        }

        /// <summary>Login (C2S 3): <c>str tên đăng nhập, str mật khẩu</c>; có ô mã xác nhận (<paramref name="captchaId"/> khác 0) hay có vé
        /// đăng nhập thì thêm <c>u32 mã, str đáp án</c> ở cuối, mã 0 là đáp án chứa vé (<see cref="CaptchaMessages"/>); không thì như cũ.
        /// Ảnh mã và vé chỉ server có mã đăng nhập mới gửi, nên server cũ không bao giờ nhận hai ô thêm.</summary>
        public static byte[] Login(string username, string password, uint captchaId = 0, string? captcha = null, string? ticket = null)
        {
            PacketWriter w = new PacketWriter().Str(username ?? "").Str(password ?? "");
            if (captchaId != 0) w.U32(captchaId).Str(captcha ?? "");
            else if (!string.IsNullOrEmpty(ticket)) w.U32(0).Str(ticket);
            return w.ToArray();
        }

        /// <summary>CreateCharacter (C2S 7): <c>str tên nhân vật, u8×6 chỉ số lựa chọn</c>.</summary>
        public static byte[] CreateCharacter(string name, byte[] appearance)
        {
            if (appearance == null || appearance.Length != CharacterBlock.Choices)
                throw new ArgumentException($"Cần {CharacterBlock.Choices} chỉ số lựa chọn", nameof(appearance));
            return new PacketWriter().Str(name ?? "").Raw(appearance).ToArray();
        }

        /// <summary>RegisterResult / LoginResult: thành công <c>u8 1, str tên đăng nhập, str họ và tên</c>; không
        /// <c>u8 0, str câu báo lỗi</c>.</summary>
        public static AuthReply AuthResult(byte[] payload)
        {
            var r = new PacketReader(payload);
            int ok = r.U8();
            AuthReply reply;
            if (ok == 1) reply = new AuthReply(true, r.Str(), r.Str(), null);
            else if (ok == 0) reply = new AuthReply(false, null, null, r.Str());
            else throw new FormatException($"Kết quả đăng nhập lạ: {ok}");
            r.End();
            return reply;
        }

        public static byte[] AuthResult(AuthReply reply) => reply.Ok
            ? new PacketWriter().U8(1).Str(reply.Username!).Str(reply.FullName!).ToArray()
            : new PacketWriter().U8(0).Str(reply.Error!).ToArray();

        /// <summary>EnterResult (S2C 5): <c>u8 0</c> chưa có nhân vật, <c>u8 1</c> có (CharacterInfo, Map… theo sau).</summary>
        public static bool EnterResult(byte[] payload)
        {
            var r = new PacketReader(payload);
            int v = r.U8();
            r.End();
            if (v > 1) throw new FormatException($"EnterResult lạ: {v}");
            return v == 1;
        }

        /// <summary>CreateResult (S2C 7): thành công <c>u8 1</c> + khối nhân vật; không <c>u8 0, str câu báo lỗi</c>.</summary>
        public static (CharacterBlock? character, string? error) CreateResult(byte[] payload)
        {
            var r = new PacketReader(payload);
            int ok = r.U8();
            (CharacterBlock?, string?) result;
            if (ok == 1) result = (CharacterBlock.Read(r), null);
            else if (ok == 0) result = (null, r.Str());
            else throw new FormatException($"Kết quả tạo nhân vật lạ: {ok}");
            r.End();
            return result;
        }

        public static byte[] CreateResult(CharacterBlock character, string error) => character != null
            ? character.Write(new PacketWriter().U8(1)).ToArray()
            : new PacketWriter().U8(0).Str(error).ToArray();

        /// <summary>Khối nhân vật ở đầu CharacterInfo (S2C 8); phần chỉ số sau đó đọc ở bước 3.</summary>
        public static CharacterBlock CharacterInfoHead(byte[] payload) => CharacterBlock.Read(new PacketReader(payload));

        /// <summary>CharacterOptions (S2C 6): <c>u8 số hàng</c>; mỗi hàng <c>str tiêu đề, u8 n</c>; mỗi lựa chọn
        /// <c>str tên, u8 số màu, u32×n màu ARGB</c>.</summary>
        public static List<OptionRow> CharacterOptions(byte[] payload)
        {
            var r = new PacketReader(payload);
            int rows = r.U8();
            var list = new List<OptionRow>(rows);
            for (int i = 0; i < rows; i++)
            {
                var row = new OptionRow { Title = r.Str() };
                int n = r.U8();
                for (int j = 0; j < n; j++)
                {
                    string name = r.Str();
                    var palette = new uint[r.U8()];
                    for (int k = 0; k < palette.Length; k++) palette[k] = r.U32();
                    row.Choices.Add((name, palette));
                }
                list.Add(row);
            }
            r.End();
            return list;
        }

        public static byte[] CharacterOptions(List<OptionRow> rows)
        {
            var w = new PacketWriter().U8(rows.Count);
            foreach (OptionRow row in rows)
            {
                w.Str(row.Title).U8(row.Choices.Count);
                foreach ((string name, uint[] palette) in row.Choices)
                {
                    w.Str(name).U8(palette.Length);
                    foreach (uint argb in palette) w.U32(argb);
                }
            }
            return w.ToArray();
        }
    }
}
