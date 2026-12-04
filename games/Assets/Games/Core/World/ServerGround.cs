using System;
using System.Globalization;
using Games.Core.Net;
using Games.Core.Specs;

namespace Games.Core.World
{
    // docs/app/map-entities.md#đồ-rơi-online
    /// <summary>Luật thuần của đồ trên đất chế độ Online (WorldScreen.Ground dùng): bản ghi hòm từ gói server, món nào tự nhặt được.</summary>
    public static class ServerGround
    {
        public static string Uid(ulong id) => id.ToString(CultureInfo.InvariantCulture);

        public static bool TryId(string uid, out ulong id) => ulong.TryParse(uid, NumberStyles.None, CultureInfo.InvariantCulture, out id);

        /// <summary>
        /// Bản ghi hòm như <c>sqir.a71</c> dựng từ <c>s2c/1182</c>/<c>1184</c> (docs/app/map-entities.md#đồ-rơi-trên-bản-đồ): giây còn lại,
        /// A = x, đáy ở y; server bản làm lại gửi x, y đơn vị server và số ms còn tới khi mất.
        /// </summary>
        public static GroundDropRecord Record(ulong id, GroundItemInfo it) => new GroundDropRecord
        {
            Uid = Uid(id),
            ItemId = (int)it.ItemId,
            Seconds = (int)(it.ExpireMs / DropSpec.MillisPerSecond),
            X = (int)Math.Round(it.X * MapSpec.ClientPerServer, MidpointRounding.AwayFromZero),
            Y = (int)Math.Round(it.Y * MapSpec.ClientPerServer, MidpointRounding.AwayFromZero),
        };

        /// <summary>
        /// Tự nhặt có nên thử món này: món không giữ riêng, hay đã hết giữ riêng (<paramref name="protectMs"/> tính từ lúc client thấy
        /// nó, <paramref name="seenMs"/>), thì được; còn giữ riêng thì chỉ khi món chưa có trên đất lúc mình vào trận (đồ trận mình vừa
        /// rơi; client không biết mã nhân vật của mình để so với người làm rơi). Món người khác còn giữ riêng thì server từ chối "Không
        /// thể nhặt vật phẩm của người khác".
        /// </summary>
        public static bool MayAutoPick(uint protectMs, long seenMs, long nowMs, bool beforeFight) =>
            protectMs == 0 || nowMs - seenMs >= protectMs || !beforeFight;
    }
}
