using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Smith;

namespace Games.Dev
{
    /// <summary>
    /// Bảo thạch ở Pháp sư giả (docs/remake/bao-thach-plan.md): Đục lỗ, Nâng sao, Khảm / Tháo, Chế Tạo Bảo Thạch, Dung hợp. Server chưa có
    /// các việc này; số ở đây là số tạm để xem giao diện, server sẽ quyết (admin sửa).
    /// </summary>
    sealed partial class MockSmith
    {
        const long HoleFee = 50_000, StarFee = 100_000, InlayFee = 10_000, CraftFee = 20_000, GemFuseFee = 30_000;

        static int HoleRate(ItemStack gear, bool top) => top ? 100 : Math.Max(25, 100 - 15 * gear.Holes);
        static int StarRate(ItemStack gear) => Math.Max(20, 100 - 8 * gear.Stars);
        static int StarNeed(ItemStack gear) => gear.Stars + 1;
        static int CraftNeed(int level) => 2 * Math.Max(1, level);
        static int FuseRate(int count) => count >= 4 ? 100 : count == 3 ? 75 : 50;

        const string BagFull = "Hành trang đã đầy", Missing = "Vật phẩm không tồn tại!", Unsuitable = "Vật phẩm không phù hợp";

        /// <summary>Món ở ô đã mở của túi (ô chưa mở coi như không có).</summary>
        ItemStack Open(int slot) => slot < _s.Items.BagOpen ? At(slot) : null;

        /// <summary>Món đục lỗ, khảm, nâng sao được (<see cref="GemSpec.IsGemGear"/>); món không có trong danh mục thì không.</summary>
        static bool GemGear(ItemStack gear) => GemSpec.IsGemGear(Cat?.Get(gear.ItemId));

        /// <summary>
        /// Nguyên liệu của gói gộp theo ô (một ô có thể ghi nhiều dòng, server cộng dồn): ô phải đã mở, có món, mỗi dòng số dương và tổng
        /// không quá số đang có. Sai thì null và <paramref name="error"/>.
        /// </summary>
        Dictionary<int, int> Stones(SmithRequest q, out string error)
        {
            var used = new Dictionary<int, int>();
            error = null;
            foreach ((int slot, int qty) in q.Stones)
            {
                ItemStack it = Open(slot);
                used.TryGetValue(slot, out int n);
                if (it == null || qty <= 0 || qty > it.Quantity - n)     // so bằng phép trừ: cộng nhiều dòng lớn không tràn số
                {
                    error = Missing;
                    return null;
                }
                used[slot] = n + qty;
            }
            return used;
        }

        /// <summary>Ảnh chụp túi (món và số lượng) để trả lại nguyên trạng khi viên đá ra không vào được túi.</summary>
        (ItemStack it, int qty)[] Snapshot()
        {
            var snap = new (ItemStack, int)[_s.Items.Bag.Count];
            for (int i = 0; i < snap.Length; i++) snap[i] = (_s.Items.Bag[i], _s.Items.Bag[i]?.Quantity ?? 0);
            return snap;
        }

        void Restore((ItemStack it, int qty)[] snap)
        {
            while (_s.Items.Bag.Count > snap.Length) _s.Items.Bag.RemoveAt(_s.Items.Bag.Count - 1);
            for (int i = 0; i < snap.Length; i++)
            {
                _s.Items.Bag[i] = snap[i].it;
                if (snap[i].it != null) snap[i].it.Quantity = snap[i].qty;
            }
        }

        static string GemName(GemSocket g) => $"{Name(GemSpec.ItemOf(g.Kind))} cấp {g.Level}";

