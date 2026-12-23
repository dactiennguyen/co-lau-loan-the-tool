using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SetSpec = Games.Core.Items.ItemSpec.Set;

namespace Games.Core.Items
{
    public sealed class SetPart
    {
        public int Need;
        public List<KeyValuePair<int, int>> Stats = new List<KeyValuePair<int, int>>();
    }

    public sealed class NamedSet
    {
        public int Id, Flags;
        public string Name = "";
        public List<SetPart> Parts = new List<SetPart>();

        public bool SameElementOnly => (Flags & SetSpec.SameElementBit) != 0;
    }

    public sealed class GearSetConfig
    {
        public int Need = SetSpec.Need, Need2 = SetSpec.Need2;
        public List<NamedSet> Sets = new List<NamedSet>();

        public NamedSet? Find(int id)
        {
            foreach (NamedSet s in Sets)
                if (s.Id == id) return s;
            return null;
        }
    }

    /// <summary>
    /// Thưởng đúng hệ và bộ cùng hệ của một món (gói GearBonus 152, game-server/docs/rules/items.md#thưởng-đúng-hệ-và-bộ-cùng-hệ):
    /// server tính, client chỉ vẽ.
    /// </summary>
    public sealed class GearBonusRow
    {
        public int Place, Slot, Element;

        /// <summary>% "Đúng hệ nhân vật" của món (0: món không có dòng này).</summary>
        public int MatchPercent;

        /// <summary>Món cùng hệ nhân vật: thưởng đúng hệ đang cộng.</summary>
        public bool MatchActive;

        /// <summary>Các bậc bộ cùng hệ món tính vào, theo thứ tự số món tăng dần.</summary>
        public List<GearSetTier> Tiers = new List<GearSetTier>();

        /// <summary>Số món của bậc đang chạy nếu đó là bộ của hệ món này; 0: không bậc nào.</summary>
        public int ActiveNeed;
    }

    /// <summary>Một bậc bộ cùng hệ: đủ <see cref="Need"/> món thì thêm % tấn công, % HP; <see cref="Count"/> món đang mặc.</summary>
    public readonly struct GearSetTier
    {
        public readonly int Need, Attack, Hp, Count;

        public GearSetTier(int need, int attack, int hp, int count)
        {
            Need = need;
            Attack = attack;
            Hp = hp;
            Count = count;
        }
    }

    public readonly struct SetLine
    {
        public readonly string Text;
        public readonly bool Active;

        public SetLine(string text, bool active)
        {
            Text = text;
            Active = active;
        }
    }

    // docs/app/inventory.md#dòng-bộ-đồ-comgasqeb
    public static class ItemSets
    {
        public static List<SetLine> Lines(ItemStack it, IReadOnlyList<ItemStack?>? worn, int charElement, GearSetConfig cfg, ItemCatalog? catalog)
        {
            var lines = new List<SetLine>();
            if (it == null || !it.SetInfo || cfg == null) return lines;
            ItemDef? d = catalog?.Get(it.ItemId);
            bool broken = Broken(it, d);
            if (d != null && SetSpec.Types.Contains(d.type))
            {
                bool match = it.Element >= 1 && it.Element == charElement && !broken;
                if (it.MatchPercent > 0 && it.Element >= 1) lines.Add(new SetLine(SetSpec.Match + it.MatchPercent + SetSpec.MatchEnd, match));
                if (cfg.Need > 0 && (it.SetAttack > 0 || it.SetHp > 0 || cfg.Need2 > 0 && (it.Set2Attack > 0 || it.Set2Hp > 0)))
                    Tiers(lines, it, worn, charElement, cfg, catalog, match);
            }
            if (it.SetId != 0 && cfg.Find(it.SetId) is NamedSet named) Named(lines, named, worn, charElement, catalog);
            return lines;
        }

        /// <summary>
        /// Dòng đúng hệ và bộ cùng hệ của chế độ Online, từ gói GearBonus của server (server tính, kể cả bậc nào đang chạy):
        /// "Đúng hệ nhân vật: +x% chỉ số trang bị", "Bộ cùng hệ (n/k)" rồi mỗi bậc "Đủ k món: +a% tấn công, +h% sinh lực"; bậc
        /// sau bậc đầu là "Đủ k món: thêm …" và cộng dồn, nên mọi bậc đến bậc đang chạy đều sáng (đo 05/12, Bộ cùng hệ 6/6).
        /// </summary>
        public static List<SetLine> FromBonus(GearBonusRow? b)
        {
            var lines = new List<SetLine>();
            if (b == null) return lines;
            if (b.MatchPercent > 0 && b.Element >= 1) lines.Add(new SetLine(SetSpec.Match + b.MatchPercent + SetSpec.MatchEnd, b.MatchActive));
            if (b.Tiers.Count == 0) return lines;
            int most = 0;
            foreach (var t in b.Tiers) most = Math.Max(most, t.Need);
            lines.Add(new SetLine(SetSpec.Header + b.Tiers[0].Count + SetSpec.Slash + most + SetSpec.Close, b.ActiveNeed > 0));
            for (int i = 0; i < b.Tiers.Count; i++)
            {
                GearSetTier t = b.Tiers[i];
                if (Bonus(t.Attack, t.Hp) is string bonus && bonus.Length > 0)
                    lines.Add(new SetLine(SetSpec.Full + t.Need + (i == 0 ? SetSpec.FullEnd : SetSpec.FullMore) + bonus, b.ActiveNeed > 0 && t.Need <= b.ActiveNeed));
            }
            return lines;
        }

