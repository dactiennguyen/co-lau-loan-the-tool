using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Games.Core.Common;
using Games.Core.Items;
using Games.UI;
using Games.UI.Screens;

namespace Games.Dev
{
    public static class MockWorld
    {
        public static bool Enabled = true;
        public static int HeroPet = MockPlayersSpec.HeroPet;

        public const int Level = 55;

        static ItemCatalog Cat => ItemArt.Catalog;

        public static void Fill(HudState s, CharacterRecord c)
        {
            if (!Enabled || s == null) return;
            if (Filled.TryGetValue(s, out _))
            {
                if (c != null && !ReferenceEquals(c, _filledFor)) { Prepare(c); Dress(s, c); _filledFor = c; }
                return;
            }
            Filled.Add(s, new object());
            _filledFor = c;
            bool female = c != null && c.appearance != null && c.appearance.gender == 1;
            int element = c != null && c.element > 0 ? c.element : 1;
            Prepare(c);

            Character(s, element);
            Equipment(s, female, element);
            Bag(s, female, element);
            Quests(s);
            Mails(s, female, element);
            Market(s, element);
            Titles(s);
            Welfare(s);
            Ranking(s, c);
            Chat(s);
            Dress(s, c);
        }

        static CharacterRecord _filledFor;
        static readonly ConditionalWeakTable<HudState, object> Filled = new ConditionalWeakTable<HudState, object>();

        public static void Forget(HudState s) => Filled.Remove(s);

        static void Prepare(CharacterRecord c)
        {
            if (c == null) return;
            if (c.level < Level) c.level = Level;
            if (c.pet == 0) c.pet = HeroPet;
            if (c.clan == null) c.clan = new Games.Core.Common.ClanTag { id = 1, name = "SuQuanA", icon = 0, role = 1 };
        }

        static void Character(HudState s, int element)
        {
            s.Character.Id = 100012345;
            s.Character.Hp = 1240; s.Character.MaxHp = 1240; s.Character.ExpPercent = 37.4f;
            s.Character.GoldBar = 8650; s.Character.GoldBarCap = 10000;
            s.Money.Xu = 2475430; s.Money.Kim = 120;
            s.Character.Potential = 4; s.Character.SkillPoints = 2;
            s.Character.Attributes = element == 1 ? new[] { 160, 10, 20, 26 } : element == 2 ? new[] { 10, 20, 160, 26 } : new[] { 10, 160, 20, 26 };
            s.Items.BagOpen = 42;
            s.Zone.Current = 3;
            s.Zone.Population = new[] { 12, 20, 7, 5, 3, 0, 1, 0, 0, 2 };
            s.Mail.Dot = true; s.Welfare.Dots = Games.Core.Welfare.WelfareMessages.DotCheckIn;
            s.Character.Stats.Clear();
            foreach ((string, string) kv in new[] { ("Cường Lực", "185"), ("Thân Pháp", "64"), ("Tấn Công", "312"), ("Chính Xác", "640"), ("Sinh Lực", "1240"),
                         ("Nội Lực", "40"), ("Thể Lực", "88"), ("P.Thủ", "196"), ("Né Tránh", "455"), ("Chí Mạng", "12%") })
                s.Character.Stats.Add(new KeyValuePair<string, string>(kv.Item1, kv.Item2));
        }

        static ItemStack Gear(int id, int element, int plus, int quality, int durability = 60) =>
            new ItemStack { ItemId = id, Element = element, Plus = plus, Quality = (Quality)quality, Durability = durability, Locked = true, Uid = "mock-" + id };

        static ItemStack Thing(int id, int quantity, bool locked = true) => new ItemStack { ItemId = id, Quantity = quantity, Locked = locked };

        static void Equipment(HudState s, bool female, int element)
        {
            Array.Clear(s.Items.Equipped, 0, s.Items.Equipped.Length);
            s.Items.Equipped[0] = Gear(female ? 130 : 78, element, 6, 2).Stat(6, 38).Stat(9, 210);
            s.Items.Equipped[1] = Gear(female ? 229 : 178, element, 6, 2).Stat(6, 52).Stat(3, 18);
            s.Items.Equipped[4] = Gear(286, element, 6, 3).Stat(5, 96).Stat(8, 4);
            s.Items.Equipped[5] = Gear(366, element, 6, 1, 55).Stat(5, 41).Stat(2, 12);
            s.Items.Equipped[8] = Gear(female ? 689 : 683, element, 4, 1).Stat(7, 60).Stat(16, 45);
            s.Items.Equipped[9] = Gear(711, element, 6, 2).Stat(9, 150).Stat(4, 10);
            s.Items.Equipped[6] = Gear(396, 0, 3, 3, -1).Stat(14, 5).Stat(15, 5);
            s.Items.Equipped[7] = new ItemStack { ItemId = 424, Durability = -1 }.Stat(1, 19);
        }

