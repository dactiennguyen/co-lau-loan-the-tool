using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Net;
using Games.Core.Quest;

namespace Games.Core.Character
{
    /// <summary>Gói CharacterInfo (S2C 8): khối nhân vật rồi chỉ số. Thứ tự tiềm năng: Cường Lực, Thân Pháp, Nội Lực, Thể Lực.</summary>
    public sealed class CharacterInfo
    {
        public CharacterBlock Character = new CharacterBlock();
        public ulong Exp, ExpNext;
        public uint Hp, MaxHp;
        public ulong Xu;
        public int Map, X, Y;
        public uint Potential;
        public int[] Allocated = new int[4];
        public uint SkillPoints;
        public uint[] Attributes = new uint[4];
        public uint Attack, Defense, Accuracy, Evasion, Crit;
        public ulong XuLock, Luong;
        /// <summary>Loại hào quang 0–4 theo cấp cường hoá đồ đang mặc.</summary>
        public int Aura;
        public bool HideHat;
    }

    /// <summary>Một ô túi hay một món đang mặc (Bag, BagSlots, Equipment): mã, tên, số lượng và thuộc tính món.</summary>
    public sealed class ItemRow
    {
        /// <summary>Ô túi (0..sức chứa − 1), hay ô trang bị (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền, 6 thú cưng, 7 cánh).</summary>
        public int Slot;
        public uint ItemId;
        public string Name = "";
        public int Quantity = 1;
        public bool Locked;
        public int Plus;
        /// <summary>1 Hỏa, 2 Lôi, 4 Thủy, 0 không.</summary>
        public int Element;
        /// <summary>0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi.</summary>
        public int Quality;
        /// <summary>Chỉ số món: (mã chỉ số theo bảng <c>it0</c>, tổng đã cộng cường hoá), như <see cref="Games.Core.Items.ItemStack.Stats"/>.</summary>
        public List<KeyValuePair<int, int>> Stats = new List<KeyValuePair<int, int>>();
    }

    /// <summary>
    /// Khối chỉ số ở cuối mọi bản ghi món (Bag, BagSlots, Equipment, thư, Chợ trời, đồ trên đất, SmithQuote, SmithResult):
    /// <c>u8 n, n × {u8 mã chỉ số, u32 giá trị}</c>. Mã theo bảng <c>it0</c> của game gốc (1 cường lực, 2 nội lực, 3 thân pháp,
    /// 4 thể lực, 5 sức tấn công, 6 phòng thủ, 7 né tránh, 8 % chí mạng, 9 sinh lực, 16 chính xác), giá trị là tổng đã cộng
    /// cường hoá, như <c>n × {mã; giá trị}</c> cuối bản ghi món của game gốc (docs/app/events/12-skills-items.md).
    /// Món không phải trang bị: n = 0.
    /// </summary>
    public static class ItemStatLines
    {
        public static List<KeyValuePair<int, int>> Read(PacketReader r)
        {
            int n = r.U8();
            var list = new List<KeyValuePair<int, int>>(n);
            for (int i = 0; i < n; i++)
            {
                int code = r.U8();
                uint v = r.U32();
                list.Add(new KeyValuePair<int, int>(code, v > int.MaxValue ? int.MaxValue : (int)v));
            }
            return list;
        }

        public static PacketWriter Write(PacketWriter w, IReadOnlyList<KeyValuePair<int, int>> stats)
        {
            int n = stats?.Count ?? 0;
            w.U8(n);
            for (int i = 0; i < n; i++) w.U8(stats[i].Key).U32((uint)System.Math.Max(0, stats[i].Value));
            return w;
        }
    }

    /// <summary>Độ bền một món (gói Durability): nơi 0 đang mặc, 1 túi.</summary>
    public readonly struct DurabilityRow
    {
        public const int Worn = 0, Bag = 1;
        public readonly int Place, Slot;
        public readonly uint Current, Max;

        public DurabilityRow(int place, int slot, uint current, uint max)
        {
            Place = place;
            Slot = slot;
            Current = current;
            Max = max;
        }
    }

