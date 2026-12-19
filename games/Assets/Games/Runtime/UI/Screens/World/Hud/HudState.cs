using System.Collections.Generic;

namespace Games.UI.Screens
{
    /// <summary>
    /// State HUD đọc để vẽ: một view-model mỗi nghiệp vụ (nhân vật, tiền, khu, túi, thư, chợ…), mỗi nghiệp vụ một property.
    /// Phần chung ở file này; các nghiệp vụ khác ở <c>State/HudState.&lt;NghiệpVụ&gt;.cs</c>.
    /// </summary>
    public sealed partial class HudState
    {
        public HudState()
        {
            Auto = new AutoState(this);
        }

        public CharacterState Character { get; } = new CharacterState();
        public MoneyState Money { get; } = new MoneyState();
        public ZoneState Zone { get; } = new ZoneState();
        public HudFrameState Frame { get; } = new HudFrameState();
        public EffectState Effects { get; } = new EffectState();
    }

    /// <summary>Thanh máu, EXP, thanh vàng, điểm chưa cộng và chỉ số của nhân vật.</summary>
    public sealed class CharacterState
    {
        public long Hp = 100, MaxHp = 100;
        public float ExpPercent;
        /// <summary>Thanh vàng: điểm đang có và mức đầy (CharacterInfo của server; điểm có thể lớn hơn mức đầy khi server chưa đổi
        /// được thưởng). Mức mặc định chỉ để màn chưa có dữ liệu server vẫn vẽ được thanh.</summary>
        public long GoldBar, GoldBarCap = 10000;
        /// <summary>Hiện ô Ẩn Chỉ Số (server có tính năng này, gói StatsHidden); <see cref="StatsHidden"/>: đang ẩn với người khác.</summary>
        public bool StatsToggle, StatsHidden;
        public long Id;
        public int Potential, SkillPoints;
        public int[] Attributes = { 0, 0, 0, 0 };
        public List<KeyValuePair<string, string>> Stats = new List<KeyValuePair<string, string>>();
    }

    public sealed class MoneyState
    {
        public long Xu, XuLock, Luong;
    }

    /// <summary>Khu đang đứng và số người mỗi khu (cửa sổ Khu, mũi tên khu trên HUD).</summary>
    public sealed class ZoneState
    {
        public int Current;
        public int Count = 10, Capacity = 20;
        public int[] Population = new int[0];

        public int[] Status = new int[0];
        public bool Arrow = true;
        public int[] NoZoneMaps;
        /// <summary>Chữ thay "Khu N" trong hộp khu (doanh trại: tên sứ quân; bản đồ cố định khác: "Ải"); null ở bản đồ thường.</summary>
        public string Label;
        /// <summary>Bản đồ không đổi khu được: chạm hộp khu chỉ báo "Không thể đổi khu ở nơi này".</summary>
        public bool Fixed;
    }

    /// <summary>Khung HUD: hàng nút nhanh đầy, cảnh đặc biệt (ẩn nút), ping.</summary>
    public sealed class HudFrameState
    {
        public bool QuickRowFull;
        public bool SpecialScene;
        public int Ping = -1;
    }

    /// <summary>Hiệu ứng có hạn giờ (ngôi sao "x2" dưới khung nhân vật).</summary>
    public sealed class EffectState
    {
        /// <summary>Hiệu ứng có hạn giờ: loại (1 x2 EXP, 2 khoá EXP của Ẩn Binh Phù) và ms còn lại lúc nhận gói.</summary>
        public sealed class TimedEffect
        {
            public int Kind;
            public long MsLeft;
        }

        /// <summary>Danh sách hiệu ứng của gói gần nhất (Online: Effects). Như <c>sqcc.aj</c> của game gốc: giữ ms còn lại lúc
        /// nhận, không trừ dần; giờ còn lại thật là <see cref="Left"/>.</summary>
        public readonly List<TimedEffect> Active = new List<TimedEffect>();

        /// <summary>Tăng mỗi khi có danh sách hiệu ứng mới (gói mới); HUD dựng lại ngôi sao khi số này đổi.</summary>
        public int Version;

        internal object From;
        long _setAtMs;

        /// <summary>ms còn lại thật của <paramref name="e"/> lúc <paramref name="nowMs"/>; không xuống dưới 0.</summary>
        public long Left(TimedEffect e, long nowMs) => System.Math.Max(0, e.MsLeft - (nowMs - _setAtMs));

        /// <summary>Thay danh sách hiệu ứng (một gói mới): HUD dựng lại ngôi sao với giờ mới.</summary>
        public void Set(IEnumerable<TimedEffect> effects)
        {
            Active.Clear();
            if (effects != null) Active.AddRange(effects);
            _setAtMs = GameClock.UtcNowMs;
            Version++;
        }
    }
}
