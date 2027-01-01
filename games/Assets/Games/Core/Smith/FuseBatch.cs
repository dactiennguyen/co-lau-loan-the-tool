using System;
using System.Collections.Generic;
using Games.Core.Items;

namespace Games.Core.Smith
{
    /// <summary>Một lần Luyện đá của <see cref="FuseBatch"/>: các viên lấy từ túi, Đá cấp ra, phí.</summary>
    public sealed class FuseStep
    {
        public List<(int slot, int qty)> Stones = new List<(int, int)>();
        /// <summary>Số viên mỗi cấp dùng ở lần này (chỉ số = cấp đá 1..12).</summary>
        public int[] Taken = new int[FuseBatch.MaxLevel + 1];
        public int Level;
        public long Fee;
    }

    /// <summary>Kết quả tính trước cả đợt ghép trên số đá hiện có.</summary>
    public sealed class FusePlan
    {
        public int Steps;
        public long Fee;
        /// <summary>Số đá mỗi cấp sau đợt ghép (chỉ số = cấp).</summary>
        public int[] After = new int[FuseBatch.MaxLevel + 1];
        /// <summary>Cấp cao nhất có đá mới ra; 0 khi không ghép được lần nào.</summary>
        public int Highest;
    }

    /// <summary>
    /// "Ghép nhiều" của Luyện đá (project đặt, chỉ ở client; game-server/docs/rules/smith.md#ghép-nhiều-client): lặp lại Luyện đá với
    /// những phần ghép chắc chắn thành công (tổng giá trị đúng bằng 4^(T−1), tỉ lệ 100%), tới khi không còn phần nào lên được cấp đã
    /// chọn. Mỗi lần là một gói Luyện đá thường, server tính lại từ đầu như bấm tay. Một đợt chỉ dùng đá cùng loại khoá (toàn đá
    /// không khoá, ra đá không khoá; hay toàn đá khoá), để đá không khoá không bị ghép thành đá khoá.
    /// </summary>
    public sealed class FuseBatch
    {
        public const int MinLevel = 2, MaxLevel = ItemSpec.StoneLast - ItemSpec.StoneFirst + 1;

        /// <summary>Số viên tối đa một lần Luyện đá (ô lưới của <c>sqad</c>, server <c>fuse_max</c> mặc định).</summary>
        public const int MaxStones = SmithSpec.FuseSlots;

        readonly int[] _start;
        /// <summary>Số đá lúc gửi lần đang chờ; túi khác số này là gói túi sau kết quả đã tới.</summary>
        int[]? _sent;
        bool _waitingBag;
        /// <summary>Giây đã chờ server (kết quả hay gói túi) của lần đang gửi.</summary>
        float _waited;
        /// <summary>Giây còn phải đợi trước khi được gửi lần kế (<see cref="SmithSpec.Batch.StepSeconds"/> tính từ lần gửi trước).</summary>
        float _rest;

        public FuseBatch(bool unlocked, int target, int[] startCounts)
        {
            Unlocked = unlocked;
            Target = Math.Max(MinLevel, Math.Min(MaxLevel, target));
            _start = (int[])startCounts.Clone();
        }

        public bool Unlocked { get; }
        public int Target { get; }
        public int Done { get; private set; }
        public long Fee { get; private set; }
        public bool Stopped { get; private set; }

        /// <summary>Lần đã gửi, đang chờ server.</summary>
        public FuseStep? Pending { get; private set; }

        /// <summary>Đã có kết quả của lần vừa gửi, chờ gói túi mới trước khi tính lần sau.</summary>
        public bool WaitingBag => _waitingBag;

        public static int StoneLevel(int itemId) => ItemKinds.IsStone(itemId) ? itemId - ItemSpec.StoneFirst + 1 : 0;

        public static long StoneValue(int level) => 1L << (2 * (Math.Max(1, level) - 1));

        /// <summary>Phí Luyện đá ra Đá cấp <paramref name="level"/>: ⌈0,4 × 4^(T−1)⌉ (server <c>smith::fuse_fee</c>).</summary>
        public static long FeeFor(int level) => (StoneValue(level) * 2 + 4) / 5;