        /// <summary>Đục lỗ (một Búa Đục Lỗ mỗi lần, búa đặc biệt chắc chắn thành công) và Nâng sao (số Bụi Sao bằng sao kế tiếp).</summary>
        string GearStep(SmithRequest q)
        {
            bool stars = q.Job == SmithJob.StarUp;
            ItemStack gear = Open(q.Item);
            if (gear == null) return stars ? "Cần chọn trang bị và Bụi Sao" : "Cần chọn trang bị và Búa Đục Lỗ";
            if (!GemGear(gear)) return Unsuitable;
            if (!stars && gear.Holes >= GemSpec.MaxHoles) return $"Trang bị đã đủ {GemSpec.MaxHoles} lỗ";
            if (stars && gear.Stars >= GemSpec.MaxStars) return $"Trang bị đã đủ {GemSpec.MaxStars} sao";
            Dictionary<int, int> used = Stones(q, out string error);
            if (used == null) return error;
            int have = 0, hammer = -1;
            foreach ((int slot, int qty) in used)
            {
                ItemStack m = At(slot);
                if (stars ? m.ItemId != GemSpec.StarDust : !GemSpec.IsHammer(m.ItemId)) return Unsuitable;
                have += qty;
                if (!stars && (hammer < 0 || m.ItemId == GemSpec.HammerTop)) hammer = slot;   // búa đặc biệt dùng trước, và chính nó bị trừ
            }
            bool top = hammer >= 0 && At(hammer).ItemId == GemSpec.HammerTop;
            int need = stars ? StarNeed(gear) : 1, rate = stars ? StarRate(gear) : HoleRate(gear, top);
            long fee = stars ? StarFee * (gear.Stars + 1) : HoleFee * (gear.Holes + 1);
            string what = stars ? $"Nâng sao thứ {gear.Stars + 1}\nCần: {need} Bụi Sao (đã đặt {have})" : $"Đục lỗ thứ {gear.Holes + 1}\nCần: 1 Búa Đục Lỗ (đã đặt {have})";
            string text = $"{what}\nCần: {Dots(fee)} Xu\nTỉ lệ thành công: {rate}%";
            if (!q.Start)
            {
                Quoted?.Invoke(new SmithQuote { Job = q.Job, Ready = have >= need, Text = text, Rate = rate, Fee = (ulong)fee });
                return null;
            }
            if (have < need) return "Chưa đủ nguyên liệu. Vui lòng thử lại!";
            if (_s.Money.Xu < fee) return NotEnoughXu;
            Pay(fee);
            if (!stars) Take(hammer, 1);
            else
            {
                int left = need;
                foreach ((int slot, int qty) in used)
                {
                    int n = Math.Min(left, qty);
                    Take(slot, n);
                    left -= n;
                    if (left == 0) break;
                }
            }
            bool ok = _rng.Next(100) < rate;
            if (ok && stars) gear.Stars++;
            else if (ok) gear.Holes++;
            string done = stars ? (ok ? $"Nâng sao thành công! {Name(gear.ItemId)} {gear.Stars} sao" : "Nâng sao thất bại!")
                : ok ? $"Đục lỗ thành công! {Name(gear.ItemId)} có {gear.Holes} lỗ" : "Đục lỗ thất bại!";
            var r = new SmithResult { Job = q.Job, Success = ok, Text = done };
            r.Items.Add(Row(q.Item, gear));
            Finished?.Invoke(r);
            return null;
        }

        /// <summary>Khảm vào lỗ trống đầu tiên; trang bị có đá khoá thì thành khoá giao dịch.</summary>
        string Inlay(SmithRequest q)
        {
            ItemStack gear = Open(q.Item), gem = Open(q.Target);
            if (gear == null || gem == null || !GemSpec.IsGem(gem.ItemId)) return "Cần chọn trang bị đã đục lỗ và 1 bảo thạch";
            if (!GemGear(gear) || !GemSpec.SocketOf(gem).Filled) return Unsuitable;
            int hole = GemSpec.FirstFreeHole(gear);
            if (hole < 0) return "Các lỗ của trang bị đã khảm đầy";
            GemSocket g = GemSpec.SocketOf(gem);
            if (GemSpec.HasKind(gear, g.Kind)) return "Trang bị đã khảm bảo thạch loại này";
            string text = $"Khảm {GemName(g)} vào lỗ {hole + 1}\nCần: {Dots(InlayFee)} Xu\nTỉ lệ thành công: 100%";
            if (!q.Start)
            {
                Quoted?.Invoke(new SmithQuote { Job = q.Job, Ready = true, Text = text, Rate = 100, Fee = InlayFee });
                return null;
            }
            if (_s.Money.Xu < InlayFee) return NotEnoughXu;
            Pay(InlayFee);
            while (gear.Gems.Count < gear.Holes) gear.Gems.Add(GemSocket.Empty);
            gear.Gems[hole] = g;
            gear.Locked |= gem.Locked;
            Take(q.Target, 1);
            var r = new SmithResult { Job = q.Job, Success = true, Text = $"Khảm thành công! {GemName(g)} vào lỗ {hole + 1}" };
            r.Items.Add(Row(q.Item, gear));
            Finished?.Invoke(r);
            return null;
        }

