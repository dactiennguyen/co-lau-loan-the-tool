using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;

namespace Games.Core.Smith
{
    /// <summary>Cửa sổ nào của Pháp sư (nút menu của NPC 161).</summary>
    public enum SmithMode
    {
        Upgrade,
        Careful,
        Transmute,
        Split,
        Fuse,
        /// <summary>Chế tạo → Đổi hệ trang bị (cửa sổ 2 ô).</summary>
        Reelement,
        /// <summary>Chế tạo → Ghép Nhẫn Luyện Ngục (cửa sổ 2 ô).</summary>
        RingMerge,
        /// <summary>Chế tạo → Linh thú → Khai Linh (2 ô), Tẩy Linh (2 ô), Phóng sinh (1 ô).</summary>
        SpiritOpen,
        SpiritWash,
        SpiritRelease,
        /// <summary>Ghép bùa (danh sách bùa, project đặt).</summary>
        CharmMerge,
        /// <summary>Chế tạo → Tẩy cánh, cải trang (cửa sổ 2 ô).</summary>
        GearWash,
        /// <summary>Bảo thạch → Đục lỗ (trang bị + Búa Đục Lỗ), Nâng sao (trang bị + vật phẩm nâng sao): docs/remake/bao-thach-plan.md.</summary>
        Socket,
        StarUp,
        /// <summary>Bảo thạch → Khảm bảo thạch: trang bị, một viên đá.</summary>
        Inlay,
        /// <summary>Bảo thạch → Chế Tạo Bảo Thạch: chọn cấp, Huyết Thạch + Kim Thạch ra một viên ngẫu nhiên.</summary>
        GemCraft,
        /// <summary>Bảo thạch → Dung hợp: 2–4 viên cùng loại, cùng cấp ra một viên cấp trên.</summary>
        GemFuse,
        /// <summary>Bảo thạch → Gỡ bảo thạch: trang bị đã khảm, chọn một viên, tốn Kim theo cấp đá (tách khỏi Khảm, chủ game 27/12).</summary>
        Unsocket,
    }

    /// <summary>Vai của một món đã đặt vào lưới.</summary>
    public enum SmithRole
    {
        Stone,
        Charm,
        Transmuter,
        /// <summary>Món server trả sau Bắt đầu, chỉ để xem (như <c>bp = món nhận được</c> của game gốc); không gửi lại.</summary>
        Received,
    }

    /// <summary>Một món đặt vào cửa sổ: ô túi gốc và bản để vẽ (số lượng là số đã đặt).</summary>
    public sealed class SmithPlaced
    {
        public int Slot;
        public ItemStack Item = null!;
        public SmithRole Role;
    }

    /// <summary>
    /// Trạng thái cửa sổ Pháp sư, như các trường tĩnh của <c>com.d.sqk</c> trong game gốc: món ở ô trái (<c>bl</c>), đích
    /// Chuyển hoá (<c>bo</c>), lưới (<c>bp</c> / <c>br</c>), cờ sẵn sàng (<c>bk</c> / <c>bq</c>), xem trước cấp sau (<c>bm</c>),
    /// chữ bên phải. Server của bản làm lại không giữ cửa sổ, nên mỗi lần đổi client gửi lại đủ món
    /// (<see cref="Request"/>) và server trả chữ + cờ sẵn sàng (captures/evidence-smith-0212/README.md).
    /// </summary>
    public sealed partial class SmithBench
    {
        readonly Func<int, ItemDef?> _def;

        /// <summary>Luật của loại cửa sổ đang mở (Nâng cấp, Luyện đá, cửa sổ 2 ô, Linh thú): <see cref="WindowRules.For"/>.</summary>
        readonly WindowRules _rules;

        public SmithBench(SmithMode mode, Func<int, ItemDef?>? def)
        {
            Mode = mode;
            _def = def ?? (_ => null);
            _rules = WindowRules.For(mode);
            Text = Prompt;
        }

        public SmithMode Mode { get; }
        public bool IsFuse => _rules.IsFuse;

        /// <summary>
        /// Đổi hệ, Ghép Nhẫn (cửa sổ 2 ô của Chế tạo, <c>sqad</c> như Luyện đá, đo CR1) và ba cửa sổ Linh thú (project đặt): vài ô, server trả
        /// chữ và cờ sẵn sàng.
        /// </summary>
        public bool IsPair => _rules.IsPair;

        /// <summary>Ghép bùa: danh sách bùa đã đặt, mỗi dòng một chồng của túi.</summary>
        public bool IsCharmMerge => _rules.IsCharmMerge;

        /// <summary>Số bùa nhiều nhất theo mã bùa server gửi (<see cref="ISmithService.CharmLimits"/>); null thì <see cref="SmithSpec.CharmMergeSlots"/>.</summary>
        public IReadOnlyDictionary<int, int>? CharmLimits { get; set; }

        /// <summary>Số món đặt được nhiều nhất khi đặt món <paramref name="itemId"/>: số ô lưới; Ghép bùa theo từng loại bùa.</summary>
        public int Capacity(int itemId) =>
            !IsCharmMerge ? GridSize : CharmLimits != null && CharmLimits.TryGetValue(itemId, out int max) ? max : SmithSpec.CharmMergeSlots;

        /// <summary>Khai Linh, Tẩy Linh, Phóng sinh.</summary>
        public bool IsSpirit => _rules.IsSpirit;

        /// <summary>Đục lỗ, Nâng sao: ô trái là trang bị, lưới là búa / vật phẩm nâng sao, có hàng lỗ / sao.</summary>
        public bool IsGearStep => Mode == SmithMode.Socket || Mode == SmithMode.StarUp;
        public bool IsInlay => Mode == SmithMode.Inlay;
        public bool IsGemCraft => Mode == SmithMode.GemCraft;
        public bool IsGemFuse => Mode == SmithMode.GemFuse;
        public bool IsUnsocket => Mode == SmithMode.Unsocket;

        /// <summary>Một trong các cửa sổ Bảo thạch (Đục lỗ, Nâng sao, Khảm, Gỡ, Chế Tạo, Dung hợp).</summary>
        public bool IsGemJob => Mode is SmithMode.Socket or SmithMode.StarUp or SmithMode.Inlay or SmithMode.Unsocket or SmithMode.GemCraft or SmithMode.GemFuse;

        /// <summary>Gỡ bảo thạch: lỗ đang chọn của trang bị ở ô trái (0…); −1 khi chưa chọn.</summary>
        public int Hole { get; private set; } = -1;

        /// <summary>Gỡ bảo thạch: viên ở lỗ đang chọn; trống khi chưa chọn hay lỗ không còn đá.</summary>
        public GemSocket ChosenGem => IsUnsocket && Main != null && Hole >= 0 ? GemSpec.At(Main.Item, Hole) : GemSocket.Empty;

        /// <summary>Gỡ bảo thạch: chọn viên ở lỗ <paramref name="hole"/> để gỡ; true khi đã đổi (cửa sổ hỏi giá lại).</summary>
        public bool ChooseHole(int hole)
        {
            if (!IsUnsocket || Main == null || hole == Hole || !GemSpec.At(Main.Item, hole).Filled) return false;
            Hole = hole;
            DropReceived();
            _resultText = null;
            Stale();
            Changed();
            return true;
        }

        /// <summary>
        /// Luật số bảo thạch vừa đổi (admin lưu cấu hình): báo giá đang hiện có thể sai phí, số nguyên liệu, nên tắt nút cho tới báo giá
        /// mới. Trả true khi là cửa sổ Bảo thạch (cần hỏi lại).
        /// </summary>
        public bool GemRulesChanged()
        {
            if (!IsGemJob) return false;
            // Chế Tạo: cấp chọn được theo luật mới (admin nâng / hạ max_level lúc cửa sổ đang mở).
            CraftMaxLevel = Math.Max(1, GemSpec.Rules.MaxLevel);
            if (CraftLevel > CraftMaxLevel) CraftLevel = CraftMaxLevel;
            DropQuote();
            return true;
        }

