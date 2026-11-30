using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Items;
using Games.UI;
using Games.UI.Screens;

namespace Games
{
    /// <summary>
    /// Dữ liệu giả cho client chạy không có server: đổ vào <see cref="HudState"/> một nhân vật cấp 55 với đồ thật của game
    /// (bảng vật phẩm và hình từ <see cref="ItemArt"/>): ô trang bị, túi đồ, nhiệm vụ, thư có quà, chợ trời, danh hiệu, phúc lợi,
    /// bảng xếp hạng (tên người chơi là tên giữ chỗ). Mặc, cởi, dùng, vứt, nhận thư chỉ đổi dữ liệu trên máy; mặc/cởi nón, áo,
    /// vũ khí đổi luôn tấm đồ trong <see cref="CharacterRecord"/> nên nhân vật trên bản đồ mặc theo. Khi nối server, gói
    /// server sẽ thay cho lớp này (xem docs/app/hud-windows.md#dữ-liệu-giả).
    /// </summary>
    public static class MockWorld
    {
        /// <summary>Tắt thì <see cref="Fill"/> không làm gì (UiMock tắt cho các kịch bản so ảnh, bật cho kịch bản mock-*).</summary>
        public static bool Enabled = true;

        /// <summary>Cấp tối thiểu của nhân vật giả: đủ mặc đồ cấp 51.</summary>
        public const int Level = 55;

        static ItemCatalog Cat => ItemArt.Catalog;

