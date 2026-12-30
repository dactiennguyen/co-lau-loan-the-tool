using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Net;

namespace Games.Core.Smith
{
    /// <summary>Việc của Pháp sư (game-server/docs/rules/smith.md): mã việc của SmithQuote, SmithResult.</summary>
    public enum SmithJob
    {
        Upgrade = 0,
        Fuse = 1,
        Split = 2,
        Transmute = 3,
        /// <summary>Chế tạo → Đổi hệ trang bị.</summary>
        Reelement = 4,
        /// <summary>Chế tạo → Ghép Nhẫn Luyện Ngục.</summary>
        RingMerge = 5,
        /// <summary>Chế tạo → Linh thú → Khai Linh, Tẩy Linh, Phóng sinh (gói SmithSpirit 118, loại 0, 1, 2).</summary>
        SpiritOpen = 6,
        SpiritWash = 7,
        SpiritRelease = 8,
        /// <summary>Ghép bùa: 2–4 Bùa bảo vệ hay Chuyển hoá cùng cấp ra 1 bùa cấp kế.</summary>
        CharmMerge = 9,
        /// <summary>Chế tạo → Tẩy cánh, cải trang (gói SmithGearWash 124).</summary>
        GearWash = 10,
        /// <summary>Bảo thạch (docs/remake/bao-thach-plan.md): Đục lỗ, Nâng sao, Khảm, Tháo, Chế Tạo Bảo Thạch, Dung hợp; cùng gói SmithGem (C2S 125).</summary>
        Socket = 11,
        StarUp = 12,
        Inlay = 13,
        Unsocket = 14,
        GemCraft = 15,
        GemFuse = 16,
    }

    /// <summary>
    /// Một lần hỏi giá / bắt đầu ở Pháp sư. Server không giữ cửa sổ: mỗi gói mang đủ món (ô túi) như cửa sổ của client
    /// đang có. Ô không dùng là −1.
    /// </summary>
    public sealed class SmithRequest
    {
        public SmithJob Job;
        public bool Start;
        /// <summary>Nâng cấp [Cẩn thận] (Nâng cấp).</summary>
        public bool Careful;
        /// <summary>Món nâng cấp / tách đá / nguồn Chuyển hoá.</summary>
        public int Item = -1;
        public int Charm = -1;
        /// <summary>Đích Chuyển hoá (+0).</summary>
        public int Target = -1;
        /// <summary>Vật phẩm Chuyển hoá.</summary>
        public int Transmuter = -1;
        /// <summary>Đá (Ghép bùa: bùa): (ô túi, số viên). Cùng ô gửi nhiều lần thì server cộng dồn.</summary>
        public List<(int slot, int qty)> Stones = new List<(int, int)>();
        /// <summary>Đổi hệ, Ghép Nhẫn, Linh thú, Tẩy cánh / cải trang: ô túi các món đặt vào cửa sổ.</summary>
        public List<int> Slots = new List<int>();
        /// <summary>Tẩy Linh có Định Linh Phù: vị trí dòng giữ lại trong <see cref="SmithQuote.Choices"/> (−1: chưa chọn, không gửi).</summary>
        public int Keep = -1;
        /// <summary>Tháo bảo thạch: lỗ cần tháo (0…).</summary>
        public int Hole = -1;
        /// <summary>Chế Tạo Bảo Thạch: cấp đá muốn chế.</summary>
        public int Level;
        /// <summary>Chế Tạo Bảo Thạch: dùng nguyên liệu khoá (ra đá khoá) hay chỉ nguyên liệu không khoá (ra đá không khoá).</summary>
        public bool UseLocked;
        /// <summary>
        /// Việc bảo thạch: số thứ tự lần hỏi (u16). SmithQuote trả lại đúng số này (<see cref="SmithQuote.Seq"/>); bàn chỉ nhận báo giá của lần hỏi
        /// mới nhất (<see cref="SmithBench.Asked"/>).
        /// </summary>
        public int Seq;
        /// <summary>
        /// Việc bảo thạch, khi làm: giá người chơi đã thấy (báo giá gần nhất). Server tính lại theo luật hiện tại, khác
        /// thì từ chối không trừ gì (admin vừa đổi số mà app chưa nhận GemRules mới).
        /// </summary>
        public GemSeenPrice Seen;