        /// <summary>Tháo một viên: tốn Kim theo cấp đá, viên tháo ra về túi và bị khoá giao dịch.</summary>
        string Unsocket(SmithRequest q)
        {
            ItemStack gear = Open(q.Item);
            if (gear == null) return Missing;
            if (!GemGear(gear)) return Unsuitable;
            GemSocket g = GemSpec.At(gear, q.Hole);
            if (!g.Filled) return "Lỗ này chưa khảm bảo thạch";
            long kim = GemSpec.UnsocketKim(g.Level);
            if (!q.Start)
            {
                string text = $"Tháo {GemName(g)} ở lỗ {q.Hole + 1}\nCần: {kim} Kim";
                Quoted?.Invoke(new SmithQuote { Job = q.Job, Ready = _s.Money.Kim >= kim, Text = text, Rate = 100, Kim = (ulong)kim });
                return null;
            }
            if (_s.Money.Kim < kim) return "Không đủ Kim để thực hiện";
            ItemStack back = GemSpec.StackOf(g, true);
            if (GiveGem(back) < 0) return BagFull;
            _s.Money.Kim -= kim;
            gear.Gems[q.Hole] = GemSocket.Empty;
            var r = new SmithResult { Job = q.Job, Success = true, Text = $"Tháo thành công! Nhận lại {GemName(g)} (khoá giao dịch), trừ {kim} Kim" };
            r.Items.Add(Row(q.Item, gear));
            Finished?.Invoke(r);
            return null;
        }

        /// <summary>Đá về túi: chỉ chồng lên viên cùng loại, cùng cấp, cùng khoá (cấp ở Plus) còn chỗ trong chồng, không thì ô trống.</summary>
        int GiveGem(ItemStack gem)
        {
            int i = GemStackFor(gem);
            if (i < 0) return GiveNew(gem);
            _s.Items.Bag[i].Quantity += gem.Quantity;
            return i;
        }

        /// <summary>Chồng đá trong túi nhận thêm được <paramref name="gem"/>; -1 khi không có.</summary>
        int GemStackFor(ItemStack gem)
        {
            int max = Cat?.Get(gem.ItemId)?.stack ?? 999;
            for (int i = 0; i < Math.Min(_s.Items.BagOpen, _s.Items.Bag.Count); i++)
                if (_s.Items.Bag[i] is ItemStack b && b.ItemId == gem.ItemId && b.Plus == gem.Plus && b.Locked == gem.Locked && b.Quantity + gem.Quantity <= max)
                    return i;
            return -1;
        }

        /// <summary>
        /// Túi nhận được viên nào trong <paramref name="gems"/> ra cũng được (còn ô trống, hay mỗi viên có chồng còn chỗ). Kiểm sau khi trừ
        /// nguyên liệu và trước khi quay số, để túi đầy không làm đổi tỉ lệ hay cho chọn lại kết quả.
        /// </summary>
        bool RoomForAll(IEnumerable<ItemStack> gems)
        {
            for (int i = 0; i < _s.Items.BagOpen; i++)
                if (i >= _s.Items.Bag.Count || _s.Items.Bag[i] == null) return true;
            foreach (ItemStack g in gems)
                if (GemStackFor(g) < 0) return false;
            return true;
        }

        IEnumerable<ItemStack> AnyKind(int level, bool locked)
        {
            for (int k = 1; k <= GemSpec.GemLast - GemSpec.GemFirst + 1; k++) yield return GemSpec.StackOf(new GemSocket((GemKind)k, level), locked);
        }

        /// <summary>Số Huyết Thạch / Kim Thạch trong túi (có tính viên khoá khi chọn "Có khoá").</summary>
        int BagCount(int itemId, bool useLocked)
        {
            int n = 0;
            for (int i = 0; i < Math.Min(_s.Items.BagOpen, _s.Items.Bag.Count); i++)
                if (_s.Items.Bag[i] is ItemStack it && it.ItemId == itemId && (useLocked || !it.Locked)) n += it.Quantity;
            return n;
        }

