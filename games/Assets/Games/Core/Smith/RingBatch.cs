using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;

namespace Games.Core.Smith
{
    /// <summary>Hàng "Dùng nhẫn:" của Ghép nhanh; giá trị theo thứ tự mảng <c>com.g.s.sqa.n</c> của game gốc 1.2.1 (0 K.khóa, 1 Khóa, 2 Cả hai).</summary>
    public enum RingLockMode
    {
        Unlocked = 0,
        Locked = 1,
        Both = 2,
    }

    /// <summary>Vì sao một đợt Ghép nhanh dừng.</summary>
    public enum RingStopReason
    {
        /// <summary>Còn đang chạy.</summary>
        None,
        /// <summary>Đã đủ số nhẫn tầng Lên muốn có.</summary>
        Target,
        /// <summary>Hết cặp nhẫn ghép được (theo Giữ lại, Dùng nhẫn).</summary>
        NoPair,
        /// <summary>Người chơi bấm Dừng hay đóng cửa sổ.</summary>
        Stopped,
        /// <summary>Server từ chối (Notice) hay mất kết nối.</summary>
        Refused,
    }

    /// <summary>
    /// Số nhẫn Luyện Ngục còn nguyên độ bền mỗi tầng trong túi, tách khoá / không khoá (như <c>K[t]</c>, <c>L[t]</c> của <c>com.g.s.sqa</c>).
    /// Chỉ số = tầng 1..<see cref="RingBatch.TopTier"/>.
    /// </summary>
    public sealed class RingStock
    {
        public readonly int[] Unlocked = new int[RingBatch.TopTier + 1];
        public readonly int[] Locked = new int[RingBatch.TopTier + 1];

        /// <summary>Nhẫn dùng được ở tầng <paramref name="tier"/> theo chế độ (<c>sqa.a(t)</c> 0x36b4c00).</summary>
        public int Usable(int tier, RingLockMode mode)
        {
            if (tier < 1 || tier > RingBatch.TopTier) return 0;
            return mode switch
            {
                RingLockMode.Unlocked => Unlocked[tier],
                RingLockMode.Locked => Locked[tier],
                _ => Unlocked[tier] + Locked[tier],
            };
        }

        /// <summary>Cả nhẫn khoá lẫn không khoá (<c>sqa.b(t)</c>).</summary>
        public int Total(int tier) => Usable(tier, RingLockMode.Both);

        public bool SameAs(RingStock other)
        {
            for (int t = 1; t <= RingBatch.TopTier; t++)
                if (Unlocked[t] != other.Unlocked[t] || Locked[t] != other.Locked[t]) return false;
            return true;
        }
    }

    /// <summary>Lựa chọn của cửa sổ Ghép nhanh: Từ, Lên, Số nhẫn muốn có (0 = tới khi hết), Giữ lại, Dùng nhẫn.</summary>
    public sealed class RingQuickPlan
    {
        public int From = 1, To = 2, Want = 1, Keep;
        public RingLockMode Mode = RingLockMode.Both;

        public RingQuickPlan Clone() => (RingQuickPlan)MemberwiseClone();
    }

    /// <summary>Một lần ghép của <see cref="RingBatch"/>: hai ô túi cùng tầng.</summary>
    public sealed class RingStep
    {
        public int SlotA, SlotB, Tier;
    }

    /// <summary>
    /// "Ghép nhanh" của Ghép Nhẫn Luyện Ngục (project đặt, chỉ ở client; game-server/docs/rules/smith.md#ghép-nhanh-nhẫn-luyện-ngục-client):
    /// cửa sổ như Ghép nhanh của game gốc 1.2.1 (<c>com.g.s.sqa</c>, captures/apk-1.2.1-vc11/notes/rings-chests-storage.md §1), nhưng thay
    /// gói 1293 bằng gói Ghép Nhẫn 2 ô thường gửi lần lượt: mỗi lần server kiểm lại từ đầu như bấm tay. Mỗi lần ghép một cặp ở tầng cao
    /// nhất trong [Từ, Lên) còn đủ 2 nhẫn, để nhẫn leo dần lên tầng Lên; chờ gói túi sau kết quả rồi đợi
    /// <see cref="SmithSpec.RingQuick.StepDelaySeconds"/> mới gửi lần sau.
    /// </summary>
    public sealed class RingBatch
    {
        /// <summary>Số tầng nhẫn (<see cref="SmithSpec.RingTiers"/>: 6 tầng của bản làm lại, game gốc 4).</summary>
        public static int TopTier => SmithSpec.RingTiers.Count;