    /// <summary>Hiệu ứng có hạn giờ (gói Effects): loại (1 x2 EXP), phần trăm, ms còn lại.</summary>
    public readonly struct EffectRow
    {
        public readonly int Kind, Percent;
        public readonly ulong MsLeft;

        public EffectRow(int kind, int percent, ulong msLeft)
        {
            Kind = kind;
            Percent = percent;
            MsLeft = msLeft;
        }
    }

    /// <summary>Một kỹ năng của hệ nhân vật (gói Skills): cấp đã học (0 chưa học) và cái cần để lên cấp sau.</summary>
    public sealed class SkillRow
    {
        public uint Id;
        public string Name = "";
        /// <summary>Kỹ năng phải học trước; 0 không cần.</summary>
        public uint Requires;
        public int Level, MaxLevel;
        /// <summary>Cấp nhân vật và điểm kỹ năng cần cho cấp sau; 0 khi đã tối đa.</summary>
        public int NextLevel, NextPoints;
        /// <summary>Nội lực, sát thương ở cấp đang có (cấp 1 khi chưa học).</summary>
        public uint Mana, Damage;
        public bool Usable;
        public string Text = "", NextText = "";
    }

    /// <summary>
    /// Gói nhân vật và túi đồ (bước 3 của docs/remake/client-server-plan.md). Bố cục: game-server/README.md; vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class CharacterMessages
    {
        public static CharacterInfo Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            var c = new CharacterInfo
            {
                Character = CharacterBlock.Read(r),
                Exp = r.U64(), ExpNext = r.U64(), Hp = r.U32(), MaxHp = r.U32(), Xu = r.U64(), Map = r.U16(), X = r.U16(), Y = r.U16(),
                Potential = r.U32(),
            };
            for (int i = 0; i < 4; i++) c.Allocated[i] = r.U16();
            c.SkillPoints = r.U32();
            for (int i = 0; i < 4; i++) c.Attributes[i] = r.U32();
            c.Attack = r.U32();
            c.Defense = r.U32();
            c.Accuracy = r.U32();
            c.Evasion = r.U32();
            c.Crit = r.U32();
            c.XuLock = r.U64();
            c.Luong = r.U64();
            c.Aura = r.U8();
            c.HideHat = r.U8() == 1;
            r.End();
            return c;
        }

        public static byte[] Info(CharacterInfo c)
        {
            PacketWriter w = c.Character.Write(new PacketWriter()).U64(c.Exp).U64(c.ExpNext).U32(c.Hp).U32(c.MaxHp).U64(c.Xu)
                .U16(c.Map).U16(c.X).U16(c.Y).U32(c.Potential);
            foreach (int a in c.Allocated) w.U16(a);
            w.U32(c.SkillPoints);
            foreach (uint a in c.Attributes) w.U32(a);
            return w.U32(c.Attack).U32(c.Defense).U32(c.Accuracy).U32(c.Evasion).U32(c.Crit).U64(c.XuLock).U64(c.Luong)
                .U8(c.Aura).U8(c.HideHat ? 1 : 0).ToArray();
        }

        /// <summary>Một món như Bag sau <c>u8 ô</c>: <c>u32 mã, str tên, u16 số lượng</c> + thuộc tính + chỉ số món.</summary>
        internal static ItemRow ReadItem(PacketReader r, int slot) => new ItemRow
        {
            Slot = slot, ItemId = r.U32(), Name = r.Str(), Quantity = r.U16(), Locked = r.U8() == 1, Plus = r.U8(), Element = r.U8(), Quality = r.U8(),
            Stats = ItemStatLines.Read(r),
        };

        internal static PacketWriter WriteItem(PacketWriter w, ItemRow it) =>
            ItemStatLines.Write(w.U32(it.ItemId).Str(it.Name).U16(it.Quantity).U8(it.Locked ? 1 : 0).U8(it.Plus).U8(it.Element).U8(it.Quality), it.Stats);