        /// <summary>Việc của bảo thạch: gửi bằng SmithGem (C2S 125, docs/remake/bao-thach-impl.md mục 4).</summary>
        public bool IsGemJob => IsGem(Job);

        public static bool IsGem(SmithJob job) => job >= SmithJob.Socket && job <= SmithJob.GemFuse;

        public int Opcode => OpcodeOf(Job);

        /// <summary>Opcode c2s gửi việc <paramref name="job"/>; server trả SmithQuote / SmithResult kèm đúng việc của gói nhận được.</summary>
        public static int OpcodeOf(SmithJob job) => IsGem(job) ? Opcodes.C2S.SmithGem : job switch
        {
            SmithJob.Upgrade => Opcodes.C2S.SmithUpgrade,
            SmithJob.Fuse => Opcodes.C2S.SmithFuse,
            SmithJob.Split => Opcodes.C2S.SmithSplit,
            SmithJob.Reelement => Opcodes.C2S.SmithReelement,
            SmithJob.RingMerge => Opcodes.C2S.SmithRingMerge,
            SmithJob.CharmMerge => Opcodes.C2S.SmithCharm,
            SmithJob.GearWash => Opcodes.C2S.SmithGearWash,
            SmithJob.SpiritOpen or SmithJob.SpiritWash or SmithJob.SpiritRelease => Opcodes.C2S.SmithSpirit,
            _ => Opcodes.C2S.SmithTransmute,
        };
    }

    /// <summary>Một dòng nguyên liệu bị lấy của việc bảo thạch: mã vật phẩm, cấp, tổng số (server gộp theo mã + cấp, xếp tăng dần).</summary>
    public readonly struct GemTake : IEquatable<GemTake>
    {
        public readonly uint ItemId;
        public readonly int Plus;
        public readonly uint Qty;

        public GemTake(uint itemId, int plus, uint qty) => (ItemId, Plus, Qty) = (itemId, plus, qty);

        public bool Equals(GemTake o) => ItemId == o.ItemId && Plus == o.Plus && Qty == o.Qty;
        public override bool Equals(object? o) => o is GemTake t && Equals(t);
        public override int GetHashCode() => HashCode.Combine(ItemId, Plus, Qty);
    }

    /// <summary>Giá của một việc bảo thạch: phí Xu, Kim, tỉ lệ, nguyên liệu bị lấy (gửi lại nguyên văn kèm SmithGem khi làm).</summary>
    public struct GemSeenPrice : IEquatable<GemSeenPrice>
    {
        public ulong Fee;
        public ulong Kim;
        public int Rate;
        /// <summary>Nguyên liệu server báo (loại, cấp, số lượng); app chỉ gửi lại. Tháo không nguyên liệu: rỗng (null như rỗng).</summary>
        public IReadOnlyList<GemTake>? Materials;

        public bool Equals(GemSeenPrice o) => Fee == o.Fee && Kim == o.Kim && Rate == o.Rate && SameTakes(Materials, o.Materials);
        public override bool Equals(object? o) => o is GemSeenPrice p && Equals(p);
        public override int GetHashCode() => HashCode.Combine(Fee, Kim, Rate, Materials?.Count ?? 0);

        static bool SameTakes(IReadOnlyList<GemTake>? a, IReadOnlyList<GemTake>? b)
        {
            int n = a?.Count ?? 0;
            if (n != (b?.Count ?? 0)) return false;
            for (int i = 0; i < n; i++)
                if (!a![i].Equals(b![i])) return false;
            return true;
        }

