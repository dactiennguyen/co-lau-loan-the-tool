using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Menu loại đồ của hộp chọn loại (của project, game gốc không có): một dòng nhắc và lưới nút, mỗi nút một loại trang bị. Rộng hẹp hơn
    /// stage dọc nên hai chiều màn hình dùng chung.
    /// </summary>
    public static class HudChooseGearSpec
    {
        const float Pad = 20, Top = 46, Foot = 20, GridTop = 80;

        public const float W = 460;
        public static readonly Rect Note = new Rect(Pad, Top, W - 2 * Pad, 24);

        /// <summary>Chiều cao khung cho <paramref name="count"/> loại.</summary>
        public static float Height(int count) => Card.At(Mathf.Max(count, 1) - 1, Mathf.Max(count, 1)).yMax + Foot;

        /// <summary>Nút một loại: hình ở trên, tên ở dưới.</summary>
        public static class Card
        {
            public const float IconSize = 62, IconTop = 12, NameTop = 78, NameH = 24;
            const int Cols = 3;
            const float CardH = 110, Gap = 12, CardW = (W - 2 * Pad - (Cols - 1) * Gap) / Cols;

            /// <summary>Nút thứ <paramref name="i"/> trong <paramref name="count"/> nút; hàng cuối thiếu nút thì căn giữa.</summary>
            public static Rect At(int i, int count)
            {
                int row = i / Cols, inRow = Mathf.Min(Cols, count - row * Cols);
                float left = (W - inRow * CardW - (inRow - 1) * Gap) / 2;
                return new Rect(left + (CardW + Gap) * (i % Cols), GridTop + (CardH + Gap) * row, CardW, CardH);
            }
        }
    }

    /// <summary>
    /// Cửa sổ hộp chọn món (của project, game gốc không có): một dòng nhắc và lưới ô, mỗi ô một món (icon, tên), tối đa 3 hàng 5 ô cho vừa
    /// khung ngang cao 500 (server giữ tối đa 15 món). Stage dọc thu theo bề ngang như mọi hộp thoại.
    /// </summary>
    public static class HudPickItemSpec
    {
        const float Pad = 20, Top = 46, Foot = 20, GridTop = 76;

        public const float W = 540;
        public const int Cols = 5;
        public static readonly Rect Note = new Rect(Pad, Top, W - 2 * Pad, 24);

        /// <summary>Chiều cao khung cho <paramref name="count"/> món.</summary>
        public static float Height(int count) => Card.At(Mathf.Max(count, 1) - 1, Mathf.Max(count, 1)).yMax + Foot;

        /// <summary>Ô một món: icon ở trên, tên và hạn dùng hay số lượng ở dưới (hai dòng; dài hơn thì chữ thu tới
        /// <see cref="FitMin"/> cỡ chữ cho vừa ô).</summary>
        public static class Card
        {
            public const float IconSize = 64, IconTop = 8, NameTop = 73, NameH = 35, NamePad = 4, FitMin = 0.7f;
            const float CardH = 110, Gap = 10, CardW = (W - 2 * Pad - (Cols - 1) * Gap) / Cols;

            /// <summary>Ô thứ <paramref name="i"/> trong <paramref name="count"/> ô; hàng cuối thiếu ô thì căn giữa.</summary>
            public static Rect At(int i, int count)
            {
                int row = i / Cols, inRow = Mathf.Min(Cols, count - row * Cols);
                float left = (W - inRow * CardW - (inRow - 1) * Gap) / 2;
                return new Rect(left + (CardW + Gap) * (i % Cols), GridTop + (CardH + Gap) * row, CardW, CardH);
            }
        }
    }
}
