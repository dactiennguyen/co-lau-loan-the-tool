using System;
using System.Collections.Generic;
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

        /// <summary>
        /// Tự nhặt có nên thử món này: món không giữ riêng, hay đã hết giữ riêng (<paramref name="protectMs"/> tính từ lúc client thấy
        /// nó, <paramref name="seenMs"/>), thì được; còn giữ riêng thì khi món chưa có trên đất lúc mình vào trận (đồ trận mình vừa
        /// rơi), hay người làm rơi là chính mình (<paramref name="mine"/>: rương trận trước còn sót, xem <see cref="SoleOwner"/>). Món
        /// người khác còn giữ riêng thì server từ chối "Không thể nhặt vật phẩm của người khác".
        /// </summary>
        public static bool MayAutoPick(uint protectMs, long seenMs, long nowMs, bool beforeFight, bool mine = false) =>
            protectMs == 0 || nowMs - seenMs >= protectMs || !beforeFight || mine;

        /// <summary>Lệch tối đa (đơn vị server) giữa chỗ server đặt món và chỗ mình đứng lúc thách đấu: làm tròn khi đổi đơn vị, y = cao − 1
        /// ở đáy bản đồ.</summary>
        public const int FightSpotSlack = 2;
        /// <summary>Món của trận nằm tới chừng này bên phải chỗ đứng (đơn vị server): server xếp món thứ i ở x + spacing·i, spacing mặc
        /// định 32 (game-server ground.spacing), tối đa 20 món một trận (REWARD_ITEMS_MAX).</summary>
        public const int FightDropSpan = 32 * 20;

        /// <summary>
        /// Món nằm đúng chỗ server thả đồ trận của mình: server đặt đồ rơi ở chỗ đứng lúc thách đấu (<paramref name="fightX"/>,
        /// <paramref name="fightY"/>, đơn vị server, như Move gửi đi), món thứ i lệch sang phải spacing·i, cùng y. Tự nhặt lấy món này
        /// bất kể nhân vật giờ ở đâu (server cho nhặt ở đâu cũng được): trận rơi nhiều món (món sau ra ngoài ±200), hay đứng lơ lửng
        /// lúc thách đấu (rương rơi xuống đất xa chân).
        /// </summary>
        public static bool AtFightSpot(GroundItemInfo it, int fightX, int fightY) =>
            Math.Abs(it.Y - fightY) <= FightSpotSlack && it.X >= fightX - FightSpotSlack && it.X <= fightX + FightDropSpan;

        /// <summary>
        /// Mã người làm rơi chung của các rương mới rơi ở chỗ thả đồ trận mình (<see cref="AtFightSpot"/>, không có trên đất lúc vào
        /// trận, còn giữ riêng): đó là mã nhân vật của mình, vì server không gửi mã đó cho chính mình. 0 khi không có rương nào, hay có
        /// hai người làm rơi khác nhau (người khác cũng vừa đánh đúng chỗ đó): không đoán.
        /// </summary>
        public static ulong SoleOwner(IEnumerable<ulong> owners)
        {
            ulong one = 0;
            foreach (ulong o in owners)
            {
                if (o == 0) continue;
                if (one == 0) one = o;
                else if (one != o) return 0;
            }
            return one;
        }
    }
}
