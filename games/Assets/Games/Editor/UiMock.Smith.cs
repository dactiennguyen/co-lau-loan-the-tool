using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Screens;

namespace Games.EditorTools
{
    /// <summary>
    /// Cửa sổ Pháp sư (captures/evidence-smith-0212): mỗi tab một ảnh, trên túi giả của MockWorld (ô 4 = Đá cấp 5 ×999,
    /// ô 10 = bùa 36 ×2, ô 12 = vũ khí +1, ô 16 = nhẫn +13, ô 17 = vũ khí +0) và Pháp sư giả <c>MockSmith</c>.
    /// </summary>
    public static partial class UiMock
    {
        public static readonly string[] SmithScreens =
        {
            "smith-upgrade", "smith-careful", "smith-switched", "smith-auto", "smith-auto-again", "smith-transmute", "smith-transmute-empty", "smith-transmute-top", "smith-split", "smith-fuse", "smith-bag", "smith-result", "smith-info",
            "smith-qty", "smith-empty", "smith-reelement", "smith-ring", "smith-ring-empty", "smith-charm", "smith-charm-empty", "smith-charm-bag", "smith-charm-done", "smith-charm-got", "smith-charm-list", "smith-spirit-open", "smith-spirit-done",
            "smith-spirit-wash", "smith-spirit-release", "smith-spirit-empty", "smith-spirit-info", "smith-batch-ask", "smith-batch-done",
            "smith-spirit-keep", "smith-spirit-kept", "smith-ring-quick", "smith-ring-quick-run", "smith-ring-quick-done", "smith-plus17",
            "smith-gear-wash", "smith-gear-wash-done", "smith-gear-wash-costume", "smith-gear-wash-empty", "smith-gear-wash-bag", "smith-spirit-wash-bag",
            "smith-worn", "smith-worn-slot", "smith-worn-placed", "smith-worn-wash", "smith-worn-stones", "smith-worn-qty", "smith-worn-charm", "smith-worn-full",
        };

        const BindingFlags AnyMember = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

        static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, AnyMember).Invoke(target, args);

        /// <summary>
        /// Hiệu ứng của một việc ở đúng tuổi: <c>&lt;cảnh&gt;@[strike:|fail:]&lt;giây&gt;</c> (cảnh Pháp sư, bảo thạch, Chế tạo). Cảnh chưa làm việc
        /// thì bấm Bắt đầu; nguồn giả luôn trúng, <c>fail:</c> luôn trượt, <c>strike:</c> dừng ở lúc búa đập.
        /// </summary>
        readonly struct FxShotAt
        {
            public readonly string Scene;
            readonly float _age;
            readonly bool _on, _strike, _fail;

            public FxShotAt(string name)
            {
                int at = name.StartsWith(FxPrefix) ? -1 : name.IndexOf('@');
                Scene = at < 0 ? name : name.Substring(0, at);
                string rest = at < 0 ? "" : name.Substring(at + 1);
                _on = at >= 0;
                _strike = rest.StartsWith("strike:");
                _fail = rest.StartsWith("fail:");
                _age = _on ? float.Parse(rest.Substring(rest.IndexOf(':') + 1), System.Globalization.CultureInfo.InvariantCulture) : 0;
            }

            /// <summary>Trước khi dựng cảnh (cửa sổ đã mở): chọn trúng / trượt, giữ kết quả lúc đập.</summary>
            public void Prepare(object window, string serviceField)
            {
                if (window is SmithWindow smith) smith.HoldResultWhenFrozen = _strike; // cửa sổ dùng chung cho mọi cảnh
                if (!_on) return;
                object service = window.GetType().GetField(serviceField, AnyMember).GetValue(window);
                service.GetType().GetField("_rng", AnyMember).SetValue(service, new FixedRoll(!_fail));
            }

            /// <summary>Sau khi dựng cảnh: làm việc nếu cảnh chưa làm, rồi đưa hiệu ứng tới tuổi đã chọn.</summary>
            public void Finish(object window, string begin)
            {
                if (!_on) return;
                var fx = (SmithFxPlayer)window.GetType().GetField("_fx", AnyMember).GetValue(window);
                if (fx.Shot.Kind == SmithFxKind.None) Call(window, begin);
                Call(window, "AgeFx", _age);
            }
        }

        sealed class FixedRoll : System.Random
        {
            readonly bool _hit;
            public FixedRoll(bool hit) => _hit = hit;
            public override int Next(int max) => _hit ? 0 : max; // max: trượt cả tỉ lệ 100%
        }

