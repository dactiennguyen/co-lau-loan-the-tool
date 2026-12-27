using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Text;

namespace Games.Core.Smith
{
    /// <summary>
    /// Đục lỗ, Khảm / Tháo, Chế Tạo Bảo Thạch, Dung hợp, Nâng sao (docs/remake/bao-thach-plan.md). Luật và số do server quyết (admin sửa);
    /// ở đây chỉ có những gì app cần để vẽ và lọc tab Hành trang.
    /// </summary>
    public static class GemSpec
    {
        public const int MaxHoles = 6;
        public const int MaxStars = 10;

        /// <summary>Số đá dung hợp nhiều nhất mỗi lần (2 viên 50%, 3 viên 75%, 4 viên 100%).</summary>
        public const int FuseSlots = 4;

        /// <summary>Cấp bảo thạch cao nhất khi server chưa gửi GemRules (bản kế hoạch: 6, admin nâng được).</summary>
        public const int CraftMaxLevel = 6;

        /// <summary>
        /// Luật số server gửi gần nhất (GemRules, S2C 113: khi vào thế giới và khi admin lưu cấu hình); trước đó và ở Offline là số mặc định
        /// của docs/remake/bao-thach-impl.md mục 1 (<see cref="GemRules.Default"/>). App chỉ dùng để chặn trước và hiện số, server mới quyết.
        /// </summary>
        public static GemRules Rules
        {
            get => _rules;
            set
            {
                _rules = value;
                RulesChanged?.Invoke();
            }
        }

        static GemRules _rules = GemRules.Default();

        /// <summary>Luật số vừa đổi (server gửi GemRules mới): cửa sổ Bảo thạch đang mở bỏ báo giá cũ, hỏi lại.</summary>
        public static event Action? RulesChanged;

        /// <summary>Kim tháo một viên cấp <paramref name="level"/> theo <see cref="Rules"/>.</summary>
        public static long UnsocketKim(int level) => Rules.UnsocketKimOf(level);

        /// <summary>Nguyên liệu Chế Tạo Bảo Thạch (data/items.json): Kim Thạch 9, Huyết Thạch 10.</summary>
        public const int KimThach = 9, HuyetThach = 10;

        /// <summary>
        /// Mã vật phẩm (data/items.json, cấu hình <c>smith.gem.items</c> của server): bảo thạch theo <see cref="GemKind"/> (<see cref="GemFirst"/>
        /// + loại − 1, cấp lưu ở <see cref="ItemStack.Plus"/>), Búa Đục Lỗ, Búa Đục Lỗ Đặc Biệt, Đá Tăng Sao.
        /// </summary>
        public const int GemFirst = 900, GemLast = GemFirst + 9, Hammer = 910, HammerTop = 911, StarStone = 912;

        public static bool IsGem(int itemId) => itemId >= GemFirst && itemId <= GemLast;

        /// <summary>Món đục lỗ, khảm, nâng sao được: 6 ô trang bị và cánh (không thú cưng, không cải trang, không danh hiệu).</summary>
        public static bool IsGemGear(ItemDef? d) => d != null && d.IsEquipment && d.type is not (SmithSpec.PetType or SmithSpec.CostumeType or SmithSpec.TitleType);
        public static bool IsHammer(int itemId) => itemId == Hammer || itemId == HammerTop;
        public static bool IsCraftStone(int itemId) => itemId == KimThach || itemId == HuyetThach;

        public static GemKind KindOf(int itemId) => IsGem(itemId) ? (GemKind)(itemId - GemFirst + 1) : GemKind.None;
        public static int ItemOf(GemKind kind) => GemFirst + (int)kind - 1;

        /// <summary>Tên hiện của món: bảo thạch ghi "tên cấp N" (<see cref="ItemStack.Plus"/> là cấp đá), món khác "tên +N".</summary>
        public static string Title(int itemId, string name, int plus) =>
            IsGem(itemId) ? L.F("item.info.gem_title", ("name", name), ("level", plus)) : ItemSlotRules.Title(name, plus);

        /// <summary>Cấp cường hoá để vẽ góc +N và hiệu ứng ô: bảo thạch không có (Plus là cấp đá).</summary>
        public static int UpgradePlus(int itemId, int plus) => IsGem(itemId) ? 0 : plus;

        /// <summary>Viên đá của món túi <paramref name="it"/> (cấp ở <see cref="ItemStack.Plus"/>); lỗ trống khi không phải bảo thạch.</summary>
        public static GemSocket SocketOf(ItemStack it) => IsGem(it.ItemId) ? new GemSocket(KindOf(it.ItemId), it.Plus) : GemSocket.Empty;

        /// <summary>Viên đá trong lỗ thành món túi (một viên) để vẽ ô và bảng chi tiết.</summary>
        public static ItemStack StackOf(GemSocket g, bool locked) =>
            new ItemStack { ItemId = ItemOf(g.Kind), Quantity = 1, Plus = g.Level, Locked = locked };