        /// <summary>Đá dùng được trong túi: ô mở, đúng loại khoá của đợt.</summary>
        static bool Usable(ItemStack? it, bool unlocked) => it != null && it.Quantity > 0 && StoneLevel(it.ItemId) > 0 && it.Locked != unlocked;

        /// <summary>Số đá mỗi cấp (chỉ số = cấp 1..12) trong <paramref name="open"/> ô đầu của túi, đúng loại khoá.</summary>
        public static int[] Count(IReadOnlyList<ItemStack?> bag, int open, bool unlocked)
        {
            var n = new int[MaxLevel + 1];
            for (int i = 0; i < Math.Min(open, bag.Count); i++)
                if (Usable(bag[i], unlocked)) n[StoneLevel(bag[i]!.ItemId)] += bag[i]!.Quantity;
            return n;
        }

        /// <summary>
        /// Lần ghép kế tiếp trên số đá <paramref name="counts"/>: cấp ra cao nhất T ≤ <paramref name="target"/> mà lấy được các viên
        /// dưới cấp T có tổng đúng 4^(T−1) trong tối đa <see cref="MaxStones"/> viên. Lấy từ cấp cao xuống (ít viên nhất); vì giá trị là
        /// luỹ thừa của 4 nên cách lấy này đủ đúng tổng khi tổng các viên dưới T đủ. Trả số viên mỗi cấp, null khi hết ghép được.
        /// </summary>
        public static int[]? NextTake(int[] counts, int target, out int level)
        {
            for (int t = Math.Min(target, MaxLevel); t >= MinLevel; t--)
            {
                var take = new int[MaxLevel + 1];
                long rest = StoneValue(t);
                int used = 0;
                for (int k = t - 1; k >= 1 && rest > 0; k--)
                {
                    long n = Math.Min(counts[k], rest / StoneValue(k));
                    take[k] = (int)n;
                    rest -= n * StoneValue(k);
                    used += (int)n;
                }
                if (rest == 0 && used <= MaxStones)
                {
                    level = t;
                    return take;
                }
            }
            level = 0;
            return null;
        }

        /// <summary>Tính trước cả đợt trên số đá <paramref name="counts"/> (xem trước trong hộp chọn).</summary>
        public static FusePlan Plan(int[] counts, int target)
        {
            var plan = new FusePlan();
            int[] c = (int[])counts.Clone();
            while (NextTake(c, target, out int level) is int[] take)
            {
                for (int k = 1; k <= MaxLevel; k++) c[k] -= take[k];
                c[level]++;
                plan.Steps++;
                plan.Fee += FeeFor(level);
                plan.Highest = Math.Max(plan.Highest, level);
            }
            plan.After = c;
            return plan;
        }

        /// <summary>Cấp mặc định của hộp chọn: cấp cao nhất ghép tới được, không thì cấp thấp nhất.</summary>
        public static int DefaultTarget(int[] counts) => Math.Max(MinLevel, Plan(counts, MaxLevel).Highest);

        /// <summary>Lần ghép kế tiếp trên túi thật: chọn ô cho từng cấp; null khi hết ghép được.</summary>
        public static FuseStep? Next(IReadOnlyList<ItemStack?> bag, int open, bool unlocked, int target)
        {
            int[]? take = NextTake(Count(bag, open, unlocked), target, out int level);
            if (take == null) return null;
            var step = new FuseStep { Level = level, Fee = FeeFor(level), Taken = take };
            int[] left = (int[])take.Clone();
            for (int i = 0; i < Math.Min(open, bag.Count); i++)
            {
                ItemStack? it = bag[i];
                if (!Usable(it, unlocked)) continue;
                int k = StoneLevel(it!.ItemId);
                int n = Math.Min(left[k], it.Quantity);
                if (n <= 0) continue;
                step.Stones.Add((i, n));
                left[k] -= n;
            }
            return step;
        }

