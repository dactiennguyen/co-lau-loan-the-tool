using System;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public bool OpenByName(string name)
        {
            // Theo thứ tự WelfareTab; Điểm danh là tab mở sẵn (cảnh "welfare").
            string[] welfare = { "welfare-online", null, "welfare-giftcode", "welfare-topup", "welfare-spend", "welfare-referral", "welfare-firstcharge" };
            // Tên nút tab = chữ trên tab (WelfareWindow).
            string[] welfareTabs =
            {
                L.T("welfare.tab.online"), L.T("welfare.tab.checkin"), L.T("welfare.tab.giftcode"), L.T("welfare.tab.topup"), L.T("welfare.tab.spend"),
                L.T("welfare.tab.referral"), L.T("welfare.tab.first_charge"),
            };
            int w = Array.IndexOf(welfare, name);
            if (w >= 0)
            {
                Welfare();
                // Tab ẩn (Nạp đầu khi TopUp.Enabled = false) thì không mở được, như người chơi.
                Transform tab = _current != null ? _current.transform.Find(WelfareWin + welfareTabs[w]) : null;
                return tab != null && tab.gameObject.activeInHierarchy && Press(tab);
            }
            switch (name)
            {
                case "world": World(); return true;
                case "firstcharge": FirstCharge(); return true;
                case "welfare-calendar": Welfare(); return ScrollToEnd(WelfareScrollPath);
                case "welfare-month": Welfare(); return ScrollToEnd(WelfareScrollPath, MockMonthScroll); // mock: thanh mốc tháng + đầu lịch
                case "settings-pickup": // mock: cuộn Cài đặt cho mục NHẶT ĐỒ lên gần đầu khung
                {
                    Settings();
                    ScrollRect sr = _current != null ? _current.GetComponentInChildren<ScrollRect>() : null;
                    if (sr == null || sr.content == null) return false;
                    float range = sr.content.rect.height - ((RectTransform)sr.transform).rect.height;
                    float top = (HudSettingsSpec.RowY.PickSection - MockPickupMargin) * HudStageSpec.Scale;
                    sr.verticalNormalizedPosition = range > 0 ? Mathf.Clamp01(1 - top / range) : 1;
                    return true;
                }
                case "welfare-giftcode-used": // mock: kết quả server trả sau khi bấm Xác nhận (so với game gốc)
                    _hud.State.Welfare.Gift.Result(false, L.T("giftcode.mock.already_used"));
                    Welfare();
                    return Press(WelfareWin + L.T("welfare.tab.giftcode"));
                case "welfare-online-end": Welfare(); Press(WelfareWin + L.T("welfare.tab.online")); return ScrollToEnd(WelfareScrollPath);
                case "chat-near": Chat(ChatState.ChatNear); return true;
                case "community": Community(); return true;
                case "market": Market(); return true;
                case "market-sell": Market(); return Press("Frame/Content/" + L.T("market.tab.sell"));
                case "market-selling": Market(); return Press("Frame/Content/" + L.T("market.tab.selling"));
                case "ranking": Ranking(); return true;
                // Bạch Hổ › Lịch sử, rồi chạm phiên đầu danh sách (dữ liệu đặt sẵn trong HudState.BachHoHistory).
                case "bachho-history": BachHo(); return Press(BachHoWindow.HistoryButtonPath);
                case "bachho-session": BachHo(); return Press(BachHoWindow.HistoryButtonPath) && Press(BachHoWindow.HistoryRowPath(0));
                case "guide": Guide(); return true;
                case "worldmap-select": WorldMap(); return Press("Scroll/Content/" + HudWorldMapSpec.Regions[2].Name);
            }
            if (name.StartsWith("ranking-") && int.TryParse(name.Substring("ranking-".Length), out int r))
            {
                _hud.State.Ranking.TabIndex = r;
                Ranking();
                return true;
            }
            if (name.StartsWith("guide-") && int.TryParse(name.Substring("guide-".Length), out int g) && g >= 0)
            {
                Guide();
                Image tab = _guide.TabAt(g);
                return tab != null && Press(tab.transform);
            }
            return false;
        }

        /// <summary>Đường tới cửa sổ Phúc lợi: khi dọc không có lớp Fit, trang nằm trong PageClip.</summary>
        static string WelfareWin => StageMode.Portrait ? "Window/" : "Fit/Window/";
        static string WelfareScrollPath => StageMode.Portrait ? "Window/PageClip/Page/Scroll" : "Fit/Window/Page/Scroll";

        internal bool Press(string path) => _current != null && Press(_current.transform.Find(path));

        /// <summary>Chỗ cuộn của mock <c>hud-welfare-month</c> (0 = đáy, 1 = đỉnh): khi ngang thấy khung Mốc tháng và đầu lịch.</summary>
        const float MockMonthScroll = 0.55f;

        /// <summary>Mock <c>hud-settings-pickup</c>: phần khung Cài đặt còn thấy phía trên tiêu đề NHẶT ĐỒ.</summary>
        const float MockPickupMargin = 150;

        bool ScrollToEnd(string path, float position = 0)
        {
            int cut = path.LastIndexOf('/');
            Transform parent = _current != null ? _current.transform.Find(path.Substring(0, cut)) : null;
            ScrollRect sr = null;
            if (parent != null)
                for (int i = 0; i < parent.childCount; i++)
                    if (parent.GetChild(i).name == path.Substring(cut + 1)) sr = parent.GetChild(i).GetComponent<ScrollRect>();
            if (sr == null) return false;
            if (sr.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(sr.content); // không ép vẽ cả canvas (WorldScreen.Place)
            sr.verticalNormalizedPosition = position;
            return true;
        }

        static bool Press(Transform t)
        {
            Button b = t != null ? t.GetComponent<Button>() : null;
            if (b == null) return false;
            b.onClick.Invoke();
            return true;
        }
    }
}
