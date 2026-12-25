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

        /// <summary>Cấp bảo thạch cao nhất app cho chọn ở Chế Tạo Bảo Thạch khi server chưa gửi trần (bản kế hoạch: 6, admin nâng được).</summary>
        public const int CraftMaxLevel = 6;

        /// <summary>
        /// Kim mỗi cấp đá khi tháo theo bản kế hoạch (cấp 1 = 1 Kim … cấp 6 = 6 Kim). Hộp hỏi Tháo hiện số này; server mới là nơi trừ Kim
        /// (admin sửa được, khi đó client lấy số của server).
        /// </summary>
        public const int UnsocketKimPerLevel = 1;

        public static long UnsocketKim(int level) => (long)Math.Max(1, level) * UnsocketKimPerLevel;

        /// <summary>Nguyên liệu Chế Tạo Bảo Thạch (data/items.json): Kim Thạch 9, Huyết Thạch 10.</summary>
        public const int KimThach = 9, HuyetThach = 10;

        /// <summary>
        /// Mã vật phẩm dự kiến (chưa có trong data/items.json; chốt mã khi làm server): bảo thạch theo <see cref="GemKind"/>
        /// (<see cref="GemFirst"/> + loại − 1, cấp lưu ở <see cref="ItemStack.Plus"/>), Búa Đục Lỗ, Búa Đục Lỗ Đặc Biệt, vật phẩm nâng sao.
        /// </summary>
        public const int GemFirst = 900, GemLast = GemFirst + 9, Hammer = 910, HammerTop = 911, StarDust = 912;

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

        /// <summary>Món đã có viên cùng loại <paramref name="kind"/> (mỗi món không khảm hai viên cùng loại).</summary>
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

        /// <summary>Số viên đã khảm.</summary>
        public static int Filled(ItemStack it)
        {
            int n = 0;
            for (int i = 0; i < it.Holes; i++)
                if (At(it, i).Filled) n++;
            return n;
        }
    }
}