        public static string Bonus(int attack, int hp)
        {
            if (attack > 0 && hp > 0) return SetSpec.Plus + attack + SetSpec.AttackAnd + hp + SetSpec.Hp;
            if (attack > 0) return SetSpec.Plus + attack + SetSpec.Attack;
            return hp > 0 ? SetSpec.Plus + hp + SetSpec.Hp : "";
        }

        public static int Nth(int[] values, int count, int need)
        {
            var copy = new int[count];
            Array.Copy(values, copy, count);
            Array.Sort(copy);
            return copy[count - need];
        }

        static bool Broken(ItemStack it, ItemDef? d) => ItemSlotRules.Broken(it.Durability, it.MaxDurabilityOf(d));

        static void Tiers(List<SetLine> lines, ItemStack it, IReadOnlyList<ItemStack?>? worn, int charElement, GearSetConfig cfg, ItemCatalog? catalog, bool match)
        {
            int n = worn?.Count ?? 0;
            var attack = new int[n];
            var hp = new int[n];
            int count = 0, min2Attack = int.MaxValue, min2Hp = int.MaxValue;
            for (int i = 0; i < n; i++)
            {
                ItemStack? w = worn![i];
                if (w == null || !w.SetInfo || !(catalog?.Get(w.ItemId) is ItemDef wd) || !SetSpec.Types.Contains(wd.type)) continue;
                if (w.Element < 1 || w.Element != charElement || Broken(w, wd)) continue;
                attack[count] = w.SetAttack;
                hp[count] = w.SetHp;
                min2Attack = Math.Min(min2Attack, w.Set2Attack);
                min2Hp = Math.Min(min2Hp, w.Set2Hp);
                count++;
            }
            int need = cfg.Need, need2 = cfg.Need2;
            bool full = match && count >= need;
            if (need2 <= 0)
            {
                lines.Add(new SetLine(SetSpec.Header + count + SetSpec.Slash + need + SetSpec.Close, full));
                if (!full)
                {
                    lines.Add(new SetLine(SetSpec.Full + need + SetSpec.FullEnd + Bonus(it.SetAttack, it.SetHp), false));
                    return;
                }
                int a = Nth(attack, count, need), h = Nth(hp, count, need);
                if (a > 0 || h > 0) lines.Add(new SetLine(Bonus(a, h), true));
                return;
            }
            lines.Add(new SetLine(SetSpec.Header + count + SetSpec.Slash + Math.Max(need, need2) + SetSpec.Close, full));
            if (it.SetAttack > 0 || it.SetHp > 0)
            {
                int a = it.SetAttack, h = it.SetHp;
                bool on = false;
                if (full)
                {
                    int na = Nth(attack, count, need), nh = Nth(hp, count, need);
                    if (na > 0 || nh > 0) (a, h, on) = (na, nh, true);
                }
                lines.Add(new SetLine(SetSpec.Full + need + SetSpec.FullEnd + Bonus(a, h), on));
            }
            if (it.Set2Attack > 0 || it.Set2Hp > 0)
            {
                int a = it.Set2Attack, h = it.Set2Hp;
                bool on = false;
                if (match && count >= need2 && (min2Attack > 0 || min2Hp > 0)) (a, h, on) = (min2Attack, min2Hp, true);
                lines.Add(new SetLine(SetSpec.Full + need2 + SetSpec.FullMore + Bonus(a, h), on));
            }
        }

        static void Named(List<SetLine> lines, NamedSet set, IReadOnlyList<ItemStack?>? worn, int charElement, ItemCatalog? catalog)
        {
            int count = 0;
            if (worn != null)
                foreach (ItemStack? w in worn)
                {
                    if (w == null || !w.SetInfo || w.SetId != set.Id || Broken(w, catalog?.Get(w.ItemId))) continue;
                    if (set.SameElementOnly && (w.Element < 1 || w.Element != charElement)) continue;
                    count++;
                }
            int most = 0, least = int.MaxValue;
            foreach (SetPart p in set.Parts)
            {
                most = Math.Max(most, p.Need);
                least = Math.Min(least, p.Need);
            }
            lines.Add(new SetLine(set.Name + SetSpec.NamedOpen + count + SetSpec.Slash + most + SetSpec.Close, count >= least));
            foreach (SetPart p in set.Parts)
                if (PartStats(p, catalog) is string stats)
                    lines.Add(new SetLine(SetSpec.PartOpen + p.Need + SetSpec.PartClose + stats, count >= p.Need));
            if (set.SameElementOnly) lines.Add(new SetLine(SetSpec.SameElementOnly, false));
        }

        static string? PartStats(SetPart p, ItemCatalog? catalog)
        {
            var sb = new StringBuilder();
            foreach (KeyValuePair<int, int> st in p.Stats)
            {
                if (catalog == null || !catalog.HasStat(st.Key)) continue;
                if (sb.Length > 0) sb.Append(SetSpec.StatJoin);
                sb.Append(catalog.StatText(st.Key, st.Value));
            }
            return sb.Length > 0 ? sb.ToString() : null;
        }
    }
}