        /// <summary>Bỏ báo giá đang hiện (tắt nút) cho tới báo giá của lần hỏi kế tiếp.</summary>
        public void DropQuote()
        {
            Ready = false;
            Stale();
            Changed();
        }

        /// <summary>Chế Tạo Bảo Thạch: cấp đá đang chọn (1…<see cref="CraftMaxLevel"/>).</summary>
        public int CraftLevel { get; private set; } = 1;

        /// <summary>Chế Tạo Bảo Thạch: dùng nguyên liệu khoá (ra đá khoá); false thì chỉ nguyên liệu không khoá.</summary>
        public bool CraftLocked { get; private set; } = true;

        /// <summary>Cấp cao nhất chọn được ở Chế Tạo Bảo Thạch (<see cref="GemRules.MaxLevel"/> server gửi).</summary>
        public int CraftMaxLevel { get; set; } = Math.Max(1, GemSpec.Rules.MaxLevel);

        /// <summary>Đổi cấp đá muốn chế (kẹp trong 1…<see cref="CraftMaxLevel"/>); true khi đã đổi (cửa sổ hỏi giá lại).</summary>
        public bool SetCraftLevel(int level)
        {
            level = Math.Max(1, Math.Min(CraftMaxLevel, level));
            if (level == CraftLevel) return false;
            CraftLevel = level;
            _resultText = null;
            Grid.Clear();
            Stale();
            Changed();
            return true;
        }

        /// <summary>Chọn dùng nguyên liệu khoá hay không khoá; true khi đã đổi.</summary>
        public bool SetCraftLocked(bool locked)
        {
            if (locked == CraftLocked) return false;
            CraftLocked = locked;
            _resultText = null;
            Grid.Clear();
            Stale();
            Changed();
            return true;
        }

        /// <summary>
        /// Bắt đầu sẽ dùng một món đã khảm đá hay nâng sao làm nguyên liệu (Ghép Nhẫn: nhẫn mất, đá và sao mất theo): cửa sổ hỏi trước
        /// (docs/remake/bao-thach-plan.md B7). Nâng cấp, Tách đá, Đổi hệ, Tẩy cánh giữ đá; Chuyển hoá mang đá sang món đích.
        /// </summary>
        public bool EatsGems => Job == SmithJob.RingMerge && Grid.Exists(p => p.Role != SmithRole.Received && GemSpec.HasGemsOrStars(p.Item));

        /// <summary><see cref="GemSpec.IsGemGear"/>.</summary>
        bool IsGemGear(ItemStack it) => GemSpec.IsGemGear(_def(it.ItemId));

        /// <summary>Cửa sổ lưới + chữ (<c>sqad</c>): Luyện đá, Ghép bùa và hai cửa sổ 2 ô.</summary>
        public bool IsGrid => IsFuse || IsPair || IsCharmMerge;

        public SmithJob Job => _rules.Job;
        public string Title => _rules.Title;
        public string Prompt => _rules.Prompt;
        public string StartLabel => _rules.StartText ?? (IsGrid ? SmithSpec.StartFuse : SmithSpec.StartUpgrade);

        /// <summary>Số ô lưới: 18, Tách đá 0, Luyện đá 24, Đổi hệ và Ghép Nhẫn 2, Khai Linh 2, Tẩy Linh 3, Phóng sinh 1, Ghép bùa 0 (danh sách), Tẩy cánh / cải trang 2.</summary>
        public int GridSize => _rules.GridSize;

        /// <summary>Có ô phải và mũi tên (<c>sqbm.r</c> = n &gt; 0): mọi cửa sổ của <c>sqjf</c> trừ Tách đá.</summary>
        public bool HasRightSlot => !IsGrid && GridSize > 0;

        public SmithPlaced? Main { get; private set; }
        public SmithPlaced? Target { get; private set; }
        public List<SmithPlaced> Grid { get; } = new List<SmithPlaced>();
        public bool Ready { get; private set; }
        public string Text { get; private set; }
        public SmithPreview? Preview { get; private set; }

        /// <summary>Tăng mỗi lần trạng thái đổi: cửa sổ vẽ lại.</summary>
        public int Version { get; private set; }

        /// <summary>Cấp cũ → mới của ô trái / ô phải sau một kết quả lên cấp (hiệu ứng <c>sqbl</c>); −1 khi không có.</summary>
        public (int from, int to) MainFlash { get; private set; } = (-1, -1);
        public (int from, int to) TargetFlash { get; private set; } = (-1, -1);

        int _quietQuotes;
        /// <summary>
        /// Số lần hỏi chung của mọi bàn (u16, vòng lại): cửa sổ đóng rồi mở lại thì bàn mới vẫn không nhận báo giá của bàn cũ.
        /// </summary>
        static int s_seq;
        /// <summary>
        /// Cửa sổ bảo thạch (<see cref="WindowRules.RequotesOnChange"/>): số của lần hỏi giá mới nhất (<see cref="SmithRequest.Seq"/>); −1 khi chưa hỏi.
        /// Server lặp lại số này trong SmithQuote (<see cref="SmithQuote.Seq"/>): báo giá mang số khác là của lựa chọn cũ (đổi cấp, đổi món trước khi
        /// giá về, cửa sổ trước), không được bật nút Bắt đầu (docs/remake/bao-thach-impl.md mục 4).
        /// </summary>
        int _askSeq = -1;
        /// <summary>Giá của báo giá nhận gần nhất (<see cref="SmithRequest.Seen"/>).</summary>
        GemSeenPrice _seen;

        /// <summary>Việc bảo thạch: giá của báo giá đang hiện (gửi kèm khi bấm làm).</summary>
        public GemSeenPrice SeenPrice => _seen;

        /// <summary>Số của các lần hỏi gửi ngay sau một kết quả (<see cref="AsksAfterResult"/>, <see cref="SyncPlaced"/>): báo giá của chúng giữ lời kết quả.</summary>
        readonly HashSet<int> _afterResultSeqs = new HashSet<int>();
        /// <summary>Lần hỏi giá của lựa chọn đang đặt không gửi được (<see cref="AskLost"/>): trả lời nào tới cũng là của lựa chọn cũ.</summary>
        bool _unasked;
        /// <summary>Lần hỏi giá sau một lần Khai Linh, Tẩy cánh / cải trang (<see cref="AsksAfterResult"/>): chỉ lấy cờ sẵn sàng, giữ lời "thành công" khi còn nâng tiếp được.</summary>
        int _afterResultQuotes;

        /// <summary>Lời của kết quả đang hiện; null khi chưa có kết quả hay người chơi đã đặt, bỏ món. Các lần hỏi giá sau kết quả viết dưới lời này.</summary>
        string? _resultText;
        /// <summary>Lời lúc trống server gửi gần nhất (<see cref="AsksWhenEmpty"/>); null thì dùng lời viết sẵn <see cref="Prompt"/>.</summary>
        string? _emptyText;
        readonly List<string> _choices = new List<string>();

        /// <summary>
        /// Tẩy Linh có Định Linh Phù (project đặt 11/12): các dòng giữ được server gửi ở lần hỏi giá khi chưa chọn dòng. Có lựa chọn thì
        /// cửa sổ hiện hộp chọn; chọn xong hỏi giá lại kèm <see cref="Keep"/>.
        /// </summary>
        public IReadOnlyList<string> Choices => _choices;

        public bool NeedsChoice => _choices.Count > 0;