        /// <summary>
        /// Bag (S2C 9): <c>u8 sức chứa, u8 n</c>; mỗi ô <c>u8 ô, u32 mã, str tên, u16 số lượng</c> + thuộc tính
        /// (<c>u8 khoá, u8 cấp cường hoá, u8 hệ, u8 phẩm chất</c>) + chỉ số món (<see cref="ItemStatLines"/>).
        /// </summary>
        public static (int capacity, List<ItemRow> items) Bag(byte[] payload)
        {
            var r = new PacketReader(payload);
            int cap = r.U8(), n = r.U8();
            var list = new List<ItemRow>(n);
            for (int i = 0; i < n; i++) list.Add(ReadItem(r, r.U8()));
            r.End();
            return (cap, list);
        }

        public static byte[] Bag(int capacity, IReadOnlyList<ItemRow> items)
        {
            var w = new PacketWriter().U8(capacity).U8(items.Count);
            foreach (ItemRow it in items) WriteItem(w.U8(it.Slot), it);
            return w.ToArray();
        }

        /// <summary>BagSlots (S2C 42): các ô vừa đổi; mỗi ô <c>u8 ô, u8 có đồ</c> [+ món]. null là ô vừa trống.</summary>
        public static List<(int slot, ItemRow item)> BagSlots(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U8();
            var list = new List<(int, ItemRow)>(n);
            for (int i = 0; i < n; i++)
            {
                int slot = r.U8();
                list.Add((slot, r.U8() == 1 ? ReadItem(r, slot) : null));
            }
            r.End();
            return list;
        }

        public static byte[] BagSlots(IReadOnlyList<(int slot, ItemRow item)> slots)
        {
            var w = new PacketWriter().U8(slots.Count);
            foreach ((int slot, ItemRow it) in slots)
            {
                w.U8(slot).U8(it != null ? 1 : 0);
                if (it != null) WriteItem(w, it);
            }
            return w.ToArray();
        }

        /// <summary>Equipment (S2C 21): <c>u8 n</c>; mỗi món <c>u8 ô trang bị, u32 mã, str tên</c> + thuộc tính + chỉ số món (số lượng luôn 1).</summary>
        public static List<ItemRow> Equipment(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U8();
            var list = new List<ItemRow>(n);
            for (int i = 0; i < n; i++)
                list.Add(new ItemRow
                {
                    Slot = r.U8(), ItemId = r.U32(), Name = r.Str(), Locked = r.U8() == 1, Plus = r.U8(), Element = r.U8(), Quality = r.U8(),
                    Stats = ItemStatLines.Read(r),
                });
            r.End();
            return list;
        }

        public static byte[] Equipment(IReadOnlyList<ItemRow> items)
        {
            var w = new PacketWriter().U8(items.Count);
            foreach (ItemRow it in items)
                ItemStatLines.Write(w.U8(it.Slot).U32(it.ItemId).Str(it.Name).U8(it.Locked ? 1 : 0).U8(it.Plus).U8(it.Element).U8(it.Quality), it.Stats);
            return w.ToArray();
        }

        /// <summary>Durability (S2C 41): <c>u8 n</c>; mỗi món <c>u8 nơi, u8 ô, u32 độ bền, u32 tối đa</c>.</summary>
        public static List<DurabilityRow> Durability(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U8();
            var list = new List<DurabilityRow>(n);
            for (int i = 0; i < n; i++) list.Add(new DurabilityRow(r.U8(), r.U8(), r.U32(), r.U32()));
            r.End();
            return list;
        }

        public static byte[] Durability(IReadOnlyList<DurabilityRow> rows)
        {
            var w = new PacketWriter().U8(rows.Count);
            foreach (DurabilityRow d in rows) w.U8(d.Place).U8(d.Slot).U32(d.Current).U32(d.Max);
            return w.ToArray();
        }