        static void Bag(HudState s, bool female, int element)
        {
            int other = element == 1 ? 2 : 1;
            var items = new List<ItemStack>
            {
                Thing(0, 25), Thing(1, 54), Thing(2, 293), Thing(7, 3, false), Thing(415, 999), Thing(416, 640), Thing(417, 120),
                Thing(419, 7), Thing(3, 269), Thing(8, 30), Thing(36, 2), Thing(11, 1),
                Gear(female ? 114 : 63, element, 1, 1).Stat(6, 30).Stat(9, 160),
                Gear(female ? 226 : 175, other, 2, 2).Stat(6, 47).Stat(1, 15),
                Gear(277, element, 8, 2).Stat(5, 88).Stat(3, 14),
                Gear(283, other, 9, 1).Stat(5, 70).Stat(8, 3),
                Gear(282, element, 13, 3).Stat(5, 140).Stat(8, 6),
                Gear(female ? 127 : 75, element, 0, 1, 0).Stat(6, 32).Stat(9, 170),
                Gear(363, element, 4, 2).Stat(5, 45).Stat(4, 11),
                Gear(female ? 688 : 684, other, 15, 1).Stat(7, 55).Stat(16, 40),
                Gear(393, 0, 5, 2, -1).Stat(14, 3).Stat(15, 3),
                new ItemStack { ItemId = 423, Durability = -1 }.Stat(1, 10),
                Thing(593, 999), Thing(599, 999), Thing(605, 704), Thing(611, 502), Thing(18, 12), Thing(19, 9), Thing(20, 4),
                Thing(39, 1), Thing(432, 2), Thing(730, 2), Thing(720, 1), Thing(716, 120, false), Thing(17, 3), Thing(642, 1),
                Thing(744, 1), Thing(745, 1), Thing(746, 1), Thing(747, 1),
                Thing(825, 1), Thing(826, 1), Thing(827, 1), Thing(828, 1),
                Thing(837, 1), Thing(838, 1), Thing(839, 1), Thing(840, 1),
            };
            s.Items.Bag.Clear();
            s.Items.Bag.AddRange(items);
            s.Items.Choosers.Clear();
            foreach ((int box, _, _) in ChooserBoxes) s.Items.Choosers[box] = new[] { 4, 1, 0, 8, 5, 9 };
            s.Items.Pickers.Clear();
            foreach ((int box, int[] gifts) in PickerBoxes)
                s.Items.Pickers[box] = gifts.Select(i => new ItemState.PickGift { Item = i, Min = 1, Max = 1 }).ToArray();
            s.Items.OpenFees.Clear();
            foreach ((int id, int fee) f in new[] { (3, 500), (4, 2000), (5, 5000), (6, 15000), (12, 35000) })
                s.Items.OpenFees[f.id] = new ItemState.OpenFee { Fee = f.fee, Currency = Games.Core.Items.ItemActionSpec.OpenFee.CurrencyXu };
        }

        public static void ActionRow(HudState s, int element)
        {
            if (s == null) return;
            var row = new List<ItemStack>
            {
                Gear(375, 0, 0, 1, 0),
                Gear(306, element, 2, 1, 21),
                new ItemStack { ItemId = 427, Durability = -1 },
                Thing(412, 25),
                Thing(3, 12345),
                Thing(0, 25),
                new ItemStack { ItemId = 147, Element = element, Quality = Quality.Rare, Durability = 60, Locked = false, Uid = "mock-unlocked-147" }.Stat(6, 7).Stat(3, 5),
            };
            s.Items.Bag.RemoveRange(0, Math.Min(row.Count, s.Items.Bag.Count));
            s.Items.Bag.InsertRange(0, row);
        }

        public static void QualityRow(HudState s, int element)
        {
            if (s == null) return;
            var row = new List<ItemStack>();
            foreach (int plus in new[] { 0, 6 })
                for (int quality = -1; quality <= 3; quality++)
                    row.Add(Gear(286, element, plus, quality).Stat(5, 96).Stat(8, 4));
            s.Items.Bag.RemoveRange(0, Math.Min(row.Count, s.Items.Bag.Count));
            s.Items.Bag.InsertRange(0, row);
        }

