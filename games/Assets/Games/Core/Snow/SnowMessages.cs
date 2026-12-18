using System.Collections.Generic;
using Games.Core.Lucky;
using Games.Core.Net;
using Games.Core.Spend;

namespace Games.Core.Snow
{
    /// <summary>Trạng thái Sự kiện Noel (byte đầu của SnowInfo).</summary>
    public enum SnowState
    {
        /// <summary>Không có sự kiện: không có NPC, không gửi gói nào.</summary>
        Off = 0,
        Running = 1,

        /// <summary>Đã hết giờ, còn vài ngày dùng nốt đồ và nhận quà mốc.</summary>
        Cleanup = 2,
    }

    /// <summary>Thẻ của cửa sổ sự kiện, như byte thẻ của SnowInfo.</summary>
    public enum SnowTab
    {
        /// <summary>Gói chỉ cập nhật, không mở cửa sổ.</summary>
        None = 0,
        Craft = 1,
        Boxes = 2,
        Build = 3,

        /// <summary>Bảng xếp hạng Người Tuyết, chỉ của client (server không gửi thẻ này).</summary>
        Ranking = 4,
    }

    /// <summary>Bảng mốc của gói nhận quà.</summary>
    public enum SnowTrack
    {
        Boxes = 0,
        Build = 1,
    }

    /// <summary>NPC của sự kiện: chỗ chân theo toạ độ của gói Map.</summary>
    public sealed class SnowNpc
    {
        public readonly uint Id;
        public readonly string Name;
        public readonly int Map, X, Y;

        /// <summary>Quái cùng nền đất không vào gần hơn số ô này mỗi bên; 0 là quái đi như thường.</summary>
        public readonly int MobGap;

        public SnowNpc(uint id, string name, int map, int x, int y, int mobGap = 0)
        {
            Id = id;
            Name = name;
            Map = map;
            X = x;
            Y = y;
            MobGap = mobGap;
        }
    }

    /// <summary>Hoa Tuyết: phát mỗi ngày một lần và bán ở NPC.</summary>
    public sealed class SnowToken
    {
        /// <summary>Mã món của server; 0: sự kiện không dùng Hoa Tuyết.</summary>
        public readonly uint ItemId;
        public readonly string Name;

        /// <summary>Số bông phát hôm nay; 0 là không phát.</summary>
        public readonly uint Free;
        public readonly bool FreeTaken;
        public readonly ulong Price;
        public readonly int Currency;

        /// <summary>Số bông hôm nay còn mua được.</summary>
        public readonly uint BuyLeft;

        public SnowToken(uint item, string name, uint free, bool freeTaken, ulong price, int currency, uint buyLeft)
        {
            ItemId = item;
            Name = name;
            Free = free;
            FreeTaken = freeTaken;
            Price = price;
            Currency = currency;
            BuyLeft = buyLeft;
        }
    }

    /// <summary>Một loại hộp quà: nguyên liệu và phí cho một hộp.</summary>
    public sealed class SnowRecipe
    {
        public readonly uint ItemId;
        public readonly string Name;
        public readonly ulong Fee;
        public readonly int Currency;
        public readonly IReadOnlyList<LuckyCard> Materials;

        public SnowRecipe(uint item, string name, ulong fee, int currency, IReadOnlyList<LuckyCard> materials)
        {
            ItemId = item;
            Name = name;
            Fee = fee;
            Currency = currency;
            Materials = materials;
        }
    }

    /// <summary>Giới hạn chế cả đợt của một loại hộp, và số mình đã chế.</summary>
    public readonly struct SnowLimit
    {
        public readonly uint ItemId, Crafted, Max;

        public SnowLimit(uint item, uint crafted, uint max)
        {
            ItemId = item;
            Crafted = crafted;
            Max = max;
        }

        /// <summary>Còn chế được bấy nhiêu hộp; quản trị hạ giới hạn xuống dưới số đã chế thì là 0.</summary>
        public uint Left => Max > Crafted ? Max - Crafted : 0;
    }

    /// <summary>Một bảng mốc hộp: các mốc đếm số hộp <see cref="ItemId"/> đã dùng (0: mọi hộp cộng lại).</summary>
    public sealed class SnowBoxTable
    {
        public readonly uint ItemId, Opened;
        public readonly IReadOnlyList<SpendMilestone> Rows;

        public SnowBoxTable(uint item, uint opened, IReadOnlyList<SpendMilestone> rows)
        {
            ItemId = item;
            Opened = opened;
            Rows = rows;
        }
    }

    /// <summary>SnowInfo đã đọc. Mã món là mã của server.</summary>
    public sealed class SnowInfo
    {
        public static readonly SnowInfo Off = new SnowInfo();

