using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using LoginP = Games.UI.Specs.LoginScreenSpec.Portrait;
using RegisterP = Games.UI.Specs.RegisterSpec.Portrait;
using CreateP = Games.UI.Specs.CharacterCreateSpec.Portrait;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md: màn trước khi vào game khi dọc (stage 500 × 1068), số từ giả lập native.
    public class PortraitLoginTests
    {
        const float W = 500, H = 1068;

        [Test]
        public void Login_logo_box_matches_emulated_sqht_x()
        {
            // sqht.x() 0xe52bd4: 500 × 1068 → setSize(263, 164), setPosition(250, 766, center); 1068 × 500 → (145, 90), (534, 445).
            Assert.AreEqual(164, LoginP.LogoHeight(H));
            Assert.AreEqual(263, LoginP.LogoWidth(H));
            Assert.AreEqual(766, H / 2 + LoginP.LogoRaise(H));
            Assert.AreEqual(90, LoginP.LogoHeight(500));
            Assert.AreEqual(145, LoginP.LogoWidth(500));
            Assert.AreEqual(445, 250 + LoginP.LogoRaise(500));
            // 500 × 889: min(164, 284,5) → 164, tâm 676,5.
            Assert.AreEqual(676.5f, 889 / 2f + LoginP.LogoRaise(889), 1e-3f);
        }

        [Test]
        public void Login_chrome_matches_emulated_sqht_u_and_sqdo_a()
        {
            // sqdo.a(): setPosition(10, 998) cho chữ cao 17 → mép trên 1068 − 998 − 17 = 53.
            Assert.AreEqual(53, LoginP.FpsTop);
            Assert.AreEqual(10, LoginP.FpsLeft);
            // sqht.u(): Phiên bản (W − 10, H − 10, topRight); Thoát game y = 999 − 37 − 8 khi getY = 999 → đỉnh = 10 + cao Phiên bản + 8.
            Assert.AreEqual(10, LoginP.Edge);
            Assert.AreEqual(35.67f, LoginP.QuitTop, 1e-3f);
        }

        [Test]
        public void Register_uses_narrow_layout_only_in_portrait()
        {
            // sqfx.a(F): f/2 + 80 > rộng (giả lập: 1068 → hẹp ở 500, 560; rộng ở 620, 1068; 960 → hẹp chỉ ở 500).
            Assert.IsTrue(RegisterP.Narrow(1068, 500));
            Assert.IsTrue(RegisterP.Narrow(1068, 560));
            Assert.IsFalse(RegisterP.Narrow(1068, 620));
            Assert.IsFalse(RegisterP.Narrow(1068, 1068));
            Assert.IsFalse(RegisterP.Narrow(960, 560));
            // sqfx.a(true): ô 400, ngày sinh 129,33 cách 4, bước hàng 46.
            Assert.AreEqual(480, RegisterP.FieldW, 1e-3f);
            Assert.AreEqual(129.333f * 1.2f, RegisterP.BirthW, 1e-2f);
            Assert.AreEqual(46 * 1.2f, RegisterP.Row, 1e-3f);
            Assert.AreEqual(RegisterP.Username.y + 3 * RegisterP.Row, RegisterP.Confirm.y, 1e-3f);
            // Hàng ngày sinh 396 căn giữa trong 400: lề 2 mỗi bên.
            Assert.AreEqual(2 * 1.2f, RegisterP.BirthInset, 1e-3f);
            Assert.AreEqual(RegisterP.BirthDay.x - RegisterP.Email.x, RegisterP.Email.xMax - RegisterP.BirthYear.xMax, 1e-2f);
            Assert.LessOrEqual(RegisterP.PanelW, 600);
            Assert.AreEqual(RegisterP.PanelW / 2, RegisterP.RegisterButton.center.x, 1e-3f);
        }

        [Test]
        public void Create_parts_match_emulated_sqbp_layout_and_sqda()
        {
            float ph = CharacterCreateSpec.PanelSize.y / HudStageSpec.Scale;
            // sqbp.layout (giả lập, prefH 254): q (250, 203) → đáy khung 76.
            Assert.AreEqual(203, CreateP.FormBottom + 254 / 2f);
            // Nút: "Vào game" x = 250 − 12 − 140 = 98, "Thoát" 262 (giả lập).
            Assert.AreEqual(98, W / 2 - CreateP.ButtonGap - 140);
            Assert.AreEqual(262, W / 2 + CreateP.ButtonGap);
            // new sqda: bệ (⌊(500 − 147) / 2⌋, round(1068 − (330 + 76)) − 40 − 49) = (176, 573).
            Assert.AreEqual(176, CreateP.StoneLeft(W));
            Assert.AreEqual(573, H - CreateP.StoneBottom - CharacterCreateSpec.StoneSize.y / HudStageSpec.Scale, 1e-3f);
            Assert.AreEqual(330, ph, 1e-3f);
        }
    }
}
