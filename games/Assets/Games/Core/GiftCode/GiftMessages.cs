using Games.Core.Net;

namespace Games.Core.GiftCode
{
    /// <summary>
    /// Gói mã quà tặng (game-server/docs/rules/giftcode.md; như <c>c2s/1223</c>, <c>s2c/1223</c> của game gốc). Vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class GiftMessages
    {
        /// <summary>GiftCode (C2S 123): <c>str mã</c> (client đã đổi chữ hoa, cắt dấu cách hai đầu).</summary>
        public static byte[] GiftCode(string code) => new PacketWriter().Str(code ?? "").ToArray();

        public static string GiftCode(byte[] payload)
        {
            var r = new PacketReader(payload);
            string code = r.Str();
            r.End();
            return code;
        }

        /// <summary>GiftCodeResult (S2C 123): <c>u8 được (1) / không (0), str lời</c>. Lỗi thì server gửi thêm Notice cùng lời.</summary>
        public static (bool ok, string text) GiftCodeResult(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U8() == 1, r.Str());
            r.End();
            return v;
        }

        public static byte[] GiftCodeResult(bool ok, string text) => new PacketWriter().U8(ok ? 1 : 0).Str(text ?? "").ToArray();

        /// <summary>GiftCodeOpen (S2C 124): rỗng, như <c>s2c/1224</c>; server gửi NpcClose ngay sau.</summary>
        public static byte[] GiftCodeOpen() => new byte[0];

        public static void GiftCodeOpen(byte[] payload) => new PacketReader(payload).End();
    }
}
