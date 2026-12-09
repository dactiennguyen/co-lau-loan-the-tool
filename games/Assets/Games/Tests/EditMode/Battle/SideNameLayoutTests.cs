using Games.Core.Battle.Presentation;
using Games.Core.Common;
using Games.Core.Map;
using NUnit.Framework;
using Side = Games.Core.Battle.Presentation.BattleLayoutSpec.Side;

namespace Games.Tests
{
    /// <summary>Icon hệ trước tên trên khung hai bên trận (docs/app/battle-screen.md#icon-hệ-trước-tên-remake).</summary>
    public class SideNameLayoutTests
    {
        [Test]
        public void Fighter_element_picks_the_same_cell_as_the_vs_box_and_mob_label()
        {
            Assert.AreEqual(0, SideNameLayout.ElementIcon(Element.Fire), "Hỏa → lửa");
            Assert.AreEqual(1, SideNameLayout.ElementIcon(Element.Thunder), "Lôi → sét");
            Assert.AreEqual(2, SideNameLayout.ElementIcon(Element.Water), "Thủy → nước");
            foreach (Element e in new[] { Element.Fire, Element.Thunder, Element.Water })
            {
                Assert.AreEqual((int)e >> 1, SideNameLayout.ElementIcon(e), "hộp VS: hệ >> 1");
                Assert.AreEqual(MobLabel.ElementIcon((int)e), SideNameLayout.ElementIcon(e), "nhãn quái cùng ô");
            }
        }

        [Test]
        public void No_icon_without_an_element()
        {
            Assert.AreEqual(-1, SideNameLayout.ElementIcon(Element.None), "người chơi mã 0: chưa có hệ");
            foreach (int code in new[] { -1, 3, 5, 6, 255 })
                Assert.AreEqual(-1, SideNameLayout.ElementIcon((Element)code), "mã lạ " + code);
            Assert.AreEqual(Side.NameLeftX, SideNameLayout.NameX(false, false), "không icon: ô tên như cũ");
            Assert.AreEqual(Side.NameRightX, SideNameLayout.NameX(true, false));
            Assert.AreEqual(Side.NameW, SideNameLayout.NameWidth(false));
        }

        [Test]
        public void Left_panel_icon_sits_between_badge_and_name()
        {
            int iconX = SideNameLayout.IconX(false), nameX = SideNameLayout.NameX(false, true);
            Assert.GreaterOrEqual(iconX, Side.BadgeLeftX + Side.BadgeW / 2, "không đè huy hiệu");
            Assert.AreEqual(iconX + Side.ElementIconSize + Side.ElementIconGap, nameX, "tên ngay sau icon");
            Assert.AreEqual(Side.NameLeftX + Side.NameW, nameX + SideNameLayout.NameWidth(true), "mép phải ô tên giữ nguyên");
        }

        [Test]
        public void Right_panel_icon_sits_between_name_and_badge()
        {
            int iconX = SideNameLayout.IconX(true), nameX = SideNameLayout.NameX(true, true), nameW = SideNameLayout.NameWidth(true);
            Assert.LessOrEqual(iconX + Side.ElementIconSize, Side.BadgeRightX - Side.BadgeW / 2, "không đè huy hiệu");
            Assert.AreEqual(iconX - Side.ElementIconGap, nameX + nameW, "tên (căn phải) dừng trước icon");
            Assert.AreEqual(Side.NameRightX, nameX, "mép trái ô tên giữ nguyên");
            Assert.AreEqual(Side.NameW - Side.ElementIconSize - Side.ElementIconGap, nameW, "tên dài xuống dòng/cắt trong ô hẹp hơn");
        }

        [Test]
        public void Icon_is_centred_on_the_name_line_and_sized_like_the_vs_box()
        {
            Assert.AreEqual(BattleVsSpec.IconSize, Side.ElementIconSize);
            Assert.AreEqual(BattleVsSpec.IconGap, Side.ElementIconGap);
            Assert.AreEqual(Side.LineY, SideNameLayout.IconY + Side.ElementIconSize / 2f, 1e-4, "tâm icon = tâm dòng tên / huy hiệu");
            Assert.GreaterOrEqual(SideNameLayout.IconY, Side.LineY - Side.BadgeH / 2f, "trong dòng tên");
            Assert.LessOrEqual(SideNameLayout.IconY + Side.ElementIconSize, Side.LineY + Side.BadgeH / 2f);
        }
    }
}