        /// <summary>Mã chỉ số (bảng <c>it0</c> của <see cref="ItemCatalog"/>) loại đá cộng vào.</summary>
        public static int StatOf(GemKind kind) => kind switch
        {
            GemKind.Power => 1,
            GemKind.Inner => 2,
            GemKind.Agility => 3,
            GemKind.Vitality => 4,
            GemKind.Attack => 5,
            GemKind.Defense => 6,
            GemKind.Evasion => 7,
            GemKind.Crit => 8,
            GemKind.Hp => 9,
            GemKind.Accuracy => 16,
            _ => 0,
        };

        static readonly Dictionary<GemKind, string> KindKeys = new Dictionary<GemKind, string>
        {
            [GemKind.Power] = "gem.kind.power", [GemKind.Agility] = "gem.kind.agility", [GemKind.Inner] = "gem.kind.inner",
            [GemKind.Vitality] = "gem.kind.vitality", [GemKind.Attack] = "gem.kind.attack", [GemKind.Defense] = "gem.kind.defense",
            [GemKind.Hp] = "gem.kind.hp", [GemKind.Crit] = "gem.kind.crit", [GemKind.Evasion] = "gem.kind.evasion",
            [GemKind.Accuracy] = "gem.kind.accuracy",
        };

        /// <summary>Tên loại đá ("Cường Lực").</summary>
        public static string KindName(GemKind kind) => KindKeys.TryGetValue(kind, out string key) ? L.T(key) : "";

        /// <summary>Lỗ trống đầu tiên của món, −1 khi đã khảm đầy (hay chưa đục lỗ nào).</summary>
        public static int FirstFreeHole(ItemStack it)
        {
            for (int i = 0; i < it.Holes; i++)
                if (i >= it.Gems.Count || !it.Gems[i].Filled) return i;
            return -1;
        }

        /// <summary>Viên trong lỗ <paramref name="hole"/>; lỗ trống hay ngoài số lỗ là <see cref="GemSocket.Empty"/>.</summary>
        public static GemSocket At(ItemStack it, int hole) => hole >= 0 && hole < it.Holes && hole < it.Gems.Count ? it.Gems[hole] : GemSocket.Empty;

        /// <summary>Món đã có viên cùng loại <paramref name="kind"/> (chặn khi <see cref="GemRules.AllowSameKind"/> tắt).</summary>
        public static bool HasKind(ItemStack it, GemKind kind)
        {
            for (int i = 0; i < it.Holes; i++)
                if (At(it, i).Kind == kind) return true;
            return false;
        }

        /// <summary>
        /// Cùng số lỗ, số sao và cùng viên ở từng lỗ. So theo lỗ qua <see cref="At"/>: danh sách thiếu phần tử hay thừa lỗ trống ở cuối vẫn là cùng
        /// một món (Kho đồ, Chợ trời, món đang đặt ở Pháp sư so lại món trong túi).
        /// </summary>
        public static bool SameGems(ItemStack a, ItemStack b)
        {
            if (a.Holes != b.Holes || a.Stars != b.Stars) return false;
            for (int i = 0; i < a.Holes; i++)
            {
                GemSocket x = At(a, i), y = At(b, i);
                if (x.Kind != y.Kind || x.Level != y.Level) return false;
            }
            return true;
        }

        /// <summary>Món có đá đã khảm hay sao: bán NPC, vứt, làm nguyên liệu thì mất theo món (app hỏi trước, docs/remake/bao-thach-plan.md B7).</summary>
        public static bool HasGemsOrStars(ItemStack? it) => it != null && (it.Stars > 0 || Filled(it) > 0);

        /// <summary>
        /// Tách dòng chỉ số <paramref name="stat"/> có tổng <paramref name="total"/> thành phần của món (gốc + cường hoá), phần đá và phần sao.
        /// Bản ghi món chỉ gửi tổng (server <c>gear::item_lines</c>: (gốc + cường hoá + đá cùng chỉ số) × (100 + % sao) / 100, làm tròn
        /// xuống); phần đá lấy từ đá trong lỗ (chỉ số theo <see cref="Rules"/>), rồi tính ngược phần trước khi nhân sao. Ba phần cộng lại
        /// đúng bằng tổng.
        /// </summary>
        public static (long own, long gem, long star) Split(ItemStack it, int stat, long total)
        {
            if (total <= 0) return (Math.Max(0, total), 0, 0);
            long flat = 0;
            for (int i = 0; i < it.Holes; i++)
            {
                GemSocket g = At(it, i);
                if (!g.Filled) continue;
                (int s, long v) = Rules.StatOf(g.Kind, g.Level);
                if (s == stat) flat += v;
            }
            long pct = it.Stars > 0 ? Rules.StarPercent(it.Stars) : 0;
            // x = gốc + cường hoá + đá; tổng = floor(x × (100 + pct) / 100), mỗi x cho một tổng khác nhau nên x nhỏ nhất ≥ là đúng x.
            long x = pct > 0 ? (total * 100 + 100 + pct - 1) / (100 + pct) : total;
            x = Math.Min(x, total);
            long gem = Math.Min(flat, x);
            return (x - gem, gem, total - x);
        }

