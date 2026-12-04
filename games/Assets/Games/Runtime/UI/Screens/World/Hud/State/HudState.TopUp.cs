using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public TopUpState TopUp { get; } = new TopUpState();
    }

    public sealed class TopUpState
    {
        public sealed class TopUpPack
        {
            public string ProductId = "", Title = "", Price = "";
            public int Luong, Bonus, Sort;
            public bool Hot, Bought;
        }

        public bool Open = true;

        // Có bán Lượng bằng tiền thật (IAP). Máy chủ chưa có nạp nên mặc định tắt: ẩn nút Nạp trên HUD,
        // mục "Nạp Lượng" trong Menu, nút + ở Bản thân, tab "Nạp đầu" của Phúc lợi và câu hỏi nạp khi đập trứng thiếu Xu.
        // docs/app/hud-windows.md#nút-nạp-ẩn
        public bool Enabled;

        // docs/app/hud-windows.md#nút-nạp-ẩn
        public bool Button = true;
        public List<TopUpPack> Packs = new List<TopUpPack>();
        public int Pending;
        public long Debt;
    }
}
