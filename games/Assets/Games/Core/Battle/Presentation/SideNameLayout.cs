using Games.Core.Common;
using Side = Games.Core.Battle.Presentation.BattleLayoutSpec.Side;

namespace Games.Core.Battle.Presentation
{
    /// <summary>
    /// Dòng tên trên khung hai bên trận với icon hệ trước tên (chỉ có ở remake, docs/app/battle-screen.md#icon-hệ-trước-tên-remake).
    /// Icon nằm sát huy hiệu cấp như hộp VS: bên trái ở đầu ô tên, bên phải (tên căn phải) ở cuối ô tên; ô tên hẹp lại đúng phần icon
    /// + khoảng cách nên tên dài không đè huy hiệu hay icon. Không icon thì ô tên như cũ.
    /// </summary>
    public static class SideNameLayout
    {
        /// <summary>Ô của <c>elementsicon</c> (lửa, sét, nước) cho hệ của một bên trận, −1 khi <see cref="Element.None"/> hay mã lạ.
        /// <c>Fighter.Element</c> giữ hệ theo mã server (1 Hỏa, 2 Lôi, 4 Thủy) cho cả người chơi lẫn quái.</summary>
        public static int ElementIcon(Element element) =>
            element == Element.Fire || element == Element.Thunder || element == Element.Water ? (int)element >> Side.ElementCellShift : -1;

        static int Room(bool icon) => icon ? Side.ElementIconSize + Side.ElementIconGap : 0;

        public static int NameX(bool right, bool icon) => right ? Side.NameRightX : Side.NameLeftX + Room(icon);

        public static int NameWidth(bool icon) => Side.NameW - Room(icon);

        public static int IconX(bool right) => right ? Side.NameRightX + Side.NameW - Side.ElementIconSize : Side.NameLeftX;

        /// <summary>Đỉnh icon: giữa dòng tên (tâm ở <see cref="BattleLayoutSpec.Side.LineY"/> như huy hiệu và tên).</summary>
        public static float IconY => Side.LineY - Side.ElementIconSize / 2f;
    }
}
