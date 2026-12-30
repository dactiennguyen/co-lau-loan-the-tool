using System;
using System.Collections.Generic;
using System.Text;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Shop;
using Games.Core.Text;

namespace Games.Core.Craft
{
    /// <summary>Cửa sổ Chế tạo nào (nút menu của Pháp sư).</summary>
    public enum CraftKind
    {
        Gear,
        Wings,
        IceSword,
    }

    /// <summary>Một chồng nguyên liệu đặt vào cửa sổ (cả chồng, như <c>c2s/97</c> loại 1 của game gốc).</summary>
    public sealed class CraftPlaced
    {
        public int Slot, ItemId;
    }

    /// <summary>
    /// Trạng thái cửa sổ Chế tạo (<c>com.g.e.sqad</c> với n = 2 / 5 ô, đo CR1): lưới <c>com.d.sqk.br</c>, cờ sẵn sàng <c>bq</c>, chữ bên phải.
    /// Game gốc giữ cửa sổ ở server (<c>c2s/97</c> đặt, <c>s2c/92</c> trả chữ + cờ, <c>c2s/91</c> chế); server của bản làm lại chỉ có
    /// Craft (mã công thức, số lần) nên client tự dựng chữ công thức và cờ sẵn sàng từ CraftList và túi
    /// (captures/evidence-craft-0312/README.md).
    /// </summary>
    public sealed class CraftBench
    {
        readonly List<CraftRecipe> _recipes;

        /// <param name="recipes">Công thức của cửa sổ: trang bị và Băng Kiếm một, cánh hai (Cánh Tiên, Cánh Quỷ).</param>
        public CraftBench(CraftKind kind, IEnumerable<CraftRecipe> recipes)
        {
            Kind = kind;
            _recipes = new List<CraftRecipe>(recipes ?? Array.Empty<CraftRecipe>());
            Text = "";
        }

        public CraftKind Kind { get; }
        public IReadOnlyList<CraftRecipe> Recipes => _recipes;

        public string Title => Kind switch
        {
            CraftKind.Wings => CraftSpec.TitleWings,
            CraftKind.IceSword => CraftSpec.TitleIceSword,
            _ => CraftSpec.TitleGear,
        };

        /// <summary>Số ô nguyên liệu của lưới (<c>s2c/99</c> n).</summary>
        public int Slots => Kind == CraftKind.Gear ? CraftSpec.GearSlots : Kind == CraftKind.Wings ? CraftSpec.WingsSlots : CraftSpec.IceSwordSlots;

        public List<CraftPlaced> Grid { get; } = new List<CraftPlaced>();
        public bool Ready { get; private set; }
        public string Text { get; private set; }

        /// <summary>Tăng mỗi lần trạng thái đổi: cửa sổ vẽ lại.</summary>
        public int Version { get; private set; }

        void Changed() => Version++;

        /// <summary>
        /// Công thức sẽ chế: trang bị và Băng Kiếm là công thức duy nhất; cánh theo mảnh đã đặt (Lông Vũ → Cánh Tiên, Vuốt Quỷ → Cánh
        /// Quỷ), chưa đặt mảnh thì null.
        /// </summary>
        public CraftRecipe? Recipe
        {
            get
            {
                if (_recipes.Count == 1) return _recipes[0];
                foreach (CraftRecipe r in _recipes)
                    if (r.Inputs.Count > 0 && Grid.Exists(p => p.ItemId == r.Inputs[0].Item)) return r;
                return null;
            }
        }

        bool Placed(int slot) => Grid.Exists(p => p.Slot == slot);

        /// <summary>Món túi như bảng chọn hiện: chồng đã đặt thì bỏ khỏi túi (<c>com.d.sqk.h</c> 0x245589c: <c>bag[ô] = null</c>).</summary>
        public ItemStack? Shown(int slot, ItemStack bag) => bag == null || Placed(slot) ? null : bag;

        /// <summary>
        /// Bảng chọn hiện món này không: chỉ nguyên liệu của các công thức cửa sổ (chủ game đặt 07/12 như cửa sổ Pháp sư; game gốc
        /// hiện cả túi [Đo J1]). Không xét số đủ hay vai đã đặt: chọn món thừa vẫn báo lỗi như game gốc ở <see cref="Put"/>.
        /// </summary>
        public bool Accepts(ItemStack? bag) => bag != null && RoleOf(bag.ItemId) >= 0;

        /// <summary>Nguyên liệu này có trong công thức nào của cửa sổ, ở vị trí nào; −1 khi không có.</summary>
        int RoleOf(int itemId)
        {
            foreach (CraftRecipe r in _recipes)
                for (int i = 0; i < r.Inputs.Count; i++)
                    if (r.Inputs[i].Item == itemId) return i;
            return -1;
        }