        readonly RingQuickPlan _plan;
        /// <summary>Số nhẫn lúc gửi lần đang chờ; túi khác số này là gói túi sau kết quả đã tới.</summary>
        RingStock? _sent;
        bool _waitingBag;
        float _wait;
        /// <summary>Giây đã chờ server (kết quả hay gói túi) của lần đang gửi.</summary>
        float _waited;

        /// <param name="start">Nhẫn lúc bắt đầu: chế độ Dùng nhẫn chốt theo túi lúc này (<see cref="EffectiveMode"/>), không đổi giữa đợt khi
        /// tầng Từ hết một loại nhẫn.</param>
        /// <param name="mode">Chế độ đã chốt từ trước (lúc hiện hộp xác nhận, theo túi lúc đó); null: theo <paramref name="start"/>.</param>
        public RingBatch(RingQuickPlan plan, RingStock start, RingLockMode? mode = null)
        {
            _plan = plan.Clone();
            _plan.Mode = mode ?? EffectiveMode(start, plan);
            Received = new int[TopTier + 1];
            Lost = new int[TopTier + 1];
        }

        public RingQuickPlan Plan => _plan;

        /// <summary>Số lần đã có kết quả.</summary>
        public int Steps { get; private set; }
        public int Successes { get; private set; }
        public int Failures => Steps - Successes;

        /// <summary>Nhẫn ra mỗi tầng (lần thành công ở tầng t cho một nhẫn tầng t + 1), như <c>k[]</c> của gói 1293.</summary>
        public int[] Received { get; }

        /// <summary>Nhẫn mất mỗi tầng do thất bại, như <c>m[]</c> của gói 1293.</summary>
        public int[] Lost { get; }

        /// <summary>Nhẫn tầng Lên đã ra trong đợt.</summary>
        public int Made => Received[_plan.To];

        public bool Stopped => Reason != RingStopReason.None;
        public RingStopReason Reason { get; private set; }

        /// <summary>Lần đã gửi, đang chờ server.</summary>
        public RingStep? Pending { get; private set; }

        /// <summary>Đã có kết quả của lần vừa gửi, chờ gói túi mới.</summary>
        public bool WaitingBag => _waitingBag;

        /// <summary>Đủ số nhẫn muốn có (Số nhẫn muốn có = 0 thì không bao giờ đủ, ghép tới khi hết).</summary>
        public bool TargetReached => _plan.Want > 0 && Made >= _plan.Want;

        public static int TierOf(int itemId) => SmithSpec.RingTiers.IndexOf(itemId) + 1;

        public static int ItemOf(int tier) => tier >= 1 && tier <= TopTier ? SmithSpec.RingTiers[tier - 1] : 0;

        /// <summary>
        /// Còn nguyên độ bền như server đòi (<c>durability &lt; max</c> là mòn). Món chưa có độ bền (gói Durability chưa tới, nguồn giả) coi
        /// là nguyên: server vẫn kiểm lại.
        /// </summary>
        public static bool FullDurability(ItemStack it, ItemDef? def)
        {
            int max = it.MaxDurabilityOf(def);
            return it.Durability < 0 || max <= 0 || it.Durability >= max;
        }

        /// <summary>Ô túi là nhẫn Luyện Ngục còn nguyên độ bền: tầng 1..6, 0 khi không.</summary>
        static int UsableTier(ItemStack? it, Func<int, ItemDef?> def)
        {
            if (it == null || it.Quantity <= 0) return 0;
            int tier = TierOf(it.ItemId);
            return tier > 0 && FullDurability(it, def(it.ItemId)) ? tier : 0;
        }

