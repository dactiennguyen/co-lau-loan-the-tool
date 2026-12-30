using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Smith;

namespace Games.Dev
{
    /// <summary>
    /// Bảo thạch ở Pháp sư giả (docs/remake/bao-thach-plan.md): Đục lỗ, Nâng sao, Khảm / Tháo, Chế Tạo Bảo Thạch, Dung hợp. Số mặc định của
    /// docs/remake/bao-thach-impl.md mục 1 (server đọc cấu hình <c>smith.gem</c>, admin sửa): đục lỗ, nâng sao, khảm luôn thành công và khoá
    /// món; dung hợp miễn phí; đá tháo ra luôn khoá; Kim tháo, cấp tối đa, khảm trùng loại theo <see cref="GemSpec.Rules"/>.
    /// </summary>
    sealed partial class MockSmith
    {
        /// <summary>Đục lỗ thứ 1–6: số búa (lỗ 6: Búa Đục Lỗ Đặc Biệt) và Xu (mục 1.3).</summary>
        static readonly int[] HoleHammers = { 1, 2, 3, 4, 5, 1 };
        static readonly long[] HoleFees = { 10_000, 30_000, 60_000, 120_000, 250_000, 500_000 };
        /// <summary>Sao thứ 1–10: số Đá Tăng Sao và Xu (mục 1.5).</summary>
        static readonly int[] StarStones = { 1, 1, 2, 2, 3, 3, 4, 5, 6, 8 };
        static readonly long[] StarFees = { 10_000, 20_000, 40_000, 60_000, 90_000, 130_000, 180_000, 250_000, 350_000, 500_000 };
        /// <summary>Khảm đá cấp 1–6 (Xu, mục 1.4).</summary>
        static readonly long[] InlayFees = { 2_000, 5_000, 15_000, 40_000, 100_000, 250_000 };
        /// <summary>Chế đá cấp 1–6: Huyết Thạch + Kim Thạch mỗi loại và Xu (mục 1.2).</summary>
        static readonly int[] CraftStones = { 1, 4, 16, 64, 256, 1024 };
        static readonly long[] CraftFees = { 5_000, 20_000, 60_000, 200_000, 600_000, 1_500_000 };

        /// <summary>Phần tử <paramref name="i"/> (từ 0) của bảng; ngoài bảng lấy phần tử cuối.</summary>
        static T Of<T>(T[] table, int i) => table[Math.Max(0, Math.Min(table.Length - 1, i))];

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

        /// <summary>
        /// Đục lỗ (lỗ 1–5: Búa Đục Lỗ, lỗ 6: Búa Đục Lỗ Đặc Biệt, số búa theo lỗ) và Nâng sao (Đá Tăng Sao theo sao): luôn thành công, món bị khoá.
        /// </summary>
        string GearStep(SmithRequest q)
        {
            bool stars = q.Job == SmithJob.StarUp;
            ItemStack gear = Open(q.Item);
            if (gear == null) return stars ? "Cần chọn trang bị và Đá Tăng Sao" : "Cần chọn trang bị và Búa Đục Lỗ";
            if (!GemGear(gear)) return Unsuitable;
            GemRules rules = GemSpec.Rules;
            if (!stars && gear.Holes >= rules.HoleCap) return $"Trang bị đã đủ {rules.HoleCap} lỗ";
            if (stars && gear.Stars >= rules.StarCap) return $"Trang bị đã đủ {rules.StarCap} sao";
            Dictionary<int, int> used = Stones(q, out string error);
            if (used == null) return error;
            int step = stars ? gear.Stars : gear.Holes;                   // lỗ / sao kế tiếp (từ 0)
            int item = stars ? GemSpec.StarStone : step == GemSpec.MaxHoles - 1 ? GemSpec.HammerTop : GemSpec.Hammer;
            int need = stars ? Of(StarStones, step) : Of(HoleHammers, step);
            long fee = stars ? Of(StarFees, step) : Of(HoleFees, step);
            if (used.Count == 0)
            {
                // Như server: phải đặt búa / Đá Tăng Sao vào ô, không tự lấy trong túi (docs/rules/smith.md#bảo-thạch).
                string place = $"Đặt {need} {Name(item)} vào ô để bắt đầu";
                if (q.Start) return place;
                Quoted?.Invoke(new SmithQuote { Seq = q.Seq, Job = q.Job, Ready = false, Text = place });
                return null;
            }
            int have = 0;
            foreach ((int slot, int qty) in used)
            {
                if (At(slot).ItemId != item) return stars ? Unsuitable : $"Lỗ thứ {step + 1} cần {Name(item)}";
                have += qty;
            }
            string what = stars ? $"Nâng sao thứ {step + 1} (+1% chỉ số)" : $"Đục lỗ thứ {step + 1}";
            string text = have < need ? $"Cần {need} {Name(item)} (đang có {have})" // như server
                : $"{what}\nCần: {need} {Name(item)} (đã đặt {have})\nCần: {Dots(fee)} Xu\nTỉ lệ thành công: 100%";
            if (!q.Start)
            {
                Quoted?.Invoke(new SmithQuote { Seq = q.Seq, Job = q.Job, Ready = have >= need, Text = text, Rate = 100, Fee = (ulong)fee });
                return null;
            }
            if (have < need) return "Chưa đủ nguyên liệu. Vui lòng thử lại!";
            if (_s.Money.Xu < fee) return NotEnoughXu;
            Pay(fee);
            int left = need;
            foreach ((int slot, int qty) in used)
            {
                int n = Math.Min(left, qty);
                Take(slot, n);
                left -= n;
                if (left == 0) break;
            }
            if (stars) gear.Stars++;
            else gear.Holes++;
            gear.Locked = true;
            string done = stars ? $"Nâng sao thành công! {Name(gear.ItemId)} {gear.Stars} sao" : $"Đục lỗ thành công! {Name(gear.ItemId)} có {gear.Holes} lỗ";
            var r = new SmithResult { Job = q.Job, Success = true, Text = done };
            r.Items.Add(Row(q.Item, gear));
            Finished?.Invoke(r);
            return null;
        }

