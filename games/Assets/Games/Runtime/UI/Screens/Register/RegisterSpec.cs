using UnityEngine;

namespace Games.UI
{
    public static partial class UiSpec
    {
        public static class Register
        {
            /// <summary>Ước lượng: cùng khung với đăng nhập, cao thêm một ô nhập.</summary>
            public static readonly Vector2 PanelSize = new Vector2(455, 400);
            public static readonly Vector2 PanelOffset = new Vector2(0, -5);
            public static readonly Vector2 ArtworkPanelSize = new Vector2(PanelSize.x, PanelSize.y + Login.ArtworkTop);
            public static readonly Vector2 ArtworkPanelOffset = PanelOffset + Vector2.up * (Login.ArtworkTop / 2);
            public static readonly Rect Title = new Rect(92.5f, -12, 270, 33);
            public static readonly Rect Username = new Rect(31, 36, 393, 45);
            public static readonly Rect Hint = new Rect(33, 82, 390, 20);
            public static readonly Rect Password = new Rect(31, 106, 393, 45);
            public static readonly Rect Confirm = new Rect(31, 162, 393, 45);
            public static readonly Rect Message = new Rect(31, 219, 393, 52);
            public static readonly Rect RegisterButton = new Rect(58, 297, 159, 41);
            public static readonly Rect BackButton = new Rect(238, 297, 159, 41);
            public static readonly Rect AgreeBox = new Rect(33, 344, 25, 25);
            public static readonly Rect AgreeText = new Rect(62, 340, 370, 42);
        }
    }
}