        public static void SetRow(HudState s, int element)
        {
            if (s == null) return;
            foreach (int kind in new[] { 0, 1, 4, 5, 8, 9 })
                if (s.Items.Equipped[kind] is ItemStack w)
                {
                    w.SetInfo = true;
                    w.SetAttack = w.SetHp = 8;
                    w.Set2Attack = w.Set2Hp = 10;
                }
            if (s.Items.Equipped[9] is ItemStack other) other.Element = element == 1 ? 2 : 1;
            ItemStack ring = Gear(366, element, 6, 2).Stat(5, 41).Stat(2, 12);
            ring.SetInfo = true;
            ring.MatchPercent = 5;
            ring.SetAttack = ring.SetHp = 8;
            ring.Set2Attack = ring.Set2Hp = 10;
            if (s.Items.Bag.Count == 0) s.Items.Bag.Add(ring);
            else s.Items.Bag[0] = ring;
        }

        public static void Dress(HudState s, CharacterRecord c)
        {
            if (c == null || s == null) return;
            int Sheet(int kind) => s.Items.Equipped[kind] is ItemStack it && Cat.Get(it.ItemId) is ItemDef d && d.graphic > 0 ? d.graphic : 0;
            c.hat = Sheet(0);
            c.clothing = Sheet(1);
            c.weapon = Sheet(4);
            c.weaponLevel = s.Items.Equipped[4]?.Plus ?? 0;
            c.weaponElement = s.Items.Equipped[4]?.Element ?? 0;
            WornLook.ApplyWing(s.Items.Equipped, Cat, c);
            WornLook.ApplyCostume(s.Items.Equipped, Cat, c);
            int worn = WornLook.Pet(s.Items.Equipped, Cat);
            c.pet = HeroPet == 0 ? 0 : worn != 0 ? worn : HeroPet;
        }

        static int FreeSlot(HudState s)
        {
            for (int i = 0; i < s.Items.Bag.Count && i < s.Items.BagOpen; i++)
                if (s.Items.Bag[i] == null) return i;
            return s.Items.Bag.Count < s.Items.BagOpen ? s.Items.Bag.Count : -1;
        }

        static void Put(HudState s, int slot, ItemStack it)
        {
            while (s.Items.Bag.Count <= slot) s.Items.Bag.Add(null);
            s.Items.Bag[slot] = it;
        }

        public static bool AddToBag(HudState s, ItemStack it)
        {
            ItemDef d = Cat.Get(it.ItemId);
            int stack = d?.stack ?? 1;
            if (stack > 1)
                foreach (ItemStack b in s.Items.Bag)
                    if (b != null && b.ItemId == it.ItemId && b.Quantity + it.Quantity <= stack)
                    {
                        b.Quantity += it.Quantity;
                        return true;
                    }
            int free = FreeSlot(s);
            if (free < 0) return false;
            Put(s, free, it.Clone());
            return true;
        }

        public static string Equip(HudState s, CharacterRecord c, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            ItemDef d = it != null ? Cat.Get(it.ItemId) : null;
            if (d == null || !d.IsEquipment) return "Không mặc được món này";
            int level = c != null ? c.level : 1;
            if (d.level > level) return $"Cần đạt cấp {d.level}";
            if (d.gender <= 1 && c != null && (c.appearance.gender == 1 ? 1 : 0) != d.gender) return "Không hợp giới tính";
            int kind = ItemCatalog.EquipKind(d.type);
            ItemStack old = s.Items.Equipped[kind];
            s.Items.Equipped[kind] = it;
            s.Items.Bag[slot] = old;
            Dress(s, c);
            return "Đã trang bị " + d.name;
        }

        public static string Unequip(HudState s, CharacterRecord c, int kind)
        {
            ItemStack it = s.Items.Equipped[kind];
            if (it == null) return "";
            int free = FreeSlot(s);
            if (free < 0) return "Hành trang đã đầy";
            Put(s, free, it);
            s.Items.Equipped[kind] = null;
            Dress(s, c);
            return "Đã cởi " + Cat.Name(it.ItemId);
        }

        public static string Use(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            if (it == null) return "";
            ItemDef d = Cat.Get(it.ItemId);
            if (d != null && d.type == Games.Core.Items.ItemActionSpec.TitleType)
            {
                int kind = ItemCatalog.EquipKind(d.type);
                s.Items.Bag[slot] = s.Items.Equipped[kind];
                s.Items.Equipped[kind] = it;
                return "Đã dùng " + d.name;
            }
            if (MockGemItems.SmithOnly(it.ItemId)) return "Mang tới Pháp sư để dùng";
            string msg = "Đã dùng " + (d?.name ?? "vật phẩm");
            if (it.ItemId == 0) { s.Character.Hp = Math.Min(s.Character.MaxHp, s.Character.Hp + s.Character.MaxHp * 3 / 10); msg = "Hồi 30% sinh lực"; }
            if (--it.Quantity <= 0) s.Items.Bag[slot] = null;
            return msg;
        }

