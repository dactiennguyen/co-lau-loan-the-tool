using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Text;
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
            Rect box = HudBachHoSpec.Box;
            Vector4 grow = HudBachHoSpec.Grow;
            float dw = 0, dh = 0, scale = 1;
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                float fw = HudBachHoSpec.Portrait.FrameW(sw);
                Rect frame = FromStage(HudPortraitDialogSpec.Box(fw, HudBachHoSpec.Portrait.FrameH, sw, sh));
                scale = HudPortraitDialogSpec.Scale(fw, sw);
                dw = HudBachHoSpec.Portrait.Shrink(sw);
                dh = HudBachHoSpec.Portrait.ListGrow;
                box = new Rect(frame.x + grow.x, frame.y + grow.y, fw - grow.x - grow.z, HudBachHoSpec.Portrait.FrameH - grow.y - grow.w);
            }
            Rect Wide(Rect r) => new Rect(r.x, r.y, r.width + dw, r.height);
            RectTransform f = Dialog("BachHo", L.T("bachho.window.title"), box, grow);
            if (scale != 1) f.parent.localScale = new Vector3(scale, scale, 1);
            Label(f, "Status", s.BossStatus, HudBachHoSpec.StatusSize, Ink, false,
                TextAnchor.MiddleCenter, Wide(HudBachHoSpec.Status));
            Label(f, "Session", s.BossSession, HudBachHoSpec.SessionSize, UiColor.Of(Palette.Gdx.DarkGray), false,
                TextAnchor.MiddleCenter, Wide(HudBachHoSpec.Session));
            Label(f, "Killer", s.BossKiller, HudBachHoSpec.KillerSize, UiColor.Of(Palette.Red), false,
                TextAnchor.MiddleCenter, Wide(HudBachHoSpec.Killer));
            Text info = Label(f, "TierInfo", "", HudBachHoSpec.TierInfoSize, UiColor.Of(Palette.Gdx.DarkGray), false,
                TextAnchor.MiddleCenter, Wide(HudBachHoSpec.TierInfo));
            Rect listRect = new Rect(HudBachHoSpec.List.x, HudBachHoSpec.List.y, HudBachHoSpec.List.width + dw, HudBachHoSpec.List.height + dh);
            Panel(f, "List", listRect);
            RectTransform list = Scroll(f, "Rows", listRect, out ScrollRect scroll);
            var tabs = new Image[HudBachHoSpec.Tiers];
            void Fill(int tier)
            {
                foreach (Transform child in list) UnityEngine.Object.Destroy(child.gameObject);
                info.text = s.BossTierInfo.Length > tier ? s.BossTierInfo[tier] : "";
                List<HudState.BossRow> rows = s.BossTiers.Length > tier ? s.BossTiers[tier] : new List<HudState.BossRow>();
                for (int i = 0; i < rows.Count; i++) BossRow(list, i, rows[i], dw);
                ContentHeight(list, Mathf.Max(listRect.height, BossRowSpec.Top + BossRowSpec.Step * rows.Count));
                scroll.verticalNormalizedPosition = 1;
            }
            for (int i = 0; i < HudBachHoSpec.Tiers; i++)
            {
                int k = i;
                tabs[i] = Tab(f, L.F("bachho.tab.tier", ("tier", i + 1)), i == s.BossTier, HudBachHoSpec.TabX + HudBachHoSpec.TabStep * i, HudBachHoSpec.TabY,
                    HudBachHoSpec.TabW, HudBachHoSpec.TabH, () =>
                {
                    for (int j = 0; j < HudBachHoSpec.Tiers; j++) SetTab(tabs[j], j == k);
                    Fill(k);
                });
            }
            Fill(s.BossTier);
            Rect mine = HudBachHoSpec.Mine, mineValue = HudBachHoSpec.MineValue, refresh = HudBachHoSpec.Refresh;
            Label(f, "Mine", s.BossMine, HudBachHoSpec.MineSize, Ink, false, TextAnchor.MiddleLeft,
                new Rect(mine.x, mine.y + dh, mine.width + dw, mine.height));
            Label(f, "MineValue", s.BossMineValue, HudBachHoSpec.MineSize, Ink, false, TextAnchor.MiddleRight,
                new Rect(mineValue.x + dw, mineValue.y + dh, mineValue.width, mineValue.height));
            Btn(f, L.T("common.button.refresh"), true, new Rect(refresh.x + dw / 2, refresh.y + dh, refresh.width, refresh.height),
                () => UiKit.Toast(f, L.T("common.error.not_connected")));
        }

        /// <param name="dw">dọc: danh sách hẹp hơn ngang (<see cref="HudBachHoSpec.Portrait"/>); cột cấp và sát thương giữ khoảng cách tới mép phải.</param>
        static void BossRow(RectTransform list, int i, HudState.BossRow r, float dw = 0)
        {
            bool top3 = i < BossRowSpec.TopRanks;
            Image row = UiKit.Image("Row " + i, list, top3 ? UiColor.Of(HudColorSpec.BossTopRow) : UiColor.Of(HudColorSpec.BossRow));
            row.raycastTarget = false;
            HudUi.Put(row.rectTransform, BossRowSpec.X, BossRowSpec.Top + BossRowSpec.Step * i, BossRowSpec.W + dw, BossRowSpec.H);
            Color rank = i == 0 ? Color.red : i == 1 ? Color.blue : i == 2 ? UiColor.Of(Palette.Gdx.Orange) : Color.black;
            Label(row.transform, "Rank", (i + 1).ToString(), BossRowSpec.Size, rank, true, TextAnchor.MiddleCenter, BossRowSpec.Rank);
            Label(row.transform, "Name", r.Name, BossRowSpec.Size, Color.black, false,
                TextAnchor.MiddleLeft, BossRowSpec.Name);
            Rect level = BossRowSpec.Level, damage = BossRowSpec.Damage;
            Label(row.transform, "Level", "Lv " + r.Level, BossRowSpec.Size, Color.black, false, TextAnchor.MiddleLeft,
                new Rect(level.x + dw, level.y, level.width, level.height));
            Label(row.transform, "Damage", Dots(r.Damage), BossRowSpec.Size, Color.black, false, TextAnchor.MiddleRight,
                new Rect(damage.x + dw, damage.y, damage.width, damage.height));
        }
    }
}