        public static GemSeenPrice Of(SmithQuote q) =>
            new GemSeenPrice { Fee = q.Fee, Kim = q.Kim, Rate = q.Rate, Materials = new List<GemTake>(q.Materials) };
    }

    /// <summary>SmithQuote (S2C 110): trả lời hỏi giá, không đổi gì.</summary>
    public sealed class SmithQuote
    {
        public SmithJob Job;
        public bool Ready;
        public string Text = "";
        public int Rate;
        public ulong Fee;
        /// <summary>0 Xu, 2 Kim.</summary>
        public int FeeCurrency;
        public ulong Kim;
        /// <summary>Món sẽ ra (ô = 0).</summary>
        public List<ItemRow> Preview = new List<ItemRow>();
        /// <summary>Lựa chọn phải chọn trước khi bắt đầu (Tẩy Linh có Định Linh Phù: các dòng giữ được); gói không có phần này là rỗng.</summary>
        public List<string> Choices = new List<string>();
        /// <summary>Việc bảo thạch: số lần hỏi server trả lại (<see cref="SmithRequest.Seq"/>); −1 với việc khác.</summary>
        public int Seq = -1;
        /// <summary>Việc bảo thạch: nguyên liệu việc này lấy (búa, Đá Tăng Sao, Huyết Thạch + Kim Thạch, viên đá: loại, cấp, số lượng); gửi lại khi làm.</summary>
        public List<GemTake> Materials = new List<GemTake>();
    }

    /// <summary>SmithResult (S2C 111): kết quả bắt đầu; món sau việc với ô túi của chúng.</summary>
    public sealed class SmithResult
    {
        public SmithJob Job;
        public bool Success;
        public string Text = "";
        public List<ItemRow> Items = new List<ItemRow>();
    }

    /// <summary>Một dòng chỉ số của UpgradePreview / ItemDetail.</summary>
    public readonly struct SmithStatLine
    {
        public readonly int Stat;
        public readonly string Name;
        public readonly uint Base, Plus;

        public SmithStatLine(int stat, string name, uint b, uint plus)
        {
            Stat = stat;
            Name = name ?? "";
            Base = b;
            Plus = plus;
        }
    }

    /// <summary>UpgradePreview (S2C 151): món ở cấp sau, như <c>s2c/1258</c> của game gốc (bố cục như ItemDetail 150).</summary>
    public sealed class SmithPreview
    {
        public int Place, Slot;
        public uint ItemId;
        public string Name = "";
        public Quality Quality;
        public int Plus, Element, Tier;
        public List<SmithStatLine> Lines = new List<SmithStatLine>();
    }

    /// <summary>
    /// SmithAutoStones (S2C 116, game-server/docs/rules/smith.md#tự-chọn-đá): các viên server chọn cho lần nâng của món ở ô
    /// <see cref="Item"/>: tỉ lệ của chúng, có đạt tỉ lệ cao nhất không, và <c>(ô túi, số viên)</c>.
    /// </summary>
    public sealed class SmithAutoPick
    {
        public int Item, Rate;
        public bool Best;
        public List<(int slot, int qty)> Picks = new List<(int slot, int qty)>();
    }

