using System;

namespace Games.Core.Skills
{
    /// <summary>Hướng đổi ô chọn trong lưới hộp kỹ năng, đúng số của <c>com.g.t.sqex.b(int)</c> (0x38c6b14) và thứ tự mảng
    /// <c>sqex.c(int)</c>.</summary>
    public enum SkillGridMove { Right = 0, Left = 1, Down = 2, Up = 3 }

    // docs/app/battle-skills.md#phím-trong-hộp-kỹ-năng
    /// <summary>
    /// Ô kế bên trong lưới hộp kỹ năng trong trận (<c>com.g.t.sqex.c(int)</c> 0x38c6d48, bảng <c>l</c> dựng ở <c>sqex.a(sqon[])</c>
    /// 0x38c04b0; giả lập 05/12): lưới <see cref="Columns"/> cột; phải/trái là ô sau/trước trong danh sách (sang được hàng kế),
    /// xuống/lên là cách một hàng; không có ô thì −1.
    /// </summary>
    public static class SkillGrid
    {
        /// <summary>Số cột: <c>min(5, số kỹ năng)</c>, ít nhất 1.</summary>
        public static int Columns(int count) => Math.Max(1, Math.Min(BattleSkillSpec.Dialog.MaxColumns, count));

        public static int Neighbour(int index, int count, SkillGridMove move)
        {
            if (index < 0 || index >= count) return -1;
            int columns = Columns(count);
            int next = move switch
            {
                SkillGridMove.Right => index + 1,
                SkillGridMove.Left => index - 1,
                SkillGridMove.Down => index + columns,
                _ => index - columns,
            };
            return next >= 0 && next < count ? next : -1;
        }
    }
}