        /// <summary>Đổ dữ liệu giả một lần cho mỗi <see cref="HudState"/>, rồi mặc đồ cho <paramref name="c"/>.</summary>
        public static void Fill(HudState s, CharacterRecord c)
        {
            if (!Enabled || s == null) return;
            if (s.mockFilled)
            {
                // Đăng xuất rồi vào nhân vật khác: màn bản đồ (và HudState) dùng lại, chỉ mặc đồ cho nhân vật mới.
                if (c != null && !ReferenceEquals(c, filledFor)) { Prepare(c); Dress(s, c); filledFor = c; }
                return;
            }
            s.mockFilled = true;
            filledFor = c;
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

        static CharacterRecord filledFor;

        /// <summary>Cấp đủ mặc đồ cấp 51 và thẻ sứ quân giữ chỗ trên đầu.</summary>
        static void Prepare(CharacterRecord c)
        {
            if (c == null) return;
            if (c.level < Level) c.level = Level;
            if (c.clan == null) c.clan = new Games.Core.Art.ClanTag { id = 1, name = "SuQuanA", icon = 0, role = 1 };
        }

        // ------------------------------------------------------------------------------------------------ Nhân vật

        static void Character(HudState s, int element)
        {
            s.id = 100012345;
            s.hp = 1240; s.maxHp = 1240; s.expPercent = 37.4f;
            s.stamina = 8650; s.maxStamina = 10000;
            s.xu = 125430; s.xuLock = 2350000; s.luong = 120;
            s.potential = 4; s.skillPoints = 2;
            // Đã cộng: Cường Lực, Nội Lực, Thân Pháp, Thể Lực (thứ tự thẻ trong tab Chỉ số).
            s.attributes = element == 1 ? new[] { 160, 10, 20, 26 } : element == 2 ? new[] { 10, 20, 160, 26 } : new[] { 10, 160, 20, 26 };
            s.bagOpen = 42;
            s.zone = 3;
            s.zonePopulation = new[] { 12, 20, 7, 5, 3, 0, 1, 0, 0, 2 };
            s.mailDot = true; s.welfareDot = true;
            s.stats.Clear();
            foreach (var kv in new[] { ("Cường Lực", "185"), ("Thân Pháp", "64"), ("Tấn Công", "312"), ("Chính Xác", "640"), ("Sinh Lực", "1240"),
                         ("Nội Lực", "40"), ("Thể Lực", "88"), ("P.Thủ", "196"), ("Né Tránh", "455"), ("Chí Mạng", "12%") })
                s.stats.Add(new KeyValuePair<string, string>(kv.Item1, kv.Item2));
        }

        static ItemStack Gear(int id, int element, int plus, int quality, int durability = 60) =>
            new ItemStack { itemId = id, element = element, plus = plus, quality = quality, durability = durability, locked = true };

        static ItemStack Thing(int id, int quantity, bool locked = true) => new ItemStack { itemId = id, quantity = quantity, locked = locked };

        static void Equipment(HudState s, bool female, int element)
        {
            Array.Clear(s.equipped, 0, s.equipped.Length);
            s.equipped[0] = Gear(female ? 130 : 78, element, 6, 2).Stat(6, 38).Stat(9, 210);          // Vòng Anh Hùng
            s.equipped[1] = Gear(female ? 229 : 178, element, 6, 2).Stat(6, 52).Stat(3, 18);          // Giáp/Áo Anh Hùng
            s.equipped[4] = Gear(286, element, 6, 3).Stat(5, 96).Stat(8, 4);                           // Kiếm Anh Hùng
            s.equipped[5] = Gear(366, element, 6, 1, 55).Stat(5, 41).Stat(2, 12);                      // Nhẫn Quỷ
            s.equipped[8] = Gear(female ? 689 : 683, element, 4, 1).Stat(7, 60).Stat(16, 45);          // Giày Anh Hùng
            s.equipped[9] = Gear(711, element, 6, 2).Stat(9, 150).Stat(4, 10);                         // Dây Chuyền Chữ Thập
            s.equipped[6] = Gear(396, 0, 3, 3, -1).Stat(14, 5).Stat(15, 5);                           // Cánh Quỷ
            s.equipped[7] = new ItemStack { itemId = 424, durability = -1 }.Stat(1, 19);               // Thú cưng Chồn nhỏ
        }

        static void Bag(HudState s, bool female, int element)
        {
            int other = element == 1 ? 2 : 1;
            var items = new List<ItemStack>
            {
                Thing(0, 25), Thing(1, 54), Thing(2, 293), Thing(7, 3, false), Thing(415, 999), Thing(416, 640), Thing(417, 120),
                Thing(419, 7), Thing(3, 269), Thing(8, 30), Thing(36, 2), Thing(11, 1),
                Gear(female ? 114 : 63, element, 0, 1).Stat(6, 30).Stat(9, 160),                     // Nón Đại Tướng
                Gear(female ? 226 : 175, other, 2, 2).Stat(6, 47).Stat(1, 15),                        // Áo Âu Cơ / Áo Long Quân
                Gear(277, element, 8, 2).Stat(5, 88).Stat(3, 14),                                     // Thanh Lam Đao
                Gear(283, other, 0, 1).Stat(5, 70).Stat(8, 3),                                        // Xà Kiếm
                Gear(282, element, 0, 3).Stat(5, 140).Stat(8, 6),                                     // Lôi Kiếm (cấp 101)
                Gear(female ? 127 : 75, element, 0, 1, 0).Stat(6, 32).Stat(9, 170),                   // Mão Âu Cơ / Khăn Long Quân, hỏng
                Gear(363, element, 4, 2).Stat(5, 45).Stat(4, 11),                                     // Nhẫn Long Cơ
                Gear(female ? 688 : 684, other, 0, 1).Stat(7, 55).Stat(16, 40),                       // Giày Đại Tướng
                Gear(393, 0, 0, 2, -1).Stat(14, 3).Stat(15, 3),                                       // Cánh Tiên
                new ItemStack { itemId = 423, durability = -1 }.Stat(1, 10),                           // Thú cưng Slime
                Thing(593, 999), Thing(599, 999), Thing(605, 704), Thing(611, 502), Thing(18, 12), Thing(19, 9), Thing(20, 4),
                Thing(39, 1), Thing(432, 2), Thing(730, 2), Thing(720, 1), Thing(716, 120, false), Thing(17, 3), Thing(642, 1),
            };
            s.bagItems.Clear();
            s.bagItems.AddRange(items);
        }

        // ------------------------------------------------------------------------------------------------ Mặc đồ

        /// <summary>Tấm đồ của nón, áo, vũ khí đang mặc → <see cref="CharacterRecord"/> (hình trên người = <c>graphic</c> của bảng vật phẩm).</summary>
        public static void Dress(HudState s, CharacterRecord c)
        {
            if (c == null || s == null) return;
            int Sheet(int kind) => s.equipped[kind] is ItemStack it && Cat.Get(it.itemId) is ItemDef d && d.graphic > 0 ? d.graphic : 0;
            c.hat = Sheet(0);
            c.clothing = Sheet(1);
            c.weapon = Sheet(4);
            c.weaponLevel = s.equipped[4]?.plus ?? 0;
            c.weaponElement = s.equipped[4]?.element ?? 0;
        }

        static int FreeSlot(HudState s)
        {
            for (int i = 0; i < s.bagItems.Count && i < s.bagOpen; i++)
                if (s.bagItems[i] == null) return i;
            return s.bagItems.Count < s.bagOpen ? s.bagItems.Count : -1;
        }

        static void Put(HudState s, int slot, ItemStack it)
        {
            while (s.bagItems.Count <= slot) s.bagItems.Add(null);
            s.bagItems[slot] = it;
        }

        /// <summary>Thêm vào túi: dồn vào ô cùng món còn chỗ rồi sang ô trống. Trả false khi túi đầy.</summary>
        public static bool AddToBag(HudState s, ItemStack it)
        {
            ItemDef d = Cat.Get(it.itemId);
            int stack = d?.stack ?? 1;
            if (stack > 1)
                foreach (ItemStack b in s.bagItems)
                    if (b != null && b.itemId == it.itemId && b.quantity + it.quantity <= stack)
                    {
                        b.quantity += it.quantity;
                        return true;
                    }
            int free = FreeSlot(s);
            if (free < 0) return false;
            Put(s, free, it.Clone());
            return true;
        }

        /// <summary>Mặc món ở ô túi <paramref name="slot"/>; món cũ cùng ô trang bị về chỗ vừa trống. Trả câu báo.</summary>
        public static string Equip(HudState s, CharacterRecord c, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.bagItems.Count ? s.bagItems[slot] : null;
            ItemDef d = it != null ? Cat.Get(it.itemId) : null;
            if (d == null || !d.IsEquipment) return "Không mặc được món này";
            int level = c != null ? c.level : 1;
            if (d.level > level) return $"Cần đạt cấp {d.level}";
            if (d.gender <= 1 && c != null && (c.appearance.gender == 1 ? 1 : 0) != d.gender) return "Không hợp giới tính";
            int kind = ItemCatalog.EquipKind(d.type);
            ItemStack old = s.equipped[kind];
            s.equipped[kind] = it;
            s.bagItems[slot] = old;
            Dress(s, c);
            return "Đã trang bị " + d.name;
        }

        /// <summary>Cởi món ở ô trang bị <paramref name="kind"/> vào ô trống đầu tiên của túi.</summary>
        public static string Unequip(HudState s, CharacterRecord c, int kind)
        {
            ItemStack it = s.equipped[kind];
            if (it == null) return "";
            int free = FreeSlot(s);
            if (free < 0) return "Hành trang đã đầy";
            Put(s, free, it);
            s.equipped[kind] = null;
            Dress(s, c);
            return "Đã cởi " + Cat.Name(it.itemId);
        }

        /// <summary>Dùng một món ở ô túi (bình hồi HP, Tăng Kinh Nghiệm, trứng…): bớt 1, có tác dụng giả trên máy.</summary>
        public static string Use(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.bagItems.Count ? s.bagItems[slot] : null;
            if (it == null) return "";
            ItemDef d = Cat.Get(it.itemId);
            string msg = "Đã dùng " + (d?.name ?? "vật phẩm");
            if (it.itemId == 0) { s.hp = Math.Min(s.maxHp, s.hp + s.maxHp * 3 / 10); msg = "Hồi 30% sinh lực"; }
            if (--it.quantity <= 0) s.bagItems[slot] = null;
            return msg;
        }

        public static string Drop(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.bagItems.Count ? s.bagItems[slot] : null;
            if (it == null) return "";
            s.bagItems[slot] = null;
            return "Đã vứt bỏ " + Cat.Name(it.itemId);
        }

        /// <summary>Sửa món đang mặc về đầy độ bền, tốn 1 Búa Sửa Chữa (mã 2) như game.</summary>
        public static string Repair(HudState s, int kind)
        {
            ItemStack it = s.equipped[kind];
            ItemDef d = it != null ? Cat.Get(it.itemId) : null;
            if (d == null || d.durability <= 0 || it.durability >= d.durability) return "Không cần sửa";
            int hammer = s.bagItems.FindIndex(b => b != null && b.itemId == 2);
            if (hammer < 0) return "Cần 1 búa để sửa chữa";
            if (--s.bagItems[hammer].quantity <= 0) s.bagItems[hammer] = null;
            it.durability = d.durability;
            return "Đã sửa " + d.name;
        }

        /// <summary>Gộp các món về đầu túi, giữ thứ tự (nút Sắp xếp).</summary>
        public static void Sort(HudState s) => s.bagItems.RemoveAll(b => b == null);

        // ------------------------------------------------------------------------------------------------ Nhiệm vụ

        static void Quests(HudState s)
        {
            // Nhiệm vụ chính 7 của game (data/quests.json, s2c/39), đang ở bước diệt Chỉ Huy Sơn Tặc.
            s.questId = 7;
            s.questName = "Quét Sạch Sơn Trại";
            s.questDescription = "Nguồn gốc của mọi rắc rối đã được xác định. Hãy cùng quân lính tiến công sơn trại và tiêu diệt những kẻ đứng sau các cuộc tập kích.";
            s.questSteps = new List<HudState.QuestStep>
            {
                new HudState.QuestStep { text = "Đạt cấp độ 9" },
                new HudState.QuestStep { text = "Bàn bạc với Thành Chủ Nguyễn Khang" },
                new HudState.QuestStep { text = "Đánh bại Chỉ Huy Sơn Tặc", required = 4 },
                new HudState.QuestStep { text = "Gây 500 sát thương lên Thủ Lĩnh Sơn Tặc", required = 500 },
                new HudState.QuestStep { text = "Báo cáo với Thành Chủ Nguyễn Khang" },
            };
            s.questStep = 2;
            s.questProgress = 1;
            s.questTitle = s.questName;
            s.questGoal = "Đánh bại Chỉ Huy Sơn Tặc (1/4)";
            s.sideQuestTitle = "Nhiệm vụ hằng ngày";
            s.sideQuestGoal = "Sử dụng 3 vật phẩm trong trận đấu (1/3)";
        }

        // ------------------------------------------------------------------------------------------------ Thư

        static HudState.Mail Mail(HudState s, string title, string sender, string time, string body, bool read, bool claimed, params ItemStack[] items)
        {
            var m = new HudState.Mail { title = title, sender = sender, time = time, read = read, claimed = claimed, gift = items.Length > 0 };
            s.mails.Add(m);
            var extra = new HudState.MailExtra { body = body };
            extra.items.AddRange(items);
            s.mailExtras[m] = extra;
            return m;
        }

        static void Mails(HudState s, bool female, int element)
        {
            s.mails.Clear();
            s.mailExtras.Clear();
            Mail(s, "Quà tham gia Bạch Hổ", "Hệ Thống", "1 giờ trước",
                "Cảm ơn bạn đã tham gia đánh Bạch Hổ. Phần quà tham gia gửi kèm thư này.", false, false,
                Thing(44, 30000), Thing(419, 2), Thing(7, 1));
            Mail(s, "Thưởng mốc cấp 50", "Hệ Thống", "Hôm qua",
                "Chúc mừng bạn đạt cấp 50! Nhận quà mốc cấp trong thư.", false, false,
                Gear(female ? 119 : 68, element, 0, 1).Stat(6, 20).Stat(9, 90), Thing(0, 20), Thing(1, 20));
            Mail(s, "Tranh hùng 12 châu", "Hệ Thống", "2 ngày trước",
                "Sứ quân của bạn giữ châu Hồng Giang. Thưởng thành viên:", true, true, Thing(658, 1), Thing(44, 50000));
            Mail(s, "Thư của NguoiChoiA", "NguoiChoiA", "3 ngày trước", "Gửi bạn ít đá để nâng đồ nhé!", true, false, Thing(417, 5));
            Mail(s, "Bảo trì máy chủ", "Hệ Thống", "5 ngày trước",
                "Máy chủ bảo trì từ 9:00 đến 10:00 sáng nay. Mong bạn thông cảm.", true, false);
        }

        /// <summary>Nhận quà của thư vào túi (nút Nhận); đủ chỗ mới nhận.</summary>
        public static string ClaimMail(HudState s, HudState.Mail m)
        {
            if (m == null || !s.mailExtras.TryGetValue(m, out HudState.MailExtra extra) || extra.items.Count == 0) return "Thư không có vật phẩm";
            if (m.claimed) return "Đã nhận quà của thư này";
            int free = 0;
            for (int i = 0; i < s.bagOpen; i++) if (i >= s.bagItems.Count || s.bagItems[i] == null) free++;
            if (free < extra.items.Count) return "Hành trang không đủ chỗ";
            foreach (ItemStack it in extra.items)
            {
                if (it.itemId == 44 || it.itemId == 41) s.xuLock += it.quantity;   // Xu khóa vào ví, như game
                else if (it.itemId == 40) s.xu += it.quantity;
                else AddToBag(s, it);
            }
            m.claimed = true;
            m.read = true;
            return "Đã nhận quà";
        }

        // ------------------------------------------------------------------------------------------------ Chợ trời

        static HudState.MarketItem Sale(int id, string seller, int price, int quantity, int quality, string left)
        {
            ItemDef d = Cat.Get(id);
            return new HudState.MarketItem { itemId = id, icon = d?.icon ?? -1, name = d?.name ?? "", seller = seller, price = price,
                quantity = quantity, quality = quality, timeLeft = left };
        }

        static void Market(HudState s, int element)
        {
            s.marketCategories.Clear();
            foreach (var c in new[] { ("Vũ Khí", 169), ("Nón Nam", 102), ("Nón Nữ", 9), ("Giáp Nam", 50), ("Giáp Nữ", 9), ("Nhẫn", 77),
                         ("Vật Phẩm Khác", 139), ("Đá Quý", 16), ("Vật Dụng", 23) })
                s.marketCategories.Add(new HudState.MarketCategory { id = s.marketCategories.Count, name = c.Item1, count = c.Item2 });
            s.marketCategory = 0; s.marketPage = 1; s.marketPages = 3;
            s.marketItems.Clear();
            s.marketItems.Add(Sale(286, "NguoiChoiA", 1800000, 1, 3, "23 giờ 10 phút"));
            s.marketItems.Add(Sale(277, "NguoiChoiB", 650000, 1, 2, "20 giờ 2 phút"));
            s.marketItems.Add(Sale(283, "NguoiChoiC", 240000, 1, 1, "18 giờ 45 phút"));
            s.marketItems.Add(Sale(278, "NguoiChoiD", 300000, 1, 1, "9 giờ 30 phút"));
            s.marketItems.Add(Sale(282, "NguoiChoiE", 4500000, 1, 3, "5 giờ 41 phút"));
            s.marketItems.Add(Sale(419, "NguoiChoiF", 250000, 99, 0, "1 giờ 3 phút"));
            s.marketSelling.Clear();
            s.marketSelling.Add(Sale(283, "Bạn", 220000, 1, 1, "22 giờ 58 phút"));
            s.marketSelling.Add(Sale(415, "Bạn", 900, 200, 0, "12 giờ 4 phút"));
        }

        // ------------------------------------------------------------------------------------------------ Danh hiệu

        static void Titles(HudState s)
        {
            s.titles.Clear();
            void T(int id, int group, bool owned, long expires, string source)
            {
                ItemDef d = Cat.Get(id);
                s.titles.Add(new HudState.TitleEntry { itemId = id, name = d?.name ?? "", icon = d?.icon ?? -1, group = group, owned = owned,
                    expiresMs = expires, source = source });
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
            s.titleWorn = 658;
        }

        // ------------------------------------------------------------------------------------------------ Phúc lợi

        static HudState.Reward R(int id, int qty, bool locked = true)
        {
            ItemDef d = Cat.Get(id);
            return new HudState.Reward { itemId = id, icon = d?.icon ?? -1, name = d?.name ?? "", quantity = qty, locked = locked };
        }

        static HudState.Milestone M(long id, int need, int state, params HudState.Reward[] rewards)
        {
            var m = new HudState.Milestone { id = id, need = need, state = state };
            m.rewards.AddRange(rewards);
            return m;
        }

        static void Welfare(HudState s)
        {
            s.checkinDay = 30; s.checkedIn = false; s.luckyFlips = 2;
            s.levelUpMilestones.Clear();
            s.levelUpMilestones.Add(M(303, 10, 2, R(44, 25000)));
            s.levelUpMilestones.Add(M(304, 21, 2, R(7, 1)));
            s.levelUpMilestones.Add(M(305, 30, 2, R(0, 10), R(1, 10)));
            s.levelUpMilestones.Add(M(306, 40, 2, R(7, 1)));
            s.levelUpMilestones.Add(M(307, 51, 1, R(617, 1)));
            s.levelUpMilestones.Add(M(308, 75, 0, R(419, 3)));
            s.levelUpMilestones.Add(M(309, 101, 0, R(36, 1)));
            s.onlineMinutes = 95;
            s.onlineMilestones.Clear();
            s.onlineMilestones.Add(M(47, 30, 2, R(44, 5000, false)));
            s.onlineMilestones.Add(M(48, 60, 1, R(415, 1)));
            s.onlineMilestones.Add(M(49, 120, 0, R(44, 10000, false)));
            s.onlineMilestones.Add(M(50, 180, 0, R(416, 1)));
            s.rechargeTotal = 0; s.spendTotal = 150;
            s.rechargeMilestones.Clear();
            s.rechargeMilestones.Add(M(1, 100, 0, R(419, 1)));
            s.rechargeMilestones.Add(M(2, 500, 0, R(36, 1)));
            s.spendMilestones.Clear();
            s.spendMilestones.Add(M(3, 100, 2, R(7, 1)));
            s.spendMilestones.Add(M(4, 300, 0, R(417, 2)));
            s.firstChargeMilestones.Clear();
            s.firstChargeMilestones.Add(M(1, 1, 0, R(419, 2), R(36, 1), R(7, 2)));
            s.groupBuyers = 12; s.groupBuyUntil = "07-12-2026";
            s.groupPacks.Clear();
            for (int p = 0; p < 2; p++)
            {
                var pack = new HudState.GroupPack { name = p == 0 ? "Gói 1" : "Gói 2", price = p == 0 ? 50 : 200, unlocked = p == 0 };
                pack.milestones.Add(M(10 + p, 10, p == 0 ? 2 : 0, R(415, 2)));
                pack.milestones.Add(M(20 + p, 50, 0, R(416, 2)));
                pack.milestones.Add(M(30 + p, 100, 0, R(419, 1)));
                s.groupPacks.Add(pack);
            }
            s.giftCodes.Clear();
            s.giftCodes.Add(new HudState.GiftCode { code = "MAQUAMAU1", note = "Quà mẫu", used = true });
            s.giftCodes.Add(new HudState.GiftCode { code = "MAQUAMAU2", note = "Quà mẫu" });
        }

        // ------------------------------------------------------------------------------------------------ BXH, chat

        static void Ranking(HudState s, CharacterRecord c)
        {
            s.rankLists.Clear();
            var top = new HudState.RankList { myRank = 27, myValue = c?.level ?? Level, myReachedAt = 1795440780000 };
            for (int i = 0; i < 30; i++)
                top.rows.Add(new HudState.RankRow { rank = i + 1, id = 1000 + i, name = "NguoiChoi" + (char)('A' + i % 26) + (i >= 26 ? "2" : ""),
                    value = 150 - i / 3, reachedAt = 1795440780000 - 3600000L * i });
            s.rankLists.Add(top);
            var clans = new HudState.RankList();
            foreach (var cl in new[] { ("SuQuanA", 11), ("SuQuanB", 9), ("SuQuanC", 8), ("SuQuanD", 5) })
                clans.rows.Add(new HudState.RankRow { rank = clans.rows.Count + 1, name = cl.Item1, value = cl.Item2 });
            s.rankLists.Add(clans);
            var chau = new HudState.RankList();
            foreach (string n in new[] { "Hồng Giang", "Vân Sơn", "Thanh Khê", "Lạc Cốc", "Luyện Ngục", "Bạch Nham" })
                chau.rows.Add(new HudState.RankRow { rank = chau.rows.Count + 1, name = n + ": chưa có chủ" });
            s.rankLists.Add(chau);
            s.rankTab = 0;
        }

        static void Chat(HudState s)
        {
            s.chatLines.Clear();
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatWorld, name = "NguoiChoiA", text = "ai đi Bạch Hổ không" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatSystem, text = "Bạch Hổ sẽ xuất hiện lúc 21:00" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatNear, name = "NguoiChoiB", text = "chào cả nhà" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatClan, name = "NguoiChoiC", text = "tối nay tranh châu nhé" });
        }
    }
}