        /// <summary>Effects (S2C 40): <c>u8 n</c>; mỗi hiệu ứng <c>u8 loại, u16 phần trăm, u64 ms còn lại</c>.</summary>
        public static List<EffectRow> Effects(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U8();
            var list = new List<EffectRow>(n);
            for (int i = 0; i < n; i++) list.Add(new EffectRow(r.U8(), r.U16(), r.U64()));
            r.End();
            return list;
        }

        public static byte[] Effects(IReadOnlyList<EffectRow> rows)
        {
            var w = new PacketWriter().U8(rows.Count);
            foreach (EffectRow e in rows) w.U8(e.Kind).U16(e.Percent).U64(e.MsLeft);
            return w.ToArray();
        }

        /// <summary>
        /// Skills (S2C 24): <c>u16 n</c>; mỗi kỹ năng <c>u32 mã, str tên, u32 học trước, u8 cấp, u8 cấp tối đa, u16 cấp nhân vật
        /// cần, u8 điểm cần, u32 nội lực, u32 sát thương, u8 dùng được, str mô tả, str mô tả cấp sau</c>.
        /// </summary>
        public static List<SkillRow> Skills(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var list = new List<SkillRow>(n);
            for (int i = 0; i < n; i++)
                list.Add(new SkillRow
                {
                    Id = r.U32(), Name = r.Str(), Requires = r.U32(), Level = r.U8(), MaxLevel = r.U8(), NextLevel = r.U16(), NextPoints = r.U8(),
                    Mana = r.U32(), Damage = r.U32(), Usable = r.U8() == 1, Text = r.Str(), NextText = r.Str(),
                });
            r.End();
            return list;
        }

        public static byte[] Skills(IReadOnlyList<SkillRow> rows)
        {
            var w = new PacketWriter().U16(rows.Count);
            foreach (SkillRow k in rows)
                w.U32(k.Id).Str(k.Name).U32(k.Requires).U8(k.Level).U8(k.MaxLevel).U16(k.NextLevel).U8(k.NextPoints)
                    .U32(k.Mana).U32(k.Damage).U8(k.Usable ? 1 : 0).Str(k.Text).Str(k.NextText);
            return w.ToArray();
        }

        /// <summary>LearnSkill (C2S 21): <c>u32 mã kỹ năng</c>; mỗi gói lên một cấp.</summary>
        public static byte[] LearnSkill(int skill) => new PacketWriter().U32((uint)skill).ToArray();

        /// <summary>OpenPanel (C2S 24): <c>u8 bảng</c>, số trong <see cref="Panels"/>.</summary>
        public static byte[] OpenPanel(int panel) => new PacketWriter().U8((byte)panel).ToArray();

        public static byte[] Equip(int bagSlot) => new PacketWriter().U8(bagSlot).ToArray();
        public static byte[] Unequip(int equipSlot) => new PacketWriter().U8(equipSlot).ToArray();
        public static byte[] UseItem(int bagSlot) => new PacketWriter().U8(bagSlot).ToArray();
        public static byte[] DropItem(int bagSlot) => new PacketWriter().U8(bagSlot).ToArray();

        /// <summary>HideHat (C2S 25): <c>u8 ẩn</c>.</summary>
        public static byte[] HideHat(bool hide) => new PacketWriter().U8(hide ? 1 : 0).ToArray();

        /// <summary>AddPoints (C2S 17): <c>u8 tiềm năng (0 Cường Lực, 1 Thân Pháp, 2 Nội Lực, 3 Thể Lực), u16 số điểm</c>.</summary>
        public static byte[] AddPoints(int stat, int amount) => new PacketWriter().U8(stat).U16(amount).ToArray();

        /// <summary>Repair (C2S 40): <c>u8 nơi (0 đang mặc, 1 túi), u8 ô</c>.</summary>
        public static byte[] Repair(int place, int slot) => new PacketWriter().U8(place).U8(slot).ToArray();
    }
}
