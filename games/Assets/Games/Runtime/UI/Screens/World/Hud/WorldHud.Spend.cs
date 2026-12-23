using System;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: gửi SpendClaim (mã mốc, 0 = mọi mốc nhận được), trả câu lỗi hay "" khi đã gửi; null: Offline.</summary>
        public Func<uint, string> SpendHandler;
    }
}
