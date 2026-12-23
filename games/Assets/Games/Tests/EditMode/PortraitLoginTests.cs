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
        public void Login_captcha_row_opens_a_gap_under_the_password_and_stays_on_screen()
        {
            Rect row = LoginScreenSpec.Captcha.Row;
            float shift = LoginScreenSpec.Captcha.Shift;
            // Cùng cột, cùng cỡ với ô Mật khẩu, cách nó như ô Mật khẩu cách ô Tên tài khoản.
            Assert.AreEqual((LoginScreenSpec.Password.x, LoginScreenSpec.Password.size), (row.x, row.size));
            Assert.AreEqual(LoginScreenSpec.Password.y - LoginScreenSpec.Username.y, row.y - LoginScreenSpec.Password.y, 1e-3f);
            // Hàng mã nằm gọn giữa ô Mật khẩu và ô Ghi nhớ đã lùi xuống.
            Assert.Greater(row.y, LoginScreenSpec.Password.yMax);
            Assert.LessOrEqual(row.yMax, LoginScreenSpec.Remember.y + shift);
            // Bản ngang (canvas cao 600): đỉnh khung giữ chỗ, đáy khung dài thêm vẫn nằm trên dòng FPS / Xóa dữ liệu, cả hai bản.
            const float canvas = 600;
            float textsTop = canvas - UiSpec.Chrome.BottomMargin - LoginScreenSpec.ClearSize.y;
            float artBottom = canvas / 2 - LoginScreenSpec.ArtworkPanelOffset.y + LoginScreenSpec.ArtworkPanelSize.y / 2 + shift;
            float plainBottom = canvas / 2 - LoginScreenSpec.PanelOffset.y + LoginScreenSpec.PanelSize.y / 2 + shift;
            Assert.Less(artBottom, textsTop);
            Assert.Less(plainBottom, textsTop);
            // Ảnh 5 ký tự (168 × 60) hiện đủ cỡ; ảnh 8 ký tự (252 × 60) bị thu lại, ô nhập còn đủ chỗ cho 8 chữ.
            Assert.LessOrEqual(LoginScreenSpec.Captcha.PictureHeight * 168 / 60, LoginScreenSpec.Captcha.MaxPictureWidth);
            float input = row.width - LoginScreenSpec.Captcha.RefreshWidth - 2 * LoginScreenSpec.Captcha.Gap
                - LoginScreenSpec.Captcha.MaxPictureWidth - 2 * LoginScreenSpec.Captcha.FramePad;
            Assert.GreaterOrEqual(input, 140);
            // Bản không ảnh: dòng báo lỗi nằm giữa hai nút và dòng đồng ý (đã lùi), không đè lên đâu.
            Rect message = LoginScreenSpec.Captcha.PlainMessage;
            Assert.GreaterOrEqual(message.y, LoginScreenSpec.LoginButton.yMax + shift - 1e-3f);
            Assert.LessOrEqual(message.yMax, LoginScreenSpec.AgreeText.y + shift + 1e-3f);
            Assert.GreaterOrEqual(message.height, 2 * LoginScreenSpec.TextFont);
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
        public void Register_gmail_note_sits_between_gmail_and_agreement()
        {
            AssertNoteRow(RegisterSpec.Email, RegisterSpec.EmailNote, RegisterSpec.Agreement);
            AssertNoteRow(RegisterP.Email, RegisterP.EmailNote, RegisterP.Agreement);
            // Nút và khung lùi xuống đúng một hàng chữ nhắc, khoảng từ đỉnh nút tới đáy khung giữ nguyên.
            Assert.AreEqual(RegisterSpec.PanelSize.y - RegisterSpec.RegisterButton.y, RegisterP.PanelSize.y - RegisterP.RegisterButton.y, 1e-3f);
            Assert.LessOrEqual(RegisterSpec.RegisterButton.yMax, RegisterSpec.PanelSize.y);
            Assert.LessOrEqual(RegisterSpec.Agreement.yMax, RegisterSpec.RegisterButton.y);
        }

        static void AssertNoteRow(Rect email, Rect note, Rect agreement)
        {
            Assert.GreaterOrEqual(note.y, email.yMax);
            Assert.LessOrEqual(note.yMax, agreement.y);
            Assert.GreaterOrEqual(note.x, email.x);
            Assert.LessOrEqual(note.xMax, email.xMax + 1e-3f);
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
