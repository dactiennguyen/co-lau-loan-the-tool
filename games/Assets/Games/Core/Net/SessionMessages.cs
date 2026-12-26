namespace Games.Core.Net
{
    /// <summary>Các gói của phiên kết nối (bắt tay, giữ kết nối, server đóng): Hello/Welcome, Ping/Pong, Error, Kicked.</summary>
    public static class SessionMessages
    {
        /// <summary>
        /// Hello (C2S 1): <c>u16 phiên bản giao thức</c>, rồi máy nếu có (game-server/docs/rules/device.md#mã-máy): <c>u8 nền tảng, str tên
        /// máy, str hệ điều hành, str mã máy</c>, để server ghi máy vào mọi dòng lịch sử đăng nhập của kết nối. Phải là gói đầu tiên.
        /// </summary>
        public static byte[] Hello(int version = Opcodes.ProtocolVersion, Games.Core.Device.DeviceHello device = null)
        {
            var w = new PacketWriter().U16(version);
            if (device != null)
                w.U8((byte)device.Platform).Str(device.Machine.Model).Str(device.Machine.Os).Str(device.Machine.Id);
            return w.ToArray();
        }

        /// <summary>Welcome (S2C 1): <c>u16 phiên bản, str tên server</c>.</summary>
        public static (int version, string serverName) Welcome(byte[] payload)
        {
            var r = new PacketReader(payload);
            int version = r.U16();
            string name = r.Str();
            r.End();
            return (version, name);
        }

        /// <summary>Ping (C2S 4): <c>u32 số bất kỳ</c>; server trả Pong cùng số.</summary>
        public static byte[] Ping(uint nonce) => new PacketWriter().U32(nonce).ToArray();

        /// <summary>Pong (S2C 4): <c>u32</c> số của Ping.</summary>
        public static uint Pong(byte[] payload)
        {
            var r = new PacketReader(payload);
            uint nonce = r.U32();
            r.End();
            return nonce;
        }

        /// <summary>Refused (S2C 254): <c>u16 opcode c2s của yêu cầu bị từ chối</c>.</summary>
        public static int Refused(byte[] payload)
        {
            var r = new PacketReader(payload);
            int opcode = r.U16();
            r.End();
            return opcode;
        }

        /// <summary>Refused (S2C 254) cho test và nguồn giả.</summary>
        public static byte[] Refused(int opcode) => new PacketWriter().U16(opcode).ToArray();

        /// <summary>Error (S2C 255) và Kicked (S2C 56): <c>str lý do</c>; server đóng kết nối ngay sau gói này.</summary>
        public static string Reason(byte[] payload)
        {
            var r = new PacketReader(payload);
            string reason = r.Str();
            r.End();
            return reason;
        }
    }
}
