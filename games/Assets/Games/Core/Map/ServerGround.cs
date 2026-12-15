using System;
using System.Globalization;

namespace Games.Core.Map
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

        /// <summary>ID nhân vật trong game = số này + mã nhân vật (game-server/docs/rules/characters.md#id-nhân-vật).</summary>
        const ulong CharacterIdBase = 100_000_000;

        /// <summary>Món do nhân vật có ID <paramref name="selfId"/> (gói SelfId) làm rơi: <paramref name="owner"/> của món là mã nhân vật.</summary>
        public static bool DroppedBy(ulong owner, ulong selfId) => owner != 0 && selfId == CharacterIdBase + owner;

        /// <summary>
        /// Tự nhặt có nên thử món này: món của mình (<paramref name="mine"/>, <see cref="DroppedBy"/>), món không giữ riêng, hay món đã hết
        /// giữ riêng (<paramref name="protectMs"/> tính từ lúc client thấy nó, <paramref name="seenMs"/>). Món người khác còn giữ riêng thì
        /// server từ chối "Không thể nhặt vật phẩm của người khác".
        /// </summary>
        public static bool MayAutoPick(uint protectMs, long seenMs, long nowMs, bool mine) => mine || protectMs == 0 || nowMs - seenMs >= protectMs;
    }
}
