using UnityEngine;

namespace Games.UI
{
    public static partial class UiSpec
    {
        /// <summary>
        /// Form đăng ký theo form trong game (lớp com.g.e.sqfx, bản 1.1.1): mỗi hàng cao 40, thứ tự ô Tên đăng nhập,
        /// Mật khẩu, Nhập lại mật khẩu, Họ và tên, Ngày sinh (ngày/tháng/năm), Số điện thoại, rồi ô đồng ý.
        /// Toạ độ là ước lượng: chưa có ảnh chụp màn đăng ký thật. Cùng bề rộng khung với đăng nhập.
        /// </summary>
        public static class Register
        {
            public static readonly Vector2 PanelSize = new Vector2(455, 424);
            /// <summary>Lệch xuống 38 để thẻ tiêu đề không chạm logo ở trên.</summary>
            public static readonly Vector2 PanelOffset = new Vector2(0, -38);
            public static readonly Rect Title = new Rect(92.5f, -12, 270, 33);
            public const float RowHeight = 40, RowGap = 6;
            public static readonly Rect Username = Row(0);
            public static readonly Rect Password = Row(1);
            public static readonly Rect Confirm = Row(2);
            public static readonly Rect FullName = Row(3);
            /// <summary>Hàng ngày sinh: chữ "Ngày sinh" rồi ba ô chọn ngày, tháng, năm.</summary>
            public static readonly Rect BirthLabel = new Rect(31, Row(4).y, 112, RowHeight);
            public static readonly Rect BirthDay = new Rect(147, Row(4).y, 72, RowHeight);
            public static readonly Rect BirthMonth = new Rect(225, Row(4).y, 72, RowHeight);
            public static readonly Rect BirthYear = new Rect(303, Row(4).y, 121, RowHeight);
            public static readonly Rect Phone = Row(5);
            public static readonly Rect Message = new Rect(31, 304, 393, 22);
            public static readonly Rect RegisterButton = new Rect(58, 330, 159, 41);
            public static readonly Rect BackButton = new Rect(238, 330, 159, 41);
            public static readonly Rect AgreeBox = new Rect(33, 380, 25, 25);
            public static readonly Rect AgreeText = new Rect(62, 376, 370, 42);
            public const int InputFont = 19, BirthFont = 18;

            static Rect Row(int i) => new Rect(31, 30 + i * (RowHeight + RowGap), 393, RowHeight);
        }
    }
}