        public SnowState State;
        public SnowTab Tab;
        public string Name = "";

        /// <summary>Hết sự kiện và hết ngày thu dọn, ms Unix.</summary>
        public ulong EndMs, CloseMs;
        public SnowNpc Npc = new SnowNpc(0, "", 0, 0, 0);
        public SnowToken Token = new SnowToken(0, "", 0, false, 0, 0, 0);
        public IReadOnlyList<SnowRecipe> Recipes = new SnowRecipe[0];

        /// <summary>Khối Tuyết.</summary>
        public uint SnowItem;
        public string SnowName = "";

        /// <summary>Số khối đã đắp, số khối của mốc cuối, số hộp đã mở (mọi loại).</summary>
        public uint Built, BuildTop, Boxes;

        /// <summary>Mốc hộp, mỗi loại hộp một bảng (bảng mọi hộp trước, rồi theo thứ tự công thức).</summary>
        public IReadOnlyList<SnowBoxTable> BoxTables = new SnowBoxTable[0];
        public IReadOnlyList<SpendMilestone> BuildRows = new SpendMilestone[0];

        public bool Running => State == SnowState.Running;
    }

    /// <summary>Một dòng của bảng xếp hạng Người Tuyết.</summary>
    public sealed class SnowRankRow
    {
        public SnowRankRow(uint rank, ulong id, string name, uint blocks)
        {
            Rank = rank;
            Id = id;
            Name = name;
            Blocks = blocks;
        }

        public uint Rank { get; }
        /// <summary>Mã nhân vật (ID nhân vật hiện ra là 100000000 + mã).</summary>
        public ulong Id { get; }
        public string Name { get; }
        /// <summary>Số Khối Tuyết đã đắp trong đợt.</summary>
        public uint Blocks { get; }
    }

    /// <summary>Bảng xếp hạng Người Tuyết đã đọc (game-server/docs/rules/snow.md#bảng-xếp-hạng): top theo số khối đã đắp, hạng của mình.</summary>
    public sealed class SnowRanking
    {
        public SnowRanking(IReadOnlyList<SnowRankRow> rows, uint myRank, uint myBlocks)
        {
            Rows = rows;
            MyRank = myRank;
            MyBlocks = myBlocks;
        }

        public IReadOnlyList<SnowRankRow> Rows { get; }
        /// <summary>Hạng của mình, 0 khi chưa đắp khối nào.</summary>
        public uint MyRank { get; }
        public uint MyBlocks { get; }
    }

    /// <summary>Gói Sự kiện Noel (game-server/docs/rules/snow.md#gói). Vector byte: game-server/tests/vectors/protocol.txt.</summary>
    public static class SnowMessages
    {
        /// <summary>Mã mốc 0: mọi mốc đang nhận được của bảng.</summary>
        public const uint All = 0;

        const int DoInfo = 0, DoCraft = 1, DoFree = 2, DoBuy = 3, DoBuild = 4, DoClaim = 5, DoRanking = 6;

        /// <summary>Snow (C2S 290), hỏi lại SnowInfo: <c>u8 0</c>.</summary>
        public static byte[] Ask() => new PacketWriter().U8(DoInfo).ToArray();

        /// <summary>Chế hộp: <c>u8 1, u32 mã hộp, u16 số lượng</c>.</summary>
        public static byte[] Craft(uint item, int quantity) => new PacketWriter().U8(DoCraft).U32(item).U16(quantity).ToArray();

        /// <summary>Nhận Hoa Tuyết hôm nay: <c>u8 2</c>.</summary>
        public static byte[] Free() => new PacketWriter().U8(DoFree).ToArray();

        /// <summary>Mua Hoa Tuyết: <c>u8 3, u16 số bông</c>.</summary>
        public static byte[] Buy(int quantity) => new PacketWriter().U8(DoBuy).U16(quantity).ToArray();

        /// <summary>Đắp Người Tuyết: <c>u8 4, u16 số khối</c>.</summary>
        public static byte[] Build(int quantity) => new PacketWriter().U8(DoBuild).U16(quantity).ToArray();

        /// <summary>Nhận quà mốc: <c>u8 5, u8 bảng, u32 mã mốc</c> (<see cref="All"/>: mọi mốc nhận được).</summary>
        public static byte[] Claim(SnowTrack track, uint id) => new PacketWriter().U8(DoClaim).U8((int)track).U32(id).ToArray();

        /// <summary>Hỏi bảng xếp hạng Người Tuyết: <c>u8 6</c>; server trả SnowRanking.</summary>
        public static byte[] AskRanking() => new PacketWriter().U8(DoRanking).ToArray();