        /// <summary>Lấy <paramref name="n"/> viên từ túi, viên khoá trước (khi được dùng); trả về đã dùng viên khoá không.</summary>
        bool TakeFromBag(int itemId, int n, bool useLocked)
        {
            bool locked = false;
            foreach (bool pass in new[] { true, false })
                for (int i = 0; i < Math.Min(_s.Items.BagOpen, _s.Items.Bag.Count) && n > 0; i++)
                {
                    if (!(_s.Items.Bag[i] is ItemStack it) || it.ItemId != itemId || it.Locked != pass || pass && !useLocked) continue;
                    int k = Math.Min(n, it.Quantity);
                    Take(i, k);
                    n -= k;
                    locked |= pass;
                }
            return locked;
        }

        /// <summary>Chế tạo: cấp chọn được 1–6, loại đá ngẫu nhiên; dùng nguyên liệu khoá thì đá ra khoá.</summary>
        string GemCraft(SmithRequest q)
        {
            int level = Math.Max(1, Math.Min(GemSpec.CraftMaxLevel, q.Level));
            int need = CraftNeed(level);
            int blood = BagCount(GemSpec.HuyetThach, q.UseLocked), gold = BagCount(GemSpec.KimThach, q.UseLocked);
            long fee = CraftFee * level;
            bool ready = blood >= need && gold >= need;
            string text = $"Chế tạo bảo thạch cấp {level}\nCần: {need} Huyết Thạch (có {blood})\nCần: {need} Kim Thạch (có {gold})\nCần: {Dots(fee)} Xu";
            if (!q.Start)
            {
                Quoted?.Invoke(new SmithQuote { Job = q.Job, Ready = ready, Text = ready ? text : text + "\n|1|Chưa đủ nguyên liệu", Rate = 100, Fee = (ulong)fee });
                return null;
            }
            if (!ready) return "Chưa đủ nguyên liệu. Vui lòng thử lại!";
            if (_s.Money.Xu < fee) return NotEnoughXu;
            var snap = Snapshot();
            bool locked = TakeFromBag(GemSpec.HuyetThach, need, q.UseLocked) | TakeFromBag(GemSpec.KimThach, need, q.UseLocked);
            if (!RoomForAll(AnyKind(level, locked)))
            {
                Restore(snap);
                return BagFull;
            }
            var g = new GemSocket((GemKind)(1 + _rng.Next(10)), level);
            ItemStack made = GemSpec.StackOf(g, locked);
            int at = GiveGem(made.Clone());     // sau khi trừ: ô nguyên liệu vừa hết cũng nhận được
            if (at < 0)
            {
                Restore(snap);
                return BagFull;
            }
            Pay(fee);
            var r = new SmithResult { Job = q.Job, Success = true, Text = $"Chế tạo thành công! Nhận được {GemName(g)}" };
            r.Items.Add(Row(at, made));     // ô kết quả: viên vừa nhận, không phải cả chồng trong túi
            Finished?.Invoke(r);
            return null;
        }

