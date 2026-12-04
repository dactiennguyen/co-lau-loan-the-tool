using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Friends
{
    /// <summary>Một dòng của gói Friends: mã nhân vật, tên, cấp hiện tại, đang trong game hay không.</summary>
    public sealed class FriendRow
    {
        public ulong Id;
        public string Name = "";
        public int Level;
        public bool Online;
    }

    /// <summary>Một tin chat riêng (gói Whisper): người gửi và người nhận (mã, tên), chữ server đã làm sạch.</summary>
    public sealed class WhisperMessage
    {
        public ulong From;
        public string FromName = "";
        public ulong To;
        public string ToName = "";
        public string Text = "";
    }

    /// <summary>
    /// Gói Bạn bè và chat riêng (game-server/docs/rules/friends.md; như <c>c2s/1196</c>–<c>1199</c>, <c>s2c/1196</c>,
    /// <c>s2c/1199</c> của game gốc). Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class FriendMessages
    {
        /// <summary>FriendAdd (C2S 171), FriendRemove (C2S 172): <c>u64 mã nhân vật</c>. FriendList (C2S 170) rỗng.</summary>
        public static byte[] FriendId(ulong id) => new PacketWriter().U64(id).ToArray();

        public static ulong FriendId(byte[] payload)
        {
            var r = new PacketReader(payload);
            ulong id = r.U64();
            r.End();
            return id;
        }

        /// <summary>Whisper (C2S 173): <c>u64 mã người nhận, str chữ</c>.</summary>
        public static byte[] Whisper(ulong to, string text) => new PacketWriter().U64(to).Str(text ?? "").ToArray();

        public static (ulong to, string text) WhisperSend(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U64(), r.Str());
            r.End();
            return v;
        }

        /// <summary>Friends (S2C 170): <c>u16 n, n × {u64 mã, str tên, u16 cấp, u8 đang trong game}</c>, người online trước rồi theo tên.</summary>
        public static List<FriendRow> Friends(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var list = new List<FriendRow>(n);
            for (int i = 0; i < n; i++) list.Add(new FriendRow { Id = r.U64(), Name = r.Str(), Level = r.U16(), Online = r.U8() == 1 });
            r.End();
            return list;
        }

        public static byte[] Friends(IReadOnlyList<FriendRow> list)
        {
            var w = new PacketWriter().U16(list.Count);
            foreach (FriendRow f in list) w.U64(f.Id).Str(f.Name).U16(f.Level).U8(f.Online ? 1 : 0);
            return w.ToArray();
        }

        /// <summary>Whisper (S2C 171): <c>u64 mã người gửi, str tên người gửi, u64 mã người nhận, str tên người nhận, str chữ</c>.
        /// Server gửi cho cả người nhận lẫn người gửi.</summary>
        public static WhisperMessage Whisper(byte[] payload)
        {
            var r = new PacketReader(payload);
            var m = new WhisperMessage { From = r.U64(), FromName = r.Str(), To = r.U64(), ToName = r.Str(), Text = r.Str() };
            r.End();
            return m;
        }

        public static byte[] Whisper(WhisperMessage m) => new PacketWriter().U64(m.From).Str(m.FromName).U64(m.To).Str(m.ToName).Str(m.Text).ToArray();
    }
}
