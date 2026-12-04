using System;
using System.Collections.Generic;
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
            s.Id = 100012345;
            s.Hp = 1240; s.MaxHp = 1240; s.ExpPercent = 37.4f;
            s.Stamina = 8650; s.MaxStamina = 10000;
            s.Xu = 125430; s.XuLock = 2350000; s.Luong = 120;
            s.Potential = 4; s.SkillPoints = 2;
            s.Attributes = element == 1 ? new[] { 160, 10, 20, 26 } : element == 2 ? new[] { 10, 20, 160, 26 } : new[] { 10, 160, 20, 26 };
            s.BagOpen = 42;
            s.Zone = 3;
            s.ZonePopulation = new[] { 12, 20, 7, 5, 3, 0, 1, 0, 0, 2 };
            s.MailDot = true; s.WelfareDot = true;
            s.Stats.Clear();
            foreach ((string, string) kv in new[] { ("Cường Lực", "185"), ("Thân Pháp", "64"), ("Tấn Công", "312"), ("Chính Xác", "640"), ("Sinh Lực", "1240"),
                         ("Nội Lực", "40"), ("Thể Lực", "88"), ("P.Thủ", "196"), ("Né Tránh", "455"), ("Chí Mạng", "12%") })
                s.Stats.Add(new KeyValuePair<string, string>(kv.Item1, kv.Item2));
        }

        static ItemStack Gear(int id, int element, int plus, int quality, int durability = 60) =>
            new ItemStack { ItemId = id, Element = element, Plus = plus, Quality = (Quality)quality, Durability = durability, Locked = true, Uid = "mock-" + id };

        static ItemStack Thing(int id, int quantity, bool locked = true) => new ItemStack { ItemId = id, Quantity = quantity, Locked = locked };

        static void Equipment(HudState s, bool female, int element)
        {
            Array.Clear(s.Equipped, 0, s.Equipped.Length);
            s.Equipped[0] = Gear(female ? 130 : 78, element, 6, 2).Stat(6, 38).Stat(9, 210);
            s.Equipped[1] = Gear(female ? 229 : 178, element, 6, 2).Stat(6, 52).Stat(3, 18);
            s.Equipped[4] = Gear(286, element, 6, 3).Stat(5, 96).Stat(8, 4);
            s.Equipped[5] = Gear(366, element, 6, 1, 55).Stat(5, 41).Stat(2, 12);
            s.Equipped[8] = Gear(female ? 689 : 683, element, 4, 1).Stat(7, 60).Stat(16, 45);
            s.Equipped[9] = Gear(711, element, 6, 2).Stat(9, 150).Stat(4, 10);
            s.Equipped[6] = Gear(396, 0, 3, 3, -1).Stat(14, 5).Stat(15, 5);
            s.Equipped[7] = new ItemStack { ItemId = 424, Durability = -1 }.Stat(1, 19);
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
            };
            s.BagItems.Clear();
            s.BagItems.AddRange(items);
            s.OpenFees.Clear();
            foreach ((int id, int fee, int currency) f in new[] { (3, 500, 0), (4, 2000, 0), (5, 5000, 1), (6, 15000, 1), (12, 35000, 1) })
                s.OpenFees[f.id] = new HudState.OpenFee { Fee = f.fee, Currency = f.currency };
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
            s.BagItems.RemoveRange(0, Math.Min(row.Count, s.BagItems.Count));
            s.BagItems.InsertRange(0, row);
        }

        public static void QualityRow(HudState s, int element)
        {
            if (s == null) return;
            var row = new List<ItemStack>();
            foreach (int plus in new[] { 0, 6 })
                for (int quality = -1; quality <= 3; quality++)
                    row.Add(Gear(286, element, plus, quality).Stat(5, 96).Stat(8, 4));
            s.BagItems.RemoveRange(0, Math.Min(row.Count, s.BagItems.Count));
            s.BagItems.InsertRange(0, row);
        }

        public static void SetRow(HudState s, int element)
        {
            if (s == null) return;
            foreach (int kind in new[] { 0, 1, 4, 5, 8, 9 })
                if (s.Equipped[kind] is ItemStack w)
                {
                    w.SetInfo = true;
                    w.SetAttack = w.SetHp = 8;
                    w.Set2Attack = w.Set2Hp = 10;
                }
            if (s.Equipped[9] is ItemStack other) other.Element = element == 1 ? 2 : 1;
            ItemStack ring = Gear(366, element, 6, 2).Stat(5, 41).Stat(2, 12);
            ring.SetInfo = true;
            ring.MatchPercent = 5;
            ring.SetAttack = ring.SetHp = 8;
            ring.Set2Attack = ring.Set2Hp = 10;
            if (s.BagItems.Count == 0) s.BagItems.Add(ring);
            else s.BagItems[0] = ring;
        }

        public static void Dress(HudState s, CharacterRecord c)
        {
            if (c == null || s == null) return;
            int Sheet(int kind) => s.Equipped[kind] is ItemStack it && Cat.Get(it.ItemId) is ItemDef d && d.graphic > 0 ? d.graphic : 0;
            c.hat = Sheet(0);
            c.clothing = Sheet(1);
            c.weapon = Sheet(4);
            c.weaponLevel = s.Equipped[4]?.Plus ?? 0;
            c.weaponElement = s.Equipped[4]?.Element ?? 0;
            WornLook.ApplyWing(s.Equipped, Cat, c);
            int worn = WornLook.Pet(s.Equipped, Cat);
            c.pet = HeroPet == 0 ? 0 : worn != 0 ? worn : HeroPet;
        }

        static int FreeSlot(HudState s)
        {
            for (int i = 0; i < s.BagItems.Count && i < s.BagOpen; i++)
                if (s.BagItems[i] == null) return i;
            return s.BagItems.Count < s.BagOpen ? s.BagItems.Count : -1;
        }

        static void Put(HudState s, int slot, ItemStack it)
        {
            while (s.BagItems.Count <= slot) s.BagItems.Add(null);
            s.BagItems[slot] = it;
        }

        public static bool AddToBag(HudState s, ItemStack it)
        {
            ItemDef d = Cat.Get(it.ItemId);
            int stack = d?.stack ?? 1;
            if (stack > 1)
                foreach (ItemStack b in s.BagItems)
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
            ItemStack it = slot >= 0 && slot < s.BagItems.Count ? s.BagItems[slot] : null;
            ItemDef d = it != null ? Cat.Get(it.ItemId) : null;
            if (d == null || !d.IsEquipment) return "Không mặc được món này";
            int level = c != null ? c.level : 1;
            if (d.level > level) return $"Cần đạt cấp {d.level}";
            if (d.gender <= 1 && c != null && (c.appearance.gender == 1 ? 1 : 0) != d.gender) return "Không hợp giới tính";
            int kind = ItemCatalog.EquipKind(d.type);
            ItemStack old = s.Equipped[kind];
            s.Equipped[kind] = it;
            s.BagItems[slot] = old;
            Dress(s, c);
            return "Đã trang bị " + d.name;
        }

        public static string Unequip(HudState s, CharacterRecord c, int kind)
        {
            ItemStack it = s.Equipped[kind];
            if (it == null) return "";
            int free = FreeSlot(s);
            if (free < 0) return "Hành trang đã đầy";
            Put(s, free, it);
            s.Equipped[kind] = null;
            Dress(s, c);
            return "Đã cởi " + Cat.Name(it.ItemId);
        }

        public static string Use(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.BagItems.Count ? s.BagItems[slot] : null;
            if (it == null) return "";
            ItemDef d = Cat.Get(it.ItemId);
            if (d != null && d.type == Games.Core.Items.ItemActionSpec.TitleType)
            {
                int kind = ItemCatalog.EquipKind(d.type);
                s.BagItems[slot] = s.Equipped[kind];
                s.Equipped[kind] = it;
                return "Đã dùng " + d.name;
            }
            string msg = "Đã dùng " + (d?.name ?? "vật phẩm");
            if (it.ItemId == 0) { s.Hp = Math.Min(s.MaxHp, s.Hp + s.MaxHp * 3 / 10); msg = "Hồi 30% sinh lực"; }
            if (--it.Quantity <= 0) s.BagItems[slot] = null;
            return msg;
        }

        public static string Drop(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.BagItems.Count ? s.BagItems[slot] : null;
            if (it == null) return "";
            s.BagItems[slot] = null;
            return "Đã vứt bỏ " + Cat.Name(it.ItemId);
        }

        public static string Repair(HudState s, int kind)
        {
            ItemStack it = kind >= 0 && kind < s.Equipped.Length ? s.Equipped[kind] : null;
            return it == null ? "" : RepairStack(s, it);
        }

        public static string RepairBag(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.BagItems.Count ? s.BagItems[slot] : null;
            return it == null ? "" : RepairStack(s, it);
        }

        static string RepairStack(HudState s, ItemStack it)
        {
            ItemDef d = Cat.Get(it.ItemId);
            if (d == null || !ItemSlotRules.CanRepair(it.Durability, d.durability, d.hammers)) return ItemSlotRules.RepairLine(d?.hammers ?? -1);
            int have = 0;
            foreach (ItemStack b in s.BagItems)
                if (b != null && b.ItemId == RepairHammer) have += b.Quantity;
            if (have < d.hammers) return ItemSlotRules.RepairLine(d.hammers);
            int left = d.hammers;
            for (int i = 0; i < s.BagItems.Count && left > 0; i++)
                if (s.BagItems[i] is ItemStack b && b.ItemId == RepairHammer)
                {
                    int take = Math.Min(left, b.Quantity);
                    b.Quantity -= take;
                    left -= take;
                    if (b.Quantity <= 0) s.BagItems[i] = null;
                }
            it.Durability = d.durability;
            return "Đã sửa " + d.name;
        }

        public static string Open(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.BagItems.Count ? s.BagItems[slot] : null;
            ItemDef d = it != null ? Cat.Get(it.ItemId) : null;
            if (d == null) return "";
            if (s.OpenFees.TryGetValue(it.ItemId, out HudState.OpenFee f))
            {
                if (f.Currency == Games.Core.Items.ItemActionSpec.OpenFee.CurrencyXu) s.Xu -= f.Fee;
                else s.XuLock -= f.Fee;
            }
            if (--it.Quantity <= 0) s.BagItems[slot] = null;
            AddToBag(s, new ItemStack { ItemId = RepairHammer, Quantity = 1 });
            return "Bạn vừa nhận được 1 " + Cat.Name(RepairHammer);
        }

        const int RepairHammer = 2;

        public static void Sort(HudState s) => s.BagItems.RemoveAll(b => b == null);

        static void Quests(HudState s)
        {
            s.QuestId = 7;
            s.QuestName = "Quét Sạch Sơn Trại";
            s.QuestDescription = "Nguồn gốc của mọi rắc rối đã được xác định. Hãy cùng quân lính tiến công sơn trại và tiêu diệt những kẻ đứng sau các cuộc tập kích.";
            s.QuestSteps = new List<HudState.QuestStep>
            {
                new HudState.QuestStep { Text = "Đạt cấp độ 9" },
                new HudState.QuestStep { Text = "Bàn bạc với Thành Chủ Nguyễn Khang" },
                new HudState.QuestStep { Text = "Đánh bại Chỉ Huy Sơn Tặc", Required = 4 },
                new HudState.QuestStep { Text = "Gây 500 sát thương lên Thủ Lĩnh Sơn Tặc", Required = 500 },
                new HudState.QuestStep { Text = "Báo cáo với Thành Chủ Nguyễn Khang" },
            };
            s.QuestStepIndex = 2;
            s.QuestProgress = 1;
            s.QuestTitle = s.QuestName;
            s.QuestGoal = "Đánh bại Chỉ Huy Sơn Tặc (1/4)";
            s.SideQuestTitle = "Nhiệm vụ hằng ngày";
            s.SideQuestGoal = "Sử dụng 3 vật phẩm trong trận đấu (1/3)";
        }

        static HudState.Mail Mail(HudState s, string title, string sender, string time, string body, bool read, bool claimed, params ItemStack[] items)
        {
            var m = new HudState.Mail { Title = title, Sender = sender, Time = time, Read = read, Claimed = claimed, Gift = items.Length > 0 };
            s.Mails.Add(m);
            var extra = new HudState.MailExtra { Body = body };
            extra.Items.AddRange(items);
            s.MailExtras[m] = extra;
            return m;
        }

        static void Mails(HudState s, bool female, int element)
        {
            s.Mails.Clear();
            s.MailExtras.Clear();
            Mail(s, "Quà tham gia Bạch Hổ", "Hệ Thống", "1 giờ trước",
                "Cảm ơn bạn đã tham gia đánh Bạch Hổ. Phần quà tham gia gửi kèm thư này.", false, false,
                Thing(44, 30000), Thing(419, 2), Thing(7, 1));
            Mail(s, "Thưởng mốc cấp 50", "Hệ Thống", "Hôm qua",
                "Chúc mừng bạn đạt cấp 50! Nhận quà mốc cấp trong thư.", false, false,
                Gear(female ? 119 : 68, element, 0, 1).Stat(6, 20).Stat(9, 90), Thing(0, 20), Thing(1, 20));
            Mail(s, "Tranh hùng 12 châu", "Hệ Thống", "2 ngày trước",
                "Sứ quân của bạn giữ châu Hồng Giang. Thưởng thành viên:", true, true, Thing(658, 1), Thing(44, 50000));
            Mail(s, "Thư của NguoiChoiA", "NguoiChoiA", "3 ngày trước", "Gửi bạn ít đá để nâng đồ nhé!", true, false, Thing(417, 5));
            Mail(s, "Quà sự kiện mẫu", "Hệ Thống", "4 ngày trước", "Thư mẫu có 8 món quà, đã nhận.", true, true,
                Thing(0, 5), Thing(1, 5), Thing(2, 5), Thing(415, 10), Thing(416, 10), Thing(417, 10), Thing(419, 3), Thing(7, 1));
            Mail(s, "Bảo trì máy chủ", "Hệ Thống", "5 ngày trước",
                "Máy chủ bảo trì từ 9:00 đến 10:00 sáng nay. Mong bạn thông cảm.", true, false);
            s.SentMails.Clear();
            s.SentMails.Add(new HudState.SentMail { To = "NguoiChoiA", Title = "Gửi đá", Body = "Tặng bạn ít đá.", Time = "2 giờ trước", Received = true,
                Items = { Thing(415, 10, false) } });
            s.SentMails.Add(new HudState.SentMail { To = "NguoiChoiB", Title = "Trả bình máu", Time = "Hôm qua", Items = { Thing(0, 5, false) } });
        }

        public static string EnterRegion(HudState s, int region) =>
            WorldMapRules.InRange(region) ? "Vào thành " + Games.UI.Specs.HudWorldMapSpec.Regions[region].Name : null;

        public static string ClaimMail(HudState s, HudState.Mail m)
        {
            if (m == null || !s.MailExtras.TryGetValue(m, out HudState.MailExtra extra) || extra.Items.Count == 0) return "Thư không có vật phẩm";
            if (m.Claimed) return "Đã nhận quà của thư này";
            int free = 0;
            for (int i = 0; i < s.BagOpen; i++) if (i >= s.BagItems.Count || s.BagItems[i] == null) free++;
            if (free < extra.Items.Count) return "Hành trang không đủ chỗ";
            foreach (ItemStack it in extra.Items)
            {
                if (it.ItemId == 44 || it.ItemId == 41) s.XuLock += it.Quantity;
                else if (it.ItemId == 40) s.Xu += it.Quantity;
                else AddToBag(s, it);
            }
            m.Claimed = true;
            m.Read = true;
            return "Đã nhận quà";
        }

        static HudState.MarketItem Sale(int id, string seller, int price, int quantity, int quality, string left, int plus = 0)
        {
            ItemDef d = Cat.Get(id);
            return new HudState.MarketItem
            {
                ItemId = id,
                Icon = d?.icon ?? -1,
                Name = d?.name ?? "",
                Seller = seller,
                Price = price,
                Quantity = quantity,
                Quality = (Quality)quality,
                Plus = plus,
                Uuid = plus > 0 ? "mock-sale-" + id + "-" + seller : "",
                TimeLeft = left
            };
        }

        static void Market(HudState s, int element)
        {
            s.MarketCategories.Clear();
            foreach ((string, int) c in new[] { ("Vũ Khí", 169), ("Nón Nam", 102), ("Nón Nữ", 9), ("Giáp Nam", 50), ("Giáp Nữ", 9), ("Nhẫn", 77),
                         ("Vật Phẩm Khác", 139), ("Đá Quý", 16), ("Vật Dụng", 23) })
                s.MarketCategories.Add(new HudState.MarketCategory { Id = s.MarketCategories.Count, Name = c.Item1, Count = c.Item2 });
            s.MarketCategoryIndex = 0; s.MarketPage = 1; s.MarketPages = 3;
            s.MarketItems.Clear();
            s.MarketOfflineAll = null;
            s.MarketQuery = s.MarketDraft = ""; s.MarketSort = 0;
            s.MarketItems.Add(Sale(286, "NguoiChoiA", 1800000, 1, 3, "23 giờ 10 phút", 13));
            s.MarketItems.Add(Sale(277, "NguoiChoiB", 650000, 1, 2, "20 giờ 2 phút", 7));
            s.MarketItems.Add(Sale(283, "NguoiChoiC", 240000, 1, 1, "18 giờ 45 phút"));
            s.MarketItems.Add(Sale(278, "NguoiChoiD", 300000, 1, 1, "9 giờ 30 phút"));
            s.MarketItems.Add(Sale(282, "NguoiChoiE", 4500000, 1, 3, "5 giờ 41 phút", 16));
            s.MarketItems.Add(Sale(419, "NguoiChoiF", 250000, 99, 0, "1 giờ 3 phút"));
            s.MarketSelling.Clear();
            s.MarketSelling.Add(Sale(283, "Bạn", 220000, 1, 1, "22 giờ 58 phút", 3));
            s.MarketSelling.Add(Sale(415, "Bạn", 900, 200, 0, "12 giờ 4 phút"));
            s.MarketListFee = MockListFee;
            s.MarketListHours = MockListHours;
        }

        const long MockListFee = 5000;
        const int MockListHours = 24;

        public static string AddPoints(HudState s, int stat, int amount)
        {
            if (stat < 0 || stat >= s.Attributes.Length || amount < 1) return "";
            if (s.Potential < amount) return Games.Core.Auth.AttributeSpec.NoPoints;
            s.Potential -= amount;
            s.Attributes[stat] += amount;
            return "";
        }

        public static string Sell(HudState s, int slot, int quantity, long price)
        {
            ItemStack it = slot >= 0 && slot < s.BagItems.Count ? s.BagItems[slot] : null;
            if (it == null || quantity < 1 || quantity > it.Quantity || price < 1) return "";
            ItemDef d = Cat.Get(it.ItemId);
            HudState.MarketItem sale = Sale(it.ItemId, "Bạn", (int)Math.Min(price, int.MaxValue), quantity, (int)it.Quality, MockListHours + " giờ", it.Plus);
            s.MarketSelling.Add(sale);
            it.Quantity -= quantity;
            if (it.Quantity <= 0) s.BagItems[slot] = null;
            return "Đã rao bán " + (d?.name ?? "vật phẩm");
        }

        static void Titles(HudState s)
        {
            s.Titles.Clear();
            void T(int id, int group, bool owned, long expires, string source)
            {
                ItemDef d = Cat.Get(id);
                s.Titles.Add(new HudState.TitleEntry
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
            s.TitleWorn = 658;
        }

        static HudState.Reward R(int id, int qty, bool locked = true)
        {
            ItemDef d = Cat.Get(id);
            return new HudState.Reward { ItemId = id, Icon = d?.icon ?? -1, Name = d?.name ?? "", Quantity = qty, Locked = locked };
        }

        static HudState.Milestone M(long id, int need, int state, params HudState.Reward[] rewards)
        {
            var m = new HudState.Milestone { Id = id, Need = need, State = state };
            m.Rewards.AddRange(rewards);
            return m;
        }

        static void Welfare(HudState s)
        {
            s.CheckinDay = 30; s.CheckedIn = false; s.LuckyFlips = 2;
            s.LevelUpMilestones.Clear();
            s.LevelUpMilestones.Add(M(303, 10, 2, R(44, 25000)));
            s.LevelUpMilestones.Add(M(304, 21, 2, R(7, 1)));
            s.LevelUpMilestones.Add(M(305, 30, 2, R(0, 10), R(1, 10)));
            s.LevelUpMilestones.Add(M(306, 40, 2, R(7, 1)));
            s.LevelUpMilestones.Add(M(307, 51, 1, R(617, 1)));
            s.LevelUpMilestones.Add(M(308, 75, 0, R(419, 3)));
            s.LevelUpMilestones.Add(M(309, 101, 0, R(36, 1)));
            s.OnlineMinutes = 95;
            s.OnlineMilestones.Clear();
            s.OnlineMilestones.Add(M(47, 30, 2, R(44, 5000, false)));
            s.OnlineMilestones.Add(M(48, 60, 1, R(415, 1)));
            s.OnlineMilestones.Add(M(49, 120, 0, R(44, 10000, false)));
            s.OnlineMilestones.Add(M(50, 180, 0, R(416, 1)));
            s.RechargeTotal = 0; s.SpendTotal = 150;
            s.RechargeMilestones.Clear();
            s.RechargeMilestones.Add(M(1, 100, 0, R(419, 1)));
            s.RechargeMilestones.Add(M(2, 500, 0, R(36, 1)));
            s.SpendMilestones.Clear();
            s.SpendMilestones.Add(M(3, 100, 2, R(7, 1)));
            s.SpendMilestones.Add(M(4, 300, 0, R(417, 2)));
            s.FirstChargeMilestones.Clear();
            s.FirstChargeMilestones.Add(M(1, 1, 0, R(419, 2), R(36, 1), R(7, 2)));
            s.GroupBuyers = 12; s.GroupBuyUntil = "07-12-2026";
            s.GroupPacks.Clear();
            for (int p = 0; p < 2; p++)
            {
                var pack = new HudState.GroupPack { Name = p == 0 ? "Gói 1" : "Gói 2", Price = p == 0 ? 50 : 200, Unlocked = p == 0 };
                pack.Milestones.Add(M(10 + p, 10, p == 0 ? 2 : 0, R(415, 2)));
                pack.Milestones.Add(M(20 + p, 50, 0, R(416, 2)));
                pack.Milestones.Add(M(30 + p, 100, 0, R(419, 1)));
                s.GroupPacks.Add(pack);
            }
            s.GiftCodes.Clear();
            s.GiftCodes.Add(new HudState.GiftCode { Code = "MAQUAMAU1", Note = "Quà mẫu", Used = true });
            s.GiftCodes.Add(new HudState.GiftCode { Code = "MAQUAMAU2", Note = "Quà mẫu" });
        }

        static void Ranking(HudState s, CharacterRecord c)
        {
            s.RankLists.Clear();
            var top = new HudState.RankList { MyRank = 27, MyValue = c?.level ?? Level, MyReachedAt = 1795440780000 };
            for (int i = 0; i < 30; i++)
                top.Rows.Add(new HudState.RankRow
                {
                    Rank = i + 1,
                    Id = 1000 + i,
                    Name = "NguoiChoi" + (char)('A' + i % 26) + (i >= 26 ? "2" : ""),
                    Value = 150 - i / 3,
                    ReachedAt = 1795440780000 - 3600000L * i
                });
            s.RankLists.Add(top);
            var clans = new HudState.RankList();
            foreach ((string, int) cl in new[] { ("SuQuanA", 11), ("SuQuanB", 9), ("SuQuanC", 8), ("SuQuanD", 5) })
                clans.Rows.Add(new HudState.RankRow { Rank = clans.Rows.Count + 1, Name = cl.Item1, Value = cl.Item2 });
            s.RankLists.Add(clans);
            var chau = new HudState.RankList();
            foreach (string n in new[] { "Hồng Giang", "Vân Sơn", "Thanh Khê", "Lạc Cốc", "Luyện Ngục", "Bạch Nham" })
                chau.Rows.Add(new HudState.RankRow { Rank = chau.Rows.Count + 1, Name = n + ": chưa có chủ" });
            s.RankLists.Add(chau);
            s.RankTabIndex = 0;
        }

        static void Chat(HudState s)
        {
            s.ChatLines.Clear();
            s.ChatLines.Add(new HudState.ChatLine { Channel = HudState.ChatWorld, Name = "NguoiChoiA", Text = "ai đi Bạch Hổ không" });
            s.ChatLines.Add(new HudState.ChatLine { Channel = HudState.ChatSystem, Text = "Bạch Hổ sẽ xuất hiện lúc 21:00" });
            s.ChatLines.Add(new HudState.ChatLine { Channel = HudState.ChatNear, Name = "NguoiChoiB", Text = "chào cả nhà" });
            s.ChatLines.Add(new HudState.ChatLine { Channel = HudState.ChatClan, Name = "NguoiChoiC", Text = "tối nay tranh châu nhé" });
        }
    }
}
