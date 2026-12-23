using Games.Core.Referral;
using Games.Core.Text;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>Tab Giới thiệu (docs/app/hud-windows.md#tab-giới-thiệu): chưa nhập mã, đã nhập (-done), quá hạn nhập và chưa mời ai (-late), đang
        /// chờ server (-wait). Trả tên cửa sổ cho WorldHud.Open.</summary>
        static string MockReferral(WorldHud hud, string part)
        {
            HudState s = hud.State;
            bool topUp = s.TopUp.Enabled, done = part == "welfare-referral-done", late = part == "welfare-referral-late";
            s.TopUp.Enabled = false; // như production: tab Nạp đầu ẩn
            var info = new ReferralInfo
            {
                Percent = 5, InviteePercent = 5, Days = done ? 30u : 0, DaysLeft = done ? 12u : 0, Code = "KTRMQB", Inviter = done ? "Thiên Hạ Đệ Nhất" : "",
                Refused = done ? "Bạn đã nhập mã giới thiệu rồi" : late ? "Chỉ tài khoản tạo chưa quá 7 ngày mới nhập được mã giới thiệu" : "",
            };
            if (!late)
            {
                (info.Invited, info.Kim) = (9, 12_460);
                info.Friends = new[]
                {
                    new ReferralFriend("Clouisd", 151, 12_000), new ReferralFriend("Tiểu Long Nữ", 87, 300), new ReferralFriend("vuongphamtuan", 42, 160),
                    new ReferralFriend("Hắc Bạch Vô Thường", 30, 0), new ReferralFriend("abc", 9, 0), new ReferralFriend("Kiếm Khách", 3, 0),
                    new ReferralFriend("Lam Vũ", 2, 0), new ReferralFriend("Bạch Vân", 1, 0), new ReferralFriend("Thử Một", 1, 0),
                };
            }
            s.Referral.Set(true, part == "welfare-referral-wait" ? null : info);
            hud.ReferralHandler = _ => "";
            AfterShot.Add(() =>
            {
                s.Referral.Set(false, null);
                s.TopUp.Enabled = topUp;
                hud.ReferralHandler = null;
            });
            hud.Open("welfare");
            ClickDeep(hud.Windows.CurrentRoot, L.T("welfare.tab.referral"));
            return null;
        }
    }
}
