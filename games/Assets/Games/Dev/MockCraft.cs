using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Specs;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    /// <summary>
    /// Chế tạo giả cho chế độ Offline: bảng công thức chép từ game-server data/world.toml (<c>[[craft]]</c>) và luật của
    /// game-server/crates/core/src/craft (docs/rules/craft.md) trên túi của <see cref="HudState"/>; trả lời ngay trong <see cref="Craft"/>.
    /// </summary>
    sealed class MockCraft : ICraftService
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => CraftSource.Offline = (state, who) => new MockCraft(state, who);

        const string LackGear = "Cần chọn đủ 2 loại nguyên liệu và Xu", BagFull = "Rương đồ không đủ ô trống", NoRecipe = "Không có công thức này";
        const int RepeatMax = 999;

        /// <summary>Ô trang bị của server (Weapon 0, Armor 1, Hat 2, Ring 4) → loại món của client (Nón 0, Áo 1, Vũ khí 2, Nhẫn 3).</summary>
        static readonly Dictionary<int, int> SlotType = new Dictionary<int, int> { [0] = 2, [1] = 1, [2] = 0, [4] = 3 };

        /// <summary>Trang bị <c>fixed = true</c> của world.toml ở ô, cấp chế được (Luyện Ngục Tầng …): server không bốc các món này.</summary>
        static readonly HashSet<int> Fixed = new HashSet<int> { 375, 402, 405, 408 };

        /// <summary>Hệ của trang bị chế ra (server <c>ground::ELEMENTS</c>).</summary>
        static readonly int[] Elements = { 1, 2, 4 };

        /// <summary>(mã, nhóm, tên, nguyên liệu, Xu, cấp, tỉ lệ, món ra, ô, cấp món ra, mất khi thất bại, khoá, nhiều lần) như world.toml.</summary>
        static readonly (int id, int group, string name, (int item, int qty)[] inputs, ulong xu, int level, int rate, int item, int slot, int outLevel,
            (int item, int qty)[] failLose, bool locked, bool repeat)[] Table =
        {
            (1, 0, "Nón Bậc I", new[] { (592, 24), (610, 24) }, 2400, 21, 100, 0, 2, 21, null, false, false),
            (2, 0, "Nón Bậc II", new[] { (593, 24), (611, 24) }, 26500, 51, 100, 0, 2, 51, null, false, false),
            (3, 0, "Nón Bậc III", new[] { (594, 24), (612, 24) }, 90000, 101, 100, 0, 2, 101, null, false, false),
            (4, 0, "Áo Bậc I", new[] { (592, 24), (604, 24) }, 2400, 21, 100, 0, 1, 21, null, false, false),
            (5, 0, "Áo Bậc II", new[] { (593, 24), (605, 24) }, 26500, 51, 100, 0, 1, 51, null, false, false),
            (6, 0, "Áo Bậc III", new[] { (594, 24), (606, 24) }, 90000, 101, 100, 0, 1, 101, null, false, false),
            (7, 0, "Vũ khí Bậc I", new[] { (598, 24), (604, 24) }, 2400, 21, 100, 0, 0, 21, null, false, false),
            (8, 0, "Vũ khí Bậc II", new[] { (599, 24), (605, 24) }, 26500, 51, 100, 0, 0, 51, null, false, false),
            (9, 0, "Vũ khí Bậc III", new[] { (600, 24), (606, 24) }, 90000, 101, 100, 0, 0, 101, null, false, false),
            (10, 0, "Nhẫn Bậc I", new[] { (598, 24), (610, 24) }, 2400, 21, 100, 0, 4, 21, null, false, false),
            (11, 0, "Nhẫn Bậc II", new[] { (599, 24), (611, 24) }, 26500, 51, 100, 0, 4, 51, null, false, false),
            (12, 0, "Nhẫn Bậc III", new[] { (600, 24), (612, 24) }, 90000, 101, 100, 0, 4, 101, null, false, false),
            (13, 1, "Cánh Tiên", new[] { (13, 1), (9, 100), (10, 100) }, 0, 0, 50, 393, CraftRecipe.NoSlot, 0, new[] { (13, 1), (9, 50), (10, 50) }, false, false),
            (14, 1, "Cánh Quỷ", new[] { (14, 1), (9, 100), (10, 100) }, 0, 0, 50, 396, CraftRecipe.NoSlot, 0, new[] { (14, 1), (9, 50), (10, 50) }, false, false),
            (15, 2, "Băng Kiếm", new[] { (21, 20), (9, 30), (10, 30) }, 0, 0, 100, 292, CraftRecipe.NoSlot, 0, null, false, false),
            (16, 3, "Đổi Bình Huyết Linh (Rỗng)", new[] { (21, 8) }, 0, 0, 100, 16, CraftRecipe.NoSlot, 0, null, true, true),
        };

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
                    Id = t.id, Group = t.group, Name = t.name, Xu = t.xu, Level = t.level, Rate = t.rate, Item = (uint)t.item, Slot = t.slot,
                    OutLevel = t.outLevel, Repeat = t.repeat,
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
            foreach (ItemStack it in _s.BagItems)
                if (it != null && it.ItemId == id) n += it.Quantity;
            return n;
        }

        void Remove(int id, long qty)
        {
            for (int i = 0; i < _s.BagItems.Count && qty > 0; i++)
            {
                ItemStack it = _s.BagItems[i];
                if (it == null || it.ItemId != id) continue;
                long take = Math.Min(qty, it.Quantity);
                it.Quantity -= (int)take;
                qty -= take;
                if (it.Quantity <= 0) _s.BagItems[i] = null;
            }
        }

        int FreeSlots()
        {
            int n = 0;
            for (int i = 0; i < _s.BagOpen; i++)
                if (i >= _s.BagItems.Count || _s.BagItems[i] == null) n++;
            return n;
        }

        int Give(ItemStack it)
        {
            int stack = Cat?.Get(it.ItemId)?.stack ?? 1;
            if (stack > 1)
                for (int i = 0; i < _s.BagItems.Count; i++)
                    if (_s.BagItems[i] is ItemStack b && b.ItemId == it.ItemId && b.Locked == it.Locked && b.Quantity + it.Quantity <= stack)
                    {
                        b.Quantity += it.Quantity;
                        return i;
                    }
            for (int i = 0; i < _s.BagOpen; i++)
            {
                if (i < _s.BagItems.Count && _s.BagItems[i] != null) continue;
                while (_s.BagItems.Count <= i) _s.BagItems.Add(null);
                _s.BagItems[i] = it;
                return i;
            }
            return -1;
        }

        long Affordable(CraftRecipe c)
        {
            long n = long.MaxValue;
            foreach (CraftInput i in c.Inputs) n = Math.Min(n, Count((int)i.Item) / Math.Max(1, i.Quantity));
            if (c.Xu > 0) n = Math.Min(n, Math.Max(0, _s.Xu) / (long)c.Xu);
            return n == long.MaxValue ? 0 : n;
        }

        string Lacking(CraftRecipe c)
        {
            if (c.Repeat) return $"Cần {c.Inputs[0].Quantity} {c.Inputs[0].Name} để đổi {c.Quantity} {Name((int)c.Item)}";
            if (c.Inputs.Count == 2 && c.Xu > 0) return LackGear;
            return $"Cần {List(c.Inputs, 1)} để chế tạo {c.Name}";
        }

        static string List(IEnumerable<CraftInput> items, long times)
        {
            var parts = new List<string>();
            foreach (CraftInput i in items) parts.Add($"{ShopDots(i.Quantity * times)} {i.Name}");
            return string.Join(", ", parts);
        }

        static string ShopDots(long v) => Games.Core.World.ShopRules.Dots((ulong)Math.Max(0, v));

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
            if (!c.Repeat && times != 1) return NoRecipe;
            long can = Math.Min(Affordable(c), RepeatMax);
            long n = times == 0 ? can : Math.Min(times, RepeatMax);
            if (n == 0 || can < n) return Lacking(c);
            // Thiếu chỗ: server lấy nguyên liệu trước rồi mới thêm món, thiếu thì không đổi gì; ở đây kiểm trước (đồ cũ cộng chồng được).
            if (c.Item == 0 && FreeSlots() < n) return BagFull;
            var row = (id: c.Id, times: (int)n, successes: 0, items: new List<uint>());
            var got = new List<ItemStack>();
            var table = Array.Find(Table, t => t.id == c.Id);
            for (long k = 0; k < n; k++)
            {
                bool ok = _rng.Next(100) < c.Rate;
                if (ok || table.failLose == null) foreach (CraftInput i in c.Inputs) Remove((int)i.Item, i.Quantity);
                else foreach ((int item, int qty) in table.failLose) Remove(item, qty);
                if (c.Xu > 0) _s.Xu -= (long)c.Xu;
                if (!ok) continue;
                row.successes++;
                ItemStack it;
                if (c.Item != 0) it = new ItemStack { ItemId = (int)c.Item, Quantity = c.Quantity, Locked = table.locked };
                else
                {
                    ItemDef d = PickGear(c);
                    if (d == null) return NoRecipe;
                    it = new ItemStack
                    {
                        ItemId = d.id, Quantity = 1, Locked = table.locked, Element = Elements[_rng.Next(Elements.Length)], Quality = 2,
                        Durability = d.durability > 0 ? d.durability : -1,
                    };
                }
                if (!row.items.Contains((uint)it.ItemId)) row.items.Add((uint)it.ItemId);
                got.Add(it);
            }
            foreach (ItemStack it in got)
                if (Give(it) < 0) return BagFull;
            if (c.Repeat && row.successes > 0)
                said.Add($"Đã đổi {List(c.Inputs, row.successes)} lấy {row.successes * c.Quantity} {Name((int)c.Item)}");
            else
                foreach (ItemStack it in got)
                    said.Add(it.Quantity == 1 ? $"Bạn vừa nhận được {Name(it.ItemId)}" : $"Bạn vừa nhận được {it.Quantity} {Name(it.ItemId)}");
            long failed = n - row.successes;
            if (failed > 0)
                said.Add($"Chế tạo {c.Name} thất bại, mất {(table.failLose == null ? List(c.Inputs, failed) : ListPairs(table.failLose, failed))}");
            done = new CraftResultRow { Id = row.id, Times = row.times, Successes = row.successes, Items = row.items };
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
