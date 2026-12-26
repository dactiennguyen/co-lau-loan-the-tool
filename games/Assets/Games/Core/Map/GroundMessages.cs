using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Net;

namespace Games.Core.Map
{
    /// <summary>Một món nằm trên đất (GroundList, GroundAdd). <see cref="X"/>, <see cref="Y"/> đơn vị server.</summary>
    public sealed class GroundItemInfo
    {
        public ulong Id;
        public uint ItemId;
        public string Name = "";
        public uint Quantity;
        public int X, Y;
        public int Element;
        public Quality Quality;
        /// <summary>Mã nhân vật được nhặt trước (đánh rơi ra món này).</summary>
        public ulong Owner;
        /// <summary>Còn bao lâu thì người khác cũng nhặt được, và còn bao lâu thì món biến mất (ms, tính lúc server gửi).</summary>
        public uint ProtectMs, ExpireMs;
        /// <summary>Chỉ số món (<see cref="ItemStatLines"/>): (mã it0, tổng); đồ trên đất luôn +0.</summary>
        public List<KeyValuePair<int, int>> Stats = new List<KeyValuePair<int, int>>();
    }

    /// <summary>
    /// Gói đồ trên đất (bước 5 của docs/remake/client-server-plan.md). Luật: game-server/docs/rules/drops.md; vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class GroundMessages
    {
        /// <summary>Lý do món rời khỏi đất (GroundRemove).</summary>
        public const int Picked = 0, Expired = 1, Evicted = 2;

        /// <summary>PickUp (C2S 100): <c>u64 mã món trên đất</c>.</summary>
        public static byte[] PickUp(ulong id) => new PacketWriter().U64(id).ToArray();

        /// <summary>GroundList (S2C 100, cả danh sách của khu) và GroundAdd (S2C 101, món mới rơi): <c>u16 bản đồ, u16 n</c>,
        /// mỗi món <c>u64 mã, u32 mã vật phẩm, str tên, u32 số lượng, u16 x, u16 y, u8 hệ, u8 phẩm chất, u64 chủ, u32 ms còn
        /// giữ cho chủ, u32 ms còn trên đất</c> + đuôi đá (<see cref="ItemGemTail"/>, giao thức 21; đồ rơi không có đá, app bỏ qua) + chỉ số món
        /// (<see cref="ItemStatLines"/>).</summary>
        public static (int map, List<GroundItemInfo> items) Items(byte[] payload)
        {
            var r = new PacketReader(payload);
            int map = r.U16(), n = r.U16();
            var list = new List<GroundItemInfo>(n);
            for (int i = 0; i < n; i++)
            {
                var g = new GroundItemInfo
                {
                    Id = r.U64(), ItemId = r.U32(), Name = r.Str(), Quantity = r.U32(), X = r.U16(), Y = r.U16(), Element = r.U8(), Quality = (Quality)r.U8(),
                    Owner = r.U64(), ProtectMs = r.U32(), ExpireMs = r.U32(),
                };
                ItemGemTail.Skip(r);
                g.Stats = ItemStatLines.Read(r);
                list.Add(g);
            }
            r.End();
            return (map, list);
        }

        public static byte[] Items(int map, IReadOnlyList<GroundItemInfo> items)
        {
            var w = new PacketWriter().U16(map).U16(items.Count);
            foreach (GroundItemInfo it in items)
                ItemStatLines.Write(ItemGemTail.Write(w.U64(it.Id).U32(it.ItemId).Str(it.Name).U32(it.Quantity).U16(it.X).U16(it.Y).U8(it.Element)
                    .U8((int)it.Quality).U64(it.Owner).U32(it.ProtectMs).U32(it.ExpireMs), 0, 0, null), it.Stats);
            return w.ToArray();
        }

        /// <summary>GroundRemove (S2C 102): <c>u16 bản đồ, u64 mã, u8 lý do</c> (<see cref="Picked"/>, <see cref="Expired"/>,
        /// <see cref="Evicted"/>).</summary>
        public static (int map, ulong id, int reason) Remove(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U16(), r.U64(), r.U8());
            r.End();
            return v;
        }

        public static byte[] Remove(int map, ulong id, int reason) => new PacketWriter().U16(map).U64(id).U8(reason).ToArray();
    }
}
