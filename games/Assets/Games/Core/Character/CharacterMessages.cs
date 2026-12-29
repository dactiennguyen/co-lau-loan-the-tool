using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Net;

namespace Games.Core.Character
{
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
            c.Kim = r.U64();
            c.Aura = r.U8();
            c.HideHat = r.U8() == 1;
            c.Fame = r.U32();
            c.Title = r.U16();
            c.TitleUntil = (long)r.U64();
            c.GoldBar = r.U64();
            c.GoldBarCap = r.U64();
            r.End();
            return c;
        }

        /// <summary>SelfId (S2C 34): <c>u64 ID nhân vật</c> (người chơi thấy ở Bản thân, Cài đặt).</summary>
        public static ulong SelfId(byte[] payload)
        {
            var r = new PacketReader(payload);
            ulong id = r.U64();
            r.End();
            return id;
        }

        public static byte[] SelfId(ulong id) => new PacketWriter().U64(id).ToArray();

        /// <summary>ID nhân vật trong game = số này + mã nhân vật (game-server/docs/rules/characters.md#id-nhân-vật).</summary>
        const ulong SelfIdBase = 100_000_000;

        /// <summary>Mã nhân vật <paramref name="character"/> có phải của người có ID <paramref name="selfId"/> (gói SelfId).</summary>
        public static bool IsSelf(ulong character, ulong selfId) => character != 0 && selfId == SelfIdBase + character;

        /// <summary>StatsHidden (S2C 36): <c>u64 mã nhân vật, u8 đang Ẩn Chỉ Số</c>.</summary>
        public static (ulong character, bool hidden) StatsHidden(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U64(), r.U8() != 0);
            r.End();
            return v;
        }

        public static byte[] StatsHidden(ulong character, bool hidden) => new PacketWriter().U64(character).U8(hidden ? 1 : 0).ToArray();

        public static byte[] Info(CharacterInfo c)
        {
            PacketWriter w = c.Character.Write(new PacketWriter()).U64(c.Exp).U64(c.ExpNext).U32(c.Hp).U32(c.MaxHp).U64(c.Xu)
                .U16(c.Map).U16(c.X).U16(c.Y).U32(c.Potential);
            foreach (int a in c.Allocated) w.U16(a);
            w.U32(c.SkillPoints);
            foreach (uint a in c.Attributes) w.U32(a);
            return w.U32(c.Attack).U32(c.Defense).U32(c.Accuracy).U32(c.Evasion).U32(c.Crit).U64(c.Kim)
                .U8(c.Aura).U8(c.HideHat ? 1 : 0).U32(c.Fame).U16(c.Title).U64((ulong)c.TitleUntil).U64(c.GoldBar).U64(c.GoldBarCap).ToArray();
        }

        /// <summary>Một món như Bag sau <c>u8 ô</c>: <c>u32 mã, str tên, u16 số lượng</c> + thuộc tính + đuôi đá + chỉ số món.</summary>
        internal static ItemRow ReadItem(PacketReader r, int slot)
        {
            var it = new ItemRow
            {
                Slot = slot, ItemId = r.U32(), Name = r.Str(), Quantity = r.U16(), Locked = r.U8() == 1, Plus = r.U8(), Element = r.U8(), Quality = (Quality)r.U8(),
            };
            return Tail(r, it);
        }

        /// <summary>Đuôi đá (giao thức 21, <see cref="ItemGemTail"/>) rồi chỉ số món.</summary>
        static ItemRow Tail(PacketReader r, ItemRow it)
        {
            ItemGemTail.Read(r, out it.Holes, out it.Stars, it.Gems);
            it.Stats = ItemStatLines.Read(r);
            return it;
        }

        static PacketWriter WriteTail(PacketWriter w, ItemRow it) => ItemStatLines.Write(ItemGemTail.Write(w, it.Holes, it.Stars, it.Gems), it.Stats);

        internal static PacketWriter WriteItem(PacketWriter w, ItemRow it) =>
            WriteTail(w.U32(it.ItemId).Str(it.Name).U16(it.Quantity).U8(it.Locked ? 1 : 0).U8(it.Plus).U8(it.Element).U8((int)it.Quality), it);

        /// <summary>
        /// Bag (S2C 9): <c>u8 sức chứa, u8 n</c>; mỗi ô <c>u8 ô, u32 mã, str tên, u16 số lượng</c> + thuộc tính
        /// (<c>u8 khoá, u8 cấp cường hoá, u8 hệ, u8 phẩm chất</c>) + đuôi đá (<see cref="ItemGemTail"/>, giao thức 21) + chỉ số món
        /// (<see cref="ItemStatLines"/>).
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
        public static List<(int slot, ItemRow? item)> BagSlots(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U8();
            var list = new List<(int, ItemRow?)>(n);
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

        /// <summary>Equipment (S2C 21): <c>u8 n</c>; mỗi món <c>u8 ô trang bị, u32 mã, str tên</c> + thuộc tính + đuôi đá + chỉ số món (số lượng luôn 1).</summary>
        public static List<ItemRow> Equipment(byte[] payload)
        {
            var r = new PacketReader(payload);
            List<ItemRow> list = ReadEquipment(r);
            r.End();
            return list;
        }

        /// <summary>Phần Equipment giữa gói (đuôi của PlayerInfo S2C 230).</summary>
        internal static List<ItemRow> ReadEquipment(PacketReader r)
        {
            int n = r.U8();
            var list = new List<ItemRow>(n);
            for (int i = 0; i < n; i++)
                list.Add(Tail(r, new ItemRow
                {
                    Slot = r.U8(), ItemId = r.U32(), Name = r.Str(), Locked = r.U8() == 1, Plus = r.U8(), Element = r.U8(), Quality = (Quality)r.U8(),
                }));
            return list;
        }

        public static byte[] Equipment(IReadOnlyList<ItemRow> items) => WriteEquipment(new PacketWriter(), items).ToArray();

        internal static PacketWriter WriteEquipment(PacketWriter w, IReadOnlyList<ItemRow> items)
        {
            w.U8(items.Count);
            foreach (ItemRow it in items)
                WriteTail(w.U8(it.Slot).U32(it.ItemId).Str(it.Name).U8(it.Locked ? 1 : 0).U8(it.Plus).U8(it.Element).U8((int)it.Quality), it);
            return w;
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

        /// <summary>Costume (S2C 35): bố cục ở <see cref="Opcodes.S2C.Costume"/>.</summary>
        public static CostumeState Costume(byte[] payload)
        {
            var r = new PacketReader(payload);
            var c = new CostumeState { Hidden = r.U8() == 1 };
            int n = r.U8();
            for (int i = 0; i < n; i++) c.Rows.Add(new CostumeRow(r.U8(), r.U8(), CostumeTerm.FromWire(r.U8(), r.U64())));
            r.End();
            return c;
        }

        public static byte[] Costume(CostumeState c)
        {
            PacketWriter w = new PacketWriter().U8(c.Hidden ? 1 : 0).U8(c.Rows.Count);
            foreach (CostumeRow row in c.Rows) w.U8(row.Place).U8(row.Slot).U8(row.Term.WireState).U64((ulong)row.Term.Value);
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

        /// <summary>OpenPanel (C2S 24): <c>u8 bảng</c>, số trong <c>Quest/Panels</c> (bước <c>open</c> của Nhiệm vụ tân thủ).</summary>
        public static byte[] OpenPanel(int panel) => new PacketWriter().U8((byte)panel).ToArray();

        public static byte[] Equip(int bagSlot) => new PacketWriter().U8(bagSlot).ToArray();
        public static byte[] Unequip(int equipSlot) => new PacketWriter().U8(equipSlot).ToArray();
        public static byte[] UseItem(int bagSlot) => new PacketWriter().U8(bagSlot).ToArray();
        /// <summary>UseMany (C2S 32): <c>u8 ô túi, u16 số món</c>.</summary>
        public static byte[] UseMany(int bagSlot, int count) => new PacketWriter().U8(bagSlot).U16(count).ToArray();
        public static byte[] DropItem(int bagSlot) => new PacketWriter().U8(bagSlot).ToArray();

        /// <summary>Titles (S2C 243): <c>u64 giờ máy chủ (ms), u16 đang đeo, u16 n</c>; mỗi dòng <c>u16 danh hiệu, u64 hạn (ms)</c>.</summary>
        public static TitleBook Titles(byte[] payload, long receivedMs = 0)
        {
            var r = new PacketReader(payload);
            var book = new TitleBook { ServerNowMs = (long)r.U64(), Worn = r.U16(), ReceivedMs = receivedMs };
            int n = r.U16();
            for (int i = 0; i < n; i++) book.Rows.Add(new TitleRow { Title = r.U16(), UntilMs = (long)r.U64() });
            r.End();
            return book;
        }

        public static byte[] Titles(TitleBook book)
        {
            PacketWriter w = new PacketWriter().U64((ulong)book.ServerNowMs).U16(book.Worn).U16(book.Rows.Count);
            foreach (TitleRow t in book.Rows) w.U16(t.Title).U64((ulong)t.UntilMs);
            return w.ToArray();
        }

        /// <summary>TitleWear (C2S 244): <c>u16 danh hiệu</c>, 0 = Tháo.</summary>
        public static byte[] TitleWear(int title) => new PacketWriter().U16(title).ToArray();

        /// <summary>EndEffect (C2S 30): <c>u8 loại</c>.</summary>
        public static byte[] EndEffect(int kind) => new PacketWriter().U8(kind).ToArray();
        /// <summary>HideHat (C2S 25): <c>u8 ẩn</c>.</summary>
        public static byte[] HideHat(bool hide) => new PacketWriter().U8(hide ? 1 : 0).ToArray();

        /// <summary>HideCostume (C2S 29): <c>u8 ẩn</c>.</summary>
        public static byte[] HideCostume(bool hide) => new PacketWriter().U8(hide ? 1 : 0).ToArray();

        /// <summary>HideStats (C2S 31): <c>u8 ẩn</c>.</summary>
        public static byte[] HideStats(bool hide) => new PacketWriter().U8(hide ? 1 : 0).ToArray();

        /// <summary>AddPoints (C2S 17): <c>u8 tiềm năng (0 Cường Lực, 1 Thân Pháp, 2 Nội Lực, 3 Thể Lực), u16 số điểm</c>.</summary>
        public static byte[] AddPoints(int stat, int amount) => new PacketWriter().U8(stat).U16(amount).ToArray();

        /// <summary>Repair (C2S 40): <c>u8 nơi (0 đang mặc, 1 túi), u8 ô</c>.</summary>
        public static byte[] Repair(int place, int slot) => new PacketWriter().U8(place).U8(slot).ToArray();

        /// <summary>ItemDetail (C2S 150): <c>u8 nơi, u8 ô</c>; server trả ItemDetail 150 rồi GearBonus 152.</summary>
        public static byte[] ItemDetail(int place, int slot) => new PacketWriter().U8(place).U8(slot).ToArray();

        /// <summary>
        /// GearBonus (S2C 152): <c>u8 nơi, u8 ô, u8 hệ, u16 % đúng hệ, u8 đúng hệ nhân vật, u8 số món của bậc thấp nhất, u16 %
        /// tấn công, u16 % HP, u8 số món cùng hệ, u8 bộ đang chạy, u8 n, n × {u8 số món, u16 % tấn công, u16 % HP, u8 số món cùng
        /// hệ}, u8 số món của bậc đang chạy</c>. Server cũ (trước khi có danh sách bậc) dừng sau "bộ đang chạy": dựng một bậc
        /// từ bậc thấp nhất.
        /// </summary>
        public static GearBonusRow GearBonus(byte[] payload)
        {
            var r = new PacketReader(payload);
            var b = new GearBonusRow { Place = r.U8(), Slot = r.U8(), Element = r.U8(), MatchPercent = r.U16(), MatchActive = r.U8() == 1 };
            int need = r.U8(), attack = r.U16(), hp = r.U16(), count = r.U8();
            bool active = r.U8() == 1;
            if (r.Done)
            {
                if (need > 0) b.Tiers.Add(new GearSetTier(need, attack, hp, count));
                b.ActiveNeed = active && need > 0 ? need : 0;
                return b;
            }
            ReadTiers(r, b);
            r.End();
            return b;
        }

        /// <summary>Một GearBonus đủ bậc giữa gói (đuôi của PlayerInfo S2C 230: thưởng đồ người được xem đang mặc).</summary>
        public static GearBonusRow ReadGearBonus(PacketReader r)
        {
            var b = new GearBonusRow { Place = r.U8(), Slot = r.U8(), Element = r.U8(), MatchPercent = r.U16(), MatchActive = r.U8() == 1 };
            r.U8();
            r.U16();
            r.U16();
            r.U8();
            r.U8();
            ReadTiers(r, b);
            return b;
        }

        static void ReadTiers(PacketReader r, GearBonusRow b)
        {
            int n = r.U8();
            for (int i = 0; i < n; i++) b.Tiers.Add(new GearSetTier(r.U8(), r.U16(), r.U16(), r.U8()));
            b.ActiveNeed = r.U8();
        }

        /// <summary>Ghi <paramref name="b"/> theo bố cục GearBonus (bậc thấp nhất là bậc đầu; test, giả server).</summary>
        public static PacketWriter WriteGearBonus(PacketWriter w, GearBonusRow b)
        {
            GearSetTier low = b.Tiers.Count > 0 ? b.Tiers[0] : default;
            w.U8(b.Place).U8(b.Slot).U8(b.Element).U16(b.MatchPercent).U8(b.MatchActive ? 1 : 0)
                .U8(low.Need).U16(low.Attack).U16(low.Hp).U8(low.Count).U8(b.ActiveNeed > 0 ? 1 : 0).U8(b.Tiers.Count);
            foreach (GearSetTier t in b.Tiers) w.U8(t.Need).U16(t.Attack).U16(t.Hp).U8(t.Count);
            return w.U8(b.ActiveNeed);
        }
    }
}