        /// <summary>Vị trí dòng giữ lại đã chọn trong <see cref="Choices"/>; −1 khi chưa chọn. Đổi món trong cửa sổ thì chọn lại.</summary>
        public int Keep { get; private set; } = -1;

        /// <summary>Cửa sổ đã tự mở hộp chọn cho các món đang đặt (đóng hộp thì không tự mở lại, bấm Kết hợp để mở).</summary>
        public bool ChoiceShown { get; set; }

        public void ChooseKeep(int index)
        {
            Keep = index;
            Changed();
        }

        void ResetKeep()
        {
            Keep = -1;
            ChoiceShown = false;
            _choices.Clear();
        }

        public static bool IsCharm(int id) =>
            id >= SmithSpec.CharmFirst && id <= SmithSpec.CharmLast || id == SmithSpec.CharmTop;
        public static bool IsTransmuter(int id) =>
            id >= SmithSpec.TransmuterFirst && id <= SmithSpec.TransmuterLast || id == SmithSpec.TransmuterTop;
        public static bool IsLinhChau(int id) => id >= SmithSpec.LinhChauFirst && id <= SmithSpec.LinhChauLast;
        public static bool IsHellRing(int id) => SmithSpec.RingTiers.IndexOf(id) >= 0;

        bool IsEquipment(ItemStack it) => _def(it.ItemId)?.IsEquipment ?? false;
        bool IsPet(int id) => _def(id)?.type == SmithSpec.PetType;

        /// <summary>Trang bị Pháp sư nhận (không phải thú cưng, thẻ danh hiệu: server không coi là trang bị, trả "Vật phẩm không phù hợp").</summary>
        bool IsGear(ItemStack it) => IsEquipment(it) && _def(it.ItemId)?.type is not (SmithSpec.PetType or SmithSpec.TitleType);

        /// <summary>Cánh, cải trang: không có hệ nên không đổi hệ được.</summary>
        bool HasNoElement(int id) => _def(id)?.type is SmithSpec.WingType or SmithSpec.CostumeType;

        /// <summary>Món túi đặt được vào cửa sổ đang mở (<see cref="WindowRules.Accepts"/>).</summary>
        public bool Accepts(ItemStack? bag) => bag != null && _rules.Accepts(this, bag);

        /// <summary>
        /// Nâng cấp [Thường], [Cẩn thận]: không có tab, trang bị, đá, bùa chọn ở bảng mở từ dấu "+" của ô trang bị, lưới đá, ô bùa
        /// (<see cref="SmithPick"/>).
        /// </summary>
        public bool UsesPickers => _rules.UsesPickers;

        /// <summary>Món hiện ở bảng chọn <paramref name="pick"/>: món cửa sổ nhận, đúng loại của bảng.</summary>
        public bool Pickable(SmithPick pick, ItemStack? it) =>
            it != null && _rules.Accepts(this, it) && pick switch
            {
                SmithPick.Gear => IsGear(it),
                SmithPick.Stone => ItemKinds.IsStone(it.ItemId),
                SmithPick.Charm => IsCharm(it.ItemId),
                SmithPick.Other => !IsEquipment(it),
                SmithPick.Source => IsGear(it) && it.Plus > 0,
                SmithPick.Target => IsGear(it) && it.Plus == 0 && it.Holes == 0 && it.Stars == 0 && !IsHellRing(it.ItemId) && FitsSource(it),
                _ => true,
            };

        /// <summary>
        /// Chuyển hoá: đồ đích cùng ô mặc với đồ nguồn đã đặt, cấp mặc bằng hoặc cao hơn (server từ chối "phải cùng loại" hay vì bậc);
        /// chưa đặt nguồn thì món nào cũng được.
        /// </summary>
        internal bool FitsSource(ItemStack it)
        {
            if (Main == null) return true;
            ItemDef? src = _def(Main.Item.ItemId), dst = _def(it.ItemId);
            if (src == null || dst == null) return true;
            bool known = ItemSpec.EquipSlots.TryGetValue(src.type, out int a) & ItemSpec.EquipSlots.TryGetValue(dst.type, out int b);
            return (!known || a == b) && dst.level >= src.level;
        }

        /// <summary>Bảng trang bị (đặt từng món, không hỏi số lượng): ô trang bị, đồ nguồn, đồ đích.</summary>
        public static bool IsGearPick(SmithPick pick) => pick is SmithPick.Gear or SmithPick.Source or SmithPick.Target;

        /// <summary>
        /// Bảng mở từ dấu "+" của lưới: Nâng cấp chỉ đá (bùa ở ô riêng); cửa sổ có ô trang bị riêng (Chuyển hoá, Đục lỗ, Nâng sao) chỉ vật
        /// phẩm không phải trang bị; Luyện đá, hai cửa sổ 2 ô, Ghép bùa, Dung hợp mọi món cửa sổ nhận.
        /// </summary>
        public SmithPick GridPick => UsesPickers ? SmithPick.Stone : HasRightSlot || IsGearStep ? SmithPick.Other : SmithPick.Any;

        /// <summary>Cửa sổ nhận món đang mặc (Nâng cấp [Thường], [Cẩn thận], Tẩy cánh / cải trang): <see cref="SmithWorn"/>.</summary>
        public bool TakesWorn => _rules.TakesWorn;

        /// <summary>
        /// Cửa sổ trống vẫn hỏi server (0 ô) để lấy lời lúc trống theo luật đang chạy (admin sửa được): Luyện đá (số viên), Đổi hệ (số Linh
        /// Châu theo bậc), Ghép Nhẫn (tỉ lệ), Ghép bùa, ba cửa sổ Linh thú, Tẩy cánh / cải trang. Lời viết sẵn chỉ hiện trong lúc chờ trả lời.
        /// </summary>
        public bool AsksWhenEmpty => _rules.AsksWhenEmpty;

        void Changed() => Version++;

        /// <summary>Món đặt từng viên và cộng dồn được từ cùng một chồng: đá, bùa của Ghép bùa.</summary>
        bool ByUnit(ItemStack bag) => IsCharmMerge || ItemKinds.IsStone(bag.ItemId) || _rules.ByUnit(bag.ItemId);

        /// <summary>Số món của ô túi đang nằm trong cửa sổ (không tính món server trả).</summary>
        public int PlacedFrom(int slot)
        {
            int n = 0;
            if (Main != null && Main.Slot == slot && Main.Role != SmithRole.Received) n += Main.Item.Quantity;
            if (Target != null && Target.Slot == slot) n += Target.Item.Quantity;
            foreach (SmithPlaced p in Grid)
                if (p.Slot == slot && p.Role != SmithRole.Received) n += p.Item.Quantity;
            return n;
        }

        /// <summary>Viên trong lưới (không tính món server trả).</summary>
        public int GridUnits
        {
            get
            {
                int n = 0;
                foreach (SmithPlaced p in Grid)
                    if (p.Role == SmithRole.Stone) n += p.Item.Quantity;
                return n;
            }
        }

        /// <summary>
        /// Món túi như bảng chọn hiện: đã đặt thì bỏ khỏi túi (<c>bag[ô] = null</c>), riêng đá thì trừ từng viên
        /// (<c>com.d.sqk.c</c>: <c>bag[ô].s -= 1</c>).
        /// </summary>
        public ItemStack? Shown(int slot, ItemStack? bag)
        {
            if (bag == null) return null;
            int n = PlacedFrom(slot);
            if (n == 0) return bag;
            if (!ByUnit(bag) || bag.Quantity - n <= 0) return null;
            ItemStack c = bag.Clone();
            c.Quantity = bag.Quantity - n;
            return c;
        }