        /// <summary>
        /// Gói Luyện đá của lần kế tiếp (nhớ số đá lúc gửi để biết khi nào túi đã cập nhật); null khi hết ghép được hay đã dừng.
        /// </summary>
        public SmithRequest? NextRequest(IReadOnlyList<ItemStack?> bag, int open)
        {
            if (Stopped) return null;
            FuseStep? step = Next(bag, open, Unlocked, Target);
            Pending = step;
            _waitingBag = false;
            _waited = 0;
            if (step == null) return null;
            _sent = Count(bag, open, Unlocked);
            _rest = SmithSpec.Batch.StepSeconds;
            var q = new SmithRequest { Job = SmithJob.Fuse, Start = true };
            q.Stones.AddRange(step.Stones);
            return q;
        }

        /// <summary>
        /// Server trả kết quả của lần đang chờ: đếm lần, cộng phí, chờ gói túi mới (server gửi sau kết quả; nguồn giả Offline sửa túi
        /// trước). Thất bại (không xảy ra ở tỉ lệ 100%) thì không gửi thêm.
        /// </summary>
        public void Finished(bool success)
        {
            FuseStep? step = Pending;
            Pending = null;
            if (step == null) return;
            _waitingBag = true;
            if (!success)
            {
                Stopped = true;
                return;
            }
            Done++;
            Fee += step.Fee;
        }

        /// <summary>Đang chờ túi và số đá trong túi đã khác lúc gửi (gói túi sau kết quả đã tới): tính được lần sau khi <see cref="Due"/>.</summary>
        public bool BagCaughtUp(IReadOnlyList<ItemStack?> bag, int open)
        {
            if (!_waitingBag || _sent == null) return false;
            int[] now = Count(bag, open, Unlocked);
            for (int k = 1; k <= MaxLevel; k++)
                if (now[k] != _sent[k])
                {
                    _waitingBag = false;
                    _waited = 0;
                    return true;
                }
            return false;
        }

        /// <summary>Không gửi thêm (nút Dừng). Lần đang chờ vẫn nhận kết quả và gói túi rồi mới xong (<see cref="Idle"/>).</summary>
        public void Stop() => Stopped = true;

        /// <summary>Server từ chối lần đang chờ (Notice: thiếu tiền, túi đổi…) hay không còn chờ được (mất kết nối, bấm Dừng lần hai).</summary>
        public void Abort()
        {
            Stopped = true;
            Pending = null;
            _waitingBag = false;
        }

        /// <summary>Không có lần nào đang chờ kết quả hay chờ gói túi.</summary>
        public bool Idle => Pending == null && !_waitingBag;

        /// <summary>Tới lúc tính lần kế: không chờ server, không chờ túi, đã cách lần gửi trước đủ lâu.</summary>
        public bool Due => Idle && _rest <= 0;

        /// <summary>Mỗi khung (giây): đếm thời gian chờ server của lần đang gửi và khoảng cách tới lần gửi kế.</summary>
        public void Advance(float dt)
        {
            dt = Math.Max(0, dt);
            _rest = Math.Max(0, _rest - dt);
            if (!Idle) _waited += dt;
        }

        /// <summary>
        /// Chờ server (kết quả hay gói túi) quá <see cref="SmithSpec.Batch.ReplyTimeoutSeconds"/>: rớt mạng (yêu cầu đang chờ bị bỏ, không
        /// báo) hay server không trả lời. Cửa sổ dừng đợt (<see cref="Abort"/>) thay vì chờ mãi.
        /// </summary>
        public bool TimedOut => !Idle && _waited >= SmithSpec.Batch.ReplyTimeoutSeconds;

        /// <summary>Đá mỗi cấp nhận thêm (dương) / đã dùng (âm) so với lúc bắt đầu.</summary>
        public int[] Net(int[] nowCounts)
        {
            var d = new int[MaxLevel + 1];
            for (int k = 1; k <= MaxLevel; k++) d[k] = nowCounts[k] - _start[k];
            return d;
        }
    }
}