        /// <summary>
        /// Đợt ghép có thể dùng một nhẫn đã khảm đá hay nâng sao (tầng <see cref="RingQuickPlan.From"/> tới dưới <see cref="RingQuickPlan.To"/>):
        /// đá, sao mất theo nhẫn, hộp hỏi thêm lời cảnh báo (docs/remake/bao-thach-plan.md B7).
        /// </summary>
        /// <param name="mode">Chế độ đợt sẽ chạy; null: <see cref="EffectiveMode"/> theo túi này (như constructor).</param>
        public static bool MayEatGems(IReadOnlyList<ItemStack?> bag, int open, Func<int, ItemDef?> def, RingQuickPlan plan,
            RingLockMode? mode = null)
        {
            // Chế độ dùng nhẫn như đợt sẽ chạy, không phải lựa chọn đang lưu.
            RingLockMode use = mode ?? EffectiveMode(Count(bag, open, def), plan);
            for (int i = 0; i < Math.Min(open, bag.Count); i++)
            {
                int tier = UsableTier(bag[i], def);
                if (tier < plan.From || tier >= plan.To || !GemSpec.HasGemsOrStars(bag[i])) continue;
                // Như NextStep: chế độ chỉ không khoá bỏ nhẫn khoá, chỉ khoá bỏ nhẫn không khoá.
                bool locked = bag[i]!.Locked;
                if (locked ? use != RingLockMode.Unlocked : use != RingLockMode.Locked) return true;
            }
            return false;
        }

        /// <summary>Đếm nhẫn trong <paramref name="open"/> ô đầu của túi. Nhẫn không chồng: mỗi ô là một nhẫn.</summary>
        public static RingStock Count(IReadOnlyList<ItemStack?> bag, int open, Func<int, ItemDef?> def)
        {
            var s = new RingStock();
            for (int i = 0; i < Math.Min(open, bag.Count); i++)
            {
                int tier = UsableTier(bag[i], def);
                if (tier == 0) continue;
                if (bag[i]!.Locked) s.Locked[tier]++;
                else s.Unlocked[tier]++;
            }
            return s;
        }

        /// <summary>Hàng "Dùng nhẫn:" chỉ hiện khi tầng Từ có cả nhẫn khoá lẫn không khoá (<c>sqa.g()</c> 0x36ba358).</summary>
        public static bool ShowsLockRow(RingStock stock, int from) =>
            from >= 1 && from <= TopTier && stock.Unlocked[from] > 0 && stock.Locked[from] > 0;

        /// <summary>Chế độ dùng thật: hàng "Dùng nhẫn:" ẩn thì Cả hai (project đặt: lựa chọn cũ của tầng khác không còn thấy được).</summary>
        public static RingLockMode EffectiveMode(RingStock stock, RingQuickPlan plan) =>
            ShowsLockRow(stock, plan.From) ? plan.Mode : RingLockMode.Both;

        /// <summary>Nút Ghép bật: <c>a(N) − Q ≥ 2</c> và <c>O &gt; N</c> (<c>sqa.h()</c> 0x36bc6bc).</summary>
        public static bool CanStart(RingStock stock, RingQuickPlan plan) =>
            plan.To > plan.From && plan.From >= 1 && plan.To <= TopTier
            && stock.Usable(plan.From, EffectiveMode(stock, plan)) - plan.Keep >= 2;

        /// <summary>Có tầng nào (dưới tầng cao nhất) đủ 2 nhẫn còn nguyên độ bền.</summary>
        public static bool AnyPair(RingStock stock)
        {
            for (int t = 1; t < TopTier; t++)
                if (stock.Total(t) >= 2) return true;
            return false;
        }

        /// <summary>Tầng Từ mặc định khi mở cửa sổ: tầng thấp nhất đủ 2 nhẫn, không có thì tầng 1 (project đặt).</summary>
        public static int DefaultFrom(RingStock stock)
        {
            for (int t = 1; t < TopTier; t++)
                if (stock.Total(t) >= 2) return t;
            return 1;
        }

