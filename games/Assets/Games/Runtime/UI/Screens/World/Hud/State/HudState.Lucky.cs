using Games.Core.Lucky;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        /// <summary>Cửa sổ Lật hình may mắn (nút Sự kiện): lưới, ô đang chọn, chữ và quà của lần lật vừa rồi, đang chờ server.</summary>
        public readonly LuckyBoard Lucky = new LuckyBoard();
    }
}
