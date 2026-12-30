using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Items;

namespace Games.Core.Smith
{
    /// <summary>Hiệu ứng ở ô món của các cửa sổ Pháp sư, Bảo thạch, Chế tạo (game-server/docs/rules/smith.md#hiệu-ứng-nâng-cấp-app).</summary>
    public enum SmithFxKind
    {
        None,
        /// <summary>Từ lúc bấm Bắt đầu tới lúc hiện kết quả: búa đập hai nhát.</summary>
        Strike,
        Success,
        /// <summary>Thành công và lên mốc đổi kiểu viền (<see cref="SlotFx.ChangesLook"/>).</summary>
        TierUp,
        Fail,
        /// <summary>Việc luôn thành công (<see cref="SmithFxTimeline.Strikes"/> sai): loé sáng ngắn ở ô kết quả, không có búa và băng giữa màn.</summary>
        Done,
    }

    public enum SmithFxSound
    {
        Strike,
        Success,
        TierUp,
        Fail,
    }

    /// <summary>Một lần hiệu ứng: loại, cấp trước và sau (−1 khi không biết).</summary>
    public readonly struct SmithFxShot
    {
        public readonly SmithFxKind Kind;
        public readonly int From, To;

        public SmithFxShot(SmithFxKind kind, int from = -1, int to = -1)
        {
            Kind = kind;
            From = from;
            To = to;
        }

        /// <summary>Thất bại làm món tụt cấp.</summary>
        public bool Dropped => Kind == SmithFxKind.Fail && From >= 0 && To >= 0 && To < From;
    }

    /// <summary>Dòng thời gian của hiệu ứng nâng cấp: dài bao lâu, tiếng nào phát lúc nào. Chỉ có số, không vẽ.</summary>
    public static class SmithFxTimeline
    {
        public static float Length(SmithFxKind kind) => kind switch
        {
            SmithFxKind.Strike => SmithFxSpec.StrikeSeconds,
            SmithFxKind.Success => SmithFxSpec.SuccessSeconds,
            SmithFxKind.TierUp => SmithFxSpec.TierUpSeconds,
            SmithFxKind.Fail => SmithFxSpec.FailSeconds,
            SmithFxKind.Done => SmithFxSpec.DoneSeconds,
            _ => 0,
        };

        static readonly IReadOnlyList<(float at, SmithFxSound sound)> StrikeSounds =
            new[] { (SmithFxSpec.Hits[0], SmithFxSound.Strike), (SmithFxSpec.Hits[1], SmithFxSound.Strike) };
        static readonly IReadOnlyList<(float at, SmithFxSound sound)> SuccessSounds = new[] { (0f, SmithFxSound.Success) };
        static readonly IReadOnlyList<(float at, SmithFxSound sound)> TierUpSounds = new[] { (0f, SmithFxSound.Success), (SmithFxSpec.TierUpSoundAt, SmithFxSound.TierUp) };
        static readonly IReadOnlyList<(float at, SmithFxSound sound)> FailSounds = new[] { (0f, SmithFxSound.Fail) };
        static readonly IReadOnlyList<(float at, SmithFxSound sound)> NoSounds = new (float, SmithFxSound)[0];

        /// <summary>Tiếng của một loại, theo thứ tự thời điểm (giây tính từ lúc bắt đầu hiệu ứng).</summary>
        public static IReadOnlyList<(float at, SmithFxSound sound)> Sounds(SmithFxKind kind) => kind switch
        {
            SmithFxKind.Strike => StrikeSounds,
            SmithFxKind.Success or SmithFxKind.Done => SuccessSounds,
            SmithFxKind.TierUp => TierUpSounds,
            SmithFxKind.Fail => FailSounds,
            _ => NoSounds,
        };

        /// <summary>Hiệu ứng của kết quả: cấp trước và sau của món ở ô trái (−1 khi không còn món).</summary>
        public static SmithFxShot Outcome(bool success, int from, int to)
        {
            if (!success) return new SmithFxShot(SmithFxKind.Fail, from, to);
            bool up = from >= 0 && to > from;
            return new SmithFxShot(up && SlotFx.ChangesLook(from, to) ? SmithFxKind.TierUp : SmithFxKind.Success, from, to);
        }

        /// <summary>
        /// Việc server bốc tỉ lệ (Nâng cấp, Ghép Nhẫn, Ghép bùa, Dung hợp bảo thạch): búa đập hai nhát lúc chờ, thành công có băng giữa màn.
        /// Việc khác luôn thành công: chỉ loé sáng (<see cref="SmithFxKind.Done"/>). Riêng Luyện đá không có hiệu ứng (<see cref="Result"/>).
        /// </summary>
        public static bool Strikes(SmithJob job) =>
            job is SmithJob.Upgrade or SmithJob.RingMerge or SmithJob.CharmMerge or SmithJob.GemFuse;

        /// <summary>Hiệu ứng kết quả của việc <paramref name="job"/> ngoài Nâng cấp (Nâng cấp: <see cref="Outcome"/>, theo cấp trước và sau). Luyện đá: không có, việc đơn giản, làm liên tục.</summary>
        public static SmithFxShot Result(SmithJob job, bool success) =>
            new SmithFxShot(job == SmithJob.Fuse ? SmithFxKind.None : !success ? SmithFxKind.Fail : Strikes(job) ? SmithFxKind.Success : SmithFxKind.Done);