        /// <summary>Offline: trừ <paramref name="count"/> món của chồng (tối đa cả chồng), báo như server "Đã dùng N Tên món".</summary>
        public static string UseMany(HudState s, int slot, int count)
        {
            ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            if (it == null) return "";
            int n = Math.Max(1, Math.Min(count, it.Quantity));
            it.Quantity -= n;
            if (it.Quantity <= 0) s.Items.Bag[slot] = null;
            return "Đã dùng " + n + " " + Cat.Name(it.ItemId);
        }

        public static string Drop(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            if (it == null) return "";
            s.Items.Bag[slot] = null;
            return "Đã vứt bỏ " + Cat.Name(it.ItemId);
        }

        public static string Repair(HudState s, int kind)
        {
            ItemStack it = kind >= 0 && kind < s.Items.Equipped.Length ? s.Items.Equipped[kind] : null;
            return it == null ? "" : RepairStack(s, it);
        }

        public static string RepairBag(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            return it == null ? "" : RepairStack(s, it);
        }

        static string RepairStack(HudState s, ItemStack it)
        {
            ItemDef d = Cat.Get(it.ItemId);
            if (d == null || !ItemSlotRules.CanRepair(it.Durability, d.durability, d.hammers)) return ItemSlotRules.RepairLine(d?.hammers ?? -1);
            int have = 0;
            foreach (ItemStack b in s.Items.Bag)
                if (b != null && b.ItemId == RepairHammer) have += b.Quantity;
            if (have < d.hammers) return ItemSlotRules.RepairLine(d.hammers);
            int left = d.hammers;
            for (int i = 0; i < s.Items.Bag.Count && left > 0; i++)
                if (s.Items.Bag[i] is ItemStack b && b.ItemId == RepairHammer)
                {
                    int take = Math.Min(left, b.Quantity);
                    b.Quantity -= take;
                    left -= take;
                    if (b.Quantity <= 0) s.Items.Bag[i] = null;
                }
            it.Durability = d.durability;
            return "Đã sửa " + d.name;
        }

        /// <summary>Mở lần lượt <paramref name="count"/> món cùng mã (hết ô <paramref name="slot"/> thì lấy ô khác), như server.</summary>
        public static string Open(HudState s, int slot, int count)
        {
            ItemStack first = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            if (first == null || count <= 1) return Open(s, slot);
            int id = first.ItemId, opened = 0;
            for (; opened < count; opened++)
            {
                int at = s.Items.Bag[slot] != null ? slot : s.Items.Bag.FindIndex(b => b != null && b.ItemId == id);
                if (at < 0) break;
                Open(s, at);
            }
            return "Nhận: " + opened + " × " + Cat.Name(RepairHammer);
        }

        public static string Open(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            ItemDef d = it != null ? Cat.Get(it.ItemId) : null;
            if (d == null) return "";
            if (s.Items.OpenFees.TryGetValue(it.ItemId, out ItemState.OpenFee f))
            {
                if (f.Currency == Games.Core.Items.ItemActionSpec.OpenFee.CurrencyXu) s.Money.Xu -= f.Fee;
            }
            if (--it.Quantity <= 0) s.Items.Bag[slot] = null;
            AddToBag(s, new ItemStack { ItemId = RepairHammer, Quantity = 1 });
            return "Bạn vừa nhận được 1 " + Cat.Name(RepairHammer);
        }

        const int RepairHammer = 2;

        /// <summary>Hộp chọn loại đồ: mã, cấp trang bị, cường hoá (game-server/docs/rules/open.md#hộp-chọn-loại-đồ).</summary>
        static readonly (int box, int level, int plus)[] ChooserBoxes = { (837, 101, 14), (838, 101, 16), (839, 151, 18), (840, 151, 20) };

        /// <summary>Nhận món đầu bảng vật phẩm đúng cấp, giới tính của ô trang bị <paramref name="kind"/> (bản giả không bốc).</summary>
        public static string Choose(HudState s, int slot, int box, int kind)
        {
            (_, int level, int plus) = Array.Find(ChooserBoxes, b => b.box == box);
            int gender = s.Items.Equipped[1] is ItemStack worn && Cat.Get(worn.ItemId)?.gender == 1 ? 1 : 0;
            ItemDef d = Cat.All.First(i => i.level == level && ItemCatalog.EquipKind(i.type) == kind && (i.gender == gender || i.gender == ItemSpec.AnyGender));
            if (--s.Items.Bag[slot].Quantity <= 0) s.Items.Bag[slot] = null;
            AddToBag(s, Gear(d.id, s.Items.Equipped[4]?.Element ?? 1, plus, (int)Quality.Rare));
            return "Bạn vừa nhận được 1 " + d.name;
        }

