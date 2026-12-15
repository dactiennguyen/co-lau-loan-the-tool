using Games.Core.Character;
using Games.Core.Smith;

namespace Games.Core.AutoFarm
{
    public enum AutoRingNeed
    {
        /// <summary>Không phải đổi: không ở Luyện Ngục, không đeo nhẫn Luyện Ngục đủ tầng, hay nhẫn còn độ bền.</summary>
        None,
        /// <summary>Đổi sang nhẫn ở ô túi <see cref="AutoRingPlan.Slot"/>.</summary>
        Swap,
        /// <summary>Nhẫn hỏng mà túi không còn nhẫn cùng tầng dùng được.</summary>
        NoSpare,
        /// <summary>Túi còn nhẫn cùng tầng nhưng đều chưa khoá, mà người chơi chưa cho dùng nhẫn chưa khoá.</summary>
        OnlyUnlocked,
    }

    public readonly struct AutoRingPlan
    {
        public readonly AutoRingNeed Need;
        /// <summary>Tầng của nhẫn đang đeo (1…6); 0 khi <see cref="AutoRingNeed.None"/>.</summary>
        public readonly int Tier;
        /// <summary>Ô túi của nhẫn thay; chỉ có nghĩa khi <see cref="AutoRingNeed.Swap"/>.</summary>
        public readonly int Slot;

        public AutoRingPlan(AutoRingNeed need, int tier, int slot = -1)
        {
            Need = need;
            Tier = tier;
            Slot = slot;
        }
    }

    // docs/app/auto-fight-original.md#tự-đổi-nhẫn-luyện-ngục
    /// <summary>
    /// Chọn nhẫn cho "Tự đổi nhẫn Luyện Ngục" (phần thêm của bản làm lại): nhẫn đang đeo hết độ bền thì lấy nhẫn cùng tầng trong túi, không
    /// lấy tầng khác (chủ game chọn). Luật nhẫn của server: game-server/docs/rules/luyen-nguc.md.
    /// </summary>
    public static class AutoRing
    {
        /// <summary>Ô trang bị của nhẫn (<see cref="ItemRow.Slot"/>).</summary>
        public const int EquipSlot = 4;

        /// <summary>Bản đồ Luyện Ngục 1; tầng N là bản đồ thứ N kể từ đây (game-server <c>[luyen_nguc].floors</c>).</summary>
        const int FirstMap = 18;

        /// <summary>Tầng Luyện Ngục của bản đồ; 0 khi là bản đồ khác. Đánh quái ở tầng N cần nhẫn tầng ≥ N.</summary>
        public static int Floor(int map) => map >= FirstMap && map < FirstMap + RingBatch.TopTier ? map - FirstMap + 1 : 0;

        /// <param name="unlocked">Dùng cả nhẫn chưa khoá (đeo vào là khoá).</param>
        public static AutoRingPlan Plan(RemoteCharacter? c, int map, bool unlocked)
        {
            int floor = Floor(map);
            if (c == null || floor == 0 || !(Worn(c) is ItemRow worn)) return default;
            int tier = RingBatch.TierOf((int)worn.ItemId);
            if (tier < floor || !(c.DurabilityOf(DurabilityRow.Worn, EquipSlot) is DurabilityRow d) || d.Current > 0) return default;
            ItemRow? best = null;
            uint bestLeft = 0;
            bool skipped = false;
            foreach (ItemRow it in c.Bag)
            {
                if (it.ItemId != worn.ItemId || !(c.DurabilityOf(DurabilityRow.Bag, it.Slot) is DurabilityRow left) || left.Current == 0) continue;
                if (!it.Locked && !unlocked)
                {
                    skipped = true;
                    continue;
                }
                // Nhẫn đã khoá trước, rồi nhẫn mòn hơn: nhẫn còn nguyên, còn bán hay ghép được thì để dành.
                if (best != null && (best.Locked != it.Locked ? best.Locked : bestLeft <= left.Current)) continue;
                best = it;
                bestLeft = left.Current;
            }
            if (best != null) return new AutoRingPlan(AutoRingNeed.Swap, tier, best.Slot);
            return new AutoRingPlan(skipped ? AutoRingNeed.OnlyUnlocked : AutoRingNeed.NoSpare, tier);
        }

        /// <summary>Tầng của nhẫn Luyện Ngục đang đeo; 0 khi không đeo nhẫn hay đeo nhẫn thường.</summary>
        public static int WornTier(RemoteCharacter c) => Worn(c) is ItemRow it ? RingBatch.TierOf((int)it.ItemId) : 0;

        static ItemRow? Worn(RemoteCharacter c)
        {
            foreach (ItemRow it in c.Equipment)
                if (it.Slot == EquipSlot) return it;
            return null;
        }
    }
}