        /// <summary>Số viên còn đặt thêm được từ ô này: <c>sqx.a(số trong ô, tối đa, đã đặt)</c> 0x1efd7e8 = kẹp(min(số, tối đa − đã đặt), ≥ 0).</summary>
        public int MaxMore(int slot, ItemStack bag)
        {
            ItemStack? shown = Shown(slot, bag);
            if (shown == null) return 0;
            return Math.Max(0, Math.Min(shown.Quantity, Capacity(bag.ItemId) - GridUnits));
        }

        /// <summary>Có nút "Chọn nhiều": món là đá (Ghép bùa: bùa) và đặt thêm được hơn 1 viên (<c>sqo.a()</c> 0x3243da0).</summary>
        public bool CanPickMany(int slot, ItemStack bag) => bag != null && !IsPair && ByUnit(bag) && MaxMore(slot, bag) > 1;

        void DropReceived()
        {
            Grid.RemoveAll(p => p.Role == SmithRole.Received);
            if (Main != null && Main.Role == SmithRole.Received) Main.Role = SmithRole.Stone;
        }

        static SmithPlaced Unit(int slot, ItemStack bag, int qty, SmithRole role)
        {
            ItemStack c = bag.Clone();
            c.Quantity = qty;
            return new SmithPlaced { Slot = slot, Item = c, Role = role };
        }

        /// <summary>
        /// Đặt <paramref name="qty"/> món từ ô túi (nút Chọn / Chọn nhiều). Trả lỗi khi không đặt được (lời của server game
        /// gốc, ở đây client tự kiểm vì server không giữ cửa sổ; chữ ở <see cref="SmithErrorText"/>), <see cref="SmithError.None"/>
        /// khi đã đặt. Luật theo loại cửa sổ ở <see cref="WindowRules.Put"/>.
        /// </summary>
        public SmithError Put(int slot, ItemStack bag, int qty)
        {
            SmithError error = _rules.Put(this, slot, bag, qty);
            if (error != SmithError.None) return error;
            ResetKeep();
            ForgetRefill();
            _resultText = null;
            Stale();
            Changed();
            return error;
        }

        /// <summary>Món đặt hay lựa chọn vừa đổi: cửa sổ bảo thạch chờ báo giá mới (<see cref="WindowRules.RequotesOnChange"/>).</summary>
        void Stale()
        {
            if (_rules.RequotesOnChange) Ready = false;
            // Món đã đổi: bản xem trước của báo giá cũ không còn đúng, chờ báo giá mới.
            _stepRow = null;
            _coming.Clear();
        }

        /// <summary>
        /// Phần đầu chung của Nâng cấp, Luyện đá và Ghép bùa: món đổi (không còn trong túi, hay đặt lại một món không phải đá) thì báo; bỏ món
        /// server trả.
        /// </summary>
        SmithError PrepareGridPut(int slot, ItemStack bag)
        {
            if (bag == null || PlacedFrom(slot) > 0 && !ByUnit(bag)) return SmithError.ItemChanged;
            DropReceived();
            return SmithError.None;
        }

        /// <summary>Đặt <paramref name="qty"/> viên đá vào lưới (từng viên một ô); lưới không đủ chỗ thì <paramref name="full"/>.</summary>
        SmithError PutStones(int slot, ItemStack bag, int qty, SmithError full)
        {
            int n = Math.Min(Math.Max(1, qty), Shown(slot, bag)?.Quantity ?? 0);
            if (n <= 0) return SmithError.ItemChanged;
            if (GridUnits + n > GridSize) return full;
            for (int i = 0; i < n; i++) Grid.Add(Unit(slot, bag, 1, SmithRole.Stone));
            return SmithError.None;
        }

        /// <summary>Đặt <paramref name="qty"/> bùa: cộng vào dòng của chồng đó, chưa có thì thêm dòng.</summary>
        SmithError PutCharms(int slot, ItemStack bag, int qty)
        {
            int n = Math.Min(Math.Max(1, qty), Shown(slot, bag)?.Quantity ?? 0);
            if (n <= 0) return SmithError.ItemChanged;
            if (GridUnits + n > Capacity(bag.ItemId)) return SmithError.CharmGridFull;
            int i = Grid.FindIndex(p => p.Slot == slot);
            if (i < 0) Grid.Add(Unit(slot, bag, n, SmithRole.Stone));
            else Grid[i] = Unit(slot, bag, Grid[i].Item.Quantity + n, SmithRole.Stone);
            return SmithError.None;
        }

        /// <summary>Bỏ một món ra (nút Bỏ ra): về túi, như <c>sqin.a(món, món.u)</c>.</summary>
        public void TakeOut(SmithPlaced p)
        {
            if (p == null) return;
            if (p == Main)
            {
                Main = null;
                Preview = null;
            }
            else if (p == Target) Target = null;
            else if (!Grid.Remove(p)) return;
            ForgetRefill();
            _resultText = null;
            ResetKeep();
            Stale();
            Changed();
        }

        /// <summary>Chưa đặt gì: chữ là lời nhắc của cửa sổ.</summary>
        public bool Empty => Main == null && Target == null && Grid.TrueForAll(p => p.Role == SmithRole.Received);

        /// <summary>Đặt lại về lời nhắc khi cửa sổ trống.</summary>
        public void ShowPrompt()
        {
            Text = _emptyText ?? Prompt;
            Ready = false;
            // Bàn bảo thạch vừa trống: báo giá của lần hỏi trước (lúc còn món) về sau không được ghi đè lời nhắc; lần hỏi lúc trống (Chế tạo) gọi Asked lấy số mới.
            if (_rules.RequotesOnChange) _unasked = true;
            Changed();
        }

        /// <summary>Bỏ mọi món ra và hiện <paramref name="text"/> ("Ghép nhiều" bắt đầu: các ô túi sắp đổi nên món đã đặt không còn đúng).</summary>
        public void ClearAll(string text)
        {
            Main = Target = null;
            Grid.Clear();
            Preview = null;
            _stepRow = null;
            _coming.Clear();
            Ready = false;
            Text = text;
            ForgetRefill();
            _resultText = null;
            ResetKeep();
            Changed();
        }

        /// <summary>Thay chữ bảng phải (tiến độ, kết quả của "Ghép nhiều").</summary>
        public void ShowText(string text)
        {
            Text = text;
            Changed();
        }

        /// <summary>Gói hỏi giá (<paramref name="start"/> false) hay Bắt đầu với đúng các món đang đặt.</summary>
        public SmithRequest Request(bool start)
        {
            var q = new SmithRequest
            {
                Job = Job, Start = start, Careful = Mode == SmithMode.Careful,
                Item = Main != null && Main.Role != SmithRole.Received ? Main.Slot : -1, Target = Target?.Slot ?? -1,
                Seq = start ? NextSeq() : Math.Max(0, _askSeq),
                Seen = start ? _seen : default,
            };
            if (IsUnsocket)
            {
                q.Hole = ChosenGem.Filled ? Hole : -1;
                return q;
            }
            if (IsGemCraft)
            {
                q.Level = CraftLevel;
                q.UseLocked = CraftLocked;
                return q;
            }
            if (IsPair)
            {
                foreach (SmithPlaced p in Grid)
                    if (p.Role != SmithRole.Received) q.Slots.Add(p.Slot);
                if (Mode == SmithMode.SpiritWash) q.Keep = Keep;
                return q;
            }
            foreach (SmithPlaced p in Grid)
            {
                switch (p.Role)
                {
                    case SmithRole.Charm: q.Charm = p.Slot; break;
                    case SmithRole.Transmuter: q.Transmuter = p.Slot; break;
                    case SmithRole.Stone:
                        int i = q.Stones.FindIndex(s => s.slot == p.Slot);
                        if (i >= 0) q.Stones[i] = (p.Slot, q.Stones[i].qty + p.Item.Quantity);
                        else q.Stones.Add((p.Slot, p.Item.Quantity));
                        break;
                }
            }
            return q;
        }