        static async Task<bool> SmithAt(GameApp app, LocalAuthService auth, string name)
        {
            var fxAt = new FxShotAt(name);
            name = fxAt.Scene;
            Games.Dev.MockWorld.Enabled = true; // UiMock chỉ bật túi giả cho tên "mock-…"
            await MockAt(app, auth, "mock-world");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", AnyMember).GetValue(screen);
            object windows = typeof(WorldHud).GetField("_windows", AnyMember).GetValue(hud);
            object smith = windows.GetType().GetField("_smith", AnyMember).GetValue(windows); // SmithWindow
            HudState s = hud.State;
            ItemStack Bag(int slot) => slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            void Put(int slot, int qty = 1) => Call(smith, "SmithPut", slot, Bag(slot), qty);
            int Add(ItemStack it)
            {
                int slot = s.Items.Bag.Count;
                s.Items.Bag.Add(it);
                return slot;
            }

            SmithMode mode = name switch
            {
                "smith-careful" => SmithMode.Careful,
                "smith-transmute" or "smith-transmute-empty" or "smith-transmute-top" => SmithMode.Transmute,
                "smith-split" => SmithMode.Split,
                // Tab Hành trang + hộp số lượng: Luyện đá (Nâng cấp chọn món ở bảng "+", không có tab, xem smith-worn-*).
                "smith-fuse" or "smith-batch-ask" or "smith-batch-done" or "smith-bag" or "smith-info" or "smith-qty" => SmithMode.Fuse,
                "smith-reelement" => SmithMode.Reelement,
                "smith-charm" or "smith-charm-empty" or "smith-charm-bag" or "smith-charm-done" or "smith-charm-got" or "smith-charm-list" => SmithMode.CharmMerge,
                "smith-ring" or "smith-ring-empty" or "smith-ring-quick" or "smith-ring-quick-run" or "smith-ring-quick-done" => SmithMode.RingMerge,
                "smith-spirit-open" or "smith-spirit-done" or "smith-spirit-empty" or "smith-spirit-info" => SmithMode.SpiritOpen,
                "smith-spirit-wash" or "smith-spirit-wash-bag" or "smith-spirit-keep" or "smith-spirit-kept" => SmithMode.SpiritWash,
                "smith-spirit-release" => SmithMode.SpiritRelease,
                "smith-gear-wash" or "smith-gear-wash-done" or "smith-gear-wash-costume" or "smith-gear-wash-empty" or "smith-gear-wash-bag" or "smith-worn-wash" => SmithMode.GearWash,
                _ => SmithMode.Upgrade,
            };
            hud.OpenSmith(mode, true); // menu NPC có cả [Thường] và [Cẩn thận]
            fxAt.Prepare(smith, "_smithService");
            switch (name)
            {
                case "smith-upgrade":
                case "smith-careful":
                case "smith-switched":
                case "smith-result":
                    Put(12);
                    Put(4, 2);
                    Put(10);
                    if (name == "smith-result") Call(smith, "SmithBegin");
                    if (name == "smith-switched") smith.GetType().GetMethod("SetCareful", AnyMember).Invoke(smith, new object[] { true });
                    break;
                case "smith-plus17":
                    // Vũ khí 151 ở +16, 1 Đá 12 và Bùa bảo vệ thần cấp (816).
                    Put(Add(new ItemStack { ItemId = 743, Quantity = 1, Plus = 16, Quality = Games.Core.Common.Quality.Epic, Element = 4, Locked = true }));
                    Put(Add(new ItemStack { ItemId = 422, Quantity = 3, Locked = true }));
                    Put(Add(new ItemStack { ItemId = 816, Quantity = 2 }));
                    break;
                case "smith-auto":
                case "smith-auto-again":
                    // Tự chọn đá: vũ khí +1 (ô 12), Đá 1 ×30 không khoá, Đá 2 ×6 khoá; bấm nút rồi (smith-auto-again) Bắt đầu, đá được đặt lại.
                    Put(12);
                    Add(new ItemStack { ItemId = 411, Quantity = 30 });
                    Add(new ItemStack { ItemId = 412, Quantity = 6, Locked = true });
                    s.Items.BagOpen = System.Math.Max(s.Items.BagOpen, s.Items.Bag.Count);
                    Put(10);
                    Call(smith, "AutoStonesPressed");
                    if (name != "smith-auto-again") break;
                    Call(smith, "SmithBegin");
                    Call(smith, "ServerUpdated"); // Offline không có gói túi: gọi như server vừa gửi
                    break;
                case "smith-transmute":
                    Put(12);
                    Put(17);
                    Put(Add(new ItemStack { ItemId = 616, Quantity = 1, Locked = true }));
                    break;
                case "smith-transmute-top":
                    // Vũ khí 151 +20 sang vũ khí 151 +0 bằng Chuyển hoá siêu cấp (830).
                    Put(Add(new ItemStack { ItemId = 743, Quantity = 1, Plus = 20, Quality = Games.Core.Common.Quality.Epic, Element = 4, Locked = true }));
                    Put(Add(new ItemStack { ItemId = 740, Quantity = 1, Quality = Games.Core.Common.Quality.Epic, Element = 4 }));
                    Put(Add(new ItemStack { ItemId = 830, Quantity = 1 }));
                    break;
                case "smith-split":
                    Put(16);
                    break;
                case "smith-fuse":
                    Put(4, 4);
                    Put(5, 3);
                    break;
                case "smith-batch-ask":
                case "smith-batch-done":
                {
                    // Ghép nhiều: 70 Đá 1 + 3 Đá 2 khoá (thêm vào túi giả), lên tới cấp cao nhất ghép được.
                    Add(new ItemStack { ItemId = 411, Quantity = 70, Locked = true });
                    Add(new ItemStack { ItemId = 412, Quantity = 3, Locked = true });
                    s.Items.BagOpen = System.Math.Max(s.Items.BagOpen, s.Items.Bag.Count);
                    s.Money.Xu = 5000;
                    // Đợt của mock dùng đá khoá (hộp chọn mở sẵn ở nút "Đá khóa").
                    smith.GetType().GetField("_batchUnlocked", AnyMember).SetValue(smith, false);
                    if (name == "smith-batch-ask") Call(smith, "BatchPressed");
                    else
                    {
                        Call(smith, "BatchBegin", 5);
                        // Mock không có khung hình nào chạy giữa các lần: tự đẩy thời gian tới khi xong đợt.
                        for (int i = 0; i < 100 && smith.GetType().GetField("_batch", AnyMember).GetValue(smith) != null; i++)
                            Call(smith, "BatchAdvance", SmithSpec.Batch.StepSeconds);
                    }
                    break;
                }
                case "smith-reelement":
                    // 3 ô: trang bị + chồng Linh Châu khoá + chồng không khoá cùng loại (dùng chung, khoá trước).
                    Put(12);
                    Put(Add(new ItemStack { ItemId = 19, Quantity = 1, Locked = true }));
                    Put(Add(new ItemStack { ItemId = 19, Quantity = 5 }));
                    break;
                case "smith-charm":
                case "smith-charm-bag":
                case "smith-charm-done":
                {
                    int slot = Add(new ItemStack { ItemId = 38, Quantity = 12, Locked = true });
                    foreach (int id in new[] { 35, 36, 37, 816, 616, 617, 618, 830 }) Add(new ItemStack { ItemId = id, Quantity = 5 });
                    for (int i = 0; i < 4; i++) s.Items.Bag.Add(null); // chỗ cho bùa ghép ra
                    s.Items.BagOpen = s.Items.Bag.Count;
                    int free = Add(new ItemStack { ItemId = 38, Quantity = 4 });
                    s.Items.BagOpen = s.Items.Bag.Count;
                    Put(slot, 3);
                    if (name != "smith-charm-done") Put(free, 1);
                    else Put(free, 2);
                    if (name == "smith-charm-bag") Call(smith, "OpenPicker", SmithPick.Any);
                    if (name != "smith-charm-done") break;
                    Call(smith, "SmithBegin");
                    Call(smith, "ServerUpdated"); // Offline không có gói túi: gọi như server vừa gửi
                    break;
                }
                case "smith-charm-got":
                {
                    // Hết bùa sau một lần ghép: danh sách chỉ còn bùa vừa nhận.
                    int slot = Add(new ItemStack { ItemId = 617, Quantity = 5 });
                    for (int i = 0; i < 2; i++) s.Items.Bag.Add(null);
                    s.Items.BagOpen = s.Items.Bag.Count;
                    Put(slot, 5);
                    Call(smith, "SmithBegin");
                    Call(smith, "ServerUpdated");
                    break;
                }
                case "smith-charm-list":
                    // 5 chồng lẻ: danh sách dài hơn khung, cuộn được.
                    for (int i = 0; i < 5; i++) Put(Add(new ItemStack { ItemId = 616, Quantity = 1, Locked = i % 2 == 1 }));
                    break;
                case "smith-ring":
                    Put(Add(new ItemStack { ItemId = 375, Quantity = 1, Durability = 60 }));
                    Put(Add(new ItemStack { ItemId = 375, Quantity = 1, Durability = 60, Locked = true }));
                    for (int i = 0; i < 2; i++) s.Items.Bag.Add(null); // chỗ cho nhẫn ghép ra
                    s.Items.BagOpen = s.Items.Bag.Count;
                    break;
                case "smith-ring-quick":
                case "smith-ring-quick-run":
                case "smith-ring-quick-done":
                {
                    // Ghép nhanh: 7 LN1 không khoá + 4 LN1 khoá + 1 LN1 mòn (không tính), 2 LN2 (1 khoá), 1 LN4 khoá.
                    for (int i = 0; i < 7; i++) Add(new ItemStack { ItemId = 375, Quantity = 1, Durability = 60, MaxDurability = 60 });
                    for (int i = 0; i < 4; i++) Add(new ItemStack { ItemId = 375, Quantity = 1, Durability = 60, MaxDurability = 60, Locked = true });
                    Add(new ItemStack { ItemId = 375, Quantity = 1, Durability = 12, MaxDurability = 60 });
                    Add(new ItemStack { ItemId = 402, Quantity = 1, Durability = 60, MaxDurability = 60 });
                    Add(new ItemStack { ItemId = 402, Quantity = 1, Durability = 60, MaxDurability = 60, Locked = true });
                    Add(new ItemStack { ItemId = 408, Quantity = 1, Durability = 60, MaxDurability = 60, Locked = true });
                    for (int i = 0; i < 4; i++) s.Items.Bag.Add(null); // chỗ cho nhẫn ghép ra
                    s.Items.BagOpen = s.Items.Bag.Count; // Ghép nhanh chỉ đếm ô túi đã mở
                    Call(smith, "RingQuickPressed");
                    object quick = windows.GetType().GetField("_ringQuick", AnyMember).GetValue(windows); // RingQuickWindow
                    var plan = (RingQuickPlan)quick.GetType().GetProperty("Plan", AnyMember).GetValue(quick);
                    plan.To = 3;
                    plan.Want = 2;
                    Call(quick, "Sync");
                    if (name == "smith-ring-quick") break;
                    // Nguồn giả trả lời ngay: mỗi Advance(1 s) là một lần ghép.
                    Call(quick, "StartRun");
                    int steps = name == "smith-ring-quick-run" ? 2 : 200;
                    for (int i = 0; i < steps && quick.GetType().GetProperty("Batch", AnyMember).GetValue(quick) != null; i++)
                        Call(quick, "Advance", 1.1f);
                    break;
                }
                case "smith-spirit-open":
                case "smith-spirit-done":
                {
                    int pet = Add(new ItemStack { ItemId = 423, Quantity = 1, Quality = 0 }.Stat(15, 3).Stat(10, 2));
                    Put(pet);
                    Put(Add(new ItemStack { ItemId = 717, Quantity = 5 }));
                    if (name == "smith-spirit-done") Call(smith, "SmithBegin");
                    break;
                }
                case "smith-spirit-wash":
                case "smith-spirit-keep":
                case "smith-spirit-kept":
                case "smith-spirit-release":
                {
                    int pet = Add(new ItemStack { ItemId = 424, Quantity = 1, Quality = 0 }.Stat(14, 2).Stat(11, 1));
                    int pill = Add(new ItemStack { ItemId = 717, Quantity = 6 });
                    // Khai Linh lên +3 trước (qua Pháp sư giả, như người chơi đã làm).
                    hud.OpenSmith(SmithMode.SpiritOpen);
                    Put(pet); // thú và đan ở lại cửa sổ sau mỗi lần Khai Linh
                    Put(pill);
                    for (int i = 0; i < 3; i++) Call(smith, "SmithBegin");
                    hud.OpenSmith(name == "smith-spirit-release" ? SmithMode.SpiritRelease : SmithMode.SpiritWash);
                    Put(pet);
                    if (name != "smith-spirit-release")
                    {
                        Put(Add(new ItemStack { ItemId = 718, Quantity = 2, Locked = true }));
                    }
                    // Định Linh Phù: lần hỏi giá trả các dòng, cửa sổ tự mở hộp chọn; "kept" chọn dòng đầu rồi hỏi giá lại.
                    if (name == "smith-spirit-keep" || name == "smith-spirit-kept")
                        Put(Add(new ItemStack { ItemId = 719, Quantity = 1 }));
                    if (name == "smith-spirit-kept")
                    {
                        var box = (UnityEngine.GameObject)smith.GetType().GetField("_keepBox", AnyMember).GetValue(smith);
                        if (box != null) UnityEngine.Object.DestroyImmediate(box);
                        smith.GetType().GetField("_keepBox", AnyMember).SetValue(smith, null);
                        var bench = (SmithBench)smith.GetType().GetField("_smith", AnyMember).GetValue(smith);
                        bench.ChooseKeep(0);
                        Call(smith, "SmithAsk");
                        Call(smith, "DrawSmith");
                    }
                    break;
                }
                case "smith-gear-wash":
                case "smith-gear-wash-done":
                case "smith-gear-wash-costume":
                case "smith-gear-wash-bag":
                {
                    int wing = Add(new ItemStack { ItemId = 396, Quantity = 1, Plus = 9, Quality = Games.Core.Common.Quality.Epic }.Stat(15, 18).Stat(14, 13).Stat(12, 6));
                    int costume = Add(new ItemStack { ItemId = 799, Quantity = 1, Plus = 12, Locked = true }.Stat(1, 33).Stat(5, 26).Stat(9, 341));
                    int charm = Add(new ItemStack { ItemId = 831, Quantity = 3, Locked = true });
                    int face = Add(new ItemStack { ItemId = 832, Quantity = 2 });
                    bool second = name == "smith-gear-wash-costume";
                    Put(second ? costume : wing);
                    Put(second ? face : charm);
                    if (name == "smith-gear-wash-done" || second) Call(smith, "SmithBegin");
                    if (name != "smith-gear-wash-bag") break;
                    s.Items.BagOpen = s.Items.Bag.Count; // bảng chọn chỉ hiện ô đã mở
                    Call(smith, "OpenPicker", SmithPick.Any);
                    break;
                }
                case "smith-spirit-wash-bag":
                    foreach (int id in new[] { 425, 717, 718, 719 }) Add(new ItemStack { ItemId = id, Quantity = id == 425 ? 1 : 3 });
                    s.Items.BagOpen = s.Items.Bag.Count;
                    Call(smith, "OpenPicker", SmithPick.Any);
                    break;
                case "smith-spirit-info":
                {
                    // Dơi nhỏ +8 như ảnh bản 1.2.0 của người dùng (04/12): 2 dòng mặc định + 24% chia vào 5 chỉ số.
                    var bat = new ItemStack { ItemId = 425, Quantity = 1, Plus = 8, Quality = 0, Locked = true }
                        .Stat(8, 2).Stat(12, 1).Stat(15, 3).Stat(21, 9).Stat(14, 6).Stat(18, 3).Stat(17, 3);
                    int slot = Add(bat);
                    Call(smith, "SmithInfo", Bag(slot), null);
                    break;
                }
                case "smith-worn":
                case "smith-worn-slot":
                case "smith-worn-placed":
                case "smith-worn-wash":
                case "smith-worn-stones":
                case "smith-worn-qty":
                case "smith-worn-charm":
                case "smith-worn-full":
                {
                    // MockWorld mặc sẵn đồ và Cánh Quỷ; thêm cải trang 799 +5. Nâng cấp (không có tab): smith-worn-slot các ô trống có nút +,
                    // smith-worn bảng chọn trang bị (đồ đang mặc đứng đầu), smith-worn-stones bảng chọn đá sau khi đặt vũ khí đang mặc,
                    // smith-worn-qty hộp số viên của đá, smith-worn-charm bảng chọn bùa, smith-worn-placed chạm vũ khí đã đặt (Đổi / Bỏ ra /
                    // Bắt đầu), smith-worn-full đủ trang bị, đá, bùa. smith-worn-wash: Tẩy, đồ đang mặc ở đầu bảng chọn.
                    s.Items.Equipped[Games.Core.Items.ItemSpec.EquipSlots[SmithSpec.CostumeType]] =
                        new ItemStack { ItemId = 799, Quantity = 1, Plus = 5, Locked = true }.Stat(1, 33).Stat(5, 26);
                    object service = smith.GetType().GetField("_smithService", AnyMember).GetValue(smith);
                    service.GetType().GetProperty("TakesWorn").SetValue(service, true);
                    service.GetType().GetProperty("TakesWornGear").SetValue(service, true);
                    if (name == "smith-worn-wash") Add(new ItemStack { ItemId = 831, Quantity = 3, Locked = true });
                    s.Items.BagOpen = System.Math.Max(s.Items.BagOpen, s.Items.Bag.Count);
                    var bench = (SmithBench)smith.GetType().GetField("_smith", AnyMember).GetValue(smith);
                    ItemStack weapon = s.Items.Equipped[Games.Core.Items.ItemSpec.EquipSlots[SmithSpec.WeaponType]];
                    if (name != "smith-worn" && name != "smith-worn-slot" && name != "smith-worn-wash" && weapon != null) Call(smith, "SmithPut", SmithWorn.Base, weapon, 1);
                    int StoneSlot() => s.Items.Bag.FindIndex(it => it != null && Games.Core.Items.ItemKinds.IsStone(it.ItemId));
                    int CharmSlot() => s.Items.Bag.FindIndex(it => it != null && SmithBench.IsCharm(it.ItemId));
                    if (name == "smith-worn-full")
                    {
                        if (StoneSlot() >= 0) Call(smith, "SmithPut", StoneSlot(), s.Items.Bag[StoneSlot()], 4);
                        if (CharmSlot() >= 0) Call(smith, "SmithPut", CharmSlot(), s.Items.Bag[CharmSlot()], 1);
                    }
                    if (name == "smith-worn-wash") Call(smith, "OpenPicker", SmithPick.Any);
                    if (name == "smith-worn") Call(smith, "OpenPicker", SmithPick.Gear);
                    if (name == "smith-worn-stones") Call(smith, "OpenPicker", SmithPick.Stone);
                    if (name == "smith-worn-charm") Call(smith, "OpenPicker", SmithPick.Charm);
                    if (name == "smith-worn-qty" && StoneSlot() >= 0) Call(smith, "Picked", SmithPick.Stone, StoneSlot(), s.Items.Bag[StoneSlot()]);
                    if (name == "smith-worn-placed") Call(smith, "SmithPlacedInfo", bench.Main);
                    break;
                }
                case "smith-bag":
                    Put(4, 2);
                    Call(smith, "OpenPicker", SmithPick.Any);
                    break;
                case "smith-info":
                    Call(smith, "SmithInfo", Bag(4), null);
                    break;
                case "smith-qty":
                    Call(smith, "SmithAskQuantity", 4, Bag(4), false);
                    break;
                case var fx when fx.StartsWith(FxPrefix):
                {
                    // smith-fx:KIND@GIÂY (strike, success, tier, fail, drop, upN = vừa lên +N): hiệu ứng nâng cấp ở đúng tuổi đó, đồng hồ mock đứng yên.
                    string[] parts = fx.Substring(FxPrefix.Length).Split('@');
                    float age = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                    (SmithFxKind kind, int from, int to) = parts[0] switch
                    {
                        "strike" => (SmithFxKind.Strike, 1, 1),
                        "success" => (SmithFxKind.Success, 1, 2),
                        "tier" => (SmithFxKind.TierUp, 4, 5),
                        "drop" => (SmithFxKind.Fail, 7, 4),
                        var up when up.StartsWith("up") => UpTo(int.Parse(up.Substring(2))),
                        _ => (SmithFxKind.Fail, 3, 3),
                    };
                    ItemStack weapon = Bag(12);
                    Put(Add(new ItemStack { ItemId = weapon.ItemId, Quantity = 1, Plus = kind == SmithFxKind.Strike ? from : to, Quality = weapon.Quality,
                        Element = weapon.Element, Locked = true }));
                    Put(4, 2);
                    Put(10);
                    Call(smith, "ShowFx", new SmithFxShot(kind, from, to), age);
                    break;
                }
            }
            fxAt.Finish(smith, "SmithBegin");
            await Task.Delay(200);
            return true;
        }

        const string FxPrefix = "smith-fx:";

        static (SmithFxKind, int, int) UpTo(int plus) => (SmithFxTimeline.Outcome(true, plus - 1, plus).Kind, plus - 1, plus);

        static bool IsSmithScreen(string name) => SmithScreens.Contains(new FxShotAt(name).Scene) || name.StartsWith(FxPrefix);
    }
}
