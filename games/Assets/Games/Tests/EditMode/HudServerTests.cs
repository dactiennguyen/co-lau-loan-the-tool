using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Quest;
using Games.Core.Smith;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary><see cref="RemoteWorldSource"/> (bước 3, chế độ Online): dữ liệu server vào HudState, thao tác thành gói gửi server.</summary>
    public class HudServerTests
    {
        sealed class Rig
        {
            public readonly PacketRouter Router = new PacketRouter();
            public readonly List<(int op, byte[] payload)> Sent = new List<(int, byte[])>();
            public readonly RemoteCharacter Character;
            public readonly RemoteWorldSource Source;

            public Rig()
            {
                Character = new RemoteCharacter(Router, (op, p) =>
                {
                    Sent.Add((op, p));
                    return true;
                });
                Source = new RemoteWorldSource(Character, null);
            }

            public void Push(int op, byte[] payload) => Router.Dispatch(new Frame(op, payload));
        }

        static int FirstWith(System.Func<ItemDef, bool> pick)
        {
            foreach (ItemDef d in ItemArt.Catalog.All)
                if (pick(d)) return d.id;
            Assert.Inconclusive("Không có món phù hợp trong catalog");
            return -1;
        }

        static CharacterInfo Info() => new CharacterInfo
        {
            Character = new CharacterBlock { Name = "Kiếm Khách", Element = 1, Level = 12, Appearance = new byte[6] },
            Exp = 50, ExpNext = 200, Hp = 150, MaxHp = 300, Xu = 98_765, Kim = 55, Potential = 3, SkillPoints = 2,
            Attributes = new uint[] { 40, 11, 22, 33 }, Attack = 70, Defense = 20, Accuracy = 15, Evasion = 9, Crit = 6,
            GoldBar = 8650, GoldBarCap = 10_000,
        };

        [Test]
        public void Fame_and_title_fill_the_stats_and_the_worn_row_before_the_book_arrives()
        {
            // docs/rules/arena.md#danh-hiệu: danh vọng dòng 6 cột trái; chưa có gói Titles thì sổ tạm có dòng đang đeo của CharacterInfo.
            var rig = new Rig();
            CharacterInfo info = Info();
            info.Fame = 1234;
            info.Title = 726;
            info.TitleUntil = GameClock.UtcNowMs + 3L * 86_400_000;
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(info));
            var s = new HudState();
            var c = new CharacterRecord { name = "cũ", level = 1, appearance = new Appearance() };
            rig.Source.Apply(s, c);
            Assert.AreEqual(11, s.Character.Stats.Count);
            Assert.AreEqual(new KeyValuePair<string, string>("Danh Vọng", "1234"), s.Character.Stats[5]);
            Assert.AreEqual(new KeyValuePair<string, string>("Chí Mạng", "6%"), s.Character.Stats[10], "cột phải giữ 5 dòng");
            Assert.AreEqual(726, c.title, "danh hiệu trên đầu của mình");
            Assert.AreEqual((1, 726), (s.Titles.Entries.Count, s.Titles.Worn));
            TitleState.TitleEntry e = s.Titles.Entries[0];
            Assert.AreEqual((726, TitleState.ArenaGroup, true), (e.ItemId, e.Group, e.Owned));
            Assert.That(e.ExpiresMs, Is.InRange(3L * 86_400_000 - 60_000, 3L * 86_400_000));

            info.Fame = 0;
            info.Title = 0;
            info.TitleUntil = 0;
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(info));
            rig.Source.Apply(s, c);
            Assert.AreEqual((0, 0, -1), (c.title, s.Titles.Entries.Count, s.Titles.Worn), "hết danh hiệu: sổ rỗng, trên đầu không có");
        }

        const long Day = 86_400_000, Hour = 3_600_000;

        static TitleBook Book(long serverNow, int worn, params (int title, long until)[] rows)
        {
            var book = new TitleBook { ServerNowMs = serverNow, Worn = worn };
            foreach ((int title, long until) in rows) book.Rows.Add(new TitleRow { Title = title, UntilMs = until });
            return book;
        }

        static (int id, long left)[] Rows(HudState s) => s.Titles.Entries.ConvertAll(e => (e.ItemId, e.ExpiresMs)).ToArray();

        [Test]
        public void Title_book_lists_every_owned_title_with_time_left_by_the_server_clock()
        {
            // Giao thức 14: mỗi dòng của gói Titles là một danh hiệu đã có; hạn còn lại theo giờ máy chủ trong gói, đồng hồ máy sai cũng đúng.
            const long server = 1_800_000_000_000, device = 5_000_000;
            var rig = new Rig();
            rig.Character.Now = () => device;
            CharacterInfo info = Info();
            info.Title = 726;
            info.TitleUntil = server + 30 * Day;
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(info));
            rig.Push(Opcodes.S2C.Titles, CharacterMessages.Titles(Book(server, 726, (723, server + 7 * Day), (726, server + 30 * Day))));
            Assert.AreEqual(device, rig.Character.Titles.ReceivedMs);

            var s = new HudState();
            RemoteWorldSource.ApplyTitle(s, rig.Character.Info, rig.Character.Titles, device + Hour);
            CollectionAssert.AreEqual(new[] { (723, 7 * Day - Hour), (726, 30 * Day - Hour) }, Rows(s));
            Assert.AreEqual(726, s.Titles.Worn);
            Assert.IsTrue(s.Titles.Entries.TrueForAll(e => e.Owned && e.Group == TitleState.ArenaGroup && e.Source == Games.Core.Text.L.T("titles.source.arena")));

            // Danh hiệu của bản làm lại không phải thẻ của Đấu Trường.
            RemoteWorldSource.ApplyTitle(s, rig.Character.Info, Book(server, 804, (804, server + Day)), device);
            Assert.AreEqual(Games.Core.Text.L.T("titles.source.card"), s.Titles.Entries.Find(e => e.ItemId == 804).Source);

            // Dòng quá hạn trên máy trước khi gói mới của server tới: không hiện.
            RemoteWorldSource.ApplyTitle(s, rig.Character.Info, rig.Character.Titles, device + 7 * Day);
            CollectionAssert.AreEqual(new[] { (726, 23 * Day) }, Rows(s));

            // Tháo: CharacterInfo không còn danh hiệu, gói Titles giữ đủ hai dòng, không dòng nào đang đeo.
            info.Title = 0;
            info.TitleUntil = 0;
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(info));
            rig.Push(Opcodes.S2C.Titles, CharacterMessages.Titles(Book(server, 0, (723, server + 7 * Day), (726, server + 30 * Day))));
            RemoteWorldSource.ApplyTitle(s, rig.Character.Info, rig.Character.Titles, device);
            Assert.AreEqual((2, -1), (s.Titles.Entries.Count, s.Titles.Worn));

            // Đeo 723: CharacterInfo về trước, gói Titles cũ (chưa dòng nào đang đeo) còn đó. Sổ giữ đủ hai dòng, chỉ đổi dòng đang đeo.
            info.Title = 723;
            info.TitleUntil = server + 7 * Day;
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(info));
            RemoteWorldSource.ApplyTitle(s, rig.Character.Info, rig.Character.Titles, device);
            CollectionAssert.AreEqual(new[] { (723, 7 * Day), (726, 30 * Day) }, Rows(s));
            Assert.AreEqual(723, s.Titles.Worn);

            // Tháo: CharacterInfo không còn danh hiệu, gói Titles cũ còn ghi đang đeo 723. Sổ giữ đủ hai dòng, không dòng nào đang đeo.
            rig.Push(Opcodes.S2C.Titles, CharacterMessages.Titles(Book(server, 723, (723, server + 7 * Day), (726, server + 30 * Day))));
            info.Title = 0;
            info.TitleUntil = 0;
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(info));
            RemoteWorldSource.ApplyTitle(s, rig.Character.Info, rig.Character.Titles, device);
            CollectionAssert.AreEqual(new[] { (723, 7 * Day), (726, 30 * Day) }, Rows(s));
            Assert.AreEqual(-1, s.Titles.Worn);

            // Dùng thẻ 725: CharacterInfo đã đeo 725, gói Titles cũ chưa có dòng đó. Thêm dòng theo CharacterInfo, đúng thứ tự mã.
            info.Title = 725;
            info.TitleUntil = server + 3 * Day;
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(info));
            RemoteWorldSource.ApplyTitle(s, rig.Character.Info, rig.Character.Titles, device);
            CollectionAssert.AreEqual(new[] { (723, 7 * Day), (725, 3 * Day), (726, 30 * Day) }, Rows(s));
            Assert.AreEqual(725, s.Titles.Worn);

            // Hết hạn giữa trận: gói Titles mới không còn dòng 725, CharacterInfo cũ còn ghi đang đeo. Không hiện lại dòng đã hết hạn.
            rig.Push(Opcodes.S2C.Titles, CharacterMessages.Titles(Book(server + 3 * Day, 0, (723, server + 7 * Day), (726, server + 30 * Day))));
            RemoteWorldSource.ApplyTitle(s, rig.Character.Info, rig.Character.Titles, device);
            CollectionAssert.AreEqual(new[] { (723, 4 * Day), (726, 27 * Day) }, Rows(s));
            Assert.AreEqual(-1, s.Titles.Worn);

            // Sổ rỗng.
            info.Title = 0;
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(info));
            rig.Push(Opcodes.S2C.Titles, CharacterMessages.Titles(Book(server, 0)));
            RemoteWorldSource.ApplyTitle(s, rig.Character.Info, rig.Character.Titles, device);
            Assert.AreEqual((0, -1), (s.Titles.Entries.Count, s.Titles.Worn));

            // Đăng xuất: quên sổ của nhân vật cũ.
            rig.Character.Reset();
            Assert.IsNull(rig.Character.Titles);
        }

        [Test]
        public void Opening_the_title_book_asks_the_server_and_wear_or_remove_send_title_wear()
        {
            var rig = new Rig();
            int changed = 0;
            rig.Character.Changed += () => changed++;
            var s = new HudState();
            rig.Source.OpenTitles(s);
            Assert.AreEqual(1, rig.Sent.Count);
            Assert.AreEqual((Opcodes.C2S.Titles, 0), (rig.Sent[0].op, rig.Sent[0].payload.Length));

            Assert.AreEqual("", rig.Source.WearTitle(s, 726));
            Assert.AreEqual(Opcodes.C2S.TitleWear, rig.Sent[1].op);
            CollectionAssert.AreEqual(new byte[] { 0x02, 0xd6 }, rig.Sent[1].payload);
            Assert.AreEqual("", rig.Source.WearTitle(s, -1), "Tháo");
            CollectionAssert.AreEqual(new byte[] { 0, 0 }, rig.Sent[2].payload);
            Assert.AreEqual(-1, s.Titles.Worn, "Online không đổi tại chỗ: chờ gói của server");

            // Gói Titles về: báo Changed để màn bản đồ đổ lại HUD và vẽ lại sổ đang mở.
            rig.Push(Opcodes.S2C.Titles, CharacterMessages.Titles(Book(1, 0)));
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void Server_sheet_bag_and_gear_fill_the_hud()
        {
            Assume.That(ItemArt.Catalog, Is.Not.Null);
            int weapon = FirstWith(d => d.IsEquipment && ItemCatalog.EquipKind(d.type) == 4 && d.durability > 0);
            int potion = FirstWith(d => !d.IsEquipment && d.Stackable && d.id > 4);
            var rig = new Rig();
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(Info()));
            rig.Push(Opcodes.S2C.Bag, CharacterMessages.Bag(48, new[]
            {
                new ItemRow { Slot = 0, ItemId = (uint)potion, Name = "x", Quantity = 7 },
                new ItemRow { Slot = 3, ItemId = 10002, Name = "Búa Sửa Chữa", Quantity = 2 },
                new ItemRow { Slot = 4, ItemId = 3, Name = "Kiếm gỗ", Quantity = 1 },
                new ItemRow { Slot = 5, ItemId = 1, Name = "Bình máu nhỏ", Quantity = 1 },
            }));
            rig.Push(Opcodes.S2C.Equipment, CharacterMessages.Equipment(new[]
            {
                new ItemRow { Slot = 0, ItemId = (uint)weapon, Name = "y", Plus = 5, Element = 4, Quality = Quality.Precious, Locked = true },
                new ItemRow { Slot = 3, ItemId = 8_765_432, Name = "Giày lạ" },
                new ItemRow { Slot = 5, ItemId = 8_765_433, Name = "Dây chuyền lạ" },
            }));
            rig.Push(Opcodes.S2C.Durability, CharacterMessages.Durability(new[]
            {
                new DurabilityRow(DurabilityRow.Worn, 0, 0, 60), new DurabilityRow(DurabilityRow.Bag, 4, 30, 60),
            }));

            var s = new HudState();
            var c = new CharacterRecord { name = "cũ", level = 1, appearance = new Appearance() };
            rig.Source.Apply(s, c);

            Assert.AreEqual((150L, 300L, 25f), (s.Character.Hp, s.Character.MaxHp, s.Character.ExpPercent));
            Assert.AreEqual((8650L, 10_000L), (s.Character.GoldBar, s.Character.GoldBarCap), "thanh vàng của CharacterInfo (giao thức 15)");
            Assert.AreEqual((98_765L, 55L), (s.Money.Xu, s.Money.Kim));
            Assert.AreEqual((3, 2), (s.Character.Potential, s.Character.SkillPoints));
            CollectionAssert.AreEqual(new[] { 40, 22, 11, 33 }, s.Character.Attributes, "client: Cường Lực, Nội Lực, Thân Pháp, Thể Lực");
            Assert.AreEqual(AttributeSpec.Names[1], "Nội Lực");
            Assert.Contains(new KeyValuePair<string, string>("Chí Mạng", "6%"), s.Character.Stats);
            Assert.AreEqual(("Kiếm Khách", 12, 1), (c.name, c.level, c.element));

            Assert.AreEqual(48, s.Items.BagOpen);
            Assert.AreEqual(6, s.Items.Bag.Count);
            Assert.AreEqual(potion, s.Items.Bag[0].ItemId);
            Assert.AreEqual(Quality.None, s.Items.Bag[0].Quality, "đồ không phải trang bị: không phẩm chất");
            Assert.IsNull(s.Items.Bag[1]);
            Assert.AreEqual(2, s.Items.Bag[3].ItemId, "10002 của server là mã 2 của game");
            Assert.AreEqual(ServerItemIds.ServerOnlyBase + 3, s.Items.Bag[4].ItemId, "đồ mẫu 1–4 của server: mã riêng");
            Assert.AreEqual("Kiếm gỗ", ItemArt.Catalog.Name(s.Items.Bag[4].ItemId), "hiện tên server gửi");
            ItemDef sword = ItemArt.Catalog.Get(s.Items.Bag[4].ItemId);
            CollectionAssert.Contains(ItemSlotRules.Actions(sword.type, false, false), ItemAction.Equip, "đồ mẫu Kiếm gỗ mặc được");
            Assert.AreEqual((30, 60), (s.Items.Bag[4].Durability, s.Items.Bag[4].MaxDurabilityOf(sword)), "độ bền tối đa của server");
            CollectionAssert.Contains(ItemSlotRules.Actions(ItemArt.Catalog.Get(s.Items.Bag[5].ItemId).type, false, false), ItemAction.Use,
                "đồ mẫu Bình máu nhỏ dùng được");
            foreach (int slot in new[] { 4, 5 })
                Assert.IsNotNull(ItemArt.Icon(ItemArt.Catalog.Get(s.Items.Bag[slot].ItemId).icon), $"đồ mẫu ô {slot} có icon");

            ItemStack worn = s.Items.Equipped[4];
            Assert.IsNotNull(worn, "vũ khí vào ô 4 của client");
            Assert.AreEqual((weapon, 5, 4, 2, true, 0), (worn.ItemId, worn.Plus, worn.Element, (int)worn.Quality, worn.Locked, worn.Durability));
            Assert.AreEqual(60, worn.MaxDurability);
            Assert.AreEqual(8_765_432, s.Items.Equipped[8]?.ItemId, "món lạ ở ô giày của server vào ô Giày (8) của client");
            Assert.AreEqual(8_765_433, s.Items.Equipped[9]?.ItemId, "món lạ ở ô dây chuyền vào ô Dây chuyền (9)");
            Assert.IsTrue(s.Items.BrokenEquip, "độ bền 0 là hỏng");
            Assert.Greater(c.weapon, 0, "hình vũ khí trên người");
        }

        [Test]
        public void Server_wing_slot_aura_and_hide_hat_dress_the_character()
        {
            Assume.That(ItemArt.Catalog, Is.Not.Null);
            int wing = FirstWith(d => d.type == WingSpec.ItemType && d.graphic > 0);
            int pet = FirstWith(d => d.type == PetSpec.ItemType && PetSpec.Valid(d.graphic));
            var rig = new Rig();
            CharacterInfo info = Info();
            info.Aura = 3;
            info.HideHat = true;
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(info));
            rig.Push(Opcodes.S2C.Equipment, CharacterMessages.Equipment(new[]
            {
                new ItemRow { Slot = 6, ItemId = (uint)pet, Name = "thú" },
                new ItemRow { Slot = 7, ItemId = (uint)wing, Name = "cánh" },
            }));
            var s = new HudState();
            var c = new CharacterRecord { appearance = new Appearance() };
            rig.Source.Apply(s, c);

            int wingKind = ItemCatalog.EquipKind(WingSpec.ItemType);
            Assert.AreEqual(wing, s.Items.Equipped[wingKind]?.ItemId, "cánh vào ô Cánh của Bản thân");
            Assert.AreEqual(pet, s.Items.Equipped[ItemCatalog.EquipKind(PetSpec.ItemType)]?.ItemId, "thú cùng lúc");
            Assert.AreEqual(ItemArt.Catalog.Get(wing).graphic, c.wing);
            Assert.IsTrue(c.flies, "có cánh thì bay");
            Assert.AreEqual(ItemArt.Catalog.Get(pet).graphic, c.pet);
            Assert.AreEqual((3, true), (c.aura, c.hideHat));

            Assert.AreEqual("", rig.Source.Unequip(s, c, wingKind));
            Assert.AreEqual((Opcodes.C2S.Unequip, 7), (rig.Sent[0].op, (int)rig.Sent[0].payload[0]), "cởi cánh: ô 7 của server");

            rig.Push(Opcodes.S2C.Equipment, CharacterMessages.Equipment(new[] { new ItemRow { Slot = 7, ItemId = 8_765_434, Name = "Cánh lạ" } }));
            rig.Source.Apply(s, c);
            Assert.AreEqual(8_765_434, s.Items.Equipped[wingKind]?.ItemId, "món lạ ở ô 7 của server vào ô Cánh");
        }

        [Test]
        public void Server_costume_packet_sets_terms_and_the_hide_box()
        {
            Assume.That(ItemArt.Catalog, Is.Not.Null);
            var rig = new Rig();
            var s = new HudState();
            var c = new CharacterRecord { appearance = new Appearance() };
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(Info()));
            rig.Push(Opcodes.S2C.Bag, CharacterMessages.Bag(42, new[]
            {
                new ItemRow { Slot = 0, ItemId = 800, Name = "Ninja Ảnh Sát" }, new ItemRow { Slot = 1, ItemId = 801, Name = "Lãng Khách Samurai" },
                new ItemRow { Slot = 2, ItemId = 802, Name = "Rương Cải Trang", Quantity = 4 },
            }));
            rig.Push(Opcodes.S2C.Equipment, CharacterMessages.Equipment(new[] { new ItemRow { Slot = 8, ItemId = 799, Name = "Thuyền Trưởng Hải Tặc" } }));
            rig.Source.Apply(s, c);
            int sheet = ItemArt.Catalog.Get(799).graphic;
            Assert.IsFalse(s.Items.CostumeToggle, "server chưa gửi gói Costume: không có ô Ẩn Cải Trang");
            Assert.AreEqual(sheet, c.costume);
            c.hideCostume = true;
            rig.Source.HideCostume(s, c);
            Assert.AreEqual((0, false), (rig.Sent.Count, c.hideCostume), "server cũ: không gửi gói lạ");

            var state = new CostumeState();
            state.Rows.Add(new CostumeRow(DurabilityRow.Worn, 8, new CostumeTerm(CostumeTermKind.Until, 1_800_000_000_000)));
            state.Rows.Add(new CostumeRow(DurabilityRow.Bag, 1, new CostumeTerm(CostumeTermKind.Ended)));
            state.Rows.Add(new CostumeRow(DurabilityRow.Bag, 2, new CostumeTerm(CostumeTermKind.Ended)));
            rig.Push(Opcodes.S2C.Costume, CharacterMessages.Costume(state));
            rig.Source.Apply(s, c);
            Assert.IsTrue(s.Items.CostumeToggle);
            Assert.AreEqual(CostumeTermKind.Until, s.Items.Equipped[2].Term.Kind);
            Assert.AreEqual((CostumeTermKind.Forever, CostumeTermKind.Ended), (s.Items.Bag[0].Term.Kind, s.Items.Bag[1].Term.Kind));
            Assert.AreEqual(CostumeTermKind.Forever, s.Items.Bag[2].Term.Kind, "dòng cũ trỏ vào ô nay chứa món khác: bỏ qua");
            Assert.IsFalse(s.Items.BrokenEquip);

            c.hideCostume = true;
            rig.Source.HideCostume(s, c);
            Assert.AreEqual((Opcodes.C2S.HideCostume, 1), (rig.Sent[0].op, (int)rig.Sent[0].payload[0]));
            Assert.AreEqual(0, c.costume, "ẩn ngay, không đợi trả lời");

            rig.Character.Reset();
            Assert.IsNull(rig.Character.Costume, "đăng xuất: quên gói của nhân vật cũ");
        }

        [Test]
        public void Use_many_waits_for_the_server_flag()
        {
            var rig = new Rig();
            var s = new HudState();
            Assert.IsFalse(rig.Source.CanUseMany, "server cũ: không có cờ");
            rig.Source.UseMany(s, 5, 3);
            Assert.AreEqual(0, rig.Sent.Count, "server cũ: không gửi gói lạ");

            rig.Push(Opcodes.S2C.SmithFeatures, SmithMessages.Features(SmithMessages.FeatureAutoStones));
            Assert.IsFalse(rig.Source.CanUseMany, "chỉ bit Tự chọn đá");
            rig.Push(Opcodes.S2C.SmithFeatures, SmithMessages.Features(SmithMessages.FeatureAutoStones | SmithMessages.FeatureUseMany));
            Assert.IsTrue(rig.Source.CanUseMany);
            rig.Source.UseMany(s, 5, 3);
            Assert.AreEqual(Opcodes.C2S.UseMany, rig.Sent[0].op);
            CollectionAssert.AreEqual(CharacterMessages.UseMany(5, 3), rig.Sent[0].payload);

            rig.Character.Reset();
            Assert.IsFalse(rig.Source.CanUseMany, "đăng xuất: đợi cờ của phiên mới");
        }

        [Test]
        public void Stats_toggle_waits_for_the_server_and_follows_only_the_own_flag()
        {
            var rig = new Rig();
            var s = new HudState();
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(Info()));
            rig.Push(Opcodes.S2C.SelfId, CharacterMessages.SelfId(100_001_002));
            rig.Source.Apply(s, null);
            Assert.IsFalse(s.Character.StatsToggle, "server cũ: không có ô Ẩn Chỉ Số");
            rig.Source.HideStats(s, true);
            Assert.AreEqual((0, false), (rig.Sent.Count, s.Character.StatsHidden), "server cũ: không gửi gói lạ");

            rig.Push(Opcodes.S2C.StatsHidden, CharacterMessages.StatsHidden(7, true));
            rig.Source.Apply(s, null);
            Assert.IsFalse(s.Character.StatsToggle, "gói của người đang xem, không phải của mình");

            rig.Push(Opcodes.S2C.StatsHidden, CharacterMessages.StatsHidden(1002, false));
            rig.Source.Apply(s, null);
            Assert.AreEqual((true, false), (s.Character.StatsToggle, s.Character.StatsHidden));
            rig.Source.HideStats(s, true);
            Assert.IsTrue(s.Character.StatsHidden, "đổi dấu tích ngay");
            Assert.AreEqual((Opcodes.C2S.HideStats, 1), (rig.Sent[0].op, (int)rig.Sent[0].payload[0]));
            rig.Push(Opcodes.S2C.StatsHidden, CharacterMessages.StatsHidden(1002, true));
            rig.Source.Apply(s, null);
            Assert.IsTrue(s.Character.StatsHidden);

            rig.Character.Reset();
            Assert.IsNull(rig.Character.StatsHidden, "đăng xuất: quên cờ của nhân vật cũ");
        }

        [Test]
        public void A_costume_in_the_mail_keeps_the_days_in_its_name()
        {
            Assume.That(ItemArt.Catalog, Is.Not.Null);
            Assert.AreEqual("Ninja Ảnh Sát (7 ngày)", RemoteWorldSource.Stack(new ItemRow { ItemId = 800, Name = "Ninja Ảnh Sát (7 ngày)" }, null).Named);
            Assert.AreEqual("", RemoteWorldSource.Stack(new ItemRow { ItemId = 800, Name = "Ninja Ảnh Sát" }, null).Named);
            Assert.AreEqual("", RemoteWorldSource.Stack(new ItemRow { ItemId = 802, Name = "Rương Cải Trang (x)" }, null).Named, "chỉ cải trang");
        }

        [Test]
        public void An_unknown_server_item_learns_that_it_stacks()
        {
            Assume.That(ItemArt.Catalog, Is.Not.Null);
            ItemCatalog cat = ItemArt.Catalog;
            Assert.AreEqual(1, cat.Remember(8_765_499, "Món lạ", false).stack);
            Assert.AreEqual(999, cat.Remember(8_765_499, "Món lạ", true).stack, "lần sau thấy cả chồng");
            int known = FirstWith(d => !d.Stackable);
            Assert.AreEqual(1, cat.Remember(known, "x", true).stack, "món có trong bảng của game giữ nguyên");
        }

        [Test]
        public void Hud_actions_become_server_packets()
        {
            Assume.That(ItemArt.Catalog, Is.Not.Null);
            int weapon = FirstWith(d => d.IsEquipment && ItemCatalog.EquipKind(d.type) == 4);
            var rig = new Rig();
            rig.Push(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(Info()));
            rig.Push(Opcodes.S2C.Equipment, CharacterMessages.Equipment(new[] { new ItemRow { Slot = 0, ItemId = (uint)weapon, Name = "y" } }));
            var s = new HudState();
            var c = new CharacterRecord { appearance = new Appearance() };
            rig.Source.Apply(s, c);

            Assert.AreEqual("", rig.Source.Equip(s, c, 7));
            Assert.AreEqual("", rig.Source.Unequip(s, c, 4));
            Assert.AreEqual("", rig.Source.Repair(s, 4));
            Assert.AreEqual("", rig.Source.RepairBag(s, 2));
            Assert.AreEqual("", rig.Source.Use(s, 1));
            Assert.AreEqual("", rig.Source.Drop(s, 6));
            rig.Source.Sort(s);
            Assert.AreEqual("", rig.Source.AddPoints(s, 1, 2), "Nội Lực của client");
            Assert.AreEqual(AttributeSpec.NoPoints, rig.Source.AddPoints(s, 0, 9), "quá số điểm: báo ngay, không gửi");
            Assert.AreEqual(RemoteWorldSource.NotConnected, rig.Source.Open(s, 0));
            c.hideHat = true;
            rig.Source.HideHat(c);
            Assert.AreEqual("", rig.Source.EndExpLock(s));

            var want = new List<(int, byte[])>
            {
                (Opcodes.C2S.Equip, new byte[] { 7 }),
                (Opcodes.C2S.Unequip, new byte[] { 0 }),
                (Opcodes.C2S.Repair, new byte[] { 0, 0 }),
                (Opcodes.C2S.Repair, new byte[] { 1, 2 }),
                (Opcodes.C2S.UseItem, new byte[] { 1 }),
                (Opcodes.C2S.DropItem, new byte[] { 6 }),
                (Opcodes.C2S.SortBag, new byte[0]),
                (Opcodes.C2S.AddPoints, new byte[] { 2, 0, 2 }),
                (Opcodes.C2S.HideHat, new byte[] { 1 }),
                (Opcodes.C2S.EndEffect, new byte[] { 2 }),
            };
            Assert.AreEqual(want.Count, rig.Sent.Count);
            for (int i = 0; i < want.Count; i++)
            {
                Assert.AreEqual(want[i].Item1, rig.Sent[i].op, $"gói {i}");
                CollectionAssert.AreEqual(want[i].Item2, rig.Sent[i].payload, $"dữ liệu gói {i}");
            }
        }

        [Test]
        public void Server_skills_fill_the_tree_and_upgrade_sends_learn_skill()
        {
            var rig = new Rig();
            var s = new HudState();
            s.Skills.Add(new Games.Core.Skills.OwnedSkill(2000, 5, 9));
            rig.Source.Apply(s, null);
            Assert.AreEqual(2000, s.Skills[0].Id, "chưa có gói Skills: giữ nguyên");

            rig.Push(Opcodes.S2C.Skills, CharacterMessages.Skills(new[]
            {
                new SkillRow { Id = 1000, Level = 2, MaxLevel = 20, Mana = 12 },
                new SkillRow { Id = 1001, Requires = 1000, Level = 0, MaxLevel = 20, Mana = 15 },
            }));
            rig.Source.Apply(s, null);
            Assert.AreEqual(2, s.Skills.Count);
            Assert.AreEqual((1000, 2, 12), (s.Skills[0].Id, s.Skills[0].Level, s.Skills[0].Mana));
            Assert.AreEqual((1001, 0, 0), (s.Skills[1].Id, s.Skills[1].Level, s.Skills[1].Mana), "chưa học: không có nội lực");

            Assert.AreEqual("", rig.Source.UpgradeSkill(s, 1001, 1));
            Assert.AreEqual(1, rig.Sent.Count, "một gói một cấp");
            Assert.AreEqual(Opcodes.C2S.LearnSkill, rig.Sent[0].op);
            CollectionAssert.AreEqual(new byte[] { 0, 0, 3, 0xE9 }, rig.Sent[0].payload);
            Assert.AreEqual(1001, s.Skills[1].Id);
            Assert.AreEqual(0, s.Skills[1].Level, "cấp chỉ đổi khi server gửi Skills");
        }

        [Test]
        public void Opening_a_panel_tells_the_server_for_the_newbie_quest()
        {
            var rig = new Rig();
            rig.Source.OpenedPanel(Panels.Guide);
            rig.Source.OpenedPanel(Panels.Stats);
            Assert.AreEqual(2, rig.Sent.Count);
            Assert.AreEqual((Opcodes.C2S.OpenPanel, Opcodes.C2S.OpenPanel), (rig.Sent[0].op, rig.Sent[1].op));
            CollectionAssert.AreEqual(new byte[] { 0 }, rig.Sent[0].payload);
            CollectionAssert.AreEqual(new byte[] { 2 }, rig.Sent[1].payload);
        }
    }
}