        /// <summary>Hộp chọn món và các món chọn được, như bảng mặc định của server (game-server/docs/rules/open.md#hộp-chọn-món).</summary>
        static readonly (int box, int[] items)[] PickerBoxes =
        {
            (915, new[] { 423, 424, 425 }),
            (916, new[] { 627, 630, 733, 798, 833, 834, 835, 836 }),
            (917, new[] { 393, 396 }),
            (918, new[] { 734, 735, 736, 841, 842 }),
        };

        /// <summary>Nhận đúng món đã chọn, mất hộp.</summary>
        public static string Pick(HudState s, int slot, int box, int item)
        {
            if (--s.Items.Bag[slot].Quantity <= 0) s.Items.Bag[slot] = null;
            AddToBag(s, new ItemStack { ItemId = item, Quantity = 1, Locked = true });
            return "Bạn vừa nhận được 1 " + Cat.Name(item);
        }

        public static void Sort(HudState s) => s.Items.Bag.RemoveAll(b => b == null);

        static void Quests(HudState s)
        {
            s.Quest.Id = 7;
            s.Quest.Name = "Quét Sạch Sơn Trại";
            s.Quest.Description = "Nguồn gốc của mọi rắc rối đã được xác định. Hãy cùng quân lính tiến công sơn trại và tiêu diệt những kẻ đứng sau các cuộc tập kích.";
            s.Quest.Steps = new List<QuestState.QuestStep>
            {
                new QuestState.QuestStep { Text = "Đạt cấp độ 9" },
                new QuestState.QuestStep { Text = "Bàn bạc với Thành Chủ Nguyễn Khang" },
                new QuestState.QuestStep { Text = "Đánh bại Chỉ Huy Sơn Tặc", Required = 4 },
                new QuestState.QuestStep { Text = "Gây 500 sát thương lên Thủ Lĩnh Sơn Tặc", Required = 500 },
                new QuestState.QuestStep { Text = "Báo cáo với Thành Chủ Nguyễn Khang" },
            };
            s.Quest.StepIndex = 2;
            s.Quest.Progress = 1;
            s.Quest.Title = s.Quest.Name;
            s.Quest.Goal = "Đánh bại Chỉ Huy Sơn Tặc (1/4)";
            s.Quest.SideTitle = "Nhiệm vụ hằng ngày";
            s.Quest.SideGoal = "Sử dụng 3 vật phẩm trong trận đấu (1/3)";
        }

        static MailState.Mail Mail(HudState s, string title, string sender, string time, string body, bool read, bool claimed, params ItemStack[] items)
        {
            var m = new MailState.Mail { Title = title, Sender = sender, Time = time, Read = read, Claimed = claimed, Gift = items.Length > 0 };
            s.Mail.Inbox.Add(m);
            var extra = new MailState.MailExtra { Body = body };
            extra.Items.AddRange(items);
            s.Mail.Extras[m] = extra;
            return m;
        }

        static void Mails(HudState s, bool female, int element)
        {
            s.Mail.Inbox.Clear();
            s.Mail.Extras.Clear();
            Mail(s, "Quà tham gia Bạch Hổ", "Hệ Thống", "1 giờ trước",
                "Cảm ơn bạn đã tham gia đánh Bạch Hổ. Phần quà tham gia gửi kèm thư này.", false, false,
                Thing(40, 30000), Thing(419, 2), Thing(7, 1));
            Mail(s, "Thưởng mốc cấp 50", "Hệ Thống", "Hôm qua",
                "Chúc mừng bạn đạt cấp 50! Nhận quà mốc cấp trong thư.", false, false,
                Gear(female ? 119 : 68, element, 0, 1).Stat(6, 20).Stat(9, 90), Thing(0, 20), Thing(1, 20));
            Mail(s, "Tranh hùng 12 châu", "Hệ Thống", "2 ngày trước",
                "Sứ quân của bạn giữ châu Hồng Giang. Thưởng thành viên:", true, true, Thing(658, 1), Thing(40, 50000));
            Mail(s, "Thư của NguoiChoiA", "NguoiChoiA", "3 ngày trước", "Gửi bạn ít đá để nâng đồ nhé!", true, false, Thing(417, 5));
            Mail(s, "Quà sự kiện mẫu", "Hệ Thống", "4 ngày trước", "Thư mẫu có 8 món quà, đã nhận.", true, true,
                Thing(0, 5), Thing(1, 5), Thing(2, 5), Thing(415, 10), Thing(416, 10), Thing(417, 10), Thing(419, 3), Thing(7, 1));
            Mail(s, "Bảo trì máy chủ", "Hệ Thống", "5 ngày trước",
                "Máy chủ bảo trì từ 9:00 đến 10:00 sáng nay. Mong bạn thông cảm.", true, false);
            s.Mail.Sent.Clear();
            s.Mail.Sent.Add(new MailState.SentMail { To = "NguoiChoiA", Title = "Gửi đá", Body = "Tặng bạn ít đá.", Time = "2 giờ trước", Received = true,
                Items = { Thing(415, 10, false) } });
            s.Mail.Sent.Add(new MailState.SentMail { To = "NguoiChoiB", Title = "Trả bình máu", Time = "Hôm qua", Items = { Thing(0, 5, false) } });
        }

