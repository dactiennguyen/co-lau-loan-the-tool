using System;
using System.Collections.Generic;
using Games.Core.Boss;
using Games.Core.Privilege;
using Games.Core.Text;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bạch Hổ qua server (chế độ Online; game-server/docs/rules/boss.md): mở cửa sổ, bấm Làm mới thì hỏi BossBoard; bảng về thì
    /// đổ vào <see cref="HudState"/> bằng <see cref="HudBachHo.Apply"/>.
    /// </summary>
    public interface IHudBachHo
    {
        /// <summary>
        /// Cửa sổ Bạch Hổ vừa mở (<paramref name="opening"/>) hay bấm Làm mới: hỏi bảng của server. Lúc mở thì đổ ngay bảng đã có
        /// (hay "Đang tải...") vào <see cref="HudState"/> trước khi vẽ, bảng mới về thì về bậc của mình. False khi không gửi được
        /// (mất kết nối): cửa sổ báo lỗi thay vì chờ mãi.
        /// </summary>
        bool Refresh(bool opening);
    }

    /// <summary>Đổ bảng của server (<see cref="BossBoard"/>) vào <see cref="BachHoState"/>, chữ như hộp "Kết quả Bạch Hổ" game gốc
    /// (<c>com.mh.sqtq</c>, docs/app/events/17-bach-ho.md).</summary>
    public static class HudBachHo
    {
        /// <summary>Chưa có bảng: mọi ô trống, dòng trạng thái "Đang tải...".</summary>
        public static void Loading(BachHoState s)
        {
            s.Status = L.T("bachho.loading");
            s.Session = s.Killer = s.Mine = s.MineValue = "";
            for (int i = 0; i < s.TierInfo.Length; i++) s.TierInfo[i] = "";
            foreach (List<BachHoState.BossRow> t in s.Tiers) t.Clear();
        }

        /// <param name="pickTier">đặt bậc đang xem về bậc của mình (lúc mở cửa sổ); không thì giữ bậc người chơi đang xem.</param>
        public static void Apply(BachHoState s, BossBoard b, bool pickTier)
        {
            s.Status = Status(b);
            s.Session = b.Started == 0 ? "" : L.F("bachho.session", ("time", Time(b.Started)));
            s.Killer = b.HasKiller
                ? L.F("bachho.killer", ("name", b.KillerName), ("tier", b.KillerTier), ("damage", HudChrome.Dots((long)b.KillerDamage)))
                : "";
            for (int i = 0; i < s.TierInfo.Length; i++)
            {
                BossTier t = i < b.Tiers.Count ? b.Tiers[i] : null;
                s.TierInfo[i] = t == null ? "" : TierInfo(t);
                s.Tiers[i].Clear();
                if (t == null) continue;
                foreach (BossBoardRow r in t.Rows)
                    s.Tiers[i].Add(new BachHoState.BossRow { Name = r.Name, Level = r.Level, Damage = (long)r.Damage });
            }
            if (b.MyTier == 0)
            {
                s.Mine = L.T("bachho.mine.none");
                s.MineValue = "";
            }
            else
            {
                s.Mine = (b.MyRank > 0
                        ? L.F("bachho.mine.rank", ("tier", b.MyTier), ("rank", b.MyRank))
                        : L.F("bachho.mine.unranked", ("tier", b.MyTier)))
                    + (b.MyReached ? "" : L.T("bachho.mine.below"));
                s.MineValue = HudChrome.Dots((long)b.MyDamage);
            }
            if (pickTier && b.MyTier > 0) s.Tier = Math.Min(b.MyTier - 1, s.Tiers.Length - 1);
        }

        /// <summary>Dòng trạng thái như <c>sqtq.a(sqto)</c>: 0 đang diễn ra + % máu, 1 bị tiêu diệt, 2 tẩu thoát + % máu, khác chưa có phiên.</summary>
        public static string Status(BossBoard b) => b.State switch
        {
            BossState.Open => L.F("bachho.status.open", ("pct", b.Percent)),
            BossState.Killed => L.T("bachho.status.killed"),
            BossState.Escaped => L.F("bachho.status.escaped", ("pct", b.Percent)),
            _ => L.T("bachho.status.none"),
        };

        /// <summary>"Cấp 51 - 100   Ngưỡng 12.000   26 người"; bậc cuối "Cấp 151+ …" (như <c>sqtq.b(sqtn)</c>).</summary>
        static string TierInfo(BossTier t) => L.F(t.Open ? "bachho.tier_info.open" : "bachho.tier_info.range", ("min", t.MinLevel),
            ("max", t.MaxLevel), ("threshold", HudChrome.Dots((long)t.Threshold)), ("count", t.Count));

        /// <summary>Giờ Việt Nam như lịch boss (21:00).</summary>
        static string Time(ulong ms) => DateTimeOffset.FromUnixTimeMilliseconds((long)Math.Min(ms, long.MaxValue))
            .ToOffset(TimeSpan.FromHours(PrivilegeSpec.VietnamOffsetHours)).ToString("dd/MM/yyyy HH:mm");
    }

    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: bảng Bạch Hổ của server. null: Offline (cửa sổ giữ dữ liệu mẫu, Làm mới báo chưa kết nối).</summary>
        public IHudBachHo BachHoHandler;

        /// <summary><see cref="State"/> vừa nhận bảng Bạch Hổ của server: vẽ lại cửa sổ đang mở.</summary>
        public void BachHoUpdated() => _windows.BachHoChanged();
    }
}