        /// <summary>Dung hợp 2–4 viên cùng loại, cùng cấp: 50 / 75 / 100%; thất bại còn lại 1 viên.</summary>
        string GemFuse(SmithRequest q)
        {
            Dictionary<int, int> used = Stones(q, out string error);
            if (used == null) return error;
            int count = 0;
            ItemStack first = null;
            bool locked = false;
            foreach ((int slot, int qty) in used)
            {
                ItemStack it = At(slot);
                if (!GemSpec.IsGem(it.ItemId) || !GemSpec.SocketOf(it).Filled) return Unsuitable;
                if (first != null && (it.ItemId != first.ItemId || it.Plus != first.Plus)) return "Cần các viên cùng loại, cùng cấp";
                first ??= it;
                locked |= it.Locked;
                count += qty;
            }
            if (first == null || count < 2 || count > GemSpec.FuseSlots) return "Cần đặt 2 đến 4 viên cùng loại, cùng cấp";
            GemSocket g = GemSpec.SocketOf(first);
            var next = new GemSocket(g.Kind, g.Level + 1);
            int rate = FuseRate(count);
            string text = $"Dung hợp {count} viên {GemName(g)}\nThành công: {GemName(next)}\nCần: {Dots(GemFuseFee)} Xu\nTỉ lệ thành công: {rate}%";
            if (!q.Start)
            {
                Quoted?.Invoke(new SmithQuote { Job = q.Job, Ready = true, Text = text, Rate = rate, Fee = GemFuseFee });
                return null;
            }
            if (_s.Money.Xu < GemFuseFee) return NotEnoughXu;
            var snap = Snapshot();
            foreach ((int slot, int qty) in used) Take(slot, qty);
            var outcomes = new List<ItemStack> { GemSpec.StackOf(next, locked) };
            if (rate < 100) outcomes.Add(GemSpec.StackOf(g, locked));
            if (!RoomForAll(outcomes))
            {
                Restore(snap);
                return BagFull;
            }
            bool ok = _rng.Next(100) < rate;
            GemSocket got = ok ? next : g;
            ItemStack made = GemSpec.StackOf(got, locked);
            int at = GiveGem(made.Clone());     // sau khi trừ: ô vừa hết cũng nhận được
            if (at < 0)
            {
                Restore(snap);
                return BagFull;
            }
            Pay(GemFuseFee);
            var r = new SmithResult
            {
                Job = q.Job, Success = ok, Text = ok ? $"Dung hợp thành công! Nhận được {GemName(got)}" : $"Dung hợp thất bại! Còn lại 1 viên {GemName(got)}",
            };
            r.Items.Add(Row(at, made));     // ô kết quả: viên vừa nhận, không phải cả chồng trong túi
            Finished?.Invoke(r);
            return null;
        }
    }

    /// <summary>
    /// Mã 900–912 (10 bảo thạch, 2 búa, Bụi Sao) chưa có trong bảng vật phẩm: Pháp sư giả và UiMock ghi tạm vào catalog (cùng loại với Kim
    /// Thạch: vật phẩm chồng, icon i461–i473). Mã bảng đã có thì giữ nguyên (<see cref="ItemCatalog.Remember(ItemDef)"/>).
    /// </summary>
    public static class MockGemItems
    {
        static readonly string[] Names =
        {
            "Bảo Thạch Cường Lực", "Bảo Thạch Thân Pháp", "Bảo Thạch Nội Lực", "Bảo Thạch Thể Lực", "Bảo Thạch Tấn Công", "Bảo Thạch Phòng Thủ",
            "Bảo Thạch Sinh Lực", "Bảo Thạch Chí Mạng", "Bảo Thạch Né Tránh", "Bảo Thạch Chính Xác",
        };

        /// <summary>Món chỉ dùng ở Pháp sư (bảo thạch, búa, Bụi Sao): bấm Dùng trong túi không tiêu hao.</summary>
        public static bool SmithOnly(int itemId) => GemSpec.IsGem(itemId) || GemSpec.IsHammer(itemId) || itemId == GemSpec.StarDust;

        public static void Remember(ItemCatalog cat)
        {
            if (cat == null) return;
            int type = cat.Get(GemSpec.KimThach)?.type ?? 0;
            for (int i = 0; i < Names.Length; i++)
                cat.Remember(new ItemDef
                {
                    id = GemSpec.GemFirst + i, type = type, icon = 461 + i, name = Names[i], stack = 999,
                    description = "Khảm vào trang bị đã đục lỗ để tăng " + GemSpec.KindName((GemKind)(i + 1)) + ". Cấp càng cao tăng càng nhiều.",
                });
            cat.Remember(new ItemDef { id = GemSpec.Hammer, type = type, icon = 471, name = "Búa Đục Lỗ", stack = 999, description = "Đục thêm 1 lỗ trên trang bị." });
            cat.Remember(new ItemDef
            {
                id = GemSpec.HammerTop, type = type, icon = 472, name = "Búa Đục Lỗ Đặc Biệt", stack = 999, description = "Đục thêm 1 lỗ, chắc chắn thành công.",
            });
            cat.Remember(new ItemDef { id = GemSpec.StarDust, type = type, icon = 473, name = "Bụi Sao", stack = 999, description = "Dùng để nâng sao trang bị." });
        }
    }
}
