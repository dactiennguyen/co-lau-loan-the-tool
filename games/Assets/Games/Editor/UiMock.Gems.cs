using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Games.UI;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Screens;

namespace Games.EditorTools
{
    /// <summary>
    /// Các cửa sổ bảo thạch (docs/remake/bao-thach-plan.md) trên túi giả của MockWorld và Pháp sư giả <c>MockSmith</c>. Mã 900–912 có trong
    /// data/items.json; catalog chưa xuất lại thì ghi tạm (icon i461–i472, i474).
    /// </summary>
    public static partial class UiMock
    {
        public static readonly string[] GemScreens =
        {
            "gem-socket", "gem-socket-gear", "gem-socket-empty", "gem-socket-done", "gem-star", "gem-star-gear", "gem-star-done", "gem-star-high", "gem-star-bag", "gem-inlay", "gem-inlay-empty", "gem-inlay-done", "gem-inlay-info",
            "gem-inlay-bag", "gem-unsocket", "gem-unsocket-pick", "gem-unsocket-ask", "gem-unsocket-done", "gem-unsocket-bag", "gem-craft", "gem-craft-done", "gem-craft-short", "gem-fuse", "gem-fuse-done", "gem-item-gear", "gem-item-gear-gem", "gem-item-gear-star", "gem-item-gear-end", "gem-item-gem", "gem-bag-broken",
        };

        /// <summary>Ghi tạm 10 bảo thạch, 2 búa, Đá Tăng Sao vào catalog (<see cref="Games.Dev.MockGemItems"/>).</summary>
        static void RememberGems() => Games.Dev.MockGemItems.Remember(ItemArt.Catalog);

        /// <summary>
        /// Dòng chỉ số như server gửi (<c>gear::item_lines</c>): cộng chỉ số đá vào dòng cùng chỉ số (không có thì thêm dòng), rồi cả dòng
        /// × (100 + % sao) / 100, để bảng chi tiết món hiện đúng tổng và phần "(của món +đá +sao)".
        /// </summary>
        static void ServerStats(ItemStack it)
        {
            var lines = new List<KeyValuePair<int, int>>(it.Stats);
            for (int i = 0; i < it.Holes; i++)
            {
                GemSocket g = GemSpec.At(it, i);
                (int stat, long v) = GemSpec.Rules.StatOf(g.Kind, g.Level);
                if (!g.Filled || stat == 0) continue;
                int at = lines.FindIndex(l => l.Key == stat);
                if (at >= 0) lines[at] = new KeyValuePair<int, int>(stat, lines[at].Value + (int)v);
                else lines.Add(new KeyValuePair<int, int>(stat, (int)v));
            }
            long pct = GemSpec.Rules.StarPercent(it.Stars);
            it.Stats.Clear();
            foreach (KeyValuePair<int, int> l in lines) it.Stats.Add(new KeyValuePair<int, int>(l.Key, (int)(l.Value * (100 + pct) / 100)));
        }

        static ItemStack Gem(GemKind kind, int level, int qty = 1, bool locked = false) =>
            new ItemStack { ItemId = GemSpec.ItemOf(kind), Plus = level, Quantity = qty, Locked = locked };