        /// <summary>
        /// SnowRanking (S2C 291): <c>u8 n, n × {u32 hạng, u64 mã nhân vật, str tên, u32 khối đã đắp, u64 lúc đắp lần cuối}, u32 hạng của mình
        /// (0 chưa có tên), u32 khối, u64 lúc</c>.
        /// </summary>
        public static SnowRanking Ranking(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U8();
            var rows = new List<SnowRankRow>(n);
            for (int i = 0; i < n; i++)
            {
                uint rank = r.U32();
                ulong id = r.U64();
                string name = r.Str();
                uint blocks = r.U32();
                r.U64();
                rows.Add(new SnowRankRow(rank, id, name, blocks));
            }
            uint myRank = r.U32(), myBlocks = r.U32();
            r.U64();
            r.End();
            return new SnowRanking(rows, myRank, myBlocks);
        }

        /// <summary>SnowLimits (S2C 292): <c>u8 n, n × {u32 mã hộp, u32 đã chế, u32 tối đa cả đợt}</c>, chỉ loại hộp có giới hạn.</summary>
        public static IReadOnlyList<SnowLimit> Limits(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U8();
            var list = new List<SnowLimit>(n);
            for (int i = 0; i < n; i++) list.Add(new SnowLimit(r.U32(), r.U32(), r.U32()));
            r.End();
            return list;
        }

        /// <summary>
        /// SnowInfo (S2C 290): <c>u8 trạng thái</c> (0: hết gói), <c>u8 thẻ, str tên, u64 hết sự kiện, u64 hết thu dọn</c>, NPC <c>u32 mã,
        /// str tên, u16 bản đồ, u16 x, u16 y, u8 số ô quái không vào gần</c>, Hoa Tuyết <c>u32 mã, str tên, u32 phát, u8 đã nhận, u64 giá, u8 tiền, u32 còn mua
        /// được</c>, công thức <c>u8 n, n × {u32 hộp, str tên, u64 phí, u8 tiền, u8 m, m × {u32 mã, str tên, u32 số}}</c>, <c>u32 Khối Tuyết,
        /// str tên, u32 đã đắp, u32 mốc cuối, u32 hộp đã mở</c>, mốc hộp <c>u8 g, g × {u32 hộp (0 mọi hộp), u32 đã mở, bảng}</c>, bảng mốc
        /// đắp; mỗi bảng như SpendInfo. Trạng thái lạ coi như không có sự kiện.
        /// </summary>
        public static SnowInfo Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            int state = r.U8();
            if (state != (int)SnowState.Running && state != (int)SnowState.Cleanup) return SnowInfo.Off;
            var i = new SnowInfo { State = (SnowState)state, Tab = (SnowTab)r.U8(), Name = r.Str(), EndMs = r.U64(), CloseMs = r.U64() };
            i.Npc = new SnowNpc(r.U32(), r.Str(), r.U16(), r.U16(), r.U16(), r.U8());
            i.Token = new SnowToken(r.U32(), r.Str(), r.U32(), r.U8() != 0, r.U64(), r.U8(), r.U32());
            int n = r.U8();
            var recipes = new List<SnowRecipe>(n);
            for (int k = 0; k < n; k++) recipes.Add(Recipe(r));
            i.Recipes = recipes;
            i.SnowItem = r.U32();
            i.SnowName = r.Str();
            i.Built = r.U32();
            i.BuildTop = r.U32();
            i.Boxes = r.U32();
            int g = r.U8();
            var tables = new List<SnowBoxTable>(g);
            for (int k = 0; k < g; k++)
            {
                uint item = r.U32(), opened = r.U32();
                tables.Add(new SnowBoxTable(item, opened, Rows(r)));
            }
            i.BoxTables = tables;
            i.BuildRows = Rows(r);
            r.End();
            return i;
        }

        static SnowRecipe Recipe(PacketReader r)
        {
            uint item = r.U32();
            string name = r.Str();
            ulong fee = r.U64();
            int currency = r.U8(), n = r.U8();
            var materials = new List<LuckyCard>(n);
            for (int i = 0; i < n; i++) materials.Add(new LuckyCard(r.U32(), r.Str(), r.U32(), false));
            return new SnowRecipe(item, name, fee, currency, materials);
        }

        static IReadOnlyList<SpendMilestone> Rows(PacketReader r)
        {
            int n = r.U8();
            var rows = new List<SpendMilestone>(n);
            for (int i = 0; i < n; i++)
            {
                uint id = r.U32(), need = r.U32();
                int status = r.U8(), m = r.U8();
                var items = new List<LuckyCard>(m);
                for (int k = 0; k < m; k++) items.Add(new LuckyCard(r.U32(), r.Str(), r.U32(), r.U8() != 0));
                rows.Add(new SpendMilestone(id, need, status, items));
            }
            return rows;
        }
    }
}