        /// <summary>Khảm vào lỗ trống đầu tiên, tốn Xu theo cấp đá; trang bị bị khoá giao dịch.</summary>
        string Inlay(SmithRequest q)
        {
            ItemStack gear = Open(q.Item), gem = Open(q.Target);
            if (gear == null || gem == null || !GemSpec.IsGem(gem.ItemId)) return "Cần chọn trang bị đã đục lỗ và 1 bảo thạch";
            if (!GemGear(gear) || !GemSpec.SocketOf(gem).Filled) return Unsuitable;
            int hole = GemSpec.FirstFreeHole(gear);
            if (hole < 0) return "Các lỗ của trang bị đã khảm đầy";
            GemSocket g = GemSpec.SocketOf(gem);
            if (!GemSpec.Rules.AllowSameKind && GemSpec.HasKind(gear, g.Kind)) return "Trang bị đã khảm bảo thạch loại này";
            long fee = Of(InlayFees, g.Level - 1);
            string text = $"Khảm {GemName(g)} vào lỗ {hole + 1}\nCần: {Dots(fee)} Xu\nTỉ lệ thành công: 100%\nKhảm xong trang bị bị khoá giao dịch";
            if (!q.Start)
            {
                Quoted?.Invoke(new SmithQuote { Seq = q.Seq, Job = q.Job, Ready = _s.Money.Xu >= fee, Text = text, Rate = 100, Fee = (ulong)fee });
                return null;
            }
            if (_s.Money.Xu < fee) return NotEnoughXu;
            Pay(fee);
            while (gear.Gems.Count < gear.Holes) gear.Gems.Add(GemSocket.Empty);
            gear.Gems[hole] = g;
            gear.Locked = true;
            Take(q.Target, 1);
            var r = new SmithResult { Job = q.Job, Success = true, Text = $"Khảm thành công! {GemName(g)} vào lỗ {hole + 1}" };
            r.Items.Add(Row(q.Item, gear));
            Finished?.Invoke(r);
            return null;
        }

        /// <summary>Gỡ (Tháo) một viên: tốn Kim theo cấp đá, viên tháo ra về túi và bị khoá giao dịch.</summary>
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
                string text = $"Gỡ {GemName(g)} ở lỗ {q.Hole + 1}\nĐá gỡ ra bị khoá giao dịch\nCần: {kim} Kim";
                Quoted?.Invoke(new SmithQuote { Seq = q.Seq, Job = q.Job, Ready = _s.Money.Kim >= kim, Text = text, Rate = 100, Kim = (ulong)kim });
                return null;
            }
            if (_s.Money.Kim < kim) return "Không đủ Kim để thực hiện";
            ItemStack back = GemSpec.StackOf(g, true);
            int got = GiveGem(back);
            if (got < 0) return BagFull;
            _s.Money.Kim -= kim;
            gear.Gems[q.Hole] = GemSocket.Empty;
            var r = new SmithResult { Job = q.Job, Success = true, Text = $"Gỡ thành công! Nhận lại {GemName(g)} (khoá giao dịch), trừ {kim} Kim" };
            r.Items.Add(Row(q.Item, gear));
            r.Items.Add(Row(got, _s.Items.Bag[got])); // như server: viên nhận lại theo sau món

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

