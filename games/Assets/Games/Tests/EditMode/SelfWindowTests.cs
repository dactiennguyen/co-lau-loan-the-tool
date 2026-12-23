using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using Self = Games.UI.Specs.HudSelfSpec;

namespace Games.Tests
{
    public class SelfWindowTests
    {
        const float K = Self.BatchScale;

        static void Near(float want, float got, string what) => Assert.AreEqual(want, got, 0.05f, what);

        static float ContentX(float batchX) => batchX * K - Self.BoxX;

        static float ContentTop(float batchTop) => HudStageSpec.Height - batchTop * K - Self.BoxY;

        // docs/app/hud-windows.md#chỗ-nhân-vật-trong-hồ-sơ: sqci.a_(sql, Q, R + 5) với khung trong Dialog (y xuống, trước khi thu)
        // Bản thân ngang (220, 179), dọc (100, 309) với bảng ở (0, 135); Xem thông tin (312, 209) với bảng ở (194, 35).
        [Test]
        public void Character_frame_lands_where_the_emulated_runnables_draw_it()
        {
            Vector2 inFrame = Self.Figure.FootInFrame;
            Near(33.5f, inFrame.x, "chân trong khung x (168 − 101) / 2");
            Near(82, inFrame.y, "chân trong khung y 164 / 2");
            Near(220 * K - Self.BoxX, Self.CharacterFoot.x - inFrame.x * Self.CharacterBoxScale, "Bản thân ngang: khung x = K · 220");
            Near(179 * K - Self.BoxY, Self.CharacterFoot.y - inFrame.y * Self.CharacterBoxScale, "Bản thân ngang: khung y = K · 179");
            Near(100, Self.Portrait.CharacterFoot.x - inFrame.x, "Bản thân dọc: khung x 100 − bảng 0");
            Near(309 - 135, Self.Portrait.CharacterFoot.y - inFrame.y, "Bản thân dọc: khung y 309 − bảng 135");
            Vector2 info = HudPlayerMenuSpec.Sheet.CharacterFoot;
            Near(312 - 194 - HudPlayerMenuSpec.Info.PadLeft, info.x - inFrame.x, "Xem thông tin: khung x 312 so với cột trái");
            Near(209 - 35 - HudPlayerMenuSpec.Info.PadTop, info.y - inFrame.y, "Xem thông tin: khung y 209 so với cột trái");
            Assert.AreEqual(new Vector2(80, 130) + inFrame, Self.Figure.Foot(214), "Xem thông tin dọc: cột 214");
        }

        [Test]
        public void Money_boxes_fill_the_strip_of_the_original_three()
        {
            // Game gốc: ba ô (w − 20) / 3 = 160 cách 170 với w = 500 (sqdn.a4), chữ ô đầu ở Frida x 155. Bản làm lại có hai ô (Xu, Kim)
            // chia đều dải 500 đó, khe giữa vẫn 10.
            Near(ContentX(155), Self.Money.X + (Self.Money.IconDx + Self.Money.XuIcon.x + Self.Money.ValueGap) * K, "chữ Xu");
            Near(ContentTop(56), Self.Money.Y + Self.Money.ValueDy * K, "đỉnh chữ tiền (Frida y 56)");
            Near(500, Self.Money.BatchStep + Self.Money.BoxBatchW, "hai ô và khe giữa lấp đúng dải của ba ô gốc");
            Near(10, Self.Money.BatchStep - Self.Money.BoxBatchW, "khe giữa hai ô");
        }

        [Test]
        public void Bars_and_name_match_the_emulated_sqp_draw()
        {
            float[] fridaTop = { 173, 149, 125 };
            for (int row = 0; row < 3; row++)
                Near(ContentTop(fridaTop[row]), Self.Bar.HpTroughY + Self.Bar.Step * row + Self.Bar.FillDy, "đỉnh chữ thanh " + row);
            Near(ContentX(259), Self.Bar.X + Self.Bar.W / 2, "tâm chữ thanh x 259");
            Near(ContentX(155), Self.Name.x, "tên x 155 (a14)");
            Near(ContentTop(446), Self.Name.y, "tên đỉnh 446 (a14)");
            Near(207 * K, Self.Name.width, "tên rộng 207");
            Near(Self.Name.x, Self.ElementRect.x + Self.ElementRect.width, "tên ngay sau biểu tượng hệ 23");
        }
    }
}
