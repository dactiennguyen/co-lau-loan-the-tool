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
            string[] welfare = { "welfare-online", "welfare-thanks", "welfare-groupbuy", null, "welfare-giftcode", "welfare-firstcharge" };
            // Tên nút tab = chữ trên tab (WelfareWindow).
            string[] welfareTabs =
            {
                L.T("welfare.tab.online"), L.T("welfare.tab.thanks"), L.T("welfare.tab.group_buy"), L.T("welfare.tab.checkin"),
                L.T("welfare.tab.giftcode"), L.T("welfare.tab.first_charge"),
            };
            int w = Array.IndexOf(welfare, name);
            if (w >= 0) { Welfare(); return Press(WelfareWin + welfareTabs[w]); }
            switch (name)
            {
                case "world": World(); return true;
                case "firstcharge": FirstCharge(); return true;
                case "welfare-calendar": Welfare(); return ScrollToEnd(WelfareScrollPath);
                case "welfare-giftcode-used": // mock: kết quả server trả sau khi bấm Xác nhận (so với game gốc)
                    _hud.State.Gift.Result(false, L.T("giftcode.mock.already_used"));
                    Welfare();
                    return Press(WelfareWin + L.T("welfare.tab.giftcode"));
                case "welfare-online-end": Welfare(); Press(WelfareWin + L.T("welfare.tab.online")); return ScrollToEnd(WelfareScrollPath);
                case "chat-near": Chat(HudState.ChatNear); return true;
                case "community": Community(); return true;
                case "market": Market(); return true;
                case "market-sell": Market(); return Press("Frame/Content/" + L.T("market.tab.sell"));
                case "market-selling": Market(); return Press("Frame/Content/" + L.T("market.tab.selling"));
                case "ranking": Ranking(); return true;
                case "guide": Guide(); return true;
                case "worldmap-select": WorldMap(); return Press("Scroll/Content/" + HudWorldMapSpec.Regions[2].Name);
            }
            if (name.StartsWith("ranking-") && int.TryParse(name.Substring("ranking-".Length), out int r))
            {
                _hud.State.RankTabIndex = r;
                Ranking();
                return true;
            }
            if (name.StartsWith("guide-") && int.TryParse(name.Substring("guide-".Length), out int g) && g >= 0)
            {
                Guide();
                Transform tabs = _current != null ? _current.transform.Find("Fit/Page/Tabs/Content") : null;
                return tabs != null && g < tabs.childCount && Press(tabs.GetChild(g));
            }
            return false;
        }

        /// <summary>Đường tới cửa sổ Phúc lợi: khi dọc không có lớp Fit, trang nằm trong PageClip.</summary>
        static string WelfareWin => StageMode.Portrait ? "Window/" : "Fit/Window/";
        static string WelfareScrollPath => StageMode.Portrait ? "Window/PageClip/Page/Scroll" : "Fit/Window/Page/Scroll";

        internal bool Press(string path) => _current != null && Press(_current.transform.Find(path));

        bool ScrollToEnd(string path)
        {
            int cut = path.LastIndexOf('/');
            Transform parent = _current != null ? _current.transform.Find(path.Substring(0, cut)) : null;
            ScrollRect sr = null;
            if (parent != null)
                for (int i = 0; i < parent.childCount; i++)
                    if (parent.GetChild(i).name == path.Substring(cut + 1)) sr = parent.GetChild(i).GetComponent<ScrollRect>();
            if (sr == null) return false;
            Canvas.ForceUpdateCanvases();
            sr.verticalNormalizedPosition = 0;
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