        /// <summary>Số cần của nguyên liệu này (công thức đầu có nó); 0 khi không phải nguyên liệu.</summary>
        int NeedOf(int itemId)
        {
            foreach (CraftRecipe r in _recipes)
                foreach (CraftInput i in r.Inputs)
                    if (i.Item == itemId) return i.Quantity;
            return 0;
        }

        /// <summary>Tổng số của các chồng mã này đã đặt (theo túi hiện tại); −1 khi chưa đặt chồng nào.</summary>
        long PlacedQty(int itemId, Func<int, ItemStack?>? bagAt)
        {
            long n = -1;
            foreach (CraftPlaced p in Grid)
            {
                if (p.ItemId != itemId) continue;
                ItemStack? it = bagAt?.Invoke(p.Slot);
                n = Math.Max(n, 0) + (it != null && it.ItemId == p.ItemId ? it.Quantity : 0);
            }
            return n;
        }

        /// <summary>
        /// Lời của cửa sổ (chuỗi thứ hai của <c>s2c/99</c> / <c>s2c/92</c>, đo O1, CR1): công thức với số có / số cần. Lúc mở (<paramref name="bagAt"/>
        /// null) số có là tổng mọi chồng trong túi; sau khi đặt, nguyên liệu đã đặt ghi số của các chồng đã đặt (CR1: "Da Bậc 2: 999/24"
        /// khi túi có 3 chồng ×999), nguyên liệu chưa đặt vẫn ghi tổng trong túi.
        /// Trang bị "Nón Bậc I\nDa Bậc 1: 0/24\nLinh Thạch Bậc 1: 0/24\nXu: 1.710"; cánh "Cánh Tiên
        /// (Lông Vũ) hoặc Cánh Quỷ (Vuốt Quỷ): 50% thành công\nLông Vũ / Vuốt Quỷ: 0/1\n…\nThất bại mất …\nKim Thạch, Huyết Thạch khoá dùng trước, …" (tỉ lệ 100% thì không có dòng "Thất bại mất …");
        /// Băng Kiếm "Băng Kiếm: 100% thành công\nBăng Tâm: 2/20\n…\nKim Thạch, Huyết Thạch khoá dùng trước, có dùng thì Băng Kiếm khoá giao dịch".
        /// </summary>
        public string Prompt(Func<uint, long>? have, Func<int, ItemStack?>? bagAt = null)
        {
            have ??= _ => 0;
            long Count(CraftRecipe r, int i)
            {
                if (i >= r.Inputs.Count) return 0;
                int id = (int)r.Inputs[i].Item;
                long placed = bagAt != null ? PlacedQty(id, bagAt) : -1;
                return placed >= 0 ? placed : have(r.Inputs[i].Item);
            }
            var sb = new StringBuilder();
            if (_recipes.Count == 0) return "";
            CraftRecipe main = _recipes[0];
            int first = 0;
            if (Kind == CraftKind.Gear)
            {
                sb.Append(main.Name);
            }
            else if (Kind == CraftKind.Wings && _recipes.Count > 1)
            {
                CraftRecipe b = _recipes[1];
                sb.Append(L.F("craft.bench.rate_either", ("a", main.Name), ("a_input", Name(main, 0)), ("b", b.Name), ("b_input", Name(b, 0)),
                    ("rate", main.Rate)));
                sb.Append('\n').Append(Name(main, 0)).Append(" / ").Append(Name(b, 0)).Append(": ")
                    .Append(Count(main, 0) + Count(b, 0)).Append('/').Append(Need(main, 0));
                first = 1;
            }
            else
            {
                sb.Append(L.F("craft.bench.rate", ("name", main.Name), ("rate", main.Rate)));
            }
            for (int i = first; i < main.Inputs.Count; i++)
                sb.Append('\n').Append(Name(main, i)).Append(": ").Append(Count(main, i)).Append('/').Append(Need(main, i));
            if (Kind == CraftKind.Gear) sb.Append('\n').Append(CraftSpec.Xu).Append(": ").Append(ShopRules.Dots(main.Xu));
            else if (Kind == CraftKind.Wings)
            {
                // Tỉ lệ 100% (admin sửa được) thì không có lần hỏng: bỏ dòng "Thất bại mất …".
                if (_recipes.Exists(r => r.Rate < 100)) sb.Append('\n').Append(CraftSpec.WingsFail);
                sb.Append('\n').Append(CraftSpec.WingsLock);
            }
            else sb.Append('\n').Append(CraftSpec.IceSwordNote);
            return sb.ToString();
        }

