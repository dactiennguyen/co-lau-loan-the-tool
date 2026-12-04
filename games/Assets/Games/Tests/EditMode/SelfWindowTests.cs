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

        [Test]
        public void Money_values_land_on_the_three_frida_text_draws()
        {
            float[] frida = { 155, 327, 504 };
            Vector2[] icons = { Self.Money.XuIcon, Self.Money.XuLockIcon, Self.Money.GoldIcon };
            for (int i = 0; i < 3; i++)
            {
                float box = Self.Money.X + Self.Money.Step * i;
                Near(ContentX(frida[i]), box + (Self.Money.IconDx + icons[i].x + Self.Money.ValueGap) * K, "chữ tiền " + i);
            }
            Near(ContentTop(56), Self.Money.Y + Self.Money.ValueDy * K, "đỉnh chữ tiền (Frida y 56)");
            Near((500 - 20) / 3, Self.Money.BoxBatchW, "rộng ô = (w − 20) / 3 với w = 500 (sqdn.a4)");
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
