using System.Threading.Tasks;
using Games.Core.Auth;
using System.Linq;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        // Thanh tin chạy trên bản đồ (docs/app/hud-windows.md#thanh-tin-chạy-comgosqi): tin ngắn đang giữ, tin dài đang chạy giữa chừng.
        public static readonly string[] NoticeScreens = { "notice-map", "notice-scroll" };

        const string NoticeShort = "BOSS Thủ Lĩnh Sơn Tặc đang ở Làng Thanh Khê: khu 0, 1, 2";
        const string NoticeLong = "Bạch Hổ Thống Lĩnh vừa bị tiêu diệt bởi @HoaMaiTrang, công lớn thuộc về @TieuLongVan (51-100) và @bachvan (30-50). Xem kết quả ở mục Bạch Hổ";

        static async Task<bool> NoticeAt(GameApp app, LocalAuthService auth, string name)
        {
            await WorldAt(app, auth, "M1");
            app.Notices.Frozen = false;
            app.Notices.Ticker.Reset(); // cùng app với kịch bản trước: bỏ tin còn chờ
            app.Notices.Tick(0);
            app.Notices.Add(name == "notice-scroll" ? NoticeLong : NoticeShort);
            // Tin ngắn: 1 s (đã hiện hết, đang giữ). Tin dài: 0,2 + 1,5 giữ + 3 s chạy.
            float seconds = name == "notice-scroll" ? 4.7f : 1f;
            for (float t = 0; t < seconds; t += 1f / 60) app.Notices.Tick(1f / 60);
            app.Notices.Frozen = true;
            await Task.Delay(50);
            return true;
        }
    }
}
