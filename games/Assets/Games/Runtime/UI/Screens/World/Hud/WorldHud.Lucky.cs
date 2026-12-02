using System;
using Games.Core.World;

namespace Games.UI.Screens
{
    /// <summary>Lật hình may mắn (game-server/docs/rules/lucky.md): cửa sổ Sự kiện gửi qua <see cref="LuckyHandler"/> (Online) hay
    /// <see cref="OfflineLucky"/> (nguồn giả của Games.Dev).</summary>
    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: gửi <c>(chế độ, ô)</c>, trả câu lỗi hay "" khi đã gửi; kết quả về <see cref="HudState.Lucky"/>.
        /// null: Offline.</summary>
        public Func<int, int, string> LuckyHandler;

        /// <summary>Chế độ Offline: lật ngay trên máy (Games.Dev.MockLuckyFlip đăng ký). Trả kết quả, hay null khi từ chối (lời ở
        /// <c>error</c>). null: báo chưa nối máy chủ.</summary>
        public static OfflineLuckyFlip OfflineLucky;

        public delegate LuckyOutcome OfflineLuckyFlip(HudState s, int mode, int cell, out string error);

        /// <summary>Vẽ lại cửa sổ Sự kiện đang mở theo <see cref="HudState.Lucky"/> (mock UI, test).</summary>
        public void RefreshLucky() => _windows.EventsRefresh();
    }

    /// <summary>Một lần lật được: ô, lưới 9 thẻ, quà, chữ "Bạn nhận được: …" (mã của client).</summary>
    public sealed class LuckyOutcome
    {
        public int Cell;
        public LuckyBoard.Card[] Board = new LuckyBoard.Card[0];
        public LuckyBoard.Card[] Rewards = new LuckyBoard.Card[0];
        public string Text = "";
    }
}
