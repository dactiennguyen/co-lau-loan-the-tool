using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Craft;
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
        FuseLock,
        FuseXu,
        /// <summary>Chế tạo → Đổi hệ trang bị (cửa sổ 2 ô).</summary>
        Reelement,
        /// <summary>Chế tạo → Ghép Nhẫn Luyện Ngục (cửa sổ 2 ô).</summary>
        RingMerge,
        /// <summary>Chế tạo → Linh thú → Khai Linh (2 ô), Tẩy Linh (2 ô), Phóng sinh (1 ô).</summary>
        SpiritOpen,
        SpiritWash,
        SpiritRelease,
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
        public ItemStack Item;
        public SmithRole Role;
    }

    /// <summary>
    /// Trạng thái cửa sổ Pháp sư, như các trường tĩnh của <c>com.d.sqk</c> trong game gốc: món ở ô trái (<c>bl</c>), đích
    /// Chuyển hoá (<c>bo</c>), lưới (<c>bp</c> / <c>br</c>), cờ sẵn sàng (<c>bk</c> / <c>bq</c>), xem trước cấp sau (<c>bm</c>),
    /// chữ bên phải. Server của bản làm lại không giữ cửa sổ, nên mỗi lần đổi client gửi lại đủ món
    /// (<see cref="Request"/>) và server trả chữ + cờ sẵn sàng (captures/evidence-smith-0212/README.md).
    /// </summary>
    public sealed class SmithBench
    {
        readonly Func<int, ItemDef> _def;

        public SmithBench(SmithMode mode, Func<int, ItemDef> def)
        {
            Mode = mode;
            _def = def ?? (_ => null);
            Text = Prompt;
        }

        public SmithMode Mode { get; }
        public bool IsFuse => Mode == SmithMode.FuseLock || Mode == SmithMode.FuseXu;

        /// <summary>
        /// Đổi hệ, Ghép Nhẫn (cửa sổ 2 ô của Chế tạo, <c>sqad</c> như Luyện đá, đo CR1) và ba cửa sổ Linh thú (project đặt): vài ô, server trả
        /// chữ và cờ sẵn sàng.
        /// </summary>
        public bool IsPair => Mode == SmithMode.Reelement || Mode == SmithMode.RingMerge || IsSpirit;

        /// <summary>Khai Linh, Tẩy Linh, Phóng sinh.</summary>
        public bool IsSpirit => Mode == SmithMode.SpiritOpen || Mode == SmithMode.SpiritWash || Mode == SmithMode.SpiritRelease;

        /// <summary>Cửa sổ lưới + chữ (<c>sqad</c>): Luyện đá và hai cửa sổ 2 ô.</summary>
        public bool IsGrid => IsFuse || IsPair;

        public SmithJob Job => Mode switch
        {
            SmithMode.Transmute => SmithJob.Transmute,
            SmithMode.Split => SmithJob.Split,
            SmithMode.FuseLock => SmithJob.Fuse,
            SmithMode.FuseXu => SmithJob.Fuse,
            SmithMode.Reelement => SmithJob.Reelement,
            SmithMode.RingMerge => SmithJob.RingMerge,
            SmithMode.SpiritOpen => SmithJob.SpiritOpen,
            SmithMode.SpiritWash => SmithJob.SpiritWash,
            SmithMode.SpiritRelease => SmithJob.SpiritRelease,
            _ => SmithJob.Upgrade,
        };

        public string Title => Mode switch
        {
            SmithMode.Careful => SmithSpec.Window.Careful,
            SmithMode.Transmute => SmithSpec.Window.Transmute,
            SmithMode.Split => SmithSpec.Window.Split,
            SmithMode.FuseLock => SmithSpec.Window.FuseLock,
            SmithMode.FuseXu => SmithSpec.Window.FuseXu,
            SmithMode.Reelement => SmithSpec.Window.Reelement,
            SmithMode.RingMerge => SmithSpec.Window.RingMerge,
            SmithMode.SpiritOpen => SmithSpec.Window.SpiritOpen,
            SmithMode.SpiritWash => SmithSpec.Window.SpiritWash,
            SmithMode.SpiritRelease => SmithSpec.Window.SpiritRelease,
            _ => SmithSpec.Window.Upgrade,
        };

        public string Prompt => Mode switch
        {
            SmithMode.Transmute => SmithSpec.Window.TransmutePrompt,
            SmithMode.Split => SmithSpec.Window.SplitPrompt,
            SmithMode.FuseLock => SmithSpec.Window.FusePrompt,
            SmithMode.FuseXu => SmithSpec.Window.FusePrompt,
            SmithMode.Reelement => SmithSpec.Window.ReelementPrompt,
            SmithMode.RingMerge => SmithSpec.Window.RingMergePrompt,
            SmithMode.SpiritOpen => SmithSpec.Window.SpiritOpenPrompt,
            SmithMode.SpiritWash => SmithSpec.Window.SpiritWashPrompt,
            SmithMode.SpiritRelease => SmithSpec.Window.SpiritReleasePrompt,
            _ => SmithSpec.Window.UpgradePrompt,
        };

        public string TabLabel => IsGrid ? SmithSpec.TabFuse : Mode == SmithMode.Transmute ? SmithSpec.TabTransmute : SmithSpec.TabUpgrade;
        public string StartLabel => IsGrid ? SmithSpec.StartFuse : SmithSpec.StartUpgrade;

        /// <summary>Số ô lưới: 18, Tách đá 0, Luyện đá 24, Đổi hệ và Ghép Nhẫn 2, Khai Linh 2, Tẩy Linh 2, Phóng sinh 1.</summary>
        public int GridSize => Mode switch
        {
            SmithMode.SpiritOpen => SmithSpec.SpiritOpenSlots,
            SmithMode.SpiritWash => SmithSpec.SpiritWashSlots,
            SmithMode.SpiritRelease => SmithSpec.SpiritReleaseSlots,
            _ => IsPair ? SmithSpec.PairSlots : IsFuse ? SmithSpec.FuseSlots : Mode == SmithMode.Split ? 0 : SmithSpec.UpgradeSlots,
        };

        /// <summary>Có ô phải và mũi tên (<c>sqbm.r</c> = n &gt; 0): mọi cửa sổ của <c>sqjf</c> trừ Tách đá.</summary>
        public bool HasRightSlot => !IsGrid && GridSize > 0;

        public SmithPlaced Main { get; private set; }
        public SmithPlaced Target { get; private set; }
        public List<SmithPlaced> Grid { get; } = new List<SmithPlaced>();
        public bool Ready { get; private set; }
        public string Text { get; private set; }
        public SmithPreview Preview { get; private set; }

        /// <summary>Tăng mỗi lần trạng thái đổi: cửa sổ vẽ lại.</summary>
        public int Version { get; private set; }

        /// <summary>Cấp cũ → mới của ô trái / ô phải sau một kết quả lên cấp (hiệu ứng <c>sqbl</c>); −1 khi không có.</summary>
        public (int from, int to) MainFlash { get; private set; } = (-1, -1);
        public (int from, int to) TargetFlash { get; private set; } = (-1, -1);

        int _quietQuotes;
        /// <summary>Lời lúc trống server gửi gần nhất (cửa sổ Linh thú); null thì dùng lời viết sẵn <see cref="Prompt"/>.</summary>
        string _emptyText;

        public static bool IsStone(int id) => id >= SmithSpec.StoneFirst && id <= SmithSpec.StoneLast;
        public static bool IsCharm(int id) => id >= SmithSpec.CharmFirst && id <= SmithSpec.CharmLast;
        public static bool IsTransmuter(int id) => id >= SmithSpec.TransmuterFirst && id <= SmithSpec.TransmuterLast;
        public static bool IsLinhChau(int id) => id >= SmithSpec.LinhChauFirst && id <= SmithSpec.LinhChauLast;
        public static bool IsHellRing(int id) => Array.IndexOf(SmithSpec.RingTiers, id) >= 0;

        bool IsEquipment(ItemStack it) => _def(it.ItemId)?.IsEquipment ?? false;
        bool IsPet(int id) => _def(id)?.type == SmithSpec.PetType;

        /// <summary>
        /// Vai của món trong cửa sổ Linh thú: 0 thú cưng, 1 vật phẩm của việc (Khai Linh, Tẩy Linh), −1 không dùng được (trang bị khác,
        /// mọi món không phải thú ở Phóng sinh). Mã Khai Linh Đan / Tẩy Linh Phù do server giữ (<c>smith.spirit.pill/wash</c>, admin sửa
        /// được), nên client nhận mọi vật phẩm ở ô thứ hai và lần hỏi giá trả "Vật phẩm không phù hợp" nếu sai món.
        /// </summary>
        int SpiritRole(int id)
        {
            if (IsPet(id)) return 0;
            if (Mode == SmithMode.SpiritRelease || (_def(id)?.IsEquipment ?? false)) return -1;
            return 1;
        }

        /// <summary>Cửa sổ trống vẫn hỏi server (0 ô) để lấy lời lúc trống theo luật đang chạy: ba cửa sổ Linh thú.</summary>
        public bool AsksWhenEmpty => IsSpirit;

        void Changed() => Version++;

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
        /// Món túi như tab Hành trang hiện: đã đặt thì bỏ khỏi túi (<c>bag[ô] = null</c>), riêng đá thì trừ từng viên
        /// (<c>com.d.sqk.c</c>: <c>bag[ô].s -= 1</c>).
        /// </summary>
        public ItemStack Shown(int slot, ItemStack bag)
        {
            if (bag == null) return null;
            int n = PlacedFrom(slot);
            if (n == 0) return bag;
            if (!IsStone(bag.ItemId) || bag.Quantity - n <= 0) return null;
            ItemStack c = bag.Clone();
            c.Quantity = bag.Quantity - n;
            return c;
        }

        /// <summary>Số viên còn đặt thêm được từ ô này: <c>sqx.a(số trong ô, tối đa, đã đặt)</c> 0x1efd7e8 = kẹp(min(số, tối đa − đã đặt), ≥ 0).</summary>
        public int MaxMore(int slot, ItemStack bag)
        {
            ItemStack shown = Shown(slot, bag);
            if (shown == null) return 0;
            return Math.Max(0, Math.Min(shown.Quantity, GridSize - GridUnits));
        }

        /// <summary>Có nút "Chọn nhiều": món là đá và đặt thêm được hơn 1 viên (<c>sqo.a()</c> 0x3243da0).</summary>
        public bool CanPickMany(int slot, ItemStack bag) => bag != null && !IsPair && IsStone(bag.ItemId) && MaxMore(slot, bag) > 1;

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
        /// Đặt <paramref name="qty"/> món từ ô túi (nút Chọn / Chọn nhiều). Trả lời khi không đặt được (lời của server game
        /// gốc, ở đây client tự kiểm vì server không giữ cửa sổ), null khi đã đặt.
        /// </summary>
        public string Put(int slot, ItemStack bag, int qty)
        {
            if (IsPair) return PutPair(slot, bag);
            if (bag == null || PlacedFrom(slot) > 0 && !IsStone(bag.ItemId)) return SmithSpec.ItemChanged;
            DropReceived();
            int id = bag.ItemId;
            if (IsStone(id))
            {
                if (Mode == SmithMode.Split || Mode == SmithMode.Transmute) return Refuse();
                int n = Math.Min(Math.Max(1, qty), Shown(slot, bag)?.Quantity ?? 0);
                if (n <= 0) return SmithSpec.ItemChanged;
                if (GridUnits + n > GridSize) return IsFuse ? SmithSpec.Window.FusePrompt : $"Tối đa {GridSize} viên đá";
                for (int i = 0; i < n; i++) Grid.Add(Unit(slot, bag, 1, SmithRole.Stone));
            }
            else if (IsFuse)
            {
                return Refuse();
            }
            else if (IsEquipment(bag))
            {
                if (Mode == SmithMode.Transmute && bag.Plus == 0) Target = Unit(slot, bag, 1, SmithRole.Stone);
                else if (Mode == SmithMode.Split && bag.Plus == 0) return SmithSpec.Window.SplitPrompt;
                else
                {
                    Main = Unit(slot, bag, 1, SmithRole.Stone);
                    Preview = null;
                }
            }
            else if (Mode != SmithMode.Split && (Mode == SmithMode.Transmute ? IsTransmuter(id) : IsCharm(id)))
            {
                SmithRole role = Mode == SmithMode.Transmute ? SmithRole.Transmuter : SmithRole.Charm;
                Grid.RemoveAll(p => p.Role == role);
                Grid.Add(Unit(slot, bag, role == SmithRole.Charm ? bag.Quantity : 1, role));
            }
            else
            {
                return Refuse();
            }
            Changed();
            return null;
        }

        string Refuse() => Mode == SmithMode.Transmute ? TransmuteNeed : NotSuitable;

        /// <summary>
        /// Đặt một món vào cửa sổ 2 ô (project đặt, CR1 chưa đặt món lần nào): Đổi hệ nhận 1 trang bị và 1 chồng Linh Châu (cả chồng), đặt
        /// món cùng vai thì thay món cũ; Ghép Nhẫn nhận 2 nhẫn Luyện Ngục. Server kiểm phần còn lại (cùng tầng, độ bền, số Linh Châu) ở lần
        /// hỏi giá.
        /// </summary>
        string PutPair(int slot, ItemStack bag)
        {
            if (bag == null) return SmithSpec.ItemChanged;
            if (PlacedFrom(slot) > 0) return CraftSpec.AlreadyPicked;
            DropReceived();
            int id = bag.ItemId;
            if (IsSpirit)
            {
                // Linh thú (project đặt): mỗi vai một ô, đặt món cùng vai thì thay món cũ; chồng vật phẩm đặt cả chồng.
                int role = SpiritRole(id);
                if (role < 0) return NotSuitable;
                Grid.RemoveAll(p => p.Role == SmithRole.Stone && SpiritRole(p.Item.ItemId) == role);
                Grid.Add(Unit(slot, bag, role == 0 ? 1 : bag.Quantity, SmithRole.Stone));
            }
            else if (Mode == SmithMode.Reelement)
            {
                bool stone = IsLinhChau(id);
                if (!stone && !IsEquipment(bag)) return NotSuitable;
                Grid.RemoveAll(p => p.Role == SmithRole.Stone && IsLinhChau(p.Item.ItemId) == stone);
                Grid.Add(Unit(slot, bag, stone ? bag.Quantity : 1, SmithRole.Stone));
            }
            else
            {
                if (!IsHellRing(id)) return NotSuitable;
                if (GridUnits >= GridSize) return CraftSpec.Enough;
                Grid.Add(Unit(slot, bag, 1, SmithRole.Stone));
            }
            Changed();
            return null;
        }

        /// <summary>Lời từ chối của server game gốc (docs/app/events/16-upgrade.md#từ-chối).</summary>
        public const string NotSuitable = "Vật phẩm không phù hợp";
        public const string TransmuteNeed = "Cần trang bị nguồn (đã cường hoá), trang bị đích (+0) và vật phẩm Chuyển hoá";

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
            Changed();
        }

        /// <summary>Chưa đặt gì: không cần hỏi server, chữ là lời nhắc của cửa sổ.</summary>
        public bool Empty => Main == null && Target == null && Grid.TrueForAll(p => p.Role == SmithRole.Received);

        /// <summary>Đặt lại về lời nhắc khi cửa sổ trống.</summary>
        public void ShowPrompt()
        {
            Text = _emptyText ?? Prompt;
            Ready = false;
            Changed();
        }

        /// <summary>Gói hỏi giá (<paramref name="start"/> false) hay Bắt đầu với đúng các món đang đặt.</summary>
        public SmithRequest Request(bool start)
        {
            var q = new SmithRequest
            {
                Job = Job, Start = start, Careful = Mode == SmithMode.Careful, XuMode = Mode == SmithMode.FuseXu,
                Item = Main != null && Main.Role != SmithRole.Received ? Main.Slot : -1, Target = Target?.Slot ?? -1,
            };
            if (IsPair)
            {
                foreach (SmithPlaced p in Grid)
                    if (p.Role != SmithRole.Received) q.Slots.Add(p.Slot);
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
        public bool StartLit => IsGrid ? GridUnits > 0 : Main != null && Ready;

        /// <summary>
        /// Bấm Bắt đầu (<c>sqjf.e(11)</c> / <c>sqq</c> 11): null thì gửi; "" thì không làm gì (chưa có món ở ô trái);
        /// còn lại là lời báo (<see cref="SmithSpec.NotEnough"/> khi chưa sẵn sàng).
        /// </summary>
        public string StartCheck()
        {
            if (IsGrid ? GridUnits == 0 : Main == null) return "";
            return Ready ? null : SmithSpec.NotEnough;
        }

        /// <summary>
        /// Kết quả hỏi giá. Lần hỏi chỉ để lấy xem trước (sau một kết quả) thì giữ chữ và cờ. Trả lời của việc khác (cửa sổ trước đã
        /// đóng trước khi server trả lời) bỏ qua. Cửa sổ đang trống thì nhớ chữ làm lời lúc trống.
        /// </summary>
        public void Quote(SmithQuote q)
        {
            if (q == null || q.Job != Job) return;
            if (_quietQuotes > 0)
            {
                _quietQuotes--;
                return;
            }
            Text = q.Text ?? "";
            Ready = q.Ready;
            if (Empty && AsksWhenEmpty) _emptyText = Text;
            Changed();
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
        public ItemStack RightItem
        {
            get
            {
                if (Mode == SmithMode.Transmute) return Target?.Item;
                if (Main == null || Preview == null) return null;
                ItemStack c = Main.Item.Clone();
                c.Plus = Preview.Plus;
                c.Quality = Preview.Quality;
                c.Stats = new List<KeyValuePair<int, int>>();
                foreach (SmithStatLine l in Preview.Lines) c.Stats.Add(new KeyValuePair<int, int>(l.Stat, (int)(l.Base + l.Plus)));
                return c;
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
            };
            MainFlash = TargetFlash = (-1, -1);
            Grid.Clear();
            Preview = null;
            int next = 0;
            if (IsGrid)
            {
                // Hai cửa sổ 2 ô dùng chung lời kết quả của <c>sqad</c> (như Chế tạo, CraftSpec.Ok/Fail); món đã dùng nên cờ về 0.
                Text = r.Success ? SmithSpec.FuseOk : SmithSpec.FuseFail;
                // Linh thú là cửa sổ dự án đặt (bản gốc không có): hiện lời của server, có dòng chỉ số vừa mở.
                if (IsSpirit && !string.IsNullOrEmpty(r.Text)) Text = (r.Success ? "|2|" : "|1|") + r.Text;
                if (IsPair) Ready = false;
            }
            else
            {
                Ready = false;
                bool transmute = Mode == SmithMode.Transmute;
                Text = transmute ? r.Success ? SmithSpec.TransmuteOk : SmithSpec.TransmuteFail : r.Success ? SmithSpec.UpgradeOk : SmithSpec.UpgradeFail;
                if (r.Items.Count > next)
                {
                    SmithPlaced old = Main;
                    Main = new SmithPlaced { Slot = r.Items[next].Slot, Item = stack(r.Items[next]), Role = SmithRole.Stone };
                    if (old != null && old.Slot == Main.Slot && old.Item.ItemId == Main.Item.ItemId && Main.Item.Plus > old.Item.Plus)
                        MainFlash = (old.Item.Plus, Main.Item.Plus);
                    next++;
                }
                if (transmute && r.Items.Count > next)
                {
                    SmithPlaced old = Target;
                    Target = new SmithPlaced { Slot = r.Items[next].Slot, Item = stack(r.Items[next]), Role = SmithRole.Stone };
                    if (old != null && old.Slot == Target.Slot && Target.Item.Plus > old.Item.Plus) TargetFlash = (old.Item.Plus, Target.Item.Plus);
                    next++;
                }
            }
            for (int i = next; i < r.Items.Count; i++)
                Grid.Add(new SmithPlaced { Slot = r.Items[i].Slot, Item = stack(r.Items[i]), Role = SmithRole.Received });
            Changed();
        }

        /// <summary>
        /// Số trong ô của hộp "Chọn nhiều" (<c>com.g.e.sqhy.a(chữ, o)</c>): min(số, <paramref name="max"/>), chữ không phải số thì 0
        /// (dưới 1 thì báo <see cref="SmithSpec.BadQuantity"/>).
        /// </summary>
        public static int ParseQuantity(string text, int max) =>
            long.TryParse((text ?? "").Trim(), out long v) && v >= 0 ? (int)Math.Min(v, Math.Max(1, max)) : 0;

        /// <summary>Hộp bận khi bấm Bắt đầu: "Đang " + chữ thường của tiêu đề + "..." (<c>sqaz.a(tiêu đề, "Nâng cấp")</c>).</summary>
        public string BusyText => SmithSpec.BusyPrefix + (string.IsNullOrWhiteSpace(Title) ? SmithSpec.TabUpgrade : Title).Trim().ToLowerInvariant()
            + SmithSpec.BusySuffix;

        /// <summary>Đã vẽ hiệu ứng lên cấp: không phát lại ở lần vẽ sau.</summary>
        public void ClearFlash() => MainFlash = TargetFlash = (-1, -1);

        /// <summary>Sau kết quả, món ở ô trái vẫn là món trong túi: dùng để hỏi xem trước cấp sau.</summary>
        public bool WantsPreviewAfterResult => Mode == SmithMode.Upgrade || Mode == SmithMode.Careful;
    }
}