        /// <summary>
        /// Nút Bắt đầu sáng: Nâng cấp / Chuyển hoá / Tách đá khi có món ở ô trái và server báo sẵn sàng
        /// (<c>sqjf.h()</c>: <c>bl != null &amp;&amp; bk != 0</c>); Luyện đá khi lưới có món (<c>sqad.h()</c>: <c>br.size &gt; 0</c>).
        /// Món server trả (sau một lần Kết hợp) đã về túi nên không tính: lưới chỉ còn món nhận được thì nút tắt.
        /// </summary>
        public bool StartLit => _rules.Lit(this);

        /// <summary>
        /// Bấm Bắt đầu (<c>sqjf.e(11)</c> / <c>sqq</c> 11): <see cref="SmithError.None"/> thì gửi; <see cref="SmithError.NothingPlaced"/>
        /// thì không làm gì (chưa có món ở ô trái); <see cref="SmithError.NotEnough"/> khi chưa sẵn sàng.
        /// </summary>
        public SmithError StartCheck()
        {
            if (_rules.Nothing(this)) return SmithError.NothingPlaced;
            return Ready ? SmithError.None : SmithError.NotEnough;
        }

        /// <summary>
        /// Kết quả hỏi giá. Lần hỏi chỉ để lấy xem trước (sau một kết quả) thì giữ chữ và cờ. Trả lời của việc khác (cửa sổ trước đã
        /// đóng trước khi server trả lời) bỏ qua. Cửa sổ đang trống thì nhớ chữ làm lời lúc trống.
        /// </summary>
        public void Quote(SmithQuote q)
        {
            if (q == null || q.Job != Job) return;
            bool after;
            if (_rules.RequotesOnChange)
            {
                // Chỉ báo giá của lần hỏi mới nhất; lần hỏi sau kết quả nhận ra bằng số của nó. Chưa hỏi lần nào (test, bàn vừa mở) thì báo giá
                // không số (−1) khớp −1.
                if (q.Seq != _askSeq || _unasked) return;
                after = _afterResultSeqs.Contains(q.Seq) || _afterResultQuotes > 0;
                _afterResultSeqs.Clear();
                _afterResultQuotes = 0;
            }
            else
            {
                if (_quietQuotes > 0)
                {
                    _quietQuotes--;
                    return;
                }
                after = _afterResultQuotes > 0;
                if (after) _afterResultQuotes--;
            }
            if (after)
            {
                // Việc bảo thạch: lần hỏi sau kết quả ra giá khác giá vừa làm (admin đổi số) thì hiện báo giá dưới lời kết quả, để người chơi thấy
                // giá mới trước khi bấm tiếp (nút sáng gửi giá này).
                bool newPrice = IsGemJob && q.Ready && !GemSeenPrice.Of(q).Equals(_seen);
                Ready = q.Ready;
                SetChoices(q);
                // Hai lần hỏi sau một kết quả (kết quả tới, rồi túi hết vật phẩm): lời hỏi sau thay lời hỏi trước, lời kết quả vẫn ở trên.
                string shown = _resultText ?? Text;
                // Nâng cấp sau khi đặt lại đá (Refill): luôn hiện báo giá mới (tỉ lệ đổi khi món vừa lên cấp).
                Text = q.Ready && !IsCharmMerge && !IsUpgrade && !newPrice || string.IsNullOrEmpty(q.Text) ? shown : string.IsNullOrEmpty(shown) ? q.Text : shown + "\n|0|" + q.Text;
                Changed();
                return;
            }
            _resultText = null;
            Text = q.Text ?? "";
            Ready = q.Ready;
            SetChoices(q);
            if (Empty && AsksWhenEmpty) _emptyText = Text;
            Changed();
        }

        void SetChoices(SmithQuote q)
        {
            // Đục lỗ / Nâng sao: bản ghi món sau một lần của server (chỉ số đã nhân sao, khoá) cho ô phải.
            _stepRow = IsGearStep && q.Preview != null && q.Preview.Count > 0 ? q.Preview[0] : null;
            _coming.Clear();
            if (q.Preview != null) _coming.AddRange(q.Preview);
            // Việc bảo thạch: giá của báo giá đang hiện, gửi kèm khi bấm làm để server so (nút chỉ sáng sau báo giá này).
            _seen = GemSeenPrice.Of(q);
            _choices.Clear();
            if (q.Choices != null) _choices.AddRange(q.Choices);
            if (_choices.Count == 0) ChoiceShown = false;
        }

        static int NextSeq()
        {
            s_seq = (s_seq + 1) & 0xFFFF;
            return s_seq;
        }

        /// <summary>
        /// Cửa sổ sắp gửi một lần hỏi giá (<see cref="Request"/> với start false, gọi sau hàm này); gửi không được thì gọi <see cref="AskLost"/>.
        /// Cửa sổ bảo thạch lấy số lần hỏi mới: báo giá của các lần hỏi trước bị bỏ.
        /// </summary>
        public void Asked()
        {
            if (!_rules.RequotesOnChange) return;
            _askSeq = NextSeq();
            _unasked = false;
            if (_afterResultQuotes > 0)
            {
                _afterResultQuotes = 0;
                _afterResultSeqs.Add(_askSeq);
            }
        }

        /// <summary>
        /// Lần hỏi vừa báo trong <see cref="Asked"/> không gửi được: lựa chọn đang đặt chưa có giá, trả lời của các lần hỏi trước không bật nút Bắt đầu
        /// tới lần hỏi sau gửi được.
        /// </summary>
        public void AskLost()
        {
            if (!_rules.RequotesOnChange) return;
            _unasked = true;
        }

        /// <summary>Lần hỏi giá tới chỉ để lấy xem trước cấp sau (server gửi UpgradePreview sau SmithQuote).</summary>
        public void QuietNextQuote() => _quietQuotes++;

        /// <summary>UpgradePreview của món ở ô trái (như <c>s2c/1258</c> → <c>bm</c>).</summary>
        public void Previewed(SmithPreview p)
        {
            if (p == null || Main == null || p.Slot != Main.Slot) return;
            Preview = p;
            Changed();
        }

        /// <summary>
        /// Món ô phải: Chuyển hoá thì đích (<c>bo</c>), không thì bản xem trước cấp sau dựng từ món ô trái và
        /// <see cref="Preview"/> (<c>sqbm.m()</c> → <c>sqbt.a(bl, bm)</c>).
        /// </summary>
        public ItemStack? RightItem
        {
            get
            {
                if (Mode == SmithMode.Transmute) return Target?.Item;
                if (IsGearStep) return Main != null ? GearStepNext(Main.Item) : null;
                if (Main == null || Preview == null) return null;
                ItemStack c = Main.Item.Clone();
                c.Plus = Preview.Plus;
                c.Quality = Preview.Quality;
                c.Stats = new List<KeyValuePair<int, int>>();
                foreach (SmithStatLine l in Preview.Lines) c.Stats.Add(new KeyValuePair<int, int>(l.Stat, (int)(l.Base + l.Plus)));
                return c;
            }
        }

        readonly List<ItemRow> _coming = new List<ItemRow>();

        /// <summary>
        /// Món sẽ ra theo báo giá đang hiện, để vẽ trước trong khung lưới: đá của Tách đá, món của cửa sổ chỉ có lưới (Ghép Nhẫn, Đổi hệ, Linh
        /// thú). Rỗng khi chưa có báo giá, server từ chối, hay lưới đang hiện món vừa nhận.
        /// </summary>
        public IReadOnlyList<ItemRow> Coming =>
            (IsGrid || Mode == SmithMode.Split && Main != null) && !Grid.Exists(p => p.Role == SmithRole.Received) ? _coming : NoRows;

        static readonly ItemRow[] NoRows = Array.Empty<ItemRow>();