        public static string EnterRegion(HudState s, int region) =>
            WorldMapRules.InRange(region) ? "Vào thành " + Games.UI.Specs.HudWorldMapSpec.Regions[region].Name : null;

        public static string ClaimMail(HudState s, MailState.Mail m)
        {
            if (m == null || !s.Mail.Extras.TryGetValue(m, out MailState.MailExtra extra) || extra.Items.Count == 0) return "Thư không có vật phẩm";
            if (m.Claimed) return "Đã nhận quà của thư này";
            int free = 0;
            for (int i = 0; i < s.Items.BagOpen; i++) if (i >= s.Items.Bag.Count || s.Items.Bag[i] == null) free++;
            if (free < extra.Items.Count) return "Hành trang không đủ chỗ";
            foreach (ItemStack it in extra.Items)
            {
                if (it.ItemId == Games.Core.Items.ItemSpec.Xu) s.Money.Xu += it.Quantity;
                else if (it.ItemId == Games.Core.Items.ItemSpec.Kim) s.Money.Kim += it.Quantity;
                else AddToBag(s, it);
            }
            m.Claimed = true;
            m.Read = true;
            return "Đã nhận quà";
        }

        static MarketState.MarketItem Sale(int id, string seller, int price, int quantity, int quality, string left, int plus = 0,
            int currency = Games.Core.Market.MarketCurrency.Xu)
        {
            ItemDef d = Cat.Get(id);
            return new MarketState.MarketItem
            {
                ItemId = id,
                Icon = d?.icon ?? -1,
                Name = d?.name ?? "",
                Seller = seller,
                Price = price,
                Currency = currency,
                Quantity = quantity,
                Quality = (Quality)quality,
                Plus = plus,
                Uuid = plus > 0 ? "mock-sale-" + id + "-" + seller : "",
                TimeLeft = left,
                // Như gói MarketPage của server: trang bị mang độ bền và các dòng chỉ số (bảng it0: 5 tấn công, 6 phòng thủ, 8 chí mạng, 9 sinh lực).
                Durability = d != null && d.durability > 0 ? d.durability : -1,
                MaxDurability = d != null && d.durability > 0 ? d.durability : 0,
                Stats = d != null && d.IsEquipment
                    ? new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(5, 62 + 8 * plus), new KeyValuePair<int, int>(9, 58), new KeyValuePair<int, int>(8, 4) }
                    : new List<KeyValuePair<int, int>>(),
            };
        }

        static void Market(HudState s, int element)
        {
            s.Market.Categories.Clear();
            foreach ((string, int) c in new[] { ("Vũ Khí", 169), ("Nón Nam", 102), ("Nón Nữ", 9), ("Giáp Nam", 50), ("Giáp Nữ", 9), ("Nhẫn", 77),
                         ("Vật Phẩm Khác", 139), ("Đá Quý", 16), ("Vật Dụng", 23) })
                s.Market.Categories.Add(new MarketState.MarketCategory { Id = s.Market.Categories.Count, Name = c.Item1, Count = c.Item2 });
            s.Market.CategoryIndex = 0; s.Market.Page = 1; s.Market.Pages = 3;
            s.Market.Items.Clear();
            s.Market.OfflineAll = null;
            s.Market.Query = s.Market.Draft = ""; s.Market.Sort = 0; s.Market.CurrencyFilter = Games.Core.Market.MarketCurrency.Any;
            s.Market.Items.Add(Sale(286, "Thiên Hạ Đệ Nhất Kiếm", 1800000, 1, 3, "23 giờ 10 phút", 13));
            s.Market.Items.Add(Sale(277, "Mộc Lan", 650000, 1, 2, "20 giờ 2 phút", 7));
            // Tin bán bằng Kim (khác game gốc, chủ game chọn 13/12): giá hiện với đồng Kim; một tin ở hàng thứ hai cho ảnh mock-market.
            s.Market.Items.Add(Sale(288, "Hắc Long", 350, 1, 3, "15 giờ 20 phút", 10, Games.Core.Market.MarketCurrency.Kim));
            s.Market.Items.Add(Sale(283, "testchar", 240000, 1, 1, "18 giờ 45 phút"));
            s.Market.Items.Add(Sale(278, "Bạch Vân", 300000, 1, 1, "9 giờ 30 phút"));
            s.Market.Items.Add(Sale(282, "Lam Vũ", 4500000, 1, 3, "5 giờ 41 phút", 16));
            s.Market.Items.Add(Sale(419, "NguoiChoiF", 250000, 99, 0, "1 giờ 3 phút"));
            s.Market.Items.Add(Sale(415, "NguoiChoiH", 40, 50, 0, "7 giờ 12 phút", 0, Games.Core.Market.MarketCurrency.Kim));
            s.Market.Selling.Clear();
            s.Market.Selling.Add(Sale(283, "Bạn", 220000, 1, 1, "22 giờ 58 phút", 3));
            s.Market.Selling.Add(Sale(415, "Bạn", 900, 200, 0, "12 giờ 4 phút"));
            s.Market.Selling.Add(Sale(277, "Bạn", 120, 1, 2, "21 giờ 30 phút", 5, Games.Core.Market.MarketCurrency.Kim));
            s.Market.ListFee = MockListFee;
            s.Market.ListHours = MockListHours;
            s.Market.MinPrice = 1000; s.Market.MaxPrice = 100_000_000; s.Market.FeePercent = 5;
            s.Market.KimEnabled = true; s.Market.KimMinPrice = 1; s.Market.KimMaxPrice = 100_000; s.Market.KimFeePercent = 5;
            s.Market.SellCurrency = Games.Core.Market.MarketCurrency.Xu;
        }

