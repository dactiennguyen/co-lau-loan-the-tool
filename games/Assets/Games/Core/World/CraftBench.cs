using System;
using System.Collections.Generic;
using System.Text;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Specs;

namespace Games.Core.World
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
    /// Trạng thái cửa sổ Chế tạo (<c>com.g.e.sqad</c> với n = 2 / 3 ô): lưới <c>com.d.sqk.br</c>, cờ sẵn sàng <c>bq</c>, chữ bên phải.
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
        public CraftRecipe Recipe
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

        /// <summary>Món túi như tab Hành trang hiện: chồng đã đặt thì bỏ khỏi túi (<c>com.d.sqk.h</c> 0x245589c: <c>bag[ô] = null</c>).</summary>
        public ItemStack Shown(int slot, ItemStack bag) => bag == null || Placed(slot) ? null : bag;

        /// <summary>Nguyên liệu này có trong công thức nào của cửa sổ, ở vị trí nào; −1 khi không có.</summary>
        int RoleOf(int itemId)
        {
            foreach (CraftRecipe r in _recipes)
                for (int i = 0; i < r.Inputs.Count; i++)
                    if (r.Inputs[i].Item == itemId) return i;
            return -1;
        }

        /// <summary>
        /// Lời của cửa sổ (chuỗi thứ hai của <c>s2c/99</c>, đo O1): công thức với số đang có trong túi / số cần.
        /// Trang bị "Nhẫn Bậc I\nQuặng Bậc 1: 86/24\nLinh Thạch Bậc 1: 43/24\nXu: 2.400"; cánh "Cánh Tiên (Lông Vũ) hoặc Cánh Quỷ
        /// (Vuốt Quỷ): 50% thành công\nLông Vũ / Vuốt Quỷ: 0/1\n…"; Băng Kiếm "Băng Kiếm: 100% thành công\nBăng Tâm: 1/20\n…".
        /// </summary>
        public string Prompt(Func<uint, long> have)
        {
            have ??= _ => 0;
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
                sb.Append(main.Name).Append(" (").Append(Name(main, 0)).Append(") hoặc ").Append(b.Name).Append(" (").Append(Name(b, 0))
                    .Append("): ").Append(main.Rate).Append("% thành công");
                sb.Append('\n').Append(Name(main, 0)).Append(" / ").Append(Name(b, 0)).Append(": ")
                    .Append(Have(main, 0, have) + Have(b, 0, have)).Append('/').Append(Need(main, 0));
                first = 1;
            }
            else
            {
                sb.Append(main.Name).Append(": ").Append(main.Rate).Append("% thành công");
            }
            for (int i = first; i < main.Inputs.Count; i++)
                sb.Append('\n').Append(Name(main, i)).Append(": ").Append(Have(main, i, have)).Append('/').Append(Need(main, i));
            if (Kind == CraftKind.Gear) sb.Append("\nXu: ").Append(ShopRules.Dots(main.Xu));
            else if (Kind == CraftKind.Wings) sb.Append('\n').Append(CraftSpec.WingsFail);
            else sb.Append('\n').Append(CraftSpec.IceSwordNote);
            return sb.ToString();
        }

        static string Name(CraftRecipe r, int i) => i < r.Inputs.Count ? r.Inputs[i].Name : "";
        static int Need(CraftRecipe r, int i) => i < r.Inputs.Count ? r.Inputs[i].Quantity : 0;
        static long Have(CraftRecipe r, int i, Func<uint, long> have) => i < r.Inputs.Count ? have(r.Inputs[i].Item) : 0;

        /// <summary>Lời lúc mở cửa sổ: cửa sổ trống.</summary>
        public void Open(Func<uint, long> have)
        {
            Text = Prompt(have);
            Ready = false;
            Changed();
        }

        /// <summary>
        /// Đặt cả chồng ở ô túi (nút Chọn). Trả lời từ chối (lời server game gốc; client tự kiểm vì server không giữ cửa sổ), null khi
        /// đã đặt. Đặt xong thì chữ về công thức và cờ sẵn sàng tính lại như <c>s2c/92</c>.
        /// </summary>
        public string Put(int slot, ItemStack bag, Func<int, ItemStack> bagAt, Func<uint, long> have, long xu)
        {
            if (bag == null) return SmithSpec.ItemChanged;
            if (Placed(slot) || Grid.Exists(p => p.ItemId == bag.ItemId)) return CraftSpec.AlreadyPicked;
            int role = RoleOf(bag.ItemId);
            if (role < 0 || Grid.Count >= Slots) return CraftSpec.NotSuitable;
            // Hai mảnh cánh cùng vai: chỉ một.
            if (Grid.Exists(p => RoleOf(p.ItemId) == role)) return CraftSpec.NotSuitable;
            Grid.Add(new CraftPlaced { Slot = slot, ItemId = bag.ItemId });
            Recompute(bagAt, have, xu);
            return null;
        }

        /// <summary>Bỏ một chồng ra (nút Bỏ ra): về túi.</summary>
        public void TakeOut(CraftPlaced p, Func<int, ItemStack> bagAt, Func<uint, long> have, long xu)
        {
            if (p == null || !Grid.Remove(p)) return;
            Recompute(bagAt, have, xu);
        }

        void Recompute(Func<int, ItemStack> bagAt, Func<uint, long> have, long xu)
        {
            Text = Prompt(have);
            Ready = IsReady(bagAt, xu);
            Changed();
        }

        /// <summary>
        /// Sẵn sàng (thay cho cờ của <c>s2c/92</c>): mỗi nguyên liệu của công thức có một chồng đã đặt đủ số (game gốc: "Mỗi loại cần
        /// đủ số trong một ô") và đủ Xu.
        /// </summary>
        public bool IsReady(Func<int, ItemStack> bagAt, long xu)
        {
            CraftRecipe r = Recipe;
            if (r == null || (ulong)Math.Max(0, xu) < r.Xu) return false;
            foreach (CraftInput i in r.Inputs)
            {
                CraftPlaced p = Grid.Find(g => g.ItemId == i.Item);
                ItemStack it = p != null ? bagAt?.Invoke(p.Slot) : null;
                if (it == null || it.ItemId != p.ItemId || it.Quantity < i.Quantity) return false;
            }
            return true;
        }

        /// <summary>Nút Kết hợp sáng khi lưới có món (<c>sqad.h()</c>: <c>br.size &gt; 0</c>).</summary>
        public bool StartLit => Grid.Count > 0;

        /// <summary>
        /// Bấm Kết hợp (<c>sqad.e(11)</c>): "" thì không làm gì (lưới trống, nút tắt); <see cref="SmithSpec.NotEnough"/> khi chưa sẵn sàng
        /// (<c>bq</c> = 0); null thì gửi.
        /// </summary>
        public string StartCheck()
        {
            if (Grid.Count == 0) return "";
            return Ready && Recipe != null ? null : SmithSpec.NotEnough;
        }

        /// <summary>Kết quả (<c>s2c/93</c> → <c>sqk.a(B, Array)</c>): chữ "|2|Kết hợp thành công" / "|1|Kết hợp thất bại"; cờ sẵn sàng giữ nguyên.</summary>
        public void Result(CraftResultRow r)
        {
            if (r == null) return;
            Text = r.Successes > 0 ? CraftSpec.Ok : CraftSpec.Fail;
            Changed();
        }

        /// <summary>
        /// Túi vừa đổi (server, sau một lần chế): lưới giữ các chồng còn lại như <c>br</c> = món của <c>s2c/93</c> (nguyên liệu còn lại);
        /// chồng đã hết hay ô đổi món thì bỏ, cờ sẵn sàng tính lại.
        /// </summary>
        public void Sync(Func<int, ItemStack> bagAt, long xu)
        {
            int n = Grid.RemoveAll(p => bagAt?.Invoke(p.Slot) is not ItemStack it || it.ItemId != p.ItemId);
            // Cờ sẵn sàng theo túi, Xu mới (server không giữ cửa sổ nên không có s2c/92 tính lại); chữ kết quả giữ nguyên.
            bool ready = IsReady(bagAt, xu);
            if (n > 0 || ready != Ready)
            {
                Ready = ready;
                Changed();
            }
        }

        /// <summary>Hộp bận: "Đang " + chữ thường của tiêu đề + "..." (như cửa sổ Pháp sư).</summary>
        public string BusyText => SmithSpec.BusyPrefix + Title.Trim().ToLowerInvariant() + SmithSpec.BusySuffix;
    }
}