        /// <summary>Bản ghi món xem trước của báo giá Đục lỗ / Nâng sao gần nhất (null: chưa có hay báo giá bị từ chối).</summary>
        ItemRow? _stepRow;

        /// <summary>
        /// Đục lỗ / Nâng sao: món sau một lần (thêm một lỗ, một sao); null khi đã đủ. Có bản xem trước của server khớp món (cùng mã, đúng
        /// một lỗ / một sao hơn) thì lấy chỉ số, khoá, đá theo bản đó; không thì chỉ thêm lỗ / sao vào món cũ.
        /// </summary>
        ItemStack? GearStepNext(ItemStack it)
        {
            bool stars = Mode == SmithMode.StarUp;
            if (stars ? it.Stars >= GemSpec.Rules.StarCap : it.Holes >= GemSpec.Rules.HoleCap) return null;
            ItemStack c = it.Clone();
            if (stars) c.Stars++;
            else c.Holes++;
            ItemRow? r = _stepRow;
            if (r != null && ServerItemIds.ClientItemId(r.ItemId) == it.ItemId && r.Holes == c.Holes && r.Stars == c.Stars && r.Plus == it.Plus)
            {
                c.Locked = r.Locked;
                if (r.Stats != null && r.Stats.Count > 0) c.Stats = new List<KeyValuePair<int, int>>(r.Stats);
                c.Gems = r.Gems != null ? new List<GemSocket>(r.Gems) : new List<GemSocket>();
            }
            return c;
        }

        /// <summary>
        /// Ô lưới của món sau việc, để vẽ hiệu ứng kết quả: trang bị / thú vừa nhận (server trả cả chồng vật phẩm còn dư, xếp theo ô túi), món
        /// khác vừa nhận, trang bị / thú còn để lại (Tẩy, Khai Linh), không có nữa thì ô đầu.
        /// </summary>
        public int ResultCell
        {
            get
            {
                bool Main(SmithPlaced p) => IsEquipment(p.Item) || IsPet(p.Item.ItemId);
                int i = Grid.FindIndex(p => p.Role == SmithRole.Received && Main(p));
                if (i < 0) i = Grid.FindIndex(p => p.Role == SmithRole.Received);
                if (i < 0) i = Grid.FindIndex(Main);
                return System.Math.Max(0, i);
            }
        }

        /// <summary>
        /// Món vừa ghép ra trong kết quả <paramref name="r"/> của các món đang đặt (gọi trước <see cref="Result"/>): server trả mọi ô túi đã đổi,
        /// kể cả chồng nguyên liệu còn dư, nên bỏ qua món cùng mã cùng cấp với món đã đặt. Null khi không có.
        /// </summary>
        public ItemRow? MadeRow(SmithResult r) =>
            r.Items.Find(row => !Grid.Exists(p => p.Role != SmithRole.Received && p.Item.ItemId == (int)row.ItemId && p.Item.Plus == row.Plus));

        /// <summary>Dung hợp: viên sẽ ra (cùng loại, cấp trên) khi lưới có đá; null khi trống.</summary>
        public ItemStack? FuseResult
        {
            get
            {
                SmithPlaced? first = Grid.Find(p => p.Role == SmithRole.Stone);
                if (!IsGemFuse || first == null) return null;
                bool locked = Grid.Exists(p => p.Role == SmithRole.Stone && p.Item.Locked);
                return new ItemStack { ItemId = first.Item.ItemId, Quantity = 1, Plus = first.Item.Plus + 1, Locked = locked };
            }
        }

        /// <summary>
        /// Kết quả Bắt đầu (<c>com.d.sqk.sqr.run</c> / <c>squ.run</c>): món ô trái = món sau việc, lưới = các món nhận được,
        /// chữ "|2|… thành công" / "|1|… thất bại"; cờ sẵn sàng về 0 (Luyện đá giữ cờ như <c>bq</c>).
        /// </summary>
        public void Result(SmithResult r, Func<ItemRow, ItemStack> stack)
        {
            if (r == null) return;
            stack ??= row => new ItemStack
            {
                ItemId = (int)row.ItemId, Quantity = row.Quantity, Locked = row.Locked, Plus = row.Plus,
                Stats = new List<KeyValuePair<int, int>>(row.Stats ?? new List<KeyValuePair<int, int>>()),
                Holes = row.Holes, Stars = row.Stars, Gems = new List<GemSocket>(row.Gems ?? new List<GemSocket>()),
            };
            MainFlash = TargetFlash = (-1, -1);
            // Việc bảo thạch: lần hỏi gửi trước kết quả (luật đổi lúc đang chờ) hỏi cho món cũ; báo giá của nó không bật nút. Lần hỏi sau kết quả
            // (Asked) lấy số mới.
            if (_rules.RequotesOnChange) _unasked = true;
            List<SmithPlaced>? kept = _rules.KeepsPlaced(r) ? Grid.FindAll(p => p.Role != SmithRole.Received) : null;
            AsksAfterResult = kept != null && kept.Count > 0 || _rules.AsksAfterResult;
            if (AsksAfterResult) _afterResultQuotes++;
            if (_refill != null) _refill.Armed = true;
            if (_upgradeRefill != null) _upgradeRefill.Armed = true;
            Grid.Clear();
            Preview = null;
            _coming.Clear();
            ResetKeep();
            int next = _rules.TakeResult(this, r, stack);
            _resultText = Text;
            if (kept != null)
            {
                // Món vẫn ở đúng ô túi (server sửa món tại chỗ, trừ vật phẩm trong chồng): đặt lại, món lấy bản sau việc.
                foreach (SmithPlaced p in kept)
                {
                    ItemRow? row = r.Items.Find(x => x.Slot == p.Slot);
                    Grid.Add(new SmithPlaced { Slot = p.Slot, Item = row != null ? stack(row) : p.Item, Role = p.Role });
                }
            }
            for (int i = next; i < r.Items.Count; i++)
                if (kept == null || !kept.Exists(p => p.Slot == r.Items[i].Slot))
                    Grid.Add(new SmithPlaced { Slot = r.Items[i].Slot, Item = stack(r.Items[i]), Role = SmithRole.Received });
            Changed();
        }

        /// <summary>
        /// Kết quả vừa rồi để các món lại trong cửa sổ (Khai Linh, Tẩy cánh / cải trang thành công, project đặt): bấm Kết hợp tiếp mà
        /// không phải đặt lại món và vật phẩm. Cửa sổ gửi ngay một lần hỏi giá; lần đó sẵn sàng thì giữ lời "thành công", không thì thêm lời của server bên dưới.
        /// Chế Tạo Bảo Thạch không đặt món nhưng cũng hỏi lại (nguyên liệu trong túi đã đổi).
        /// </summary>
        public bool AsksAfterResult { get; private set; }

        /// <summary>
        /// Việc bảo thạch: kết quả tới sau khi hết hạn chờ. Sau khi hết hạn người chơi có thể đã đặt, bỏ hay đổi món, nên không đoán món nào
        /// còn đúng: bỏ mọi món ra (túi đã theo server), hiện <paramref name="text"/>, và bỏ mọi báo giá đang trên đường (không bật nút) tới lần
        /// hỏi kế tiếp.
        /// </summary>
        public void DropForLateResult(string text)
        {
            ClearAll(text);
            _afterResultQuotes = 0;
            _afterResultSeqs.Clear();
            if (_rules.RequotesOnChange) _unasked = true;
        }

        /// <summary>Lần hỏi giá sau kết quả không gửi được (mất kết nối): lần hỏi giá thường sau đó không bị coi là lần hỏi sau kết quả.</summary>
        public void SkipAfterResult()
        {
            if (_afterResultQuotes > 0) _afterResultQuotes--;
        }