    /// <summary>
    /// Gói Pháp sư 110–113, 116–119, 124 và 151 (game-server/README.md, bảng giao thức; game-server/docs/rules/smith.md). Vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class SmithMessages
    {
        const int NoSlot = 255;

        static int Slot(int s) => s < 0 ? NoSlot : s;
        static int Back(int s) => s == NoSlot ? -1 : s;

        /// <summary>
        /// SmithUpgrade 110: <c>u8 việc, u8 chế độ, u8 ô món, u8 ô bùa (255 không có), u8 n, n × {u8 ô đá, u16 số viên}</c>;
        /// SmithFuse 111: <c>u8 việc, u8 n, n × đá</c>; SmithSplit 112: <c>u8 việc, u8 ô món</c>;
        /// SmithTransmute 113: <c>u8 việc, u8 ô nguồn, u8 ô đích, u8 ô vật phẩm</c>; SmithReelement 116, SmithRingMerge 117, SmithGearWash 124:
        /// <c>u8 việc, u8 n, n × u8 ô</c>; SmithSpirit 118: <c>u8 việc, u8 loại, u8 n, n × u8 ô</c> (+ <c>u8 dòng giữ lại</c> của Tẩy Linh
        /// khi đã chọn); SmithCharm 119: <c>u8 việc, u8 n, n × {u8 ô, u16 số bùa}</c>.
        /// SmithGem 125 (giao thức 21, docs/remake/bao-thach-impl.md mục 4): <c>u8 việc (0 hỏi giá, 1 làm), u8 mã việc (11–16), u16 lần hỏi,
        /// u8 ô món, u8 ô viên đá (khảm), u8 lỗ (tháo, từ 0), u8 cấp (chế), u8 dùng nguyên liệu khoá (chế), u8 n, n × {u8 ô, u16 số}</c>;
        /// không có là 255 (cấp, dùng khoá: 0). Làm thì thêm giá đã thấy <c>u64 phí, u64 Kim, u8 tỉ lệ, u8 n × {u32 mã, u8 cấp, u32 số}</c> (nguyên liệu)
        /// (<see cref="SmithRequest.Seen"/>).
        /// </summary>
        public static byte[] Request(SmithRequest q)
        {
            var w = new PacketWriter().U8(q.Start ? 1 : 0);
            if (q.IsGemJob)
            {
                bool craft = q.Job == SmithJob.GemCraft;
                w.U8((int)q.Job).U16(q.Seq & 0xFFFF).U8(Slot(q.Item)).U8(Slot(q.Target)).U8(Slot(q.Hole))
                    .U8(craft ? Math.Max(0, Math.Min(255, q.Level)) : 0).U8(craft && q.UseLocked ? 1 : 0);
                Stones(w, q.Stones);
                if (q.Start) Takes(w.U64(q.Seen.Fee).U64(q.Seen.Kim).U8(Math.Max(0, Math.Min(255, q.Seen.Rate))), q.Seen.Materials);
                return w.ToArray();
            }
            switch (q.Job)
            {
                case SmithJob.Upgrade:
                    Stones(w.U8(q.Careful ? 1 : 0).U8(Slot(q.Item)).U8(Slot(q.Charm)), q.Stones);
                    break;
                case SmithJob.Fuse:
                    Stones(w, q.Stones);
                    break;
                case SmithJob.CharmMerge:
                    Stones(w, q.Stones);
                    break;
                case SmithJob.Split:
                    w.U8(Slot(q.Item));
                    break;
                case SmithJob.SpiritOpen:
                case SmithJob.SpiritWash:
                case SmithJob.SpiritRelease:
                    w.U8(q.Job - SmithJob.SpiritOpen);
                    w.U8(q.Slots.Count);
                    foreach (int s in q.Slots) w.U8(s);
                    if (q.Job == SmithJob.SpiritWash && q.Keep >= 0) w.U8(q.Keep);
                    break;
                case SmithJob.Reelement:
                case SmithJob.RingMerge:
                case SmithJob.GearWash:
                    w.U8(q.Slots.Count);
                    foreach (int s in q.Slots) w.U8(s);
                    break;
                default:
                    w.U8(Slot(q.Item)).U8(Slot(q.Target)).U8(Slot(q.Transmuter));
                    break;
            }
            return w.ToArray();
        }

        static void Stones(PacketWriter w, List<(int slot, int qty)> stones)
        {
            w.U8(stones.Count);
            foreach ((int slot, int qty) in stones) w.U8(slot).U16(qty);
        }

        public static SmithRequest Request(int opcode, byte[] payload)
        {
            var r = new PacketReader(payload);
            var q = new SmithRequest { Start = r.U8() == 1 };
            switch (opcode)
            {
                case Opcodes.C2S.SmithGem:
                    q.Job = (SmithJob)r.U8();
                    q.Seq = r.U16();
                    q.Item = Back(r.U8());
                    q.Target = Back(r.U8());
                    q.Hole = Back(r.U8());
                    q.Level = r.U8();
                    q.UseLocked = r.U8() == 1;
                    ReadStones(r, q.Stones);
                    if (q.Start) q.Seen = new GemSeenPrice { Fee = r.U64(), Kim = r.U64(), Rate = r.U8(), Materials = ReadTakes(r) };
                    break;
                case Opcodes.C2S.SmithUpgrade:
                    q.Job = SmithJob.Upgrade;
                    q.Careful = r.U8() != 0;
                    q.Item = Back(r.U8());
                    q.Charm = Back(r.U8());
                    ReadStones(r, q.Stones);
                    break;
                case Opcodes.C2S.SmithFuse:
                    q.Job = SmithJob.Fuse;
                    ReadStones(r, q.Stones);
                    break;
                case Opcodes.C2S.SmithCharm:
                    q.Job = SmithJob.CharmMerge;
                    ReadStones(r, q.Stones);
                    break;
                case Opcodes.C2S.SmithSplit:
                    q.Job = SmithJob.Split;
                    q.Item = Back(r.U8());
                    break;
                case Opcodes.C2S.SmithReelement:
                case Opcodes.C2S.SmithRingMerge:
                case Opcodes.C2S.SmithGearWash:
                    q.Job = opcode switch
                    {
                        Opcodes.C2S.SmithReelement => SmithJob.Reelement,
                        Opcodes.C2S.SmithRingMerge => SmithJob.RingMerge,
                        _ => SmithJob.GearWash,
                    };
                    for (int i = 0, n = r.U8(); i < n; i++) q.Slots.Add(r.U8());
                    break;
                case Opcodes.C2S.SmithSpirit:
                    q.Job = SmithJob.SpiritOpen + r.U8();
                    for (int i = 0, n = r.U8(); i < n; i++) q.Slots.Add(r.U8());
                    if (q.Job == SmithJob.SpiritWash && !r.Done) q.Keep = r.U8();
                    break;
                default:
                    q.Job = SmithJob.Transmute;
                    q.Item = Back(r.U8());
                    q.Target = Back(r.U8());
                    q.Transmuter = Back(r.U8());
                    break;
            }
            r.End();
            return q;
        }

        static void ReadStones(PacketReader r, List<(int, int)> stones)
        {
            int n = r.U8();
            for (int i = 0; i < n; i++) stones.Add((r.U8(), r.U16()));
        }

        static ItemRow ReadItem(PacketReader r, int slot) => CharacterMessages.ReadItem(r, slot);

        static PacketWriter WriteItem(PacketWriter w, ItemRow it) => CharacterMessages.WriteItem(w, it);

        /// <summary>
        /// SmithQuote (S2C 110): <c>u8 việc, u8 sẵn sàng, str chữ, u8 tỉ lệ, u64 phí, u8 tiền phí, u64 Kim, u8 n</c>, n món sẽ ra
        /// <c>u32 mã, str tên, u16 số lượng</c> + thuộc tính + chỉ số món; có lựa chọn thì thêm <c>u8 m, m × str</c>. Việc bảo thạch (11–16):
        /// luôn có <c>u8 m</c> (0) rồi <c>u16 lần hỏi</c> lặp lại số của SmithGem và nguyên liệu <c>u8 n × {u32 mã, u8 cấp, u32 số}</c> (giao thức 21).
        /// </summary>
        public static SmithQuote Quote(byte[] payload)
        {
            var r = new PacketReader(payload);
            var q = new SmithQuote
            {
                Job = (SmithJob)r.U8(), Ready = r.U8() == 1, Text = r.Str(), Rate = r.U8(), Fee = r.U64(), FeeCurrency = r.U8(), Kim = r.U64(),
            };
            int n = r.U8();
            for (int i = 0; i < n; i++) q.Preview.Add(ReadItem(r, 0));
            bool gem = SmithRequest.IsGem(q.Job);
            if (gem || !r.Done)
                for (int i = 0, m = r.U8(); i < m; i++) q.Choices.Add(r.Str());
            if (gem)
            {
                q.Seq = r.U16();
                q.Materials = ReadTakes(r);
            }
            r.End();
            return q;
        }

        public static byte[] Quote(SmithQuote q)
        {
            var w = new PacketWriter().U8((int)q.Job).U8(q.Ready ? 1 : 0).Str(q.Text).U8(q.Rate).U64(q.Fee).U8(q.FeeCurrency).U64(q.Kim)
                .U8(q.Preview.Count);
            foreach (ItemRow it in q.Preview) WriteItem(w, it);
            bool gem = SmithRequest.IsGem(q.Job);
            if (gem || q.Choices.Count > 0)
            {
                w.U8(q.Choices.Count);
                foreach (string c in q.Choices) w.Str(c);
            }
            if (gem) Takes(w.U16(Math.Max(0, q.Seq) & 0xFFFF), q.Materials);
            return w.ToArray();
        }

        /// <summary>Nguyên liệu bị lấy của việc bảo thạch: <c>u8 n × {u32 mã vật phẩm, u8 cấp, u32 số}</c> (báo giá và SmithGem lúc làm).</summary>
        static void Takes(PacketWriter w, IReadOnlyList<GemTake>? takes)
        {
            int n = Math.Min(255, takes?.Count ?? 0);
            w.U8(n);
            for (int i = 0; i < n; i++) w.U32(takes![i].ItemId).U8(Math.Max(0, Math.Min(255, takes[i].Plus))).U32(takes[i].Qty);
        }

        static List<GemTake> ReadTakes(PacketReader r)
        {
            var list = new List<GemTake>();
            for (int i = 0, n = r.U8(); i < n; i++) list.Add(new GemTake(r.U32(), r.U8(), r.U32()));
            return list;
        }

        /// <summary>SmithResult (S2C 111): <c>u8 việc, u8 kết quả, str chữ, u8 n</c>, n món <c>u8 ô túi</c> + món như Bag.</summary>
        public static SmithResult Result(byte[] payload)
        {
            var r = new PacketReader(payload);
            var d = new SmithResult { Job = (SmithJob)r.U8(), Success = r.U8() == 1, Text = r.Str() };
            int n = r.U8();
            for (int i = 0; i < n; i++) d.Items.Add(ReadItem(r, r.U8()));
            r.End();
            return d;
        }

        public static byte[] Result(SmithResult d)
        {
            var w = new PacketWriter().U8((int)d.Job).U8(d.Success ? 1 : 0).Str(d.Text).U8(d.Items.Count);
            foreach (ItemRow it in d.Items) WriteItem(w.U8(it.Slot), it);
            return w.ToArray();
        }

        /// <summary>SmithCharmLimits (S2C 112): <c>u8 n, n × {u32 mã bùa, u8 số bùa nhiều nhất}</c>.</summary>
        public static Dictionary<int, int> CharmLimits(byte[] payload)
        {
            var r = new PacketReader(payload);
            var limits = new Dictionary<int, int>();
            for (int i = 0, n = r.U8(); i < n; i++)
            {
                int id = (int)r.U32();
                limits[id] = r.U8();
            }
            r.End();
            return limits;
        }

        public static byte[] CharmLimits(IReadOnlyDictionary<int, int> limits)
        {
            var w = new PacketWriter().U8(limits.Count);
            foreach (KeyValuePair<int, int> l in limits) w.U32((uint)l.Key).U8(l.Value);
            return w.ToArray();
        }

        /// <summary>
        /// GemRules (S2C 113, giao thức 21, docs/remake/bao-thach-impl.md mục 4): <c>u8 cấp tối đa, u8 cho khảm trùng loại, u8 số lỗ tối đa,
        /// u8 số sao tối đa, u32 mã đá đầu, u32 Búa Đục Lỗ, u32 Búa Đặc Biệt, u32 Đá Tăng Sao, u8 n, n × u32 Kim tháo đá cấp 1..n,
        /// u8 k, k × {u8 mã chỉ số, u8 n, n × u32 chỉ số đá cấp 1..n}</c> (k loại theo thứ tự <see cref="Items.GemKind"/> 1..k).
        /// </summary>
        public static GemRules GemRules(byte[] payload)
        {
            var r = new PacketReader(payload);
            var g = new GemRules
            {
                MaxLevel = r.U8(), AllowSameKind = r.U8() != 0, MaxHoles = r.U8(), MaxStars = r.U8(),
                GemFirst = (int)r.U32(), Hammer = (int)r.U32(), HammerTop = (int)r.U32(), StarStone = (int)r.U32(),
            };
            for (int i = 0, n = r.U8(); i < n; i++) g.UnsocketKim.Add(r.U32());
            for (int k = 0, kinds = r.U8(); k < kinds; k++)
            {
                var row = new GemStatRow { Stat = r.U8() };
                for (int i = 0, n = r.U8(); i < n; i++) row.Values.Add(r.U32());
                g.Stats.Add(row);
            }
            r.End();
            return g;
        }

        /// <summary>GemStars (S2C 115, sau mỗi GemRules): <c>u8 n, n × u16 % của sao 1..n</c>.</summary>
        public static List<uint> GemStars(byte[] payload)
        {
            var r = new PacketReader(payload);
            var list = new List<uint>();
            for (int i = 0, n = r.U8(); i < n; i++) list.Add((uint)r.U16());
            r.End();
            return list;
        }

        public static byte[] GemStars(IReadOnlyList<uint> pct)
        {
            var w = new PacketWriter().U8(pct.Count);
            foreach (uint p in pct) w.U16((int)Math.Min(p, ushort.MaxValue));
            return w.ToArray();
        }

        /// <summary>Cờ của SmithFeatures: server làm Tự chọn đá (C2S <see cref="Opcodes.C2S.SmithAutoStones"/>).</summary>
        public const int FeatureAutoStones = 1;

        /// <summary>
        /// Cờ của SmithFeatures: server nhận C2S <see cref="Opcodes.C2S.UseMany"/> (game-server/docs/rules/items.md#dùng-nhiều). Không phải
        /// việc của Pháp sư, dùng chung gói cờ để biết server mới.
        /// </summary>
        public const int FeatureUseMany = 2;

        /// <summary>
        /// Cờ của SmithFeatures: Nâng cấp, Tự chọn đá, Tẩy cánh / cải trang nhận cánh, cải trang đang mặc qua mã <see cref="SmithWorn"/>
        /// (game-server/docs/rules/smith.md#đồ-đang-mặc). Server cũ không có: bảng chọn không hiện món đang mặc.
        /// </summary>
        public const int FeatureWorn = 4;

        /// <summary>
        /// Cờ của SmithFeatures: Nâng cấp, Tự chọn đá nhận thêm vũ khí, áo, nón, giày, nhẫn, dây chuyền đang mặc (<see cref="SmithWorn"/>).
        /// Server chỉ có <see cref="FeatureWorn"/> trả "Vật phẩm không phù hợp" cho các mã này: bảng chọn chỉ hiện cánh, cải trang.
        /// </summary>
        public const int FeatureWornGear = 8;

        /// <summary>SmithFeatures (S2C 117, khi vào thế giới): <c>u8 cờ</c> các việc Pháp sư server làm thêm; server cũ không gửi.</summary>
        public static int Features(byte[] payload)
        {
            var r = new PacketReader(payload);
            int flags = r.U8();
            r.End();
            return flags;
        }

        public static byte[] Features(int flags) => new PacketWriter().U8(flags).ToArray();

        /// <summary>SmithAutoStones (C2S 126): <c>u8 ô món, u8 cẩn thận</c>.</summary>
        public static byte[] AutoStonesRequest(int item, bool careful) => new PacketWriter().U8(Slot(item)).U8(careful ? 1 : 0).ToArray();

        public static (int item, bool careful) AutoStonesRequest(byte[] payload)
        {
            var r = new PacketReader(payload);
            int item = Back(r.U8());
            bool careful = r.U8() != 0;
            r.End();
            return (item, careful);
        }

        /// <summary>SmithAutoStones (S2C 116): <c>u8 ô món, u8 tỉ lệ, u8 đạt tỉ lệ cao nhất, u8 n, n × {u8 ô, u16 số viên}</c>.</summary>
        public static SmithAutoPick AutoStones(byte[] payload)
        {
            var r = new PacketReader(payload);
            var p = new SmithAutoPick { Item = r.U8(), Rate = r.U8(), Best = r.U8() != 0 };
            for (int i = 0, n = r.U8(); i < n; i++) p.Picks.Add((r.U8(), r.U16()));
            r.End();
            return p;
        }

        public static byte[] AutoStones(SmithAutoPick p)
        {
            var w = new PacketWriter().U8(p.Item).U8(Math.Max(0, Math.Min(255, p.Rate))).U8(p.Best ? 1 : 0).U8(p.Picks.Count);
            foreach ((int slot, int qty) in p.Picks) w.U8(slot).U16(qty);
            return w.ToArray();
        }

        public static byte[] GemRules(GemRules g)
        {
            var w = new PacketWriter().U8(g.MaxLevel).U8(g.AllowSameKind ? 1 : 0).U8(g.MaxHoles).U8(g.MaxStars)
                .U32((uint)g.GemFirst).U32((uint)g.Hammer).U32((uint)g.HammerTop).U32((uint)g.StarStone).U8(g.UnsocketKim.Count);
            foreach (uint kim in g.UnsocketKim) w.U32(kim);
            w.U8(g.Stats.Count);
            foreach (GemStatRow row in g.Stats)
            {
                w.U8(row.Stat).U8(row.Values.Count);
                foreach (uint v in row.Values) w.U32(v);
            }
            return w.ToArray();
        }

        /// <summary>
        /// UpgradePreview (S2C 151): <c>u8 nơi, u8 ô, u32 mã, str tên, u8 phẩm chất, u8 cấp cường hoá, u8 hệ, u16 bậc, u8 n,
        /// n × {u8 mã chỉ số (bảng it0), str tên, u32 gốc, u32 cường hoá}</c>.
        /// </summary>
        public static SmithPreview Preview(byte[] payload)
        {
            var r = new PacketReader(payload);
            var p = new SmithPreview
            {
                Place = r.U8(), Slot = r.U8(), ItemId = r.U32(), Name = r.Str(), Quality = (Quality)r.U8(), Plus = r.U8(), Element = r.U8(), Tier = r.U16(),
            };
            int n = r.U8();
            for (int i = 0; i < n; i++) p.Lines.Add(new SmithStatLine(r.U8(), r.Str(), r.U32(), r.U32()));
            r.End();
            return p;
        }

        public static byte[] Preview(SmithPreview p)
        {
            var w = new PacketWriter().U8(p.Place).U8(p.Slot).U32(p.ItemId).Str(p.Name).U8((int)p.Quality).U8(p.Plus).U8(p.Element).U16(p.Tier)
                .U8(p.Lines.Count);
            foreach (SmithStatLine l in p.Lines) w.U8(l.Stat).Str(l.Name).U32(l.Base).U32(l.Plus);
            return w.ToArray();
        }
    }
}
