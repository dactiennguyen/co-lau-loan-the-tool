using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] MockScreens =
        {
            "mock-world", "mock-world-male", "mock-self", "mock-self-fx", "mock-self-quality", "mock-item", "mock-item-epic", "mock-item-set", "mock-item-worn", "mock-item-phone", "mock-item-potion", "mock-equip", "mock-mail",
            "mock-bag-actions", "mock-item-ring", "mock-item-repair", "mock-item-title", "mock-item-stone", "mock-item-egg", "mock-item-pet-chest", "mock-item-worn-repair",
            "mock-ask-bind", "mock-ask-open", "mock-ask-drop", "mock-ask-repair", "mock-open-many", "mock-use-many",
            "mock-self-stats", "mock-quests", "mock-titles", "mock-market", "mock-welfare", "mock-ranking", "mock-notice", "mock-notice-2", "mock-notice-long", "mock-friends-delete", "mock-toast", "mock-toast3", "mock-toast-tall", "mock-toast-repeat",
            "mock-market-sell", "mock-market-sell-empty", "mock-market-sell-info", "mock-market-raoban", "mock-market-raoban-one", "mock-self-add", "mock-mail-many", "mock-mail-sent", "mock-mail-send", "mock-mail-send-quantity", "mock-mail-send-empty",
            "mock-self-focus", "mock-self-focus-worn", "mock-market-detail", "mock-market-detail-mine", "mock-market-search", "mock-market-kim-only",
            "mock-market-raoban-kim", "mock-market-detail-kim", "mock-market-buy-kim", "mock-market-selling",
            "mock-whisper", "mock-self-plus20", "mock-self-plus20-scroll", "mock-self-costume", "mock-self-costume-ninja", "mock-self-costume-samurai", "mock-item-costume", "mock-item-costume-ended", "mock-item-costume-new", "mock-item-costume-chest",
            "mock-exp-potion", "mock-exp-potion-info",
        };

        const int SlotFxTicks = 6;

        /// <summary>Bình Kinh Nghiệm Nhỏ, Lớn của "mock-exp-potion".</summary>
        static readonly int[] ExpPotions = { 919, 920 };

        static async Task<bool> MockAt(GameApp app, LocalAuthService auth, string name)
        {
            if (!MockScreens.Contains(name)) return false;
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            MockWorld.Forget(hud.State);
            hud.CloseAll();
            foreach (UiModal m in UnityEngine.Object.FindObjectsOfType<UiModal>()) UnityEngine.Object.Destroy(m.gameObject);
            foreach (UiToast t in UnityEngine.Object.FindObjectsOfType<UiToast>()) UnityEngine.Object.Destroy(t.gameObject);
            await Task.Delay(100);
            await WorldAt(app, auth, name == "mock-world-male" ? "M1+x=520+y=600+gender=0" : "M1+x=520+y=600+gender=1");
            hud.SetQuickRowOpen(true, true);
            hud.Refresh();
            Transform root = screen.Root;
            switch (name)
            {
                case "mock-world":
                case "mock-world-male":
                    break;
                case "mock-self":
                    hud.Open("self");
                    break;
                case "mock-self-fx":
                {
                    hud.Open("self");
                    await Task.Delay(400);
                    Vector2Int size = Size();
                    await Capture(app, size.x, size.y, Path.Combine(OutputDir, name + "-a.png"));
                    GameClock.Freeze(FrozenSeconds + (SlotFxTicks + 0.5) * Games.Core.Map.PhysicsSpec.Tick);
                    break;
                }
                case "mock-self-quality":
                    MockWorld.QualityRow(hud.State, app.Character.element);
                    hud.Open("self");
                    break;
                case "mock-item-epic":
                    MockWorld.QualityRow(hud.State, app.Character.element);
                    hud.Open("self");
                    ClickDeep(root, "Item 9");
                    break;
                case "mock-item-set":
                    MockWorld.SetRow(hud.State, app.Character.element);
                    hud.Open("self");
                    ClickDeep(root, "Item 0");
                    await Task.Delay(100);
                    FindDeep(root, "ItemInfo").GetComponentInChildren<UnityEngine.UI.ScrollRect>().verticalNormalizedPosition = 0;
                    break;
                case "mock-item":
                    hud.Open("self");
                    ClickDeep(root, "Item 14");
                    break;
                // Vũ khí 151 ở +16…+20 trong túi (hàng đầu và hàng hai), đang cầm cây +20.
                case "mock-self-plus20":
                case "mock-self-plus20-scroll":
                {
                    Games.Core.Items.ItemStack Weapon(int id, int plus) => new Games.Core.Items.ItemStack
                        { ItemId = id, Plus = plus, Durability = 200, Locked = true, Quality = Games.Core.Common.Quality.Epic, Element = 4, Uid = "mock-plus-" + id + "-" + plus };
                    for (int i = 0; i < 5; i++) hud.State.Items.Bag.Insert(i, Weapon(738 + i, 16 + i));
                    for (int i = 0; i < 4; i++) hud.State.Items.Bag.Insert(12 + i * 2, Weapon(743 - i, 20 - i));
                    hud.State.Items.Equipped[4] = Weapon(743, 20);
                    bool scrolled = name == "mock-self-plus20-scroll";
                    if (scrolled) hud.State.Items.BagOpen = 90;
                    hud.Open("self");
                    if (scrolled) FindDeep(root, "BagGrid").GetComponentInChildren<UnityEngine.UI.ScrollRect>().verticalNormalizedPosition = 0.9f;
                    break;
                }
                // Cải trang 799 đang mặc (còn 6 ngày), 800 đã hết hạn và 801 chưa mặc lần nào ở đầu túi; -item: bảng chi tiết của món đang mặc, -ended: của 800, -new: của 801, -chest: Rương Thiên Diện 803.
                case "mock-self-costume":
                case "mock-self-costume-ninja":
                case "mock-self-costume-samurai":
                case "mock-item-costume":
                case "mock-item-costume-ended":
                case "mock-item-costume-new":
                case "mock-item-costume-chest":
                {
                    var until = new Games.Core.Items.CostumeTerm(Games.Core.Items.CostumeTermKind.Until, GameClock.UtcNowMs + 6L * 86_400_000 + 5L * 3_600_000 + 12L * 60_000 + 33_000);
                    var ended = new Games.Core.Items.CostumeTerm(Games.Core.Items.CostumeTermKind.Ended);
                    hud.State.Items.Equipped[2] = new Games.Core.Items.ItemStack { ItemId = name.EndsWith("ninja") ? 800 : name.EndsWith("samurai") ? 801 : 799, Durability = -1, Plus = 8, Locked = true, Quality = Games.Core.Common.Quality.Epic, Term = until }
                        .Stat(15, 10).Stat(14, 8).Stat(11, 5);
                    hud.State.Items.Bag.Insert(0, new Games.Core.Items.ItemStack { ItemId = 803, Durability = -1, Quantity = 1 });
                    hud.State.Items.Bag.Insert(0, new Games.Core.Items.ItemStack { ItemId = 802, Durability = -1, Quantity = 2 });
                    hud.State.Items.Bag.Insert(0, new Games.Core.Items.ItemStack { ItemId = 801, Durability = -1, Term = new Games.Core.Items.CostumeTerm(Games.Core.Items.CostumeTermKind.Days, 7) }
                        .Stat(15, 4).Stat(14, 3).Stat(11, 2));
                    hud.State.Items.Bag.Insert(0, new Games.Core.Items.ItemStack { ItemId = 800, Durability = -1, Plus = 3, Locked = true, Term = ended });
                    hud.State.Items.CostumeToggle = true;
                    MockWorld.Dress(hud.State, app.Character);
                    hud.Refresh();
                    hud.Open("self");
                    if (name == "mock-item-costume") ClickDeep(root, "Worn 2");
                    if (name == "mock-item-costume-ended") ClickDeep(root, "Item 0");
                    if (name == "mock-item-costume-new") ClickDeep(root, "Item 1");
                    if (name == "mock-item-costume-chest") ClickDeep(root, "Item 3");
                    break;
                }
                case "mock-item-worn":
                    hud.Open("self");
                    ClickDeep(root, "Worn 4");
                    break;
                case "mock-item-phone":
                    hud.State.Items.Equipped[4] = new Games.Core.Items.ItemStack { ItemId = 286, Element = 2, Plus = 6, Quality = Games.Core.Common.Quality.Rare, Durability = 34, Locked = true, Uid = "mock-phone-286" }
                        .Stat(5, 62).Stat(2, 41).Stat(3, 39);
                    app.Character.level = 121;
                    hud.Open("self");
                    ClickDeep(root, "Worn 4");
                    break;
                case "mock-notice":
                    UiKit.Notice(root, "Bạn đã nhận được 30.000 Xu từ thư.");
                    break;
                case "mock-notice-2":
                    UiKit.Notice(root, "Cờ Lau Loạn Thế\nChính thức Open Beta vào 12h ngày 20/11");
                    break;
                case "mock-notice-long":
                    // Câu dài tự xuống dòng (player-menu-ui.md, com.mh.sqlp trường b).
                    UiKit.Notice(root, "Bạn đang ở bật chế độ chặn khiêu chiến. Bạn không thể chiến đấu ngay lúc này. Hãy tắt chế độ chặn khiêu chiến để chiến đấu nào! (Hướng dẫn: Bạn hãy chọn Menu > Hỗ trợ > Cài đặt)");
                    break;
                case "mock-friends-delete":
                    // docs/app/hud-windows.md#bạn-bè-comgesqbe
                    hud.Open("friends");
                    await Task.Delay(100);
                    ClickDeep(root, "Row 0");
                    await Task.Delay(100);
                    ClickDeep(root, "Xóa");
                    break;
                case "mock-toast":
                    UiKit.Toast(root, "Đã trang bị Thanh Lam Đao");
                    break;
                case "mock-whisper":
                {
                    // Hộp "Chat với X" (WhisperBox), mở như "Chat với" của cửa sổ Bạn bè.
                    hud.Open("friends");
                    var windows = (HudWindows)typeof(WorldHud).GetField("_windows", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(hud);
                    windows.WhisperBox(root, 1, "Hoa Mai");
                    break;
                }
                case "mock-toast3":
                    UiKit.Toast(root, "Đã trang bị Thanh Lam Đao");
                    UiKit.Toast(root, "Nhận được 30.000 Xu");
                    UiKit.Toast(root, "Hết điểm tiềm năng!");
                    break;
                case "mock-toast-repeat":
                    for (int i = 0; i < 3; i++)
                    {
                        if (i > 0) await Task.Delay(150);
                        UiKit.Toast(root, "Hãy lại gần Kẻ Gây Rối để thách đấu");
                    }
                    break;
                case "mock-toast-tall":
                    UiKit.Toast(root, "Đã trang bị Thanh Lam Đao");
                    UiKit.Toast(root, string.Join("\n", System.Linq.Enumerable.Repeat("Dòng thông báo thử kẹp mép", 16)));
                    break;
                case "mock-bag-actions":
                    MockWorld.ActionRow(hud.State, app.Character.element);
                    hud.Open("self");
                    break;
                case "mock-item-ring":
                case "mock-item-repair":
                case "mock-item-title":
                case "mock-item-stone":
                case "mock-item-egg":
                case "mock-item-pet-chest":
                case "mock-ask-bind":
                case "mock-ask-open":
                case "mock-ask-drop":
                case "mock-ask-repair":
                case "mock-open-many":
                case "mock-use-many":
                {
                    MockWorld.ActionRow(hud.State, app.Character.element);
                    // Một quả: câu hỏi "Đập 1 …" của game gốc; nhiều quả: hộp chọn số món của bản làm lại.
                    if (name == "mock-ask-open")
                    {
                        var bag = hud.State.Items.Bag;
                        for (int i = 0; i < bag.Count; i++)
                            if (i != 4 && bag[i] != null && bag[i].ItemId == bag[4].ItemId) bag[i] = null;
                        bag[4].Quantity = 1;
                    }
                    // 5 Tăng Kinh Nghiệm ở ô 4: Sử dụng hỏi số món (game-server/docs/rules/items.md#dùng-nhiều).
                    if (name == "mock-use-many")
                        hud.State.Items.Bag[4] = new Games.Core.Items.ItemStack { ItemId = 7, Quantity = 5 };
                    // Rương Thú Cưng (744) ở ô 4, Rương Thần Thú (745) ở ô 5 (project đặt 11/12).
                    if (name == "mock-item-pet-chest")
                    {
                        var bag = hud.State.Items.Bag;
                        bag[4] = new Games.Core.Items.ItemStack { ItemId = 744, Quantity = 1, Locked = true };
                        bag[5] = new Games.Core.Items.ItemStack { ItemId = 745, Quantity = 2, Locked = true };
                    }
                    hud.Open("self");
                    (int slot, string press) = ActionCase(name);
                    ClickDeep(root, "Item " + slot);
                    if (press != null)
                    {
                        await Task.Delay(100);
                        ClickDeep(FindDeep(root, "ItemInfo"), press);
                    }
                    break;
                }
                case "mock-item-worn-repair":
                    hud.State.Items.Equipped[5].Durability = 21;
                    hud.Open("self");
                    ClickDeep(root, "Worn 5");
                    break;
                case "mock-item-potion":
                    hud.Open("self");
                    ClickDeep(root, "Item 0");
                    break;
                // Bình Kinh Nghiệm Nhỏ, Lớn ở hai ô đầu (túi mẫu đã kín ô mở); "-info" chạm sẵn bình lớn.
                case "mock-exp-potion":
                case "mock-exp-potion-info":
                    hud.Open("self");
                    hud.State.Items.Bag[0] = new Games.Core.Items.ItemStack { ItemId = ExpPotions[0], Quantity = 5, Locked = true };
                    hud.State.Items.Bag[1] = new Games.Core.Items.ItemStack { ItemId = ExpPotions[1], Quantity = 2, Locked = true };
                    hud.CloseAll();
                    hud.Open("self");
                    await Task.Delay(100);
                    if (name == "mock-exp-potion-info") ClickDeep(root, "Item 1");
                    break;
                case "mock-equip":
                    foreach (int slot in new[] { 12, 13, 14 })
                    {
                        hud.Open("self");
                        await Task.Delay(100);
                        ClickDeep(root, "Item " + slot);
                        ClickDeep(FindDeep(root, "ItemInfo"), "Trang bị");
                        await Task.Delay(100);
                    }
                    hud.CloseAll();
                    break;
                case "mock-mail":
                    hud.Open("mail");
                    ClickDeep(root, hud.State.Mail.Inbox[0].Title);
                    break;
                case "mock-mail-many":
                    hud.Open("mail");
                    ClickDeep(root, hud.State.Mail.Inbox.Find(m => m.Title == "Quà sự kiện mẫu").Title);
                    break;
                case "mock-mail-sent":
                    hud.Open("mail");
                    ClickDeep(root, "Thư đã gửi");
                    await Task.Delay(100);
                    if (hud.State.Mail.Sent.Count > 0) ClickDeep(root, hud.State.Mail.Sent[0].Title);
                    break;
                case "mock-mail-send-quantity":
                    hud.State.Mail.Attach.Clear();
                    hud.Open("mail");
                    ClickDeep(root, "Gửi thư");
                    await Task.Delay(100);
                    ClickDeep(FindDeep(root, "BagGrid"), "Item 3");
                    await Task.Delay(100);
                    ClickDeep(FindDeep(root, "ItemInfo"), Games.Core.Text.L.T("common.button.choose"));
                    break;
                case "mock-mail-send-empty":
                    foreach (Games.Core.Items.ItemStack it in hud.State.Items.Bag)
                        if (it != null) it.Locked = true;
                    hud.Open("mail");
                    ClickDeep(root, "Gửi thư");
                    break;
                case "mock-mail-send":
                    hud.State.Mail.To = "NguoiChoiA";
                    hud.State.Mail.Subject = "Gửi đá";
                    hud.State.Mail.Body = "Tặng bạn ít đá để nâng đồ.";
                    hud.State.Mail.Attach.Clear();
                    hud.State.Mail.Attach.Add((4, 10));
                    hud.State.Mail.Attach.Add((3, 3));
                    hud.Open("mail");
                    ClickDeep(root, "Gửi thư");
                    break;
                case "mock-market-raoban-kim":
                    // Bán bằng Kim (khác game gốc, chủ game chọn 13/12): Chọn món ở tab Bán, bấm nút Kim ở hàng chọn tiền, gõ giá 250.
                    hud.State.Items.Bag[4].Locked = false; // tab Bán chỉ hiện món không khoá
                    hud.Open("market-sell");
                    await Task.Delay(100);
                    ClickDeep(FindDeep(root, "BagGrid"), "Item 4");
                    await Task.Delay(100);
                    ClickDeep(FindDeep(root, "ItemInfo"), Games.Core.Text.L.T("common.button.choose"));
                    await Task.Delay(100);
                    ClickDeep(FindDeep(root, "CurrencyRow"), Games.Core.Text.L.T("common.currency.kim"));
                    await Task.Delay(100);
                    FindDeep(FindDeep(root, "SellDialog"), "Price").GetComponentInChildren<UnityEngine.UI.InputField>(true).text = "250";
                    break;
                case "mock-market-raoban":
                case "mock-market-raoban-one":
                case "mock-market-sell-info":
                    // Chạm món ở tab Bán: bảng chi tiết với nút Chọn (game gốc, 14-npc.md CT1), Chọn mở hộp Rao bán.
                    hud.State.Items.Bag[4].Locked = hud.State.Items.Bag[12].Locked = false; // tab Bán chỉ hiện món không khoá
                    hud.Open("market-sell");
                    await Task.Delay(100);
                    ClickDeep(FindDeep(root, "BagGrid"), name == "mock-market-raoban-one" ? "Item 12" : "Item 4");
                    if (name == "mock-market-sell-info") break;
                    await Task.Delay(100);
                    ClickDeep(FindDeep(root, "ItemInfo"), Games.Core.Text.L.T("common.button.choose"));
                    break;
                case "mock-market-sell-empty":
                    // Tab Bán khi cả túi là món khoá.
                    foreach (Games.Core.Items.ItemStack it in hud.State.Items.Bag)
                        if (it != null) it.Locked = true;
                    hud.Open("market-sell");
                    break;
                case "mock-self-focus":
                case "mock-self-focus-worn":
                    hud.Open("self");
                    await Task.Delay(100);
                    ClickDeep(root, name == "mock-self-focus" ? "Item 13" : "Worn 4");
                    await Task.Delay(100);
                    UnityEngine.Object.DestroyImmediate(FindDeep(root, "ItemInfo").gameObject);
                    break;
                case "mock-market-search":
                {
                    // Tìm, xếp (khác game gốc, yêu cầu người dùng 03/12): từ đầu của tên món giả đầu tiên, rồi bấm nút xếp một lần (Giá tăng).
                    string first = hud.State.Market.Items.Count > 0 ? hud.State.Market.Items[0].Name : "";
                    hud.State.Market.Query = hud.State.Market.Draft = first.Split(' ')[0];
                    hud.Open("market");
                    await Task.Delay(100);
                    ClickDeep(root, "SearchSort");
                    break;
                }
                case "mock-market-kim-only":
                    // Nút lọc tiền bấm hai lần: Chỉ Xu rồi Chỉ Kim.
                    hud.Open("market");
                    await Task.Delay(100);
                    ClickDeep(root, "SearchCurrency");
                    await Task.Delay(100);
                    ClickDeep(root, "SearchCurrency");
                    break;
                case "mock-market-buy-kim":
                    // Hỏi lại trước khi mua tin Kim: "Mua … với giá 350 Kim?" (món thứ 3 của chợ giả là tin Kim).
                    hud.Open("market");
                    await Task.Delay(100);
                    ClickDeep(FindDeep(root, "Rows"), "Item 2");
                    await Task.Delay(100);
                    ClickDeep(FindDeep(root, "MarketInfo"), Games.Core.Text.L.T("market.button.buy"));
                    break;
                case "mock-market-selling":
                    // Tab Đang bán: tin Xu và tin Kim của mình (MockWorld.Market).
                    hud.Open("market-selling");
                    break;
                case "mock-market-detail":
                case "mock-market-detail-mine":
                case "mock-market-detail-kim":
                    hud.Open(name == "mock-market-detail-mine" ? "market-selling" : "market");
                    await Task.Delay(100);
                    // Món thứ 3 của chợ giả là tin bán bằng Kim (MockWorld.Market).
                    ClickDeep(FindDeep(root, "Rows"), name == "mock-market-detail-kim" ? "Item 2" : "Item 0");
                    break;
                case "mock-self-add":
                    hud.Open("self-stats");
                    await Task.Delay(100);
                    ClickDeep(root, "Thân Pháp Plus");
                    break;
                default:
                    if (!hud.Open(name.Substring(5))) throw new ArgumentException("WorldHud.Open không biết " + name.Substring(5));
                    break;
            }
            return true;
        }

        static (int slot, string press) ActionCase(string name) => name switch
        {
            "mock-item-ring" => (0, null),
            "mock-item-repair" => (1, null),
            "mock-item-title" => (2, null),
            "mock-item-stone" => (3, null),
            "mock-item-egg" => (4, null),
            "mock-item-pet-chest" => (4, null),
            "mock-ask-bind" => (6, "Trang bị"),
            "mock-ask-open" => (4, "Mở"),
            "mock-open-many" => (4, "Mở"),
            "mock-use-many" => (4, "Sử dụng"),
            "mock-ask-drop" => (3, "Vứt bỏ"),
            _ => (1, "Sửa chữa"),
        };
    }
}