        /// <summary>Số viên đã khảm.</summary>
        public static int Filled(ItemStack it)
        {
            int n = 0;
            for (int i = 0; i < it.Holes; i++)
                if (At(it, i).Filled) n++;
            return n;
        }
    }

    /// <summary>Chỉ số một loại đá theo cấp (GemRules).</summary>
    public sealed class GemStatRow
    {
        /// <summary>Mã chỉ số (bảng <c>it0</c>, như <see cref="GemSpec.StatOf"/>).</summary>
        public int Stat;
        /// <summary>Chỉ số đá cấp 1..n.</summary>
        public List<uint> Values = new List<uint>();
    }

    /// <summary>
    /// Luật số bảo thạch của server (GemRules, S2C 113; cấu hình <c>smith.gem</c>, admin Pháp sư › Bảo thạch). App dùng để chặn trước (khảm trùng loại,
    /// đầy lỗ, cấp tối đa), hiện Kim tháo đá và chỉ số đá rời; không tự đặt số.
    /// </summary>
    public sealed class GemRules
    {
        public int MaxLevel = GemSpec.CraftMaxLevel;
        public bool AllowSameKind = true;
        public int MaxHoles = GemSpec.MaxHoles, MaxStars = GemSpec.MaxStars;
        public int GemFirst = GemSpec.GemFirst, Hammer = GemSpec.Hammer, HammerTop = GemSpec.HammerTop, StarStone = GemSpec.StarStone;
        /// <summary>Kim tháo đá cấp 1..n.</summary>
        public List<uint> UnsocketKim = new List<uint>();
        /// <summary>Chỉ số đá theo loại 1..10 (<see cref="GemKind"/>).</summary>
        public List<GemStatRow> Stats = new List<GemStatRow>();
        /// <summary>% chỉ số của sao 1..n (GemStars 115, gửi sau GemRules); rỗng khi server chưa gửi: mỗi sao 1% như mặc định.</summary>
        public List<uint> StarPct = new List<uint>();

        /// <summary>Tổng % của <paramref name="stars"/> sao đầu (như <c>GemRules::star_percent</c> của server): mọi dòng chỉ số món × (100 + %) / 100.</summary>
        public long StarPercent(int stars)
        {
            if (StarPct.Count == 0) return Math.Max(0, stars);
            long sum = 0;
            for (int i = 0; i < stars && i < StarPct.Count; i++) sum += StarPct[i];
            return sum;
        }

        /// <summary>Số lỗ, số sao tối đa app vẽ được (hàng lỗ, hàng sao có <see cref="GemSpec.MaxHoles"/>, <see cref="GemSpec.MaxStars"/> ô).</summary>
        public int HoleCap => Math.Max(0, Math.Min(GemSpec.MaxHoles, MaxHoles));
        public int StarCap => Math.Max(0, Math.Min(GemSpec.MaxStars, MaxStars));

        /// <summary>Kim tháo một viên cấp <paramref name="level"/>; cấp ngoài bảng lấy số của cấp gần nhất (bảng rỗng: cấp × 1).</summary>
        public long UnsocketKimOf(int level)
        {
            level = Math.Max(1, level);
            if (UnsocketKim.Count == 0) return level;
            return UnsocketKim[Math.Min(level, UnsocketKim.Count) - 1];
        }

        /// <summary>Mã chỉ số và số cộng của viên <paramref name="kind"/> cấp <paramref name="level"/>; (0, 0) khi bảng không có.</summary>
        public (int stat, long value) StatOf(GemKind kind, int level)
        {
            int k = (int)kind - 1;
            if (k < 0 || k >= Stats.Count || level < 1 || level > Stats[k].Values.Count) return (0, 0);
            return (Stats[k].Stat, Stats[k].Values[level - 1]);
        }

        /// <summary>Số mặc định của docs/remake/bao-thach-impl.md mục 1 (bảng 1.1, 1.4): Offline và trước khi server gửi.</summary>
        public static GemRules Default()
        {
            var g = new GemRules();
            for (int i = 1; i <= g.MaxLevel; i++) g.UnsocketKim.Add((uint)i);
            uint[] attr = { 1, 2, 4, 6, 9, 12 }, atk = { 2, 4, 6, 9, 13, 18 }, hp = { 20, 40, 70, 110, 160, 220 }, rare = { 1, 1, 2, 3, 4, 6 };
            for (int k = 1; k <= 10; k++)
            {
                var kind = (GemKind)k;
                uint[] values = kind switch
                {
                    GemKind.Attack or GemKind.Defense => atk,
                    GemKind.Hp => hp,
                    GemKind.Crit or GemKind.Evasion or GemKind.Accuracy => rare,
                    _ => attr,
                };
                g.Stats.Add(new GemStatRow { Stat = GemSpec.StatOf(kind), Values = new List<uint>(values) });
            }
            return g;
        }
    }
}