        /// <summary>Một nhẫn tầng k + 1 tốn trung bình c = (1 + p) / p nhẫn tầng k (p = tỉ lệ / 100).</summary>
        public static double CostPerRing(int ratePercent)
        {
            double p = Math.Max(1, Math.Min(100, ratePercent)) / 100.0;
            return (1 + p) / p;
        }

        /// <summary>
        /// Ước tính số nhẫn tầng Từ cần cho <paramref name="want"/> nhẫn tầng Lên (<c>com.mh.ae.sqc.a(J, N, O, P, int[])</c> 0x22f0d8c): tính
        /// từ trên xuống, trừ nhẫn đang có ở các tầng giữa (không trừ tầng Từ, tầng Lên). <paramref name="want"/> = 0: số nhẫn cho một nhẫn,
        /// không trừ nhẫn đang có (<c>round(c^(O−N))</c>).
        /// </summary>
        public static long Estimate(int ratePercent, int from, int to, int want, Func<int, int> held)
        {
            double c = CostPerRing(ratePercent);
            if (want <= 0) return (long)Math.Round(Math.Pow(c, to - from), MidpointRounding.AwayFromZero);
            double x = want;
            for (int t = to - 1; t >= from; t--)
            {
                x *= c;
                if (t > from) x = Math.Max(0, x - held(t));
            }
            return (long)Math.Round(x, MidpointRounding.AwayFromZero);
        }

        /// <summary>Ước tính theo túi: nhẫn đang có ở tầng giữa đếm theo chế độ Dùng nhẫn.</summary>
        public static long Estimate(int ratePercent, RingStock stock, RingQuickPlan plan)
        {
            RingLockMode mode = EffectiveMode(stock, plan);
            return Estimate(ratePercent, plan.From, plan.To, plan.Want, t => stock.Usable(t, mode));
        }

        /// <summary>
        /// Cặp kế tiếp trên túi: tầng cao nhất t trong [Từ, Lên) có 2 nhẫn dùng được (tầng Từ phải còn lại ít nhất Giữ lại chiếc). Trong một
        /// tầng ghép khoá + khoá trước (như game gốc: nhẫn khoá ghép trước), rồi không khoá + không khoá, cuối cùng mới một khoá một không, để
        /// nhẫn không khoá không bị ra nhẫn khoá khi tránh được. Dùng đúng <see cref="RingQuickPlan.Mode"/> (đã chốt theo
        /// <see cref="EffectiveMode"/>). Null khi hết cặp.
        /// </summary>
        public static RingStep? NextStep(IReadOnlyList<ItemStack?> bag, int open, Func<int, ItemDef?> def, RingQuickPlan plan)
        {
            RingStock stock = Count(bag, open, def);
            RingLockMode mode = plan.Mode;
            int top = Math.Min(plan.To, TopTier);
            var locked = new List<int>();
            var unlocked = new List<int>();
            for (int t = top - 1; t >= Math.Max(1, plan.From); t--)
            {
                int keep = t == plan.From ? plan.Keep : 0;
                if (stock.Usable(t, mode) - keep < 2) continue;
                locked.Clear();
                unlocked.Clear();
                for (int i = 0; i < Math.Min(open, bag.Count); i++)
                {
                    if (UsableTier(bag[i], def) != t) continue;
                    if (bag[i]!.Locked) { if (mode != RingLockMode.Unlocked) locked.Add(i); }
                    else if (mode != RingLockMode.Locked) unlocked.Add(i);
                }
                if (locked.Count >= 2) return new RingStep { SlotA = locked[0], SlotB = locked[1], Tier = t };
                if (unlocked.Count >= 2) return new RingStep { SlotA = unlocked[0], SlotB = unlocked[1], Tier = t };
                if (locked.Count >= 1 && unlocked.Count >= 1) return new RingStep { SlotA = unlocked[0], SlotB = locked[0], Tier = t };
            }
            return null;
        }