        const long MockListFee = 5000;
        const int MockListHours = 24;

        public static string AddPoints(HudState s, int stat, int amount)
        {
            if (stat < 0 || stat >= s.Character.Attributes.Length || amount < 1) return "";
            if (s.Character.Potential < amount) return Games.Core.Auth.AttributeSpec.NoPoints;
            s.Character.Potential -= amount;
            s.Character.Attributes[stat] += amount;
            return "";
        }

        public static string Sell(HudState s, int slot, int quantity, long price, int currency = Games.Core.Market.MarketCurrency.Xu)
        {
            ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            if (it == null || quantity < 1 || quantity > it.Quantity || price < 1 || !Games.Core.Market.MarketCurrency.Valid(currency)) return "";
            if (currency == Games.Core.Market.MarketCurrency.Kim && !s.Market.KimEnabled) return Games.Core.Mail.MailMarketText.KimOff;
            ItemDef d = Cat.Get(it.ItemId);
            MarketState.MarketItem sale = Sale(it.ItemId, "Bạn", (int)Math.Min(price, int.MaxValue), quantity, (int)it.Quality, MockListHours + " giờ", it.Plus, currency);
            s.Market.Selling.Add(sale);
            it.Quantity -= quantity;
            if (it.Quantity <= 0) s.Items.Bag[slot] = null;
            return "Đã rao bán " + (d?.name ?? "vật phẩm");
        }

        static void Titles(HudState s)
        {
            s.Titles.Entries.Clear();
            void T(int id, int group, bool owned, long expires, string source)
            {
                ItemDef d = Cat.Get(id);
                s.Titles.Entries.Add(new TitleState.TitleEntry
                {
                    ItemId = id,
                    Name = d?.name ?? "",
                    Icon = d?.icon ?? -1,
                    Group = group,
                    Owned = owned,
                    ExpiresMs = expires,
                    Source = source
                });
            }
            T(427, 0, true, 0, "Tạo nhân vật mới.");
            T(428, 0, false, 0, "Sự kiện của fanpage.");
            T(430, 0, true, 0, "Sự kiện của game.");
            T(631, 0, false, 0, "Đạt VIP 1.");
            T(646, 1, false, 0, "Chủ soái sứ quân giữ châu Hồng Giang.");
            T(658, 1, true, 3L * 86400000 + 5 * 3600000, "Thành viên sứ quân giữ châu Hồng Giang.");
            T(649, 1, false, 0, "Chủ soái sứ quân giữ châu Bạch Nham.");
            T(723, 2, false, 0, "Hạng 1 Đấu trường trong tuần.");
            T(726, 2, true, 12L * 86400000, "Cửa hàng Lôi Đài.");
            T(641, 3, false, 0, "Phần thưởng cấp 30 của Bảo Điển mùa 2.");
            s.Titles.Worn = 658;
        }

        static WelfareState.Reward R(int id, int qty, bool locked = true)
        {
            ItemDef d = Cat.Get(id);
            return new WelfareState.Reward { ItemId = id, Icon = d?.icon ?? -1, Name = d?.name ?? "", Quantity = qty, Locked = locked };
        }

        static WelfareState.Milestone M(long id, int need, int state, params WelfareState.Reward[] rewards)
        {
            var m = new WelfareState.Milestone { Id = id, Need = need, State = state };
            m.Rewards.AddRange(rewards);
            return m;
        }

