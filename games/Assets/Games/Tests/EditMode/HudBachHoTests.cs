using Games.Core.Boss;
using Games.Core.Net;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Bảng Bạch Hổ của server đổ vào cửa sổ (chữ như hộp "Kết quả Bạch Hổ" game gốc, docs/app/events/17-bach-ho.md).</summary>
    public partial class NetVectorTests
    {
        [Test]
        public void Bach_ho_board_fills_the_window_like_the_original()
        {
            var s = new BachHoState();
            BossBoard open = BossMessages.Board(V("s2c BossBoard", Opcodes.S2C.BossBoard).Bytes);
            HudBachHo.Apply(s, open, pickTier: true);
            Assert.AreEqual("Đang diễn ra - HP 75%", s.Status);
            Assert.AreEqual("Phiên 23/11/2026 20:33", s.Session, "giờ Việt Nam");
            Assert.AreEqual("", s.Killer);
            Assert.AreEqual(1, s.Tier, "mở cửa sổ: về bậc của mình");
            Assert.AreEqual("Cấp 51 - 100   Ngưỡng 12.000   2 người", s.TierInfo[1]);
            Assert.AreEqual("Cấp 151+   Ngưỡng 30.000   0 người", s.TierInfo[3]);
            Assert.AreEqual(2, s.Tiers[1].Count);
            Assert.AreEqual((CharName, 68, 15_261L), (s.Tiers[1][0].Name, s.Tiers[1][0].Level, s.Tiers[1][0].Damage));
            Assert.AreEqual(("Bạn: Bậc 2, hạng 1", "15.261"), (s.Mine, s.MineValue));

            s.Tier = 3;
            BossBoard killed = BossMessages.Board(V("s2c BossBoard(killed)", Opcodes.S2C.BossBoard).Bytes);
            HudBachHo.Apply(s, killed, pickTier: false);
            Assert.AreEqual("Boss đã bị tiêu diệt", s.Status);
            Assert.AreEqual("Kết liễu: Hà (Bậc 2)  9.800", s.Killer);
            Assert.AreEqual(3, s.Tier, "Làm mới giữ bậc đang xem");
            Assert.AreEqual(("Bạn chưa đánh phiên này", ""), (s.Mine, s.MineValue));

            killed.State = BossState.Escaped;
            killed.Hp = 540_000;
            killed.MyTier = 2;
            killed.MyRank = 0;
            killed.MyReached = false;
            HudBachHo.Apply(s, killed, pickTier: false);
            Assert.AreEqual("Boss đã tẩu thoát - HP 10%", s.Status);
            Assert.AreEqual("Bạn: Bậc 2 (chưa đạt ngưỡng)", s.Mine);

            HudBachHo.Apply(s, BossMessages.Board(V("s2c BossBoard(none)", Opcodes.S2C.BossBoard).Bytes), pickTier: true);
            Assert.AreEqual(("Chưa có phiên nào", ""), (s.Status, s.Session));
            Assert.AreEqual(0, s.Tiers[1].Count, "bậc server không gửi: trống");
        }
    }
}
