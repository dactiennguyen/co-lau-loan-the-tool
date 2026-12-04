using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Craft
{
    /// <summary>Một nguyên liệu của công thức: mã món, tên (server gửi kèm), số mỗi lần.</summary>
    public readonly struct CraftInput
    {
        public readonly uint Item;
        public readonly string Name;
        public readonly int Quantity;

        public CraftInput(uint item, string name, int quantity)
        {
            Item = item;
            Name = name ?? "";
            Quantity = quantity;
        }
    }

    /// <summary>
    /// Một công thức Chế tạo (CraftList, S2C 160; game-server <c>[[craft]]</c>). Nhóm: 0 trang bị, 1 cánh, 2 Băng Kiếm. Món ra: <see cref="Item"/> cố định, hay 0 thì một trang bị ngẫu nhiên của ô <see cref="Slot"/> (mã ô của server,
    /// 255 không có) ở cấp <see cref="OutLevel"/>.
    /// </summary>
    public sealed class CraftRecipe
    {
        public const int Gear = 0, Wings = 1, IceSword = 2;
        public const int NoSlot = 255;

        public int Id, Group, Level, Rate = 100;
        public string Name = "";
        public ulong Xu;
        /// <summary>Phí trả bằng "Xu khóa hoặc Xu" (Bậc I, đo CR1); trả Xu khóa thì món ra khoá giao dịch.</summary>
        public bool XuKhoa;
        public List<CraftInput> Inputs = new List<CraftInput>();
        public uint Item;
        public int Slot = NoSlot, OutLevel, Quantity = 1;
    }

    /// <summary>Kết quả chế (CraftResult, S2C 161): công thức, số lần, số lần thành công, mã các món nhận (mỗi mã một lần).</summary>
    public sealed class CraftResultRow
    {
        public int Id, Times, Successes;
        public List<uint> Items = new List<uint>();
    }

    /// <summary>
    /// Gói Chế tạo ở Pháp sư (game-server/README.md, bảng giao thức 160–161; game-server/docs/rules/craft.md). Vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class CraftMessages
    {
        /// <summary>Craft (C2S 161): <c>u16 mã công thức, u16 số lần</c> (luôn 1; số khác server trả "Không có công thức này").</summary>
        public static byte[] Craft(int id, int times) => new PacketWriter().U16(id).U16(times).ToArray();

        public static (int id, int times) Craft(byte[] payload)
        {
            var r = new PacketReader(payload);
            (int, int) v = (r.U16(), r.U16());
            r.End();
            return v;
        }

        /// <summary>
        /// CraftList (S2C 160): <c>u16 n</c>, mỗi công thức <c>u16 mã, u8 nhóm, str tên, u16 cấp cần, u8 tỉ lệ %, u64 Xu, u8 trả Xu
        /// khóa hoặc Xu, u8 k, k × {u32 mã, str tên, u16 số}, u32 món ra, u8 ô trang bị, u16 cấp món ra, u16 số món ra</c>.
        /// </summary>
        public static List<CraftRecipe> CraftList(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var list = new List<CraftRecipe>(n);
            for (int i = 0; i < n; i++)
            {
                var c = new CraftRecipe
                {
                    Id = r.U16(), Group = r.U8(), Name = r.Str(), Level = r.U16(), Rate = r.U8(), Xu = r.U64(), XuKhoa = r.U8() != 0,
                };
                int k = r.U8();
                for (int j = 0; j < k; j++) c.Inputs.Add(new CraftInput(r.U32(), r.Str(), r.U16()));
                c.Item = r.U32();
                c.Slot = r.U8();
                c.OutLevel = r.U16();
                c.Quantity = r.U16();
                list.Add(c);
            }
            r.End();
            return list;
        }

        public static byte[] CraftList(IReadOnlyList<CraftRecipe> list)
        {
            var w = new PacketWriter().U16(list.Count);
            foreach (CraftRecipe c in list)
            {
                w.U16(c.Id).U8(c.Group).Str(c.Name).U16(c.Level).U8(c.Rate).U64(c.Xu).U8(c.XuKhoa ? 1 : 0).U8(c.Inputs.Count);
                foreach (CraftInput i in c.Inputs) w.U32(i.Item).Str(i.Name).U16(i.Quantity);
                w.U32(c.Item).U8(c.Slot).U16(c.OutLevel).U16(c.Quantity);
            }
            return w.ToArray();
        }

        /// <summary>CraftResult (S2C 161): <c>u16 mã, u16 số lần, u16 thành công, u8 n, n × u32 món nhận</c>.</summary>
        public static CraftResultRow CraftResult(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new CraftResultRow { Id = r.U16(), Times = r.U16(), Successes = r.U16() };
            int n = r.U8();
            for (int i = 0; i < n; i++) v.Items.Add(r.U32());
            r.End();
            return v;
        }

        public static byte[] CraftResult(CraftResultRow v)
        {
            var w = new PacketWriter().U16(v.Id).U16(v.Times).U16(v.Successes).U8(v.Items.Count);
            foreach (uint id in v.Items) w.U32(id);
            return w.ToArray();
        }
    }
}