        static void Welfare(HudState s)
        {
            s.Welfare.CheckinDay = 30; s.Welfare.CheckedIn = false; s.Welfare.LuckyFlips = 2;
            s.Welfare.LevelUpMilestones.Clear();
            s.Welfare.LevelUpMilestones.Add(M(303, 10, 2, R(40, 25000)));
            s.Welfare.LevelUpMilestones.Add(M(304, 21, 2, R(7, 1)));
            s.Welfare.LevelUpMilestones.Add(M(305, 30, 2, R(0, 10), R(1, 10)));
            s.Welfare.LevelUpMilestones.Add(M(306, 40, 2, R(7, 1)));
            s.Welfare.LevelUpMilestones.Add(M(307, 51, 1, R(617, 1)));
            s.Welfare.LevelUpMilestones.Add(M(308, 75, 0, R(419, 3)));
            s.Welfare.LevelUpMilestones.Add(M(309, 101, 0, R(36, 1)));
            s.Welfare.OnlineMinutes = 95;
            s.Welfare.OnlineMilestones.Clear();
            s.Welfare.OnlineMilestones.Add(M(47, 30, 2, R(40, 5000, false)));
            s.Welfare.OnlineMilestones.Add(M(48, 60, 1, R(415, 1)));
            s.Welfare.OnlineMilestones.Add(M(49, 120, 0, R(40, 10000, false)));
            s.Welfare.OnlineMilestones.Add(M(50, 180, 0, R(416, 1)));
            s.Welfare.FirstChargeMilestones.Clear();
            s.Welfare.FirstChargeMilestones.Add(M(1, 1, 0, R(419, 2), R(36, 1), R(7, 2)));
            s.Welfare.GiftCodes.Clear();
            s.Welfare.GiftCodes.Add(new WelfareState.GiftCode { Code = "MAQUAMAU1", Note = "Quà mẫu", Used = true });
            s.Welfare.GiftCodes.Add(new WelfareState.GiftCode { Code = "MAQUAMAU2", Note = "Quà mẫu" });
        }

        static void Ranking(HudState s, CharacterRecord c)
        {
            s.Ranking.Lists.Clear();
            var top = new RankingState.RankList { MyRank = 27, MyValue = c?.level ?? Level, MyReachedAt = 1795440780000 };
            for (int i = 0; i < 30; i++)
                top.Rows.Add(new RankingState.RankRow
                {
                    Rank = i + 1,
                    Id = 1000 + i,
                    Name = "NguoiChoi" + (char)('A' + i % 26) + (i >= 26 ? "2" : ""),
                    Value = 150 - i / 3,
                    ReachedAt = 1795440780000 - 3600000L * i
                });
            s.Ranking.Lists.Add(top);
            var clans = new RankingState.RankList();
            foreach ((string, int) cl in new[] { ("SuQuanA", 11), ("SuQuanB", 9), ("SuQuanC", 8), ("SuQuanD", 5) })
                clans.Rows.Add(new RankingState.RankRow { Rank = clans.Rows.Count + 1, Name = cl.Item1, Value = cl.Item2 });
            s.Ranking.Lists.Add(clans);
            // Tab 12 châu như server gửi (game-server handlers/clan.rs siege_ranking): mỗi châu có chủ một dòng "Châu: Sứ quân", giá trị
            // là cấp map, mốc là lúc chiếm; châu chưa có chủ không có dòng.
            var chau = new RankingState.RankList { MyRank = 2, MyValue = 70, MyReachedAt = 1795440780000 };
            foreach ((string n, string clan, int level, long id) in new[] { ("Bạch Nham", "SuQuanB", 50, 1002L), ("Tiên Cốc", "SuQuanA", 70, 1001L),
                         ("Cổ Phong", "SuQuanC", 130, 1003L) })
                chau.Rows.Add(new RankingState.RankRow
                {
                    Rank = chau.Rows.Count + 1, Id = id, Name = n + ": " + clan, Value = level, ReachedAt = 1795440780000 - 86_400_000L * chau.Rows.Count,
                });
            s.Ranking.Lists.Add(chau);
            s.Ranking.TabIndex = 0;
        }

        static void Chat(HudState s)
        {
            s.Chat.Lines.Clear();
            s.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatWorld, Name = "NguoiChoiA", Text = "ai đi Bạch Hổ không" });
            s.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatSystem, Text = "Bạch Hổ sẽ xuất hiện lúc 21:00" });
            s.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatNear, Name = "NguoiChoiB", Text = "chào cả nhà" });
            s.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatClan, Name = "NguoiChoiC", Text = "tối nay tranh châu nhé" });
        }
    }
}