        /// <summary>
        /// Túi vừa đổi (gói của server tới sau kết quả): món đang đặt lấy lại số lượng, khoá, chỉ số theo ô túi; ô đã trống hay đã là món khác thì bỏ món
        /// ra. Trả true khi có món bị bỏ (cửa sổ hỏi giá lại).
        /// </summary>
        public bool SyncPlaced(Func<int, ItemStack?> bagAt)
        {
            if (!_rules.SyncsPlaced) return false;
            bool removed = false, changed = false;
            for (int i = Grid.Count - 1; i >= 0; i--)
            {
                SmithPlaced p = Grid[i];
                if (p.Role == SmithRole.Received) continue;
                ItemStack? bag = bagAt(p.Slot);
                if (bag == null || bag.ItemId != p.Item.ItemId)
                {
                    Grid.RemoveAt(i);
                    removed = true;
                    continue;
                }
                if (bag.Quantity == p.Item.Quantity && bag.Plus == p.Item.Plus && bag.Locked == p.Item.Locked && SmithResultItem.SameStats(bag.Stats, p.Item.Stats)
                    && GemSpec.SameGems(bag, p.Item)) continue;
                ItemStack c = bag.Clone();
                c.Quantity = bag.Quantity;
                p.Item = c;
                changed = true;
            }
            if (removed) ResetKeep();
            if (removed && !Empty && _resultText != null) _afterResultQuotes++; // lần hỏi lại này không xoá lời kết quả
            if (removed || changed) Changed();
            return removed;
        }

        /// <summary>
        /// Cửa sổ bảo thạch, túi vừa đổi: trang bị đang đặt (cùng món, cùng lỗ / đá / sao, cùng cấp) lấy lại chỉ số theo ô túi, để bảng chi tiết
        /// hiện đúng sau khi admin đổi chỉ số viên đá (server gửi lại túi). Chỉ để xem: giá không phụ thuộc chỉ số nên không hỏi lại; món khác
        /// hay đá khác thì để nguyên (kết quả / lần hỏi giá lo).
        /// </summary>
        public void SyncMainStats(Func<int, ItemStack?> bagAt)
        {
            if (!IsGemJob || Main == null || Main.Role == SmithRole.Received) return;
            ItemStack? bag = bagAt(Main.Slot);
            ItemStack m = Main.Item;
            if (bag == null || bag.ItemId != m.ItemId || bag.Plus != m.Plus || !GemSpec.SameGems(bag, m)) return;
            if (!string.IsNullOrEmpty(bag.Uid) && !string.IsNullOrEmpty(m.Uid) && bag.Uid != m.Uid) return;
            if (bag.Locked == m.Locked && SmithResultItem.SameStats(bag.Stats, m.Stats)) return;
            ItemStack c = bag.Clone();
            c.Quantity = m.Quantity;
            Main.Item = c;
            Changed();
        }

        /// <summary>Ghép bùa: các bùa của lần vừa bấm Kết hợp, để đặt lại cho lần sau.</summary>
        sealed class RefillPlan
        {
            public int ItemId, Before;
            /// <summary>Số bùa khoá và không khoá đã đặt: đặt lại đúng từng loại, không lấy loại này bù loại kia.</summary>
            public int Locked, Unlocked;
            public readonly List<int> Slots = new List<int>();
            public bool Armed;
        }

        RefillPlan? _refill;

        static int CountOf(IReadOnlyList<ItemStack?> bag, int open, int id)
        {
            int n = 0;
            for (int i = 0; i < Math.Min(open, bag.Count); i++)
                if (bag[i] is ItemStack it && it.ItemId == id) n += it.Quantity;
            return n;
        }

        /// <summary>Vừa gửi Bắt đầu của Ghép bùa: nhớ bùa đang đặt và số bùa đó trong túi.</summary>
        public void NoteStart(IReadOnlyList<ItemStack?> bag, int open)
        {
            ForgetRefill();
            if (IsUpgrade)
            {
                NoteUpgrade(bag, open);
                return;
            }
            if (!IsCharmMerge) return;
            foreach (SmithPlaced p in Grid)
            {
                if (p.Role == SmithRole.Received) continue;
                _refill ??= new RefillPlan { ItemId = p.Item.ItemId, Before = CountOf(bag, open, p.Item.ItemId) };
                if (p.Item.Locked) _refill.Locked += p.Item.Quantity;
                else _refill.Unlocked += p.Item.Quantity;
                if (!_refill.Slots.Contains(p.Slot)) _refill.Slots.Add(p.Slot);
            }
        }

        /// <summary>
        /// Túi mới tới sau kết quả Ghép bùa: còn đủ thì đặt lại đúng loại bùa, đúng số bùa khoá và số bùa không khoá như lần trước để bấm
        /// Kết hợp tiếp; thiếu một trong hai loại thì không đặt. Trả true khi đã đặt (cửa sổ hỏi giá lại, lời kết quả ở trên báo giá mới).
        /// </summary>
        public bool Refill(IReadOnlyList<ItemStack?> bag, int open)
        {
            if (_upgradeRefill != null) return RefillUpgrade(bag, open);
            RefillPlan? f = _refill;
            // Gói túi chưa tới (gói khác tới trước): số bùa vẫn như lúc bấm.
            if (f == null || !f.Armed || CountOf(bag, open, f.ItemId) >= f.Before) return false;
            _refill = null;
            var slots = new List<int>(f.Slots);
            for (int i = 0; i < Math.Min(open, bag.Count); i++)
                if (!slots.Contains(i)) slots.Add(i);
            var next = new List<SmithPlaced>();
            int locked = f.Locked, unlocked = f.Unlocked;
            foreach (int slot in slots)
            {
                if (slot >= Math.Min(open, bag.Count) || !(bag[slot] is ItemStack it) || it.ItemId != f.ItemId) continue;
                int take = Math.Min(it.Quantity, it.Locked ? locked : unlocked);
                if (it.Locked) locked -= take;
                else unlocked -= take;
                if (take > 0) next.Add(Unit(slot, it, take, SmithRole.Stone));
            }
            if (locked + unlocked > 0) return false;
            Grid.Clear();
            Grid.AddRange(next);
            _afterResultQuotes++;
            Changed();
            return true;
        }

        /// <summary>Nâng cấp [Thường] / [Cẩn thận]: có Tự chọn đá và đặt lại đá sau mỗi lần nâng.</summary>
        public bool IsUpgrade => Mode is SmithMode.Upgrade or SmithMode.Careful;

        void ForgetRefill()
        {
            _refill = null;
            _upgradeRefill = null;
        }

        /// <summary>Nâng cấp: đá (theo mã, mọi cấp khoá lẫn không khoá) và bùa của lần vừa bấm Bắt đầu, để đặt lại cho lần sau.</summary>
        sealed class UpgradeRefillPlan
        {
            /// <summary>Mã đá → số viên, theo thứ tự đã đặt.</summary>
            public readonly List<(int id, int qty)> Stones = new List<(int id, int qty)>();
            /// <summary>Mã bùa bảo vệ đã đặt; −1 khi không có.</summary>
            public int CharmId = -1;
            /// <summary>Tổng số đá và bùa của các mã trên trong túi lúc bấm: túi mới có ít hơn là gói túi sau kết quả đã tới.</summary>
            public int Before;
            public bool Armed;

            public IEnumerable<int> Ids
            {
                get
                {
                    foreach ((int id, _) in Stones) yield return id;
                    if (CharmId >= 0) yield return CharmId;
                }
            }
        }

        UpgradeRefillPlan? _upgradeRefill;

        /// <summary>
        /// Lời cho người chơi của lần đặt lại vừa rồi (thiếu đá nên không đặt, hay hết bùa nên lần này không có bùa); null khi không có.
        /// Cửa sổ đọc một lần (<see cref="TakeRefillNote"/>).
        /// </summary>
        string? _refillNote;

