using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using BossRowSpec = Games.UI.Specs.HudBachHoSpec.Row;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void BachHo()
        {
            HudState s = _hud.State;
            RectTransform f = Dialog("BachHo", "Kết quả Bạch Hổ", HudBachHoSpec.Box, HudBachHoSpec.Grow);
            Label(f, "Status", s.BossStatus, HudBachHoSpec.StatusSize, Ink, false,
                TextAnchor.MiddleCenter, HudBachHoSpec.Status);
            Label(f, "Session", s.BossSession, HudBachHoSpec.SessionSize, UiColor.Of(Palette.Gdx.DarkGray), false,
                TextAnchor.MiddleCenter, HudBachHoSpec.Session);
            Label(f, "Killer", s.BossKiller, HudBachHoSpec.KillerSize, UiColor.Of(Palette.Red), false,
                TextAnchor.MiddleCenter, HudBachHoSpec.Killer);
            Text info = Label(f, "TierInfo", "", HudBachHoSpec.TierInfoSize, UiColor.Of(Palette.Gdx.DarkGray), false,
                TextAnchor.MiddleCenter, HudBachHoSpec.TierInfo);
            Panel(f, "List", HudBachHoSpec.List);
            RectTransform list = Scroll(f, "Rows", HudBachHoSpec.List, out ScrollRect scroll);
            var tabs = new Image[HudBachHoSpec.Tiers];
            void Fill(int tier)
            {
                foreach (Transform child in list) UnityEngine.Object.Destroy(child.gameObject);
                info.text = s.BossTierInfo.Length > tier ? s.BossTierInfo[tier] : "";
                List<HudState.BossRow> rows = s.BossTiers.Length > tier ? s.BossTiers[tier] : new List<HudState.BossRow>();
                for (int i = 0; i < rows.Count; i++) BossRow(list, i, rows[i]);
                ContentHeight(list, Mathf.Max(HudBachHoSpec.List.height, BossRowSpec.Top + BossRowSpec.Step * rows.Count));
                scroll.verticalNormalizedPosition = 1;
            }
            for (int i = 0; i < HudBachHoSpec.Tiers; i++)
            {
                int k = i;
                tabs[i] = Tab(f, "Bậc " + (i + 1), i == s.BossTier, HudBachHoSpec.TabX + HudBachHoSpec.TabStep * i, HudBachHoSpec.TabY,
                    HudBachHoSpec.TabW, HudBachHoSpec.TabH, () =>
                {
                    for (int j = 0; j < HudBachHoSpec.Tiers; j++) SetTab(tabs[j], j == k);
                    Fill(k);
                });
            }
            Fill(s.BossTier);
            Label(f, "Mine", s.BossMine, HudBachHoSpec.MineSize, Ink, false, TextAnchor.MiddleLeft, HudBachHoSpec.Mine);
            Label(f, "MineValue", s.BossMineValue, HudBachHoSpec.MineSize, Ink, false, TextAnchor.MiddleRight, HudBachHoSpec.MineValue);
            Btn(f, "Làm mới", true, HudBachHoSpec.Refresh, () => UiKit.Toast(f, "Chưa nối máy chủ"));
        }

        static void BossRow(RectTransform list, int i, HudState.BossRow r)
        {
            bool top3 = i < BossRowSpec.TopRanks;
            Image row = UiKit.Image("Row " + i, list, top3 ? UiColor.Of(HudColorSpec.BossTopRow) : UiColor.Of(HudColorSpec.BossRow));
            row.raycastTarget = false;
            Hu.Put(row.rectTransform, BossRowSpec.X, BossRowSpec.Top + BossRowSpec.Step * i, BossRowSpec.W, BossRowSpec.H);
            Color rank = i == 0 ? Color.red : i == 1 ? Color.blue : i == 2 ? UiColor.Of(Palette.Gdx.Orange) : Color.black;
            Label(row.transform, "Rank", (i + 1).ToString(), BossRowSpec.Size, rank, true, TextAnchor.MiddleCenter, BossRowSpec.Rank);
            Label(row.transform, "Name", r.Name, BossRowSpec.Size, Color.black, false,
                TextAnchor.MiddleLeft, BossRowSpec.Name);
            Label(row.transform, "Level", "Lv " + r.Level, BossRowSpec.Size, Color.black, false, TextAnchor.MiddleLeft, BossRowSpec.Level);
            Label(row.transform, "Damage", Dots(r.Damage), BossRowSpec.Size, Color.black, false, TextAnchor.MiddleRight, BossRowSpec.Damage);
        }
    }
}
