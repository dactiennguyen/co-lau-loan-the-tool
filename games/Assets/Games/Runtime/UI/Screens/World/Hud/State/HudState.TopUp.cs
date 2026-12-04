using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class TopUpPack
        {
            public string ProductId = "", Title = "", Price = "";
            public int Luong, Bonus, Sort;
            public bool Hot, Bought;
        }

        public bool TopUpOpen = true;

        // Có bán Lượng bằng tiền thật (IAP). Máy chủ chưa có nạp nên mặc định tắt: ẩn nút Nạp trên HUD,
        // mục "Nạp Lượng" trong Menu, nút + ở Bản thân, tab "Nạp đầu" của Phúc lợi và câu hỏi nạp khi đập trứng thiếu Xu.
        // docs/app/hud-windows.md#nút-nạp-ẩn
        public bool TopUpEnabled;

        // docs/app/hud-windows.md#nút-nạp-ẩn
        public bool TopUpButton = true;
        public List<TopUpPack> TopUpPacks = new List<TopUpPack>();
        public int TopUpPending;
        public long TopUpDebt;
    }
}