        /// <summary>Chế tạo: cấp 1 tới cấp tối đa, 10 loại đều nhau, luôn thành công; dùng nguyên liệu khoá thì đá ra khoá.</summary>
        string GemCraft(SmithRequest q)
        {
            int level = Math.Max(1, Math.Min(GemSpec.Rules.MaxLevel, q.Level));
            int need = Of(CraftStones, level - 1);
            int blood = BagCount(GemSpec.HuyetThach, q.UseLocked), gold = BagCount(GemSpec.KimThach, q.UseLocked);
            long fee = Of(CraftFees, level - 1);
            bool ready = blood >= need && gold >= need;
            string text = $"Chế tạo bảo thạch cấp {level}\nCần: {need} Huyết Thạch (có {blood})\nCần: {need} Kim Thạch (có {gold})\nCần: {Dots(fee)} Xu";
            if (!q.Start)
            {
                Quoted?.Invoke(new SmithQuote { Seq = q.Seq, Job = q.Job, Ready = ready, Text = ready ? text : text + "\n|1|Chưa đủ nguyên liệu", Rate = 100, Fee = (ulong)fee });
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

        /// <summary>Dung hợp 2–4 viên cùng loại, cùng cấp: 50 / 75 / 100%, miễn phí; thất bại còn lại 1 viên; viên cấp tối đa không dung hợp.</summary>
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
            if (g.Level >= GemSpec.Rules.MaxLevel) return $"Bảo thạch đã đạt cấp tối đa (cấp {GemSpec.Rules.MaxLevel})";
            var next = new GemSocket(g.Kind, g.Level + 1);
            int rate = FuseRate(count);
            string text = $"Dung hợp {count} viên {GemName(g)}\nThành công: {GemName(next)}\nMiễn phí\nTỉ lệ thành công: {rate}%";
            if (!q.Start)
            {
                Quoted?.Invoke(new SmithQuote { Seq = q.Seq, Job = q.Job, Ready = true, Text = text, Rate = rate });
                return null;
            }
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
    /// Mã 900–912 (10 bảo thạch, 2 búa, Đá Tăng Sao) đã có trong data/items.json (ItemCatalog.txt). Bản Unity chưa chạy lại
    /// <c>npm run export:items</c> hay catalog dựng tay (test) thì Pháp sư giả và UiMock ghi tạm định nghĩa vào catalog; mã bảng đã có thì giữ
    /// nguyên (<see cref="ItemCatalog.Remember(ItemDef)"/>).
    /// </summary>
    public static class MockGemItems
    {
        static readonly string[] Names =
        {
            "Bảo Thạch Cường Lực", "Bảo Thạch Thân Pháp", "Bảo Thạch Nội Lực", "Bảo Thạch Thể Lực", "Bảo Thạch Tấn Công", "Bảo Thạch Phòng Thủ",
            "Bảo Thạch Sinh Lực", "Bảo Thạch Chí Mạng", "Bảo Thạch Né Tránh", "Bảo Thạch Chính Xác",
        };

        /// <summary>Món chỉ dùng ở Pháp sư (bảo thạch, búa, Đá Tăng Sao): bấm Dùng trong túi không tiêu hao.</summary>
        public static bool SmithOnly(int itemId) => GemSpec.IsGem(itemId) || GemSpec.IsHammer(itemId) || itemId == GemSpec.StarStone;

        public static void Remember(ItemCatalog cat)
        {
            if (cat == null) return;
            int type = cat.Get(GemSpec.KimThach)?.type ?? 0;
            for (int i = 0; i < Names.Length; i++)
                cat.Remember(new ItemDef
                {
                    id = GemSpec.GemFirst + i, type = type, icon = 461 + i, name = Names[i], stack = 999,
                    description = "Bảo thạch loại " + GemSpec.KindName((GemKind)(i + 1)) + ", khảm vào trang bị đã đục lỗ ở Pháp sư; chỉ số cộng thêm xem khi khảm.",
                });
            cat.Remember(new ItemDef { id = GemSpec.Hammer, type = type, icon = 471, name = "Búa Đục Lỗ", stack = 999, description = "Đục lỗ trên trang bị ở Pháp sư, số búa mỗi lỗ xem ở báo giá." });
            cat.Remember(new ItemDef
            {
                id = GemSpec.HammerTop, type = type, icon = 472, name = "Búa Đục Lỗ Đặc Biệt", stack = 999, description = "Búa đặc biệt để đục lỗ trên trang bị ở Pháp sư, lỗ nào cần búa này xem ở báo giá.",
            });
            cat.Remember(new ItemDef
            {
                id = GemSpec.StarStone, type = type, icon = 474, name = "Đá Tăng Sao", stack = 999, description = "Nâng sao trang bị ở Pháp sư, số đá và chỉ số cộng thêm xem ở báo giá.",
            });
        }
    }
}
