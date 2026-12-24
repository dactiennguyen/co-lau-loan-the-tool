using System;
using Games.Core.Spend;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: gửi SpendClaim (mã mốc, 0 = mọi mốc nhận được), trả câu lỗi hay "" khi đã gửi; null: Offline.</summary>
        public Func<uint, string> SpendHandler;

        /// <summary>Chế độ Online: gửi TopupClaim như <see cref="SpendHandler"/>; null: Offline.</summary>
        public Func<uint, string> TopupHandler;

        /// <summary><see cref="SpendHandler"/> hay <see cref="TopupHandler"/> theo loại.</summary>
        public Func<uint, string> MilestoneHandler(SpendKind kind) => kind == SpendKind.Topup ? TopupHandler : SpendHandler;

        public void SetMilestoneHandler(SpendKind kind, Func<uint, string> handler)
        {
            if (kind == SpendKind.Topup) TopupHandler = handler;
            else SpendHandler = handler;
        }
    }
}
