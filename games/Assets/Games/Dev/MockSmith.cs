using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    /// <summary>
    /// Pháp sư giả cho chế độ Offline: tính như server (game-server/crates/core/src/smith, game-server/docs/rules/smith.md: bảng R, trần,
    /// phí, Luyện đá, Tách đá, Chuyển hoá) trên túi của <see cref="HudState"/>, trả lời ngay trong <see cref="Send"/>.
    /// </summary>
    sealed partial class MockSmith : ISmithService
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => OfflineMocks.Registered.Smith = state => new MockSmith(state);

        /// <summary>Ô bảng phí và R của nhẫn, dây chuyền (game-server/docs/rules/smith.md#nâng-cấp, <c>STEPS</c>).</summary>
        static readonly long[] Need = { 6, 9, 50, 256, 320, 512, 1024, 5120, 10240, 20480, 40960, 81920, 163840, 327680, 655360, 1310720, 2621440, 5242880, 10485760, 20971520 };
        static readonly int[] Cap = { 80, 75, 70, 65, 60, 55, 50, 45, 40, 35, 30, 25, 20, 15, 10, 10, 8, 6, 5, 4 };
        static readonly long[] FeeRing = { 10, 23, 83, 395, 500, 800, 1625, 3856, 8608, 17215, 30988, 51646, 82633, 123950, 172152, 258228, 387300, 581000, 871500, 1307300 };
        static readonly long[] FeeArmor = { 8, 18, 50, 210, 290, 405, 1300, 3085, 6885, 13770, 24785, 41308, 66092, 99138, 137692, 206539, 309800, 464700, 697000, 1045600 };
        static readonly long[] FeeWeapon = { 30, 70, 205, 975, 1350, 2100, 4300, 10204, 22776, 45553, 81996, 136660, 218656, 327984, 455533, 683300, 1025000, 1537000, 2306000, 3459000 };
        static readonly long[] Kim = { 5, 5, 5, 5, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60, 65, 70, 75, 80 };
        static readonly long[] SplitRing = { 3, 10, 35, 163, 323, 579, 1091 };
        static readonly long[] SplitArmor = { 2, 6, 23, 89, 177, 305, 633 };
        static readonly long[] SplitWeapon = { 9, 30, 96, 409, 841, 1521, 2929 };

        readonly HudState _s;
        readonly System.Random _rng = new System.Random(161);

        public MockSmith(HudState s)
        {
            _s = s;
            MockGemItems.Remember(Cat);
        }

        /// <summary>Không có server: cửa sổ báo lời từ chối.</summary>
        public bool RefusalShown => false;
        public int RefusedOpcode => _refusedOpcode;
        int _refusedOpcode = -1;
        public int Pending => 0;

        /// <summary>Trả lời ngay trong <see cref="Send"/>: không có Notice nào chờ hết hạn.</summary>
        public void Tick(float dt) { }

        public event Action<SmithQuote> Quoted;
        public event Action<SmithResult> Finished;
        public event Action<SmithPreview> Previewed;
        public event Action<string> Refused;

        public bool CanAutoStones => true;

        /// <summary>
        /// Mặc định bảng chọn chỉ hiện món trong túi. UiMock bật để chụp các màn có món đang mặc (<c>smith-worn</c>…); khi bật thì
        /// hỏi giá, nâng cấp cũng nhận món đó.
        /// </summary>
        public bool TakesWorn { get; set; }

        /// <summary>Như <see cref="TakesWorn"/>, cho vũ khí, áo, nón, giày, nhẫn, dây chuyền đang mặc.</summary>
        public bool TakesWornGear { get; set; }
        public event Action<SmithAutoPick> AutoPicked;

        /// <summary>
        /// Tự chọn đá Offline (game-server/docs/rules/smith.md#tự-chọn-đá), gần đúng: giá trị nhỏ nhất cho tỉ lệ cao nhất, rồi lấy đá cấp cao
        /// xuống (chồng khoá trước) không vượt giá trị đó, thiếu thì thêm một viên cấp thấp nhất đủ bù. Server tìm cách ít giá trị nhất.
        /// </summary>
        public bool AutoStones(int item, bool careful)
        {
            ItemStack it = At(item);
            if (it == null || it.Plus >= PlusCap(it)) return AutoRefuse(SmithSpec.NotSuitable);
            var stacks = new List<(int slot, int level, int qty, bool locked)>();
            for (int i = 0; i < Math.Min(_s.Items.BagOpen, _s.Items.Bag.Count); i++)
                if (_s.Items.Bag[i] is ItemStack b && ItemKinds.IsStone(b.ItemId) && b.Quantity > 0) stacks.Add((i, b.ItemId - 410, b.Quantity, b.Locked));
            if (stacks.Count == 0) return AutoRefuse("Hành trang không có đá để nâng cấp");
            stacks.Sort((a, b) => a.level != b.level ? b.level.CompareTo(a.level) : a.locked != b.locked ? b.locked.CompareTo(a.locked) : a.slot.CompareTo(b.slot));
            long need = NeedFor(Kind(it), it.Plus);
            int cap = Cap[it.Plus];
            int Rate(long v)
            {
                int r = (int)Math.Min(cap, v * 100 / need);
                return careful ? Math.Min(100, r * 3 / 2) : r;
            }
            int top = Rate(long.MaxValue / 200);
            int n = 0;
            while (Rate((n * need + 99) / 100) < top) n++;
            long target = (n * need + 99) / 100, sum = 0;
            int room = SmithSpec.UpgradeSlots;
            var take = new int[stacks.Count];
            for (int i = 0; i < stacks.Count && room > 0 && sum < target; i++)
            {
                long v = StoneValue(stacks[i].level);
                int x = (int)Math.Min(Math.Min(stacks[i].qty, room), (target - sum) / v);
                take[i] = x;
                sum += x * v;
                room -= x;
            }
            if (sum < target && room > 0)
            {
                for (int i = stacks.Count - 1; i >= 0; i--)
                    if (take[i] < stacks[i].qty && sum + StoneValue(stacks[i].level) >= target)
                    {
                        take[i]++;
                        sum += StoneValue(stacks[i].level);
                        break;
                    }
            }
            var pick = new SmithAutoPick { Item = item, Rate = Rate(sum) };
            pick.Best = pick.Rate >= top;
            for (int i = 0; i < stacks.Count; i++)
                if (take[i] > 0) pick.Picks.Add((stacks[i].slot, take[i]));
            AutoPicked?.Invoke(pick);
            return true;
        }

        bool AutoRefuse(string text)
        {
            _refusedOpcode = Games.Core.Net.Opcodes.C2S.SmithAutoStones;
            Refused?.Invoke(text);
            _refusedOpcode = -1;
            return true;
        }

        static ItemCatalog Cat => ItemArt.Catalog;

        /// <summary>Món ở ô túi, hay món đang mặc ở mã server nhận (như server: chỉ khi bật <see cref="TakesWorn"/>).</summary>
        ItemStack At(int slot) =>
            SmithWorn.IsWorn(slot) && !TakesWorn ? null : SmithWorn.At(slot, _s.Items.Bag, _s.Items.Equipped, TakesWornGear);

        static int Kind(ItemStack it) => Cat?.Get(it.ItemId)?.type ?? -1;

        static int Level(ItemStack it) => Cat?.Get(it.ItemId)?.level ?? 1;

        /// <summary>Số có chấm ngăn nghìn như chữ của server.</summary>
        static string Dots(long v) => Games.Core.Lucky.LuckyBoard.Amount(v);

        static string Name(int id) => Cat?.Get(id)?.name ?? "Vật phẩm " + id;

        static long StoneValue(int k) => 1L << (2 * (Math.Max(1, k) - 1));

        /// <summary>Trần theo cấp món; trang bị cấp 151 tới +20, cánh và cải trang dừng ở +16 (smith.md#vũ-khí-17-20).</summary>
        static int PlusCap(ItemStack it)
        {
            int level = Level(it);
            return level <= 20 ? 4 : level <= 50 ? 8 : level <= 100 ? 12 : level > 150 && Kind(it) != SmithSpec.WingType && Kind(it) != SmithSpec.CostumeType ? 20 : 16;
        }

        /// <summary>R riêng của nón, áo, giày và vũ khí (0: theo nhẫn), đo ở +3→+4 … +5→+6 (log app, <c>DEFAULT_STEPS</c>).</summary>
        static readonly long[] NeedArmor = { 0, 0, 0, 132, 180, 0 };
        static readonly long[] NeedWeapon = { 0, 0, 0, 640, 864, 1344 };

        static long NeedFor(int kind, int plus)
        {
            long r = Need[plus];
            if (plus < NeedWeapon.Length && kind == 2 && NeedWeapon[plus] > 0) return NeedWeapon[plus];
            if (plus < NeedArmor.Length && (kind == 0 || kind == 1 || kind == 8) && NeedArmor[plus] > 0) return NeedArmor[plus];
            if (plus < 6 || kind == 3 || kind == 9) return r;
            return kind == 2 ? r * 11 / 4 : r * 16 / 25;
        }

        static long FeeFor(int kind, int plus) => kind == 3 || kind == 9 ? FeeRing[plus] : kind == 2 ? FeeWeapon[plus] : FeeArmor[plus];

        long Stones(List<(int slot, int qty)> stones, out string error)
        {
            error = null;
            long v = 0;
            foreach ((int slot, int qty) in stones)
            {
                ItemStack it = At(slot);
                if (it == null || !ItemKinds.IsStone(it.ItemId)) { error = SmithSpec.NotSuitable; return 0; }
                v += StoneValue(it.ItemId - 410) * qty;
            }
            return v;
        }

        public bool Send(SmithRequest q)
        {
            string error;
            switch (q.Job)
            {
                case SmithJob.Upgrade: error = Upgrade(q); break;
                case SmithJob.Fuse: error = Fuse(q); break;
                case SmithJob.Split: error = Split(q); break;
                case SmithJob.Reelement: error = Reelement(q); break;
                case SmithJob.RingMerge: error = RingMerge(q); break;
                case SmithJob.CharmMerge: error = CharmMerge(q); break;
                case SmithJob.SpiritOpen:
                case SmithJob.SpiritWash:
                case SmithJob.SpiritRelease: error = Spirit(q); break;
                case SmithJob.GearWash: error = GearWash(q); break;
                case SmithJob.Socket:
                case SmithJob.StarUp: error = GearStep(q); break;
                case SmithJob.Inlay: error = Inlay(q); break;
                case SmithJob.Unsocket: error = Unsocket(q); break;
                case SmithJob.GemCraft: error = GemCraft(q); break;
                case SmithJob.GemFuse: error = GemFuse(q); break;
                default: error = Transmute(q); break;
            }
            if (error != null)
            {
                if (q.Start) Refused?.Invoke(error);
                else Quoted?.Invoke(new SmithQuote { Job = q.Job, Text = error, Seq = q.IsGemJob ? q.Seq : -1 });
            }
            return true;
        }

        /// <summary>Dòng chỉ số của bản xem trước: nguồn giả không có công thức cộng theo cấp của server, giữ chỉ số hiện có.</summary>
        static List<SmithStatLine> StatLines(ItemStack it)
        {
            var lines = new List<SmithStatLine>();
            foreach (KeyValuePair<int, int> kv in it.Stats) lines.Add(new SmithStatLine(kv.Key, "", (uint)Math.Max(0, kv.Value), 0));
            return lines;
        }

        /// <summary>Cấp sau khi thất bại không bùa: mốc gần nhất bên dưới (<c>fail_level</c> của server), dưới +4 giữ nguyên.</summary>
        static int FailLevel(int plus)
        {
            foreach (int m in new[] { 18, 16, 14, 12, 8, 4 })
                if (plus >= m) return m;
            return plus;
        }

        string Upgrade(SmithRequest q)
        {
            ItemStack it = At(q.Item);
            if (it == null) return SmithSpecText.NeedItem;
            int kind = Kind(it);
            if (!(kind >= 0 && kind <= 3) && kind != 8 && kind != 9 || SmithBench.IsHellRing(it.ItemId)) return SmithSpec.NotSuitable;
            int cap = PlusCap(it);
            if (it.Plus >= cap) return $"{Name(it.ItemId)} đã đạt cấp cường hoá tối đa (+{cap})";
            long v = Stones(q.Stones, out string bad);
            if (bad != null) return bad;
            int rate = (int)Math.Min(Cap[it.Plus], v * 100 / NeedFor(kind, it.Plus));
            if (q.Careful) rate = Math.Min(100, rate * 3 / 2);
            long fee = FeeFor(kind, it.Plus), kim = q.Careful ? Kim[it.Plus] : 0;
            ItemStack charm = At(q.Charm);
            if (!q.Start)
            {
                int drop = FailLevel(it.Plus);
                bool saves = drop < it.Plus;
                string fail = charm == null ? (saves ? $"Thất bại: tụt về +{drop}, mất đá" : $"Thất bại: giữ +{it.Plus}, mất đá")
                    : saves ? $"Thất bại: giữ +{it.Plus} nhờ bùa bảo vệ, mất đá và bùa" : $"Thất bại: giữ +{it.Plus}, mất đá và bùa (cấp này không cần bùa)";
                string text = $"Cần: {Dots(fee)} Xu\n" + (kim > 0 ? $"Cần: {kim} Kim\n" : "") + $"Tỉ lệ thành công: {rate}%" + (rate < 100 ? "\n" + fail : "");
                bool ready = v > 0;
                if (!ready) text = SmithSpecText.NeedItem;
                Quoted?.Invoke(new SmithQuote { Job = SmithJob.Upgrade, Ready = ready, Text = text, Rate = rate, Fee = (ulong)fee, Kim = (ulong)kim });
                Previewed?.Invoke(new SmithPreview { Place = 1, Slot = q.Item, ItemId = (uint)it.ItemId, Name = Name(it.ItemId), Quality = it.Quality, Plus = it.Plus + 1, Lines = StatLines(it) });
                return null;
            }
            if (v <= 0) return SmithSpecText.NeedItem;
            if (_s.Money.Kim < kim) return "Không đủ Kim để thực hiện";
            if (_s.Money.Xu < fee) return NotEnoughXu;
            _s.Money.Kim -= kim;
            Pay(fee);
            foreach ((int slot, int qty) in q.Stones) Take(slot, qty);
            if (charm != null) Take(q.Charm, 1);
            bool ok = _rng.Next(100) < rate;
            if (ok)
            {
                it.Plus++;
                it.Locked = true;
            }
            else if (charm == null) it.Plus = FailLevel(it.Plus);
            var r = new SmithResult { Job = SmithJob.Upgrade, Success = ok, Text = ok ? $"Nâng cấp thành công! {Name(it.ItemId)} +{it.Plus}" : "Nâng cấp thất bại!" };
            r.Items.Add(Row(q.Item, it));
            Finished?.Invoke(r);
            return null;
        }

        string Fuse(SmithRequest q)
        {
            long v = Stones(q.Stones, out string bad);
            if (bad != null) return bad;
            int count = 0;
            foreach ((int _, int qty) in q.Stones) count += qty;
            if (count < 2 || count > 24) return "Cần chọn đá số lượng 2 đến 24";
            int t = 1;
            while (t < 12 && StoneValue(t) < v) t++;
            if (StoneValue(t) < v) return "Không luyện được đá cao hơn Đá cấp 12";
            int rate = (int)Math.Min(100, v * 100 / StoneValue(t));
            long fee = (StoneValue(t) * 2 + 4) / 5;
            bool unlocked = q.Stones.TrueForAll(s => !At(s.slot).Locked);
            string text = $"Luyện thành Đá cấp {t}{(unlocked ? "" : " Khóa")}\nCần: {Dots(fee)} Xu\nTỉ lệ thành công: {rate}%";
            if (!q.Start)
            {
                bool ready = rate > 40;
                Quoted?.Invoke(new SmithQuote
                {
                    Job = SmithJob.Fuse, Ready = ready, Text = ready ? text : text + "\nTỉ lệ trên 40% mới có thể thực hiện", Rate = rate, Fee = (ulong)fee,
                });
                return null;
            }
            if (rate <= 40) return "Tỉ lệ trên 40% mới có thể thực hiện";
            if (_s.Money.Xu < fee) return NotEnoughXu;
            Pay(fee);
            (int slot, int qty) best = q.Stones[0];
            foreach ((int slot, int qty) s in q.Stones) if (At(s.slot).ItemId > At(best.slot).ItemId) best = s;
            ItemStack keep = At(best.slot).Clone();
            foreach ((int slot, int qty) in q.Stones) Take(slot, qty);
            bool ok = _rng.Next(100) < rate;
            var r = new SmithResult { Job = SmithJob.Fuse, Success = ok };
            ItemStack got = ok ? new ItemStack { ItemId = 410 + t, Quantity = 1, Locked = !unlocked, Durability = -1 } : keep;
            got.Quantity = 1;
            int at = Give(got);
            r.Text = ok ? $"Luyện đá thành công! Nhận được 1 {Name(got.ItemId)}" : $"Luyện đá thất bại! Mất {count - 1} viên đá, còn lại 1 {Name(got.ItemId)}";
            if (at >= 0) r.Items.Add(Row(at, At(at)));
            Finished?.Invoke(r);
            return null;
        }

        static long SplitValue(int kind, int plus)
        {
            long[] table = kind == 3 || kind == 9 ? SplitRing : kind == 2 ? SplitWeapon : SplitArmor;
            long v = plus <= 0 ? 0 : table[Math.Min(plus, 7) - 1];
            for (int k = 7; k < plus; k++) v += (NeedFor(kind, k) + 1) / 2;
            return v;
        }

        static List<(int level, long n)> StonesFor(long v)
        {
            var list = new List<(int, long)>();
            for (int k = 12; k >= 1; k--)
            {
                long n = v / StoneValue(k);
                if (n <= 0) continue;
                list.Insert(0, (k, n));
                v -= n * StoneValue(k);
            }
            return list;
        }

        string Split(SmithRequest q)
        {
            ItemStack it = At(q.Item);
            if (it == null || Cat?.Get(it.ItemId)?.IsEquipment != true) return SmithSpec.NotSuitable;
            if (it.Plus <= 0) return "Cần chọn trang bị đã nâng cấp";
            List<(int level, long n)> stones = StonesFor(SplitValue(Kind(it), it.Plus));
            string text = "Nhận được: ";
            text += string.Join(", ", stones.ConvertAll(s => $"{s.n} {Name(410 + s.level)}"));
            if (!q.Start)
            {
                var quote = new SmithQuote { Job = SmithJob.Split, Ready = true, Text = text };
                foreach ((int level, long n) in stones) quote.Preview.Add(Row(0, new ItemStack { ItemId = 410 + level, Quantity = (int)n, Locked = true, Durability = -1 }));
                Quoted?.Invoke(quote);
                return null;
            }
            it.Plus = 0;
            var r = new SmithResult { Job = SmithJob.Split, Success = true, Text = "Tách đá thành công! " + text };
            r.Items.Add(Row(q.Item, it));
            foreach ((int level, long n) in stones)
            {
                int at = Give(new ItemStack { ItemId = 410 + level, Quantity = (int)n, Locked = true, Durability = -1 });
                if (at >= 0) r.Items.Add(Row(at, At(at)));
            }
            r.Items.Sort((a, b) => a.Slot.CompareTo(b.Slot)); // như server: theo ô túi
            Finished?.Invoke(r);
            return null;
        }

        string Transmute(SmithRequest q)
        {
            ItemStack src = At(q.Item), dst = At(q.Target), tool = At(q.Transmuter);
            if (src == null || dst == null || tool == null || src.Plus <= 0 || dst.Plus != 0)
                return SmithSpec.TransmuteNeed;
            if (SmithBench.IsHellRing(dst.ItemId)) return SmithSpec.NotSuitable;
            if (Kind(src) != Kind(dst)) return "Trang bị đích phải cùng loại với trang bị nguồn";
            if (dst.Holes > 0 || dst.Stars > 0) return "Không thể chuyển: trang bị đích đã đục lỗ hoặc nâng sao";
            int max = tool.ItemId switch { 616 => 10, 617 => 13, SmithSpec.TransmuterTop => 20, _ => 16 };
            if (src.Plus > max) return $"{Name(tool.ItemId)} chỉ chuyển được trang bị tới +{max}";
            int plus = Math.Min(src.Plus, PlusCap(dst));
            string text = $"Nguồn: {Name(src.ItemId)} +{src.Plus}\nĐích: {Name(dst.ItemId)}\nVật phẩm: {Name(tool.ItemId)} (tối đa +{max})\n" +
                $"Sau khi chuyển: {Name(dst.ItemId)} +{plus} và bị khoá giao dịch, {Name(src.ItemId)} về +0";
            if (!q.Start)
            {
                Quoted?.Invoke(new SmithQuote { Job = SmithJob.Transmute, Ready = true, Text = text });
                return null;
            }
            src.Plus = 0;
            dst.Plus = plus;
            dst.Locked = true;
            // Lỗ, đá, sao đi hết sang món đích, không xét trần bùa (docs/remake/bao-thach-plan.md mục 3.8).
            (dst.Holes, dst.Stars, dst.Gems) = (src.Holes, src.Stars, new List<GemSocket>(src.Gems));
            (src.Holes, src.Stars) = (0, 0);
            src.Gems.Clear();
            Take(q.Transmuter, 1);
            var r = new SmithResult { Job = SmithJob.Transmute, Success = true, Text = $"Chuyển hoá thành công! {Name(dst.ItemId)} +{plus}, {Name(src.ItemId)} về +0" };
            r.Items.Add(Row(q.Item, src));
            r.Items.Add(Row(q.Target, dst));
            Finished?.Invoke(r);
            return null;
        }

        static string ElementName(int e) => e == 1 ? "Hỏa" : e == 2 ? "Lôi" : e == 4 ? "Thủy" : "không hệ";

        /// <summary>Lời lúc trống có số, server mới có (lời viết sẵn của client không ghi số admin sửa được).</summary>
        const string ReelementEmpty = "Đổi hệ: 1 trang bị và Linh Châu\nBậc 1, 21: 1 viên · bậc 51: 3 viên · bậc 101, 151: 10 viên";

        static string RingText(int n) =>
            $"Ghép Nhẫn Luyện Ngục: 50% thành công, miễn phí\nNhẫn: {n}/2\nĐặt 2 nhẫn cùng tầng còn nguyên độ bền, ghép lên tầng kế tiếp\nThất bại mất 1 nhẫn (nhẫn khoá giao dịch mất trước)";

        /// <summary>
        /// Đổi hệ trang bị như server (game-server/crates/core/src/smith/pair.rs): Linh Châu 1 / 3 / 10 viên theo bậc, 100%; tối đa 2 chồng
        /// Linh Châu cùng loại, lấy chồng khoá trước.
        /// </summary>
        string Reelement(SmithRequest q)
        {
            int gear = -1;
            var stones = new List<int>();
            foreach (int slot in q.Slots)
            {
                ItemStack it = At(slot);
                if (it == null) return ReelementEmpty;
                if (SmithBench.IsLinhChau(it.ItemId))
                {
                    if (stones.Count > 0 && At(stones[0]).ItemId != it.ItemId) return "Linh Châu phải cùng loại (khoá và không khoá dùng chung được)";
                    stones.Add(slot);
                }
                else if (Kind(it) >= 0) gear = slot;
                else return SmithSpec.NotSuitable;
            }
            stones.Sort((a, b) => At(b).Locked.CompareTo(At(a).Locked));
            if (gear < 0) return ReelementEmpty;
            ItemStack g = At(gear);
            int level = Level(g), need = level >= 101 ? 10 : level >= 51 ? 3 : 1;
            string name = g.Plus > 0 ? $"{Name(g.ItemId)} +{g.Plus}" : Name(g.ItemId);
            if (stones.Count == 0) return $"Đổi hệ: {name} (hệ {ElementName(g.Element)})\nCần {need} Linh Châu";
            ItemStack st = At(stones[0]);
            int element = 1 << (st.ItemId - Games.Core.Smith.SmithSpec.LinhChauFirst);
            if (element == g.Element) return $"{name} đã là hệ {ElementName(element)}";
            int have = 0;
            foreach (int s in stones) have += At(s).Quantity;
            if (have < need) return $"Cần {need} {Name(st.ItemId)} (đang có {have})";
            var takes = new List<(int slot, int qty)>();
            int rest = need;
            bool locked = false;
            foreach (int s in stones)
            {
                int n = Math.Min(rest, At(s).Quantity);
                if (n <= 0) continue;
                takes.Add((s, n));
                locked |= At(s).Locked;
                rest -= n;
            }
            if (!q.Start)
            {
                string text = $"Đổi hệ: {name} (hệ {ElementName(g.Element)} → {ElementName(element)})\n{Name(st.ItemId)}: {have}/{need}\nTỉ lệ thành công: 100%";
                if (locked && !g.Locked) text += "\nDùng Linh Châu khoá thì trang bị khoá giao dịch";
                var quote = new SmithQuote { Job = SmithJob.Reelement, Ready = true, Text = text, Rate = 100 };
                ItemStack next = g.Clone();
                (next.Element, next.Locked) = (element, g.Locked || locked);
                quote.Preview.Add(Row(0, next));
                Quoted?.Invoke(quote);
                return null;
            }
            g.Element = element;
            g.Locked |= locked;
            foreach ((int s, int n) in takes) Take(s, n);
            var r = new SmithResult { Job = SmithJob.Reelement, Success = true, Text = $"Đổi hệ thành công! {name} thành hệ {ElementName(element)}" };
            r.Items.Add(Row(gear, g));
            foreach ((int s, _) in takes)
                if (At(s) is ItemStack left) r.Items.Add(Row(s, left));
            Finished?.Invoke(r);
            return null;
        }

        /// <summary>Tới 5 bùa để thử số bùa nhiều nhất do server gửi.</summary>
        public IReadOnlyDictionary<int, int> CharmLimits { get; } = CharmChains.SelectMany(c => c).ToDictionary(id => id, _ => CharmMax);

        const int CharmMax = 5, CharmEach = 100 / CharmMax;

        static readonly int[][] CharmChains = { new[] { 35, 36, 37, 38, 816 }, new[] { 616, 617, 618, 830 } };

        /// <summary>Ghép bùa như server với 20% mỗi bùa, tới 5 bùa, thất bại trả lại 1 bùa, miễn phí.</summary>
        string CharmMerge(SmithRequest q)
        {
            if (q.Stones.Count == 0) return SmithSpec.Window.CharmMergePrompt;
            int id = At(q.Stones[0].slot)?.ItemId ?? 0, n = 0;
            bool locked = false;
            foreach ((int slot, int qty) in q.Stones)
            {
                if (At(slot)?.ItemId != id) return SmithErrorText.Of(SmithError.CharmSameKind);
                n += qty;
                locked |= At(slot).Locked;
            }
            int[] chain = Array.Find(CharmChains, c => Array.IndexOf(c, id) >= 0);
            if (chain == null) return SmithSpec.NotSuitable;
            int tier = Array.IndexOf(chain, id);
            if (tier + 1 >= chain.Length) return Name(id) + " là cấp cao nhất, không ghép tiếp được";
            if (n < 2) return Name(id) + ": cần thêm bùa cùng loại\n2 bùa: 40%, 3 bùa: 60%, 4 bùa: 80%, 5 bùa: 100%";
            if (n > CharmMax) return SmithErrorText.Of(SmithError.CharmGridFull, CharmMax);
            int next = chain[tier + 1], rate = CharmEach * n;
            if (!q.Start)
            {
                string text = "Ghép thành: " + Name(next) + (locked ? " (khoá giao dịch)" : "") + "\nTỉ lệ thành công: " + rate + "%"
                    + (rate < 100 ? "\nThất bại: mất " + (n - 1) + " bùa, còn lại 1" : "");
                Quoted?.Invoke(new SmithQuote { Job = SmithJob.CharmMerge, Ready = true, Text = text, Rate = rate });
                return null;
            }
            bool ok = _rng.Next(100) < rate;
            int lose = ok ? n : n - 1;
            foreach ((int slot, int qty) in q.Stones)
            {
                int take = Math.Min(lose, qty);
                if (take > 0) Take(slot, take);
                lose -= take;
            }
            var r = new SmithResult { Job = SmithJob.CharmMerge, Success = ok };
            if (ok)
            {
                var made = new ItemStack { ItemId = next, Quantity = 1, Locked = locked };
                int at = GiveNew(made);
                r.Text = "Ghép thành công! Nhận được 1 " + Name(next);
                if (at >= 0) r.Items.Add(Row(at, made));
            }
            else r.Text = "Ghép thất bại, mất " + (n - 1) + " " + Name(id);
            Finished?.Invoke(r);
            return null;
        }

        /// <summary>Ghép Nhẫn Luyện Ngục như server: 2 nhẫn cùng tầng, 50%, thất bại mất 1 (khoá trước).</summary>
        string RingMerge(SmithRequest q)
        {
            IReadOnlyList<int> tiers = Games.Core.Smith.SmithSpec.RingTiers;
            foreach (int slot in q.Slots)
                if (At(slot) is not ItemStack it || !SmithBench.IsHellRing(it.ItemId)) return SmithSpec.NotSuitable;
            if (q.Slots.Count < 2) return RingText(q.Slots.Count);
            ItemStack a = At(q.Slots[0]), b = At(q.Slots[1]);
            if (a.ItemId != b.ItemId) return "Cần 2 nhẫn cùng tầng";
            int tier = tiers.IndexOf(a.ItemId);
            if (tier + 1 >= tiers.Count) return $"{Name(a.ItemId)} là tầng cao nhất";
            int next = tiers[tier + 1];
            if (!q.Start)
            {
                string text = RingText(2) + "\nThành công: " + Name(next)
                    + (a.Locked || b.Locked ? " (khoá giao dịch)" : "");
                var quote = new SmithQuote { Job = SmithJob.RingMerge, Ready = true, Text = text, Rate = 50 };
                quote.Preview.Add(Row(0, new ItemStack { ItemId = next, Quantity = 1, Locked = a.Locked || b.Locked }));
                Quoted?.Invoke(quote);
                return null;
            }
            bool ok = _rng.Next(100) < 50;
            var r = new SmithResult { Job = SmithJob.RingMerge, Success = ok };
            if (ok)
            {
                bool locked = a.Locked || b.Locked;
                Take(q.Slots[0], 1);
                Take(q.Slots[1], 1);
                var made = new ItemStack { ItemId = next, Quantity = 1, Locked = locked };
                int at = GiveNew(made);
                r.Text = "Ghép thành công! Nhận được " + Name(next);
                if (at >= 0) r.Items.Add(Row(at, made));
            }
            else
            {
                int lose = b.Locked && !a.Locked ? q.Slots[1] : q.Slots[0];
                Take(lose, 1);
                r.Text = "Ghép thất bại, mất 1 " + Name(a.ItemId);
            }
            Finished?.Invoke(r);
            return null;
        }

        /// <summary>
        /// Chỉ số của từng thú cưng trước lần Khai Linh đầu (để Tẩy Linh trả về). Chung mọi Pháp sư giả: mỗi lần mở cửa sổ là một
        /// <c>MockSmith</c> mới, dòng phải theo món như trên server (server giữ các lần Khai Linh trong mã bốc).
        /// </summary>
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ItemStack, List<KeyValuePair<int, int>>> SpiritBase =
            new System.Runtime.CompilerServices.ConditionalWeakTable<ItemStack, List<KeyValuePair<int, int>>>();

        /// <summary>Các dòng Khai Linh (mã it0, số lần) của từng thú, như mã bốc của server: tối đa 3 dòng, dòng 0 lần là dòng đã bốc chưa trúng.</summary>
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ItemStack, List<(int code, int count)>> SpiritLines =
            new System.Runtime.CompilerServices.ConditionalWeakTable<ItemStack, List<(int code, int count)>>();

        /// <summary>Bộ chỉ số Khai Linh như server (<c>SpiritRules::default</c>): mã it0, thú ra được (rỗng: mọi thú).</summary>
        static readonly (int code, int[] pets)[] SpiritPool =
        {
            (18, null), (14, null), (17, null), (21, null), (22, null), (15, null), (11, new[] { 423, 425 }),
        };

        static readonly int[] SpiritStep = { 3, 4, 5, 6 };
        /// <summary>Khai Linh Đan, Tẩy Linh Phù, Định Linh Phù của luật mặc định server (<c>smith.spirit.pill/wash/keep</c>); client thật không biết mã.</summary>
        const int SpiritPill = SmithSpec.SpiritPill, SpiritWashItem = SmithSpec.SpiritWashCharm, SpiritKeepItem = SmithSpec.SpiritKeepCharm;
        const int SpiritMax = 8, SpiritLineCount = 3, SpiritLineMax = 4;

        static string StatName(int code) => code switch
        {
            11 => "đánh xuyên giáp", 14 => "sức tấn công", 15 => "sinh lực", 17 => "kinh nghiệm", 18 => "phòng thủ",
            21 => "sát thương đánh thường lên quái", 22 => "sát thương kỹ năng lên quái", _ => "chỉ số",
        };

        static string PlusName(ItemStack it) => it.Plus > 0 ? $"{Name(it.ItemId)} +{it.Plus}" : Name(it.ItemId);

        /// <summary>Chỉ số của thú = chỉ số trước lần Khai Linh đầu + các dòng Khai Linh (dòng 0 lần là 0%).</summary>
        static void SpiritApply(ItemStack p, List<(int code, int count)> lines)
        {
            if (!SpiritBase.TryGetValue(p, out List<KeyValuePair<int, int>> base0)) return;
            int step = SpiritStep[Math.Max(0, Math.Min(3, (int)p.Quality))];
            p.Stats = new List<KeyValuePair<int, int>>(base0);
            // Dòng chưa trúng lần nào (0%) không hiện, như server.
            foreach ((int code, int count) in lines)
                if (count > 0) p.Stats.Add(new KeyValuePair<int, int>(code, count * step));
        }

        /// <summary>
        /// Linh thú như server (game-server/crates/core/src/smith/spirit.rs, 11/12): Khai Linh 1 Khai Linh Đan nâng thú +1 (tối đa +8); lần
        /// đầu bốc 3 chỉ số khác nhau, mỗi lần cộng 3% (Thường) vào một trong 3 dòng. Tẩy Linh 1 Tẩy Linh Phù đưa thú về +0; thêm Định
        /// Linh Phù thì giữ dòng đã chọn, thú về cấp của dòng đó. Phóng sinh trả 1 Khai Linh Đan mỗi cấp +.
        /// </summary>
        string Spirit(SmithRequest q)
        {
            int pet = -1, item = -1, keepItem = -1;
            foreach (int slot in q.Slots)
            {
                ItemStack it = At(slot);
                if (it == null) return SpiritPrompt(q.Job);
                if (Kind(it) == Games.Core.Smith.SmithSpec.PetType) pet = slot;
                else if (q.Job == SmithJob.SpiritOpen && it.ItemId == SpiritPill) item = slot;
                else if (q.Job == SmithJob.SpiritWash && it.ItemId == SpiritWashItem) item = slot;
                else if (q.Job == SmithJob.SpiritWash && it.ItemId == SpiritKeepItem) keepItem = slot;
                else return SmithSpec.NotSuitable;
            }
            if (pet < 0) return SpiritPrompt(q.Job);
            ItemStack p = At(pet);
            string name = PlusName(p);
            int level = p.Plus;
            int step = SpiritStep[Math.Max(0, Math.Min(3, (int)p.Quality))];
            if (!SpiritLines.TryGetValue(p, out List<(int code, int count)> lines))
            {
                lines = new List<(int code, int count)>();
                SpiritLines.Add(p, lines);
            }
            var r = new SmithResult { Job = q.Job, Success = true };
            switch (q.Job)
            {
                case SmithJob.SpiritOpen:
                {
                    if (level >= SpiritMax) return $"{name} đã đạt cấp tối đa (+{SpiritMax})";
                    if (item < 0) return $"Khai Linh: {name}\nCần 1 {Name(SpiritPill)}";
                    ItemStack st = At(item);
                    if (!q.Start)
                    {
                        Quoted?.Invoke(new SmithQuote
                        {
                            Job = q.Job, Ready = true, Rate = 100,
                            Text = $"Khai Linh: {name}\n+{level} → +{level + 1}: thêm {step}% một chỉ số ngẫu nhiên\n{Name(st.ItemId)}: {st.Quantity}/1\nTỉ lệ thành công: 100%",
                        });
                        return null;
                    }
                    if (!SpiritBase.TryGetValue(p, out _)) SpiritBase.Add(p, new List<KeyValuePair<int, int>>(p.Stats));
                    var can = new List<int>();
                    foreach ((int code, int[] pets) in SpiritPool)
                        if ((pets == null || Array.IndexOf(pets, p.ItemId) >= 0) && !lines.Exists(l => l.code == code)) can.Add(code);
                    while (lines.Count < SpiritLineCount && can.Count > 0)
                    {
                        int pick = _rng.Next(can.Count);
                        lines.Add((can[pick], 0));
                        can.RemoveAt(pick);
                    }
                    // Mỗi dòng tối đa SpiritLineMax lần (12%), dòng đủ thì vào dòng khác, như server (spirit.line_max).
                    var room = new List<int>();
                    for (int i = 0; i < lines.Count; i++)
                        if (lines[i].count < SpiritLineMax) room.Add(i);
                    if (room.Count == 0) return SmithSpec.NotSuitable;
                    int at = room[_rng.Next(room.Count)];
                    lines[at] = (lines[at].code, lines[at].count + 1);
                    SpiritApply(p, lines);
                    p.Plus = level + 1;
                    p.Locked |= st.Locked;
                    Take(item, 1);
                    r.Text = $"Khai Linh thành công! {PlusName(p)}: thêm {step}% {StatName(lines[at].code)}";
                    r.Items.Add(Row(pet, p));
                    if (At(item) is ItemStack left) r.Items.Add(Row(item, left));
                    break;
                }
                case SmithJob.SpiritWash:
                {
                    if (level == 0) return $"{name} chưa Khai Linh lần nào";
                    if (item < 0) return $"Tẩy Linh: {name}\nCần 1 {Name(SpiritWashItem)}";
                    List<(int code, int count)> keepable = lines.FindAll(l => l.count > 0);
                    bool keeps = keepItem >= 0;
                    (int code, int count) kept = keeps && q.Keep >= 0 && q.Keep < keepable.Count ? keepable[q.Keep] : (0, 0);
                    if (keeps && kept.count == 0)
                    {
                        string ask = $"Tẩy Linh: {name}\nChọn dòng Khai Linh giữ lại bằng {Name(SpiritKeepItem)}";
                        if (q.Start) return ask;
                        var choose = new SmithQuote { Job = q.Job, Text = ask };
                        foreach ((int code, int count) in keepable) choose.Choices.Add($"{count * step}% {StatName(code)} (về +{count})");
                        Quoted?.Invoke(choose);
                        return null;
                    }
                    // Giữ dòng tốn số Định Linh Phù bằng số lần của dòng (giữ 9% = 3 viên); Tẩy Linh Phù luôn 1 viên.
                    int need = keeps ? kept.count : 0;
                    string shortOf = keeps && At(keepItem).Quantity < need ? $"Cần {need} {Name(SpiritKeepItem)} (đang có {At(keepItem).Quantity})" : null;
                    if (q.Start && shortOf != null) return shortOf;
                    if (!q.Start)
                    {
                        string step2 = keeps ? $"Giữ {kept.count * step}% {StatName(kept.code)}, về +{kept.count}, xoá các dòng còn lại" : $"Về +0, xoá {level} lần Khai Linh";
                        string counts = $"{Name(At(item).ItemId)}: {At(item).Quantity}/1";
                        if (keeps) counts += $"\n{Name(SpiritKeepItem)}: {At(keepItem).Quantity}/{need}";
                        string text = $"Tẩy Linh: {name}\n{step2}\n{counts}\nTỉ lệ thành công: 100%";
                        if (shortOf != null) text += "\n" + shortOf;
                        Quoted?.Invoke(new SmithQuote { Job = q.Job, Ready = shortOf == null, Rate = 100, Text = text });
                        return null;
                    }
                    lines.Clear();
                    if (keeps) lines.Add(kept);
                    SpiritApply(p, lines);
                    p.Plus = kept.count;
                    p.Locked |= At(item).Locked || keeps && At(keepItem).Locked;
                    Take(item, 1);
                    if (keeps) Take(keepItem, need);
                    r.Text = keeps
                        ? $"Tẩy Linh thành công! {PlusName(p)} giữ {kept.count * step}% {StatName(kept.code)}"
                        : $"Tẩy Linh thành công! {Name(p.ItemId)} về +0";
                    r.Items.Add(Row(pet, p));
                    break;
                }
                default:
                {
                    if (!q.Start)
                    {
                        string back = level > 0 ? $"Nhận lại: {level} {Name(SpiritPill)}" : "Không nhận lại gì";
                        Quoted?.Invoke(new SmithQuote { Job = q.Job, Ready = true, Rate = 100, Text = $"Phóng sinh: {name}\nThú cưng sẽ mất hẳn\n{back}" });
                        return null;
                    }
                    Take(pet, 1);
                    SpiritBase.Remove(p);
                    SpiritLines.Remove(p);
                    r.Text = $"Đã phóng sinh {name}";
                    if (level > 0)
                    {
                        var made = new ItemStack { ItemId = SpiritPill, Quantity = level, Locked = p.Locked };
                        int at = Give(made);
                        if (at >= 0) r.Items.Add(Row(at, made));
                    }
                    break;
                }
            }
            Finished?.Invoke(r);
            return null;
        }

        static string SpiritPrompt(SmithJob job) => job switch
        {
            SmithJob.SpiritOpen => Games.Core.Smith.SmithSpec.Window.SpiritOpenPrompt,
            SmithJob.SpiritWash => Games.Core.Smith.SmithSpec.Window.SpiritWashPrompt,
            _ => Games.Core.Smith.SmithSpec.Window.SpiritReleasePrompt,
        };

        /// <summary>Tẩy Vũ Phù, Tẩy Diện Phù của luật mặc định server (<c>smith.gear_wash</c>); client thật không biết mã.</summary>
        const int WashWing = SmithSpec.WingWashCharm, WashCostume = SmithSpec.CostumeWashCharm;
        /// <summary>Mã chỉ số của data/items.json và khoảng bốc, như <c>[gear.wing]</c>, <c>[gear.costume]</c> của server.</summary>
        static readonly (int code, int min, int max, string name)[] WingPool =
        {
            (15, 5, 10, "sinh lực"), (14, 5, 10, "sức tấn công"), (10, 5, 10, "hấp thu sát thương"), (11, 1, 5, "đánh xuyên giáp"),
            (12, 1, 5, "cản đòn"), (13, 1, 5, "hồi sinh"),
        };
        static readonly (int code, int min, int max, string name)[] CostumePool =
        {
            (1, 10, 20, "cường lực"), (2, 10, 20, "nội lực"), (3, 10, 20, "thân pháp"), (4, 10, 20, "thể lực"), (5, 10, 20, "sức tấn công"),
            (6, 10, 20, "phòng thủ"), (9, 100, 200, "sinh lực"),
        };

        static string WashStats(ItemStack it, (int code, int min, int max, string name)[] pool)
        {
            var parts = new List<string>();
            foreach (KeyValuePair<int, int> kv in it.Stats)
                parts.Add($"{Array.Find(pool, l => l.code == kv.Key).name} +{kv.Value}{(ReferenceEquals(pool, WingPool) ? "%" : "")}");
            return parts.Count == 0 ? "chưa có" : string.Join(", ", parts);
        }

        /// <summary>
        /// Tẩy cánh, cải trang như server (game-server/crates/core/src/smith/wash.rs): 1 phù bốc lại 3 dòng khác nhau, giữ cấp +; cải trang mỗi
        /// cấp thêm 10% gốc, cánh mỗi cấp thêm 1–3 vào một dòng.
        /// </summary>
        string GearWash(SmithRequest q)
        {
            int gear = -1, charm = -1;
            foreach (int slot in q.Slots)
            {
                ItemStack it = At(slot);
                if (it == null) return SmithSpec.Window.GearWashPrompt;
                if (it.ItemId == WashWing || it.ItemId == WashCostume) charm = slot;
                else if (Kind(it) == SmithSpec.WingType || Kind(it) == SmithSpec.CostumeType) gear = slot;
                else return SmithSpec.NotSuitable;
            }
            if (gear < 0) return SmithSpec.Window.GearWashPrompt;
            ItemStack g = At(gear);
            bool wing = Kind(g) == SmithSpec.WingType;
            (int code, int min, int max, string name)[] pool = wing ? WingPool : CostumePool;
            int want = wing ? WashWing : WashCostume;
            if (charm < 0) return $"Tẩy chỉ số: {PlusName(g)}\nCần 1 {Name(want)}";
            ItemStack c = At(charm);
            if (c.ItemId != want) return $"{PlusName(g)} dùng {Name(want)}";
            if (!q.Start)
            {
                string text = $"Tẩy chỉ số: {PlusName(g)}\nĐang có: {WashStats(g, pool)}\nBốc lại mọi dòng, giữ nguyên +{g.Plus}. Chỉ số mới có thể thấp hơn\n"
                    + $"{Name(want)}: {c.Quantity}/1";
                if (c.Locked && !g.Locked) text += $"\nDùng {Name(want)} khoá thì món khoá giao dịch";
                Quoted?.Invoke(new SmithQuote { Job = q.Job, Ready = true, Rate = 100, Text = text });
                return null;
            }
            var left = new List<(int code, int min, int max, string name)>(pool);
            var lines = new List<KeyValuePair<int, int>>();
            for (int i = 0; i < 3; i++)
            {
                int at = _rng.Next(left.Count);
                (int code, int min, int max, _) = left[at];
                left.RemoveAt(at);
                int base0 = _rng.Next(min, max + 1);
                lines.Add(new KeyValuePair<int, int>(code, wing ? base0 : base0 + (base0 * g.Plus + 5) / 10));
            }
            for (int i = 0; wing && i < g.Plus; i++)
            {
                int at = _rng.Next(3);
                lines[at] = new KeyValuePair<int, int>(lines[at].Key, lines[at].Value + _rng.Next(1, 4));
            }
            g.Stats = lines;
            g.Locked |= c.Locked;
            Take(charm, 1);
            var r = new SmithResult { Job = q.Job, Success = true, Text = $"Tẩy thành công! {PlusName(g)}: {WashStats(g, pool)}" };
            r.Items.Add(Row(gear, g));
            if (At(charm) is ItemStack rest) r.Items.Add(Row(charm, rest));
            Finished?.Invoke(r);
            return null;
        }

        /// <summary>Lời server khi thiếu Xu trả phí.</summary>
        const string NotEnoughXu = "Không đủ Xu để thực hiện";

        void Pay(long fee) => _s.Money.Xu -= fee;

        void Take(int slot, int qty)
        {
            ItemStack it = At(slot);
            if (it == null) return;
            it.Quantity -= qty;
            if (it.Quantity <= 0 && !SmithWorn.IsWorn(slot)) _s.Items.Bag[slot] = null;
        }

        int Give(ItemStack it)
        {
            for (int i = 0; i < _s.Items.Bag.Count; i++)
                if (_s.Items.Bag[i] is ItemStack b && b.ItemId == it.ItemId && b.Locked == it.Locked)
                {
                    b.Quantity += it.Quantity;
                    return i;
                }
            return GiveNew(it);
        }

        /// <summary>Món không chồng (nhẫn Luyện Ngục như trên server): ô trống thấp nhất.</summary>
        int GiveNew(ItemStack it)
        {
            for (int i = 0; i < _s.Items.BagOpen; i++)
            {
                if (i < _s.Items.Bag.Count && _s.Items.Bag[i] != null) continue;
                while (_s.Items.Bag.Count <= i) _s.Items.Bag.Add(null);
                _s.Items.Bag[i] = it;
                return i;
            }
            return -1;
        }

        static ItemRow Row(int slot, ItemStack it) => new ItemRow
        {
            Slot = slot, ItemId = (uint)it.ItemId, Name = Name(it.ItemId), Quantity = it.Quantity, Locked = it.Locked, Plus = it.Plus, Element = it.Element,
            Quality = (Quality)Math.Max(0, (int)it.Quality), Stats = new List<KeyValuePair<int, int>>(it.Stats),
            Holes = it.Holes, Stars = it.Stars, Gems = new List<GemSocket>(it.Gems),
        };

        static class SmithSpecText
        {
            public const string NeedItem = "Cần chọn trang bị và đá (có thể thêm bùa bảo vệ)";
        }
    }
}
