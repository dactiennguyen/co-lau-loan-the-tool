using System;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: hỏi Mã giới thiệu (null) hay nhập mã; trả câu lỗi hay "" khi đã gửi. null: Offline.</summary>
        public Func<string, string> ReferralHandler;
    }
}