        /// <summary>
        /// Gói Ghép Nhẫn của lần kế tiếp (nhớ số nhẫn lúc gửi để biết khi nào túi đã cập nhật); null khi đã dừng, đã đủ số muốn có hay hết
        /// cặp (<see cref="Reason"/> ghi vì sao).
        /// </summary>
        public SmithRequest? NextRequest(IReadOnlyList<ItemStack?> bag, int open, Func<int, ItemDef?> def)
        {
            if (Stopped) return null;
            _waitingBag = false;
            if (TargetReached)
            {
                Reason = RingStopReason.Target;
                return null;
            }
            RingStep? step = NextStep(bag, open, def, _plan);
            Pending = step;
            _waited = 0;
            if (step == null)
            {
                Reason = RingStopReason.NoPair;
                return null;
            }
            _sent = Count(bag, open, def);
            var q = new SmithRequest { Job = SmithJob.RingMerge, Start = true };
            q.Slots.Add(step.SlotA);
            q.Slots.Add(step.SlotB);
            return q;
        }

        /// <summary>Server trả kết quả của lần đang chờ: đếm, rồi chờ gói túi mới (server gửi sau kết quả; nguồn giả Offline sửa túi trước).</summary>
        public void Finished(bool success)
        {
            RingStep? step = Pending;
            Pending = null;
            if (step == null) return;
            _waitingBag = true;
            Steps++;
            if (success)
            {
                Successes++;
                if (step.Tier + 1 <= TopTier) Received[step.Tier + 1]++;
            }
            else Lost[step.Tier]++;
        }

        /// <summary>
        /// Đang chờ túi và số nhẫn đã khác lúc gửi (gói túi sau kết quả đã tới): bắt đầu đếm <see cref="SmithSpec.RingQuick.StepDelaySeconds"/>
        /// trước lần sau.
        /// </summary>
        public bool BagCaughtUp(IReadOnlyList<ItemStack?> bag, int open, Func<int, ItemDef?> def)
        {
            if (!_waitingBag || _sent == null) return false;
            if (Count(bag, open, def).SameAs(_sent)) return false;
            _waitingBag = false;
            _waited = 0;
            _wait = SmithSpec.RingQuick.StepDelaySeconds;
            return true;
        }

        /// <summary>Mỗi khung (giây): đếm thời gian chờ giữa hai lần, và thời gian chờ server của lần đang gửi.</summary>
        public void Advance(float dt)
        {
            dt = Math.Max(0, dt);
            if (_wait > 0) _wait = Math.Max(0, _wait - dt);
            if (!Idle) _waited += dt;
        }

        /// <summary>
        /// Chờ server (kết quả hay gói túi) quá <see cref="SmithSpec.RingQuick.ReplyTimeoutSeconds"/>: mất kết nối hay server không trả lời,
        /// cửa sổ dừng đợt (<see cref="Abort"/>) thay vì đứng ở "Đang ghép lần N" mãi.
        /// </summary>
        public bool TimedOut => !Idle && _waited >= SmithSpec.RingQuick.ReplyTimeoutSeconds;

        /// <summary>Tới lúc gửi lần sau: không chờ server, không chờ túi, hết thời gian chờ.</summary>
        public bool Due => !Stopped && Pending == null && !_waitingBag && _wait <= 0;

        /// <summary>Nút Dừng, đóng cửa sổ: không gửi thêm; lần đang chờ vẫn nhận kết quả rồi mới xong (<see cref="Idle"/>).</summary>
        public void Stop()
        {
            if (!Stopped) Reason = RingStopReason.Stopped;
        }

        /// <summary>Server từ chối lần đang chờ (Notice) hay mất kết nối.</summary>
        public void Abort(RingStopReason reason = RingStopReason.Refused)
        {
            Reason = reason;
            Pending = null;
            _waitingBag = false;
        }

        /// <summary>Không có lần nào đang chờ kết quả hay chờ gói túi (đang đếm thời gian chờ vẫn là rảnh).</summary>
        public bool Idle => Pending == null && !_waitingBag;
    }
}
