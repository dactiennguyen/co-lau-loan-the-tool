using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Items;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    /// <summary>
    /// Chế tạo giả cho chế độ Offline: bảng công thức chép từ game-server data/world.toml (<c>[[craft]]</c>) và luật của
    /// game-server/crates/core/src/craft (game-server/docs/rules/craft.md) trên túi của <see cref="HudState"/>; trả lời ngay trong <see cref="Craft"/>.
    /// </summary>
    sealed class MockCraft : ICraftService
    {
        /// <summary>Không có server: cửa sổ báo lời từ chối.</summary>
        public bool RefusalShown => false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => OfflineMocks.Registered.Craft = (state, who) => new MockCraft(state, who);

        const string LackGear = "Cần chọn đủ 2 loại nguyên liệu và Xu", BagFull = "Rương đồ không đủ ô trống", NoRecipe = "Không có công thức này";

        /// <summary>
        /// Ô trang bị của server (Weapon 0, Armor 1, Hat 2, Shoes 3, Ring 4, Necklace 5) → loại món của client (Nón 0, Áo 1, Vũ khí 2,
        /// Nhẫn 3, Giày 8, Dây chuyền 9).
        /// </summary>
        static readonly Dictionary<int, int> SlotType = new Dictionary<int, int> { [0] = 2, [1] = 1, [2] = 0, [3] = 8, [4] = 3, [5] = 9 };

        /// <summary>Kim Thạch, Huyết Thạch: dùng bản khoá thì cánh, Băng Kiếm ra khoá (world.toml <c>lock_from</c>, đo CR1).</summary>
        static readonly int[] LockFrom = { 9, 10 };

        /// <summary>Trang bị <c>fixed = true</c> của world.toml ở ô, cấp chế được (Luyện Ngục Tầng …): server không bốc các món này.</summary>
        static readonly HashSet<int> Fixed = new HashSet<int> { 375, 402, 405, 408 };

        /// <summary>Hệ của trang bị chế ra (server <c>ground::ELEMENTS</c>).</summary>
        static readonly int[] Elements = { 1, 2, 4 };

        /// <summary>(mã, nhóm, tên, nguyên liệu, Xu, Xu khóa hoặc Xu, cấp, tỉ lệ, món ra, ô, cấp món ra, mất khi thất bại, khoá theo Kim/Huyết) như world.toml.</summary>
        static readonly (int id, int group, string name, (int item, int qty)[] inputs, ulong xu, bool xuKhoa, int level, int rate, int item, int slot,
            int outLevel, (int item, int qty)[] failLose, bool lockFrom)[] Table = BuildTable();

        static (int, int, string, (int, int)[], ulong, bool, int, int, int, int, int, (int, int)[], bool)[] BuildTable()
        {
            // (loại, mã đầu, ô server, nguyên liệu Bậc 1 thứ nhất, thứ hai, phí ba bậc) — đo CR1; mã Bậc IV (project đặt).
            var types = new (string name, int first, int slot, int a, int b, ulong[] fees, int tier4)[]
            {
                ("Nón", 1, 2, 592, 610, new ulong[] { 1710, 18900, 64300 }, 24),
                ("Áo", 4, 1, 592, 604, new ulong[] { 1890, 20800, 70700 }, 29),
                ("Vũ khí", 7, 0, 598, 604, new ulong[] { 2400, 26500, 90000 }, 23),
                ("Nhẫn", 10, 4, 598, 610, new ulong[] { 2140, 23700, 80400 }, 26),
                ("Giày", 17, 3, 592, 604, new ulong[] { 1890, 20800, 70700 }, 27),
                ("Dây chuyền", 20, 5, 598, 610, new ulong[] { 2140, 23700, 80400 }, 28),
            };
            int[] levels = { 21, 51, 101 };
            string[] roman = { "I", "II", "III" };
            var list = new List<(int, int, string, (int, int)[], ulong, bool, int, int, int, int, int, (int, int)[], bool)>();
            foreach (var t in types)
            {
                for (int k = 0; k < 3; k++)
                    list.Add((t.first + k, 0, $"{t.name} Bậc {roman[k]}", new[] { (t.a + k, 24), (t.b + k, 24) }, t.fees[k], k == 0, levels[k], 100, 0,
                        t.slot, levels[k], null, false));
                // Bậc IV (world.toml [[craft]] 23, 24, 26–29, project đặt): mọi loại, cấp 151, 48 + 48 nguyên liệu Bậc 4 cùng họ
                // (vũ khí: Bậc 3, như admin production 12/12), 300.000 Xu.
                int up = t.tier4 == 23 ? 2 : 3;
                list.Add((t.tier4, 0, $"{t.name} Bậc IV", new[] { (t.a + up, 48), (t.b + up, 48) }, 300000, false, 151, 100, 0, t.slot, 151, null, false));
            }
            list.Add((13, 1, "Cánh Tiên", new[] { (13, 1), (9, 100), (10, 100) }, 0, false, 0, 100, 393, CraftRecipe.NoSlot, 0,
                new[] { (13, 1), (9, 50), (10, 50) }, true));
            list.Add((14, 1, "Cánh Quỷ", new[] { (14, 1), (9, 100), (10, 100) }, 0, false, 0, 100, 396, CraftRecipe.NoSlot, 0,
                new[] { (14, 1), (9, 50), (10, 50) }, true));
            // Băng Kiếm (world.toml [[craft]] 25 như admin production, project đặt 12/12): 50 Băng Tâm + 50 Kim Thạch + 50 Huyết Thạch.
            list.Add((25, 2, "Băng Kiếm", new[] { (21, 50), (9, 50), (10, 50) }, 0, false, 0, 100, 292, CraftRecipe.NoSlot, 0, null, true));
            return list.ToArray();
        }

        readonly HudState _s;
        readonly Func<CharacterRecord> _who;
        readonly System.Random _rng = new System.Random(160);
        readonly List<CraftRecipe> _recipes = new List<CraftRecipe>();

        public MockCraft(HudState s, Func<CharacterRecord> who)
        {
            _s = s;
            _who = who ?? (() => null);
            foreach (var t in Table)
            {
                var r = new CraftRecipe
                {
                    Id = t.id, Group = t.group, Name = t.name, Xu = t.xu, XuKhoa = t.xuKhoa, Level = t.level, Rate = t.rate, Item = (uint)t.item,
                    Slot = t.slot, OutLevel = t.outLevel,
                };
                foreach ((int item, int qty) in t.inputs) r.Inputs.Add(new CraftInput((uint)item, Name(item), qty));
                _recipes.Add(r);
            }
        }

        public IReadOnlyList<CraftRecipe> Recipes => _recipes;
        public bool Waiting => false;

        public event Action RecipesChanged { add { } remove { } }
        public event Action<CraftResultRow> Crafted;
        public event Action<string> Refused;
        public event Action<string> Said;

        public bool EnsureRecipes() => true;

        public void Tick(float dt) { }

        static ItemCatalog Cat => ItemArt.Catalog;

        static string Name(int id) => Cat?.Get(id)?.name ?? "Vật phẩm #" + id;

        long Count(int id)
        {
            long n = 0;
            foreach (ItemStack it in _s.Items.Bag)
                if (it != null && it.ItemId == id) n += it.Quantity;
            return n;
        }

        /// <summary>Bỏ <paramref name="qty"/> món mã này, chồng khoá trước (server <c>items::remove</c>); true khi có lấy bản khoá.</summary>
        bool Remove(int id, long qty)
        {
            bool usedLocked = false;
            foreach (bool locked in new[] { true, false })
                for (int i = 0; i < _s.Items.Bag.Count && qty > 0; i++)
                {
                    ItemStack it = _s.Items.Bag[i];
                    if (it == null || it.ItemId != id || it.Locked != locked) continue;
                    long take = Math.Min(qty, it.Quantity);
                    it.Quantity -= (int)take;
                    qty -= take;
                    usedLocked |= locked && take > 0;
                    if (it.Quantity <= 0) _s.Items.Bag[i] = null;
                }
            return usedLocked;
        }

        int FreeSlots()
        {
            int n = 0;
            for (int i = 0; i < _s.Items.BagOpen; i++)
                if (i >= _s.Items.Bag.Count || _s.Items.Bag[i] == null) n++;
            return n;
        }

        int Give(ItemStack it)
        {
            int stack = Cat?.Get(it.ItemId)?.stack ?? 1;
            if (stack > 1)
                for (int i = 0; i < _s.Items.Bag.Count; i++)
                    if (_s.Items.Bag[i] is ItemStack b && b.ItemId == it.ItemId && b.Locked == it.Locked && b.Quantity + it.Quantity <= stack)
                    {
                        b.Quantity += it.Quantity;
                        return i;
                    }
            for (int i = 0; i < _s.Items.BagOpen; i++)
            {
                if (i < _s.Items.Bag.Count && _s.Items.Bag[i] != null) continue;
                while (_s.Items.Bag.Count <= i) _s.Items.Bag.Add(null);
                _s.Items.Bag[i] = it;
                return i;
            }
            return -1;
        }

        /// <summary>Loại tiền trả phí như server <c>fee_currency</c>: Xu khóa khi được và đủ, không thì Xu; null khi không đủ.</summary>
        bool? PayLocked(CraftRecipe c)
        {
            if (c.XuKhoa && c.Xu > 0 && (ulong)Math.Max(0, _s.Money.XuLock) >= c.Xu) return true;
            return (ulong)Math.Max(0, _s.Money.Xu) >= c.Xu ? false : (bool?)null;
        }

        bool CanMake(CraftRecipe c)
        {
            foreach (CraftInput i in c.Inputs)
                if (Count((int)i.Item) < i.Quantity) return false;
            return PayLocked(c) != null;
        }

        string Lacking(CraftRecipe c)
        {
            if (c.Group == CraftRecipe.Gear) return LackGear;
            if (c.Group == CraftRecipe.IceSword && Count((int)c.Inputs[0].Item) < c.Inputs[0].Quantity)
                return CraftSpec.IceLack(c.Inputs[0].Quantity, c.Inputs[0].Name, Count((int)c.Inputs[0].Item));
            return $"Cần {List(c.Inputs, 1)} để chế tạo {c.Name}";
        }

        static string List(IEnumerable<CraftInput> items, long times)
        {
            var parts = new List<string>();
            foreach (CraftInput i in items) parts.Add($"{ShopDots(i.Quantity * times)} {i.Name}");
            return string.Join(", ", parts);
        }

        static string ShopDots(long v) => Games.Core.Shop.ShopRules.Dots((ulong)Math.Max(0, v));

        ItemDef PickGear(CraftRecipe c)
        {
            if (Cat == null || !SlotType.TryGetValue(c.Slot, out int type)) return null;
            int gender = _who()?.appearance?.gender ?? 0;
            var pool = new List<ItemDef>();
            foreach (ItemDef d in Cat.All)
                if (d.type == type && d.level == c.OutLevel && !Fixed.Contains(d.id) && (d.gender == ItemSpec.AnyGender || d.gender == gender)) pool.Add(d);
            return pool.Count == 0 ? null : pool[_rng.Next(pool.Count)];
        }

        public bool Craft(int id, int times)
        {
            string error = Run(id, times, out CraftResultRow done, out List<string> said);
            if (error != null)
            {
                Refused?.Invoke(error);
                return true;
            }
            Crafted?.Invoke(done);
            foreach (string s in said) Said?.Invoke(s);
            return true;
        }

        string Run(int id, int times, out CraftResultRow done, out List<string> said)
        {
            done = null;
            said = new List<string>();
            CraftRecipe c = _recipes.Find(r => r.Id == id);
            if (c == null) return NoRecipe;
            int level = _who()?.level ?? 1;
            if (level < c.Level) return $"Cần đạt cấp {c.Level} mới chế tạo được {c.Name}";
            if (times != 1) return NoRecipe;
            if (!CanMake(c)) return Lacking(c);
            // Thiếu chỗ: server lấy nguyên liệu trước rồi mới thêm món, thiếu thì không đổi gì; ở đây kiểm trước (đồ cũ cộng chồng được).
            if (c.Item == 0 && FreeSlots() < 1) return BagFull;
            var table = Array.Find(Table, t => t.id == c.Id);
            bool payLocked = PayLocked(c) == true;
            bool ok = _rng.Next(100) < c.Rate;
            bool usedLocked = false;
            if (ok || table.failLose == null)
                foreach (CraftInput i in c.Inputs) usedLocked |= Remove((int)i.Item, i.Quantity) && Array.IndexOf(LockFrom, (int)i.Item) >= 0;
            else
                foreach ((int item, int qty) in table.failLose) usedLocked |= Remove(item, qty) && Array.IndexOf(LockFrom, item) >= 0;
            if (c.Xu > 0)
            {
                if (payLocked) _s.Money.XuLock -= (long)c.Xu;
                else _s.Money.Xu -= (long)c.Xu;
            }
            bool locked = (payLocked && c.Xu > 0) || (table.lockFrom && usedLocked);
            done = new CraftResultRow { Id = c.Id, Times = 1, Successes = ok ? 1 : 0 };
            if (!ok)
            {
                said.Add($"Chế tạo {c.Name} thất bại, mất {(table.failLose == null ? List(c.Inputs, 1) : ListPairs(table.failLose, 1))}");
                return null;
            }
            ItemStack it;
            if (c.Item != 0) it = new ItemStack { ItemId = (int)c.Item, Quantity = c.Quantity, Locked = locked };
            else
            {
                ItemDef d = PickGear(c);
                if (d == null) return NoRecipe;
                it = new ItemStack
                {
                    ItemId = d.id, Quantity = 1, Locked = locked, Element = Elements[_rng.Next(Elements.Length)], Quality = Quality.Precious,
                    Durability = d.durability > 0 ? d.durability : -1,
                };
            }
            if (Give(it) < 0) return BagFull;
            done.Items.Add((uint)it.ItemId);
            said.Add(it.Quantity == 1 ? $"Bạn vừa nhận được {Name(it.ItemId)}" : $"Bạn vừa nhận được {it.Quantity} {Name(it.ItemId)}");
            return null;
        }

        static string ListPairs((int item, int qty)[] items, long times)
        {
            var parts = new List<string>();
            foreach ((int item, int qty) in items) parts.Add($"{ShopDots(qty * times)} {Name(item)}");
            return string.Join(", ", parts);
        }
    }
}