        static string Name(CraftRecipe r, int i) => i < r.Inputs.Count ? r.Inputs[i].Name : "";
        static int Need(CraftRecipe r, int i) => i < r.Inputs.Count ? r.Inputs[i].Quantity : 0;

        /// <summary>Lời lúc mở cửa sổ: cửa sổ trống, số có = tổng mọi chồng trong túi (đo CR1).</summary>
        public void Open(Func<uint, long>? have)
        {
            Text = Prompt(have);
            Ready = false;
            Changed();
        }

        /// <summary>
        /// Đặt cả chồng ở ô túi (nút Chọn). Trả lỗi (client tự kiểm vì server không giữ cửa sổ; chữ ở <see cref="CraftErrorText"/>),
        /// <see cref="CraftError.None"/> khi đã đặt. Đặt xong thì chữ và
        /// cờ sẵn sàng tính lại như <c>s2c/92</c>.
        /// <list type="bullet">
        /// <item>Chồng cùng loại khi các chồng đã đặt đủ số: "Đã đủ nguyên liệu cần thiết\n" + chữ cửa sổ (đo CR1). Chưa đủ thì đặt thêm,
        /// số cộng dồn (project đặt: CR1 chưa đo chồng thứ hai khi chồng đầu thiếu).</item>
        /// <item>Băng Tâm khi cả túi chưa đủ: "Cần 20 Băng Tâm (đang có 2)" và không đặt (đo CR1 lời; không đặt là project đặt).</item>
        /// </list>
        /// </summary>
        public CraftRefusal Put(int slot, ItemStack bag, Func<int, ItemStack?>? bagAt, Func<uint, long>? have, long xu)
        {
            if (bag == null) return CraftError.ItemChanged;
            if (Placed(slot)) return CraftError.AlreadyPicked;
            int role = RoleOf(bag.ItemId);
            if (role < 0) return CraftError.NotSuitable;
            int need = NeedOf(bag.ItemId);
            if (Grid.Exists(p => p.ItemId == bag.ItemId))
            {
                if (PlacedQty(bag.ItemId, bagAt) >= need) return CraftError.Enough;
            }
            else if (Grid.Exists(p => RoleOf(p.ItemId) == role))
            {
                // Hai mảnh cánh cùng vai: chỉ một.
                return CraftError.NotSuitable;
            }
            if (Kind == CraftKind.IceSword && bag.ItemId == CraftSpec.IceHeart)
            {
                long all = have?.Invoke((uint)bag.ItemId) ?? bag.Quantity;
                if (all < need) return new CraftRefusal(CraftError.IceLack, need, _recipes[0].Inputs[role].Name, all);
            }
            if (Grid.Count >= Slots) return CraftError.NotSuitable;
            Grid.Add(new CraftPlaced { Slot = slot, ItemId = bag.ItemId });
            Recompute(bagAt, have, xu);
            return CraftError.None;
        }

        /// <summary>Bỏ một chồng ra (nút Bỏ ra): về túi.</summary>
        public void TakeOut(CraftPlaced p, Func<int, ItemStack?>? bagAt, Func<uint, long>? have, long xu)
        {
            if (p == null || !Grid.Remove(p)) return;
            Recompute(bagAt, have, xu);
        }

        void Recompute(Func<int, ItemStack?>? bagAt, Func<uint, long>? have, long xu)
        {
            Text = Prompt(have, bagAt);
            Ready = IsReady(bagAt, xu);
            Changed();
        }

        /// <summary>
        /// Sẵn sàng (thay cho cờ của <c>s2c/92</c>): mỗi nguyên liệu của công thức có các chồng đã đặt cộng lại đủ số và đủ Xu cho phí.
        /// </summary>
        public bool IsReady(Func<int, ItemStack?>? bagAt, long xu)
        {
            CraftRecipe? r = Recipe;
            if (r == null) return false;
            ulong fee = r.Xu;
            bool paid = fee == 0 || (ulong)Math.Max(0, xu) >= fee;
            if (!paid) return false;
            foreach (CraftInput i in r.Inputs)
                if (PlacedQty((int)i.Item, bagAt) < i.Quantity) return false;
            return true;
        }

        /// <summary>
        /// Nút Chế tạo sáng khi lưới có món và đủ mọi nguyên liệu, phí (project đặt; game gốc <c>sqad.h()</c> sáng ngay khi lưới có món
        /// rồi mới báo thiếu lúc bấm): thiếu thì nhìn nút là biết chưa làm được.
        /// </summary>
        public bool StartLit => Grid.Count > 0 && Ready;