        /// <summary>
        /// Hạng của băng giữa màn khi ghép ra món <paramref name="it"/>: bậc của món trên bậc cao nhất của loại đó (Nhẫn Luyện Ngục
        /// tầng 1–6, Bùa bảo vệ, Chuyển hoá, bảo thạch theo cấp), trải đều hạng 1–7.
        /// </summary>
        public static int ItemGrade(ItemStack it)
        {
            int id = it.ItemId;
            if (SmithBench.IsHellRing(id)) return StepGrade(SmithSpec.RingTiers.IndexOf(id) + 1, SmithSpec.RingTiers.Count);
            if (SmithBench.IsCharm(id)) return ChainGrade(id, SmithSpec.CharmFirst, SmithSpec.CharmLast);
            if (SmithBench.IsTransmuter(id)) return ChainGrade(id, SmithSpec.TransmuterFirst, SmithSpec.TransmuterLast);
            return GemSpec.IsGem(id) ? StepGrade(it.Plus, GemSpec.Rules.MaxLevel) : 1;
        }

        /// <summary>Bậc của chuỗi mã liền nhau <paramref name="first"/>…<paramref name="last"/> cộng một món cao nhất có mã riêng.</summary>
        static int ChainGrade(int id, int first, int last)
        {
            int n = last - first + 2;
            return StepGrade(id >= first && id <= last ? id - first + 1 : n, n);
        }

        static int StepGrade(int step, int max) =>
            max <= 1 ? 1 : System.Math.Clamp(1 + (step - 1) * (SmithFxSpec.Grades - 1) / (max - 1), 1, SmithFxSpec.Grades);

        /// <summary>
        /// Hạng của băng chữ giữa màn theo cấp mới: 1–5 theo bậc viền của ô (<see cref="SlotFx.Tier"/>: +1–4, +5–8, +9–12, +13–14, +15–16),
        /// 6 viền lửa +17–18, 7 viền lửa vàng +19–20. Hạng càng cao chữ càng to, càng nhiều tia sáng.
        /// </summary>
        public static int Grade(int plus)
        {
            if (plus >= SlotFxSpec.BlazeGoldFrom) return SmithFxSpec.Grades;
            if (plus >= SlotFxSpec.BlazeFrom) return SmithFxSpec.Grades - 1;
            return System.Math.Max(1, SlotFx.Tier(plus));
        }

        /// <summary>Độ nảy 0…1 của một nhát búa: lên nhanh rồi về trong <see cref="SmithFxSpec.HitSeconds"/>.</summary>
        public static float HitBump(float age)
        {
            float bump = 0;
            foreach (float hit in SmithFxSpec.Hits)
            {
                float t = (age - hit) / SmithFxSpec.HitSeconds;
                if (t >= 0 && t < 1) bump = System.Math.Max(bump, (float)System.Math.Sin(System.Math.PI * System.Math.Sqrt(t)));
            }
            return bump;
        }

        /// <summary>Lệch ngang của ô khi thất bại (đơn vị stage): rung tắt dần trong <see cref="SmithFxSpec.ShakeSeconds"/>.</summary>
        public static float FailShake(float age)
        {
            if (age < 0 || age >= SmithFxSpec.ShakeSeconds) return 0;
            float fade = 1 - age / SmithFxSpec.ShakeSeconds;
            return SmithFxSpec.ShakeAmplitude * fade * fade * (float)System.Math.Sin(2 * System.Math.PI * SmithFxSpec.ShakeHz * age);
        }

        /// <summary>Số ngẫu nhiên cố định 0…1 theo chỉ số (mảnh lửa, sao): cùng ảnh mỗi lần vẽ lại cửa sổ.</summary>
        public static float Noise(int i, int salt)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + salt * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }

    /// <summary>Số đo hiệu ứng nâng cấp (project đặt; game gốc chỉ có quầng lên cấp <c>sqbl</c>, xem SmithFlashFx).</summary>
    public static class SmithFxSpec
    {
        /// <summary>
        /// Nhát búa trúng đe của hộp chờ "Đang nâng cấp" (<c>com.g.t.sqz</c>, docs/app/hud-windows.md#hình-búa-đập-đe-sqz): khung 3 ở nhịp 6 và 10,
        /// mỗi nhịp 0,04 s. Kết quả giữ tới <see cref="StrikeSeconds"/> để thấy đủ hai nhát.
        /// </summary>
        public static readonly IReadOnlyList<float> Hits = new[] { 0.24f, 0.40f };
        public const float StrikeSeconds = 0.56f, HitSeconds = 0.12f;
        public const float SuccessSeconds = 1.0f, TierUpSeconds = 1.4f, TierUpSoundAt = 0.12f;
        /// <summary>Loé sáng của việc luôn thành công: ngắn, để làm liên tiếp (Tẩy, Khai Linh) không phải chờ.</summary>
        public const float DoneSeconds = 0.7f;
        public const float FailSeconds = 0.9f, ShakeSeconds = 0.42f, ShakeAmplitude = 5f, ShakeHz = 13f;
        /// <summary>Số hạng của băng chữ giữa màn (<see cref="SmithFxTimeline.Grade"/>).</summary>
        public const int Grades = 7;
    }
}