        public string? TakeRefillNote()
        {
            string? note = _refillNote;
            _refillNote = null;
            return note;
        }

        static int CountOf(IReadOnlyList<ItemStack?> bag, int open, IEnumerable<int> ids)
        {
            int n = 0;
            foreach (int id in ids) n += CountOf(bag, open, id);
            return n;
        }

        void NoteUpgrade(IReadOnlyList<ItemStack?> bag, int open)
        {
            if (Main == null) return;
            var f = new UpgradeRefillPlan();
            foreach (SmithPlaced p in Grid)
            {
                if (p.Role == SmithRole.Charm) f.CharmId = p.Item.ItemId;
                if (p.Role != SmithRole.Stone) continue;
                int i = f.Stones.FindIndex(x => x.id == p.Item.ItemId);
                if (i >= 0) f.Stones[i] = (p.Item.ItemId, f.Stones[i].qty + p.Item.Quantity);
                else f.Stones.Add((p.Item.ItemId, p.Item.Quantity));
            }
            if (f.Stones.Count == 0) return;
            f.Before = CountOf(bag, open, f.Ids);
            _upgradeRefill = f;
        }

        /// <summary>
        /// Túi mới tới sau kết quả Nâng cấp (thành công, thất bại hay tụt cấp đều vậy, chủ game 29/12): đặt lại đúng số đá từng mã như lần
        /// trước, chồng khoá trước rồi ô nhỏ trước; còn bùa cùng mã thì đặt lại bùa. Thiếu đá thì không đặt gì (lời <see cref="TakeRefillNote"/>);
        /// hết bùa thì vẫn đặt đá và báo lần này không có bùa. Trả true khi đã đặt (cửa sổ hỏi giá lại, lời kết quả ở trên báo giá mới).
        /// </summary>
        bool RefillUpgrade(IReadOnlyList<ItemStack?> bag, int open)
        {
            UpgradeRefillPlan f = _upgradeRefill!;
            // Gói túi chưa tới (gói khác tới trước): số đá vẫn như lúc bấm.
            if (!f.Armed || CountOf(bag, open, f.Ids) >= f.Before) return false;
            _upgradeRefill = null;
            if (Main == null) return false;
            int n = Math.Min(open, bag.Count);
            var order = new List<int>();
            for (int i = 0; i < n; i++)
                if (bag[i] is ItemStack it && it.Locked) order.Add(i);
            for (int i = 0; i < n; i++)
                if (bag[i] is ItemStack it && !it.Locked) order.Add(i);
            var next = new List<SmithPlaced>();
            foreach ((int id, int qty) in f.Stones)
            {
                int left = qty;
                foreach (int slot in order)
                {
                    if (left == 0) break;
                    if (slot == Main.Slot || !(bag[slot] is ItemStack it) || it.ItemId != id) continue;
                    int take = Math.Min(it.Quantity, left);
                    for (int k = 0; k < take; k++) next.Add(Unit(slot, it, 1, SmithRole.Stone));
                    left -= take;
                }
                if (left > 0)
                {
                    _refillNote = SmithSpec.Auto.RefillShort;
                    return false;
                }
            }
            if (next.Count > GridSize) return false;
            if (f.CharmId >= 0)
            {
                int at = order.FindIndex(i => i != Main.Slot && bag[i]!.ItemId == f.CharmId);
                if (at >= 0) next.Add(Unit(order[at], bag[order[at]]!, bag[order[at]]!.Quantity, SmithRole.Charm));
                else _refillNote = SmithSpec.Auto.NoCharm(_def(f.CharmId)?.name ?? f.CharmId.ToString());
            }
            Grid.Clear();
            Grid.AddRange(next);
            _afterResultQuotes++;
            Changed();
            return true;
        }

        /// <summary>
        /// Bàn Nâng cấp kiểu kia (Thường ↔ Cẩn thận) với đúng trang bị, đá và bùa đang đặt: đổi kiểu không phải đặt lại. Kết quả và báo giá của
        /// kiểu cũ bỏ, người gọi hỏi giá lại.
        /// </summary>
        public SmithBench OtherUpgrade()
        {
            var other = new SmithBench(Mode == SmithMode.Careful ? SmithMode.Upgrade : SmithMode.Careful, _def) { Main = Main, Preview = Preview };
            foreach (SmithPlaced p in Grid)
                if (p.Role != SmithRole.Received) other.Grid.Add(p);
            return other;
        }

        /// <summary>
        /// Tự chọn đá (<see cref="ISmithService.AutoStones"/>): đặt các viên server chọn thay các viên đang đặt, giữ bùa. False khi không còn
        /// đúng (món ô trái đã đổi, túi đã khác, quá số ô): không đổi gì, cửa sổ không hỏi giá.
        /// </summary>
        public bool ApplyAutoStones(SmithAutoPick pick, Func<int, ItemStack?> bagAt)
        {
            if (!IsUpgrade || pick == null || Main == null || Main.Slot != pick.Item) return false;
            var next = new List<SmithPlaced>();
            foreach ((int slot, int qty) in pick.Picks)
            {
                ItemStack? bag = bagAt(slot);
                if (bag == null || slot == Main.Slot || !ItemKinds.IsStone(bag.ItemId) || qty <= 0 || bag.Quantity < qty) return false;
                for (int k = 0; k < qty; k++) next.Add(Unit(slot, bag, 1, SmithRole.Stone));
            }
            if (next.Count == 0 || next.Count > GridSize) return false;
            DropReceived();
            Grid.RemoveAll(p => p.Role == SmithRole.Stone);
            Grid.AddRange(next);
            ResetKeep();
            ForgetRefill();
            _resultText = null;
            Stale();
            Changed();
            return true;
        }

        /// <summary>
        /// Số trong ô của hộp "Chọn nhiều" (<c>com.g.e.sqhy.a(chữ, o)</c>): min(số, <paramref name="max"/>), chữ không phải số thì 0
        /// (dưới 1 thì báo <see cref="SmithSpec.BadQuantity"/>).
        /// </summary>
        public static int ParseQuantity(string text, int max) =>
            long.TryParse((text ?? "").Trim(), out long v) && v >= 0 ? (int)Math.Min(v, Math.Max(1, max)) : 0;

        /// <summary>Hộp bận khi bấm Bắt đầu: "Đang " + chữ thường của tiêu đề + "..." (<c>sqaz.a(tiêu đề, "Nâng cấp")</c>).</summary>
        public string BusyText => BenchBusySpec.Prefix + (string.IsNullOrWhiteSpace(Title) ? SmithSpec.UpgradeWord : Title).Trim().ToLowerInvariant()
            + BenchBusySpec.Suffix;

        /// <summary>Đã vẽ hiệu ứng lên cấp: không phát lại ở lần vẽ sau.</summary>
        public void ClearFlash() => MainFlash = TargetFlash = (-1, -1);

        /// <summary>Sau kết quả, món ở ô trái vẫn là món trong túi: dùng để hỏi xem trước cấp sau.</summary>
        public bool WantsPreviewAfterResult => _rules.WantsPreviewAfterResult;
    }

    /// <summary>
    /// Bảng chọn mở từ dấu "+" của ô trống: trang bị, đá, bùa bảo vệ (ô bùa của Nâng cấp), vật phẩm không phải trang bị (lưới cạnh ô
    /// trang bị, ô bảo thạch của Khảm), mọi món cửa sổ nhận; Chuyển hoá: đồ nguồn (+N), đồ đích (+0, không lỗ, không sao).
    /// </summary>
    public enum SmithPick
    {
        Gear,
        Stone,
        Charm,
        Other,
        Any,
        Source,
        Target,
    }
}