        /// <summary>
        /// Bấm Kết hợp (<c>sqad.e(11)</c>): <see cref="CraftError.NothingPlaced"/> thì không làm gì (lưới trống, nút tắt);
        /// <see cref="CraftError.NotEnough"/> khi chưa sẵn sàng (<c>bq</c> = 0); <see cref="CraftError.None"/> thì gửi.
        /// </summary>
        public CraftError StartCheck()
        {
            if (Grid.Count == 0) return CraftError.NothingPlaced;
            return Ready && Recipe != null ? CraftError.None : CraftError.NotEnough;
        }

        /// <summary>Kết quả (<c>s2c/93</c> → <c>sqk.a(B, Array)</c>): chữ "|2|Kết hợp thành công" / "|1|Kết hợp thất bại"; cờ sẵn sàng giữ nguyên.</summary>
        public void Result(CraftResultRow r)
        {
            if (r == null) return;
            Text = r.Successes > 0 ? CraftSpec.Ok : CraftSpec.Fail;
            _made = r.Successes > 0 ? r.Items : null;
            Changed();
        }

        /// <summary>Túi lúc bấm Kết hợp (mã món, số) và các mã vừa chế được còn chờ túi mới: để tìm ô của món vừa chế.</summary>
        readonly List<(int item, int quantity)> _before = new List<(int, int)>();
        List<uint>? _made;

        /// <summary>
        /// Lần chế này có thể ăn một món đã khảm đá hay nâng sao: server lấy món không có đá trước (docs/remake/bao-thach-impl.md mục 3), nên
        /// chỉ khi món không có đá của một nguyên liệu không đủ số cần. Cửa sổ hỏi trước (docs/remake/bao-thach-plan.md B7).
        /// </summary>
        public bool EatsGems(IReadOnlyList<ItemStack?> bag)
        {
            CraftRecipe? r = Recipe;
            if (r == null) return false;
            // Cộng dồn các dòng cùng mã: server lấy lần lượt từng dòng trên cùng một túi.
            var need = new Dictionary<int, long>();
            foreach (CraftInput input in r.Inputs)
            {
                int id = ServerItemIds.ClientItemId(input.Item);
                need[id] = (need.TryGetValue(id, out long n) ? n : 0) + input.Quantity;
            }
            foreach (KeyValuePair<int, long> kv in need)
            {
                long plain = 0;
                bool gems = false;
                foreach (ItemStack? it in bag)
                {
                    if (it == null || it.ItemId != kv.Key) continue;
                    if (Smith.GemSpec.HasGemsOrStars(it)) gems = true;
                    else plain += it.Quantity;
                }
                if (gems && plain < kv.Value) return true;
            }
            return false;
        }

        /// <summary>Sắp gửi lệnh chế: nhớ túi đang có.</summary>
        public void Begin(IReadOnlyList<ItemStack?> bag)
        {
            _made = null;
            _before.Clear();
            foreach (ItemStack? it in bag) _before.Add(it != null ? (it.ItemId, it.Quantity) : (0, 0));
        }

        /// <summary>
        /// Ô túi của món vừa chế, trả một lần; −1 khi chế hỏng hay túi mới chưa tới (Online: CraftResult về trước BagSlots, và chỉ có mã món,
        /// không có ô).
        /// </summary>
        public int TakeMade(IReadOnlyList<ItemStack?> bag)
        {
            if (_made == null) return -1;
            for (int i = 0; i < bag.Count; i++)
            {
                if (bag[i] is not ItemStack it || !_made.Contains((uint)it.ItemId)) continue;
                (int item, int quantity) = i < _before.Count ? _before[i] : (0, 0);
                if (item == it.ItemId && it.Quantity <= quantity) continue;
                _made = null;
                return i;
            }
            return -1;
        }

        /// <summary>
        /// Túi vừa đổi (server, sau một lần chế): lưới giữ các chồng còn lại như <c>br</c> = món của <c>s2c/93</c> (nguyên liệu còn lại);
        /// chồng đã hết hay ô đổi món thì bỏ, cờ sẵn sàng tính lại.
        /// </summary>
        public void Sync(Func<int, ItemStack?>? bagAt, long xu)
        {
            int n = Grid.RemoveAll(p => bagAt?.Invoke(p.Slot) is not ItemStack it || it.ItemId != p.ItemId);
            // Cờ sẵn sàng theo túi, tiền mới (server không giữ cửa sổ nên không có s2c/92 tính lại); chữ kết quả giữ nguyên.
            bool ready = IsReady(bagAt, xu);
            if (n > 0 || ready != Ready)
            {
                Ready = ready;
                Changed();
            }
        }

        /// <summary>Hộp bận: "Đang " + chữ thường của tiêu đề + "..." (như cửa sổ Pháp sư).</summary>
        public string BusyText => BenchBusySpec.Prefix + Title.Trim().ToLowerInvariant() + BenchBusySpec.Suffix;
    }
}