        static async Task<bool> GemAt(GameApp app, LocalAuthService auth, string name)
        {
            var fxAt = new FxShotAt(name);
            name = fxAt.Scene;
            Games.Dev.MockWorld.Enabled = true;
            await MockAt(app, auth, "mock-world");
            RememberGems();
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", AnyMember).GetValue(screen);
            object windows = typeof(WorldHud).GetField("_windows", AnyMember).GetValue(hud);
            object smith = windows.GetType().GetField("_smith", AnyMember).GetValue(windows);
            HudState s = hud.State;
            ItemStack Bag(int slot) => slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            void Put(int slot, int qty = 1) => Call(smith, "SmithPut", slot, Bag(slot), qty);
            int Add(ItemStack it)
            {
                int slot = s.Items.Bag.Count;
                s.Items.Bag.Add(it);
                s.Items.BagOpen = System.Math.Max(s.Items.BagOpen, s.Items.Bag.Count + 4);
                return slot;
            }

            // Vũ khí ô 14 (+8): 3 lỗ, 2 viên, 4 sao; nón ô 12: chưa đục.
            ItemStack weapon = Bag(14);
            weapon.Holes = 3;
            weapon.Stars = 4;
            weapon.Gems.AddRange(new[] { new GemSocket(GemKind.Attack, 3), GemSocket.Empty, new GemSocket(GemKind.Crit, 2) });
            ServerStats(weapon);
            int hammer = Add(new ItemStack { ItemId = GemSpec.Hammer, Quantity = 6 });
            int hammerTop = Add(new ItemStack { ItemId = GemSpec.HammerTop, Quantity = 1, Locked = true });
            int dust = Add(new ItemStack { ItemId = GemSpec.StarStone, Quantity = 12 });
            int power = Add(Gem(GemKind.Power, 2, 3));
            Add(Gem(GemKind.Attack, 1, 2, true));
            int hp = Add(Gem(GemKind.Hp, 4, 1, true));
            Add(Gem(GemKind.Evasion, 1, 5));
            if (name != "gem-craft-short")
            {
                Add(new ItemStack { ItemId = GemSpec.HuyetThach, Quantity = 9 });
                Add(new ItemStack { ItemId = GemSpec.HuyetThach, Quantity = 4, Locked = true });
                Add(new ItemStack { ItemId = GemSpec.KimThach, Quantity = 7 });
            }
            s.Money.Xu = 2_500_000;
            s.Money.Kim = 20;
            if (name == "gem-bag-broken")
            {
                // Đồ có sao mà hỏng: dấu hỏng và "6★" cùng góc trên phải, sao phải lùi xuống.
                (weapon.Stars, weapon.Durability) = (6, 0);
                (Bag(12).Stars, Bag(12).Locked, Bag(12).Holes) = (10, true, 1); // có lỗ thì Khảm mới cho hiện ở Hành trang
            }

            if (name == "gem-star-high") weapon.Stars = 9;
            if (name == "gem-star-bag")
            {
                // Hành trang của Nâng sao: mười món cùng loại, 1 đến 10 sao.
                for (int n = 1; n <= GemSpec.MaxStars; n++)
                {
                    int at = Add(new ItemStack { ItemId = weapon.ItemId, Quantity = 1, Plus = 8, Durability = weapon.Durability, Locked = n % 2 == 0 });
                    Bag(at).Stars = n;
                }
            }

            SmithMode mode = name switch
            {
                var n when n.StartsWith("gem-socket") => SmithMode.Socket,
                var n when n.StartsWith("gem-star") => SmithMode.StarUp,
                var n when n.StartsWith("gem-inlay") => SmithMode.Inlay,
                var n when n.StartsWith("gem-unsocket") => SmithMode.Unsocket,
                var n when n.StartsWith("gem-craft") => SmithMode.GemCraft,
                var n when n.StartsWith("gem-fuse") => SmithMode.GemFuse,
                _ => SmithMode.Inlay,
            };
            hud.OpenSmith(mode);
            fxAt.Prepare(smith, "_smithService");
            switch (name)
            {
                case "gem-socket":
                    Put(14);
                    Put(hammer, 1);
                    break;
                case "gem-socket-gear":
                case "gem-star-gear":
                case "gem-star-high":
                    Put(14); // chỉ trang bị, chưa đặt búa / Đá Tăng Sao: nút Bắt đầu tắt
                    break;
                case "gem-socket-done":
                    // Lỗ thứ 4 cần 4 Búa Đục Lỗ (Búa Đặc Biệt chỉ cho lỗ thứ 6): ảnh có lỗ thứ 4 vừa đục.
                    Put(14);
                    Put(hammer, 4);
                    Call(smith, "SmithBegin");
                    break;
                case "gem-star":
                case "gem-star-done":
                    Put(14);
                    Put(dust, 5);
                    if (name == "gem-star-done") Call(smith, "SmithBegin");
                    break;
                case "gem-inlay":
                case "gem-inlay-done":
                    Put(14);
                    Put(power);
                    if (name == "gem-inlay-done") Call(smith, "SmithBegin");
                    break;
                case "gem-inlay-info":
                    Put(14);
                    Call(smith, "SocketInfo", 0);
                    break;
                case "gem-unsocket":
                case "gem-unsocket-pick":
                case "gem-unsocket-ask":
                case "gem-unsocket-done":
                    // Đặt vũ khí: chọn sẵn viên đầu (Tấn Công cấp 3); "-pick" chạm viên Chí Mạng ở lỗ 3; "-ask" bấm Gỡ (hộp hỏi Kim); "-done" đồng ý.
                    Put(14);
                    if (name == "gem-unsocket-pick") Call(smith, "ChooseHole", 2);
                    if (name == "gem-unsocket-ask") Call(smith, "SmithBegin");
                    if (name == "gem-unsocket-done") Call(smith, "SmithSend");
                    break;
                case "gem-unsocket-bag":
                    Call(smith, "OpenPicker", SmithPick.Gear);
                    break;
                case "gem-star-bag":
                    Call(smith, "OpenPicker", SmithPick.Gear);
                    break;
                case "gem-inlay-bag":
                    Put(14);
                    Call(smith, "OpenPicker", SmithPick.Other);
                    break;
                case "gem-craft":
                    Call(smith, "CraftLevel", 2);
                    break;
                case "gem-craft-done":
                    Call(smith, "CraftLevel", 2);
                    Call(smith, "SmithBegin");
                    break;
                case "gem-craft-short":
                    Call(smith, "CraftLevel", 3);
                    break;
                case "gem-fuse":
                case "gem-fuse-done":
                    Put(power, 3);
                    if (name == "gem-fuse-done") Call(smith, "SmithBegin");
                    break;
                case "gem-item-gear":
                case "gem-item-gear-gem":
                case "gem-item-gear-star":
                case "gem-item-gear-end":
                    Call(smith, "SmithInfo", Bag(14), null);
                    // Chạm viên đá đầu: "tên cấp N: + chỉ số"; chạm sao: "N sao: +P% mọi chỉ số của món".
                    if (name is "gem-item-gear-gem" or "gem-item-gear-star")
                    {
                        // Chờ bảng chi tiết dựng lại xong (thưởng đúng hệ về thì dựng lại) rồi mới chạm, không thì thông báo đi theo bảng cũ.
                        await Task.Delay(500);
                        string target = name == "gem-item-gear-gem" ? "GemIcon 0" : "Stars";
                        Click(FindDeep(screen.Root, "ItemInfo").GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b => b.name == target));
                    }
                    if (name == "gem-item-gear-end")
                    {
                        await Task.Delay(100);
                        FindDeep(screen.Root, "ItemInfo").GetComponentInChildren<UnityEngine.UI.ScrollRect>().verticalNormalizedPosition = 0;
                    }
                    break;
                case "gem-item-gem":
                case "gem-bag-broken":
                    if (name == "gem-bag-broken")
                    {
                        Call(smith, "OpenPicker", SmithPick.Any);
                        break;
                    }
                    Call(smith, "SmithInfo", Bag(hp), null);
                    break;
            }
            fxAt.Finish(smith, "SmithBegin");
            await Task.Delay(200);
            return true;
        }

        static bool IsGemScreen(string name) => GemScreens.Contains(new FxShotAt(name).Scene);
    }
}
