using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using BossRowSpec = Games.UI.Specs.HudBachHoSpec.Row;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class BachHoWindow : HudWindowBase
    {
        public BachHoWindow(HudWindows host) : base(host) { }

        public void Open()
        {
            HudState s = Hud.State;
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
            UiKit.Txt(f, "Status", s.BachHo.Status, TextStyle.Body(HudBachHoSpec.StatusSize, Ink, TextAnchor.MiddleCenter), Wide(HudBachHoSpec.Status));
            UiKit.Txt(f, "Session", s.BachHo.Session, TextStyle.Body(HudBachHoSpec.SessionSize, UiColor.Of(Palette.Gdx.DarkGray), TextAnchor.MiddleCenter), Wide(HudBachHoSpec.Session));
            UiKit.Txt(f, "Killer", s.BachHo.Killer, TextStyle.Body(HudBachHoSpec.KillerSize, UiColor.Of(Palette.Red), TextAnchor.MiddleCenter), Wide(HudBachHoSpec.Killer));
            Text info = UiKit.Txt(f, "TierInfo", "", TextStyle.Body(HudBachHoSpec.TierInfoSize, UiColor.Of(Palette.Gdx.DarkGray), TextAnchor.MiddleCenter), Wide(HudBachHoSpec.TierInfo));
            Rect listRect = new Rect(HudBachHoSpec.List.x, HudBachHoSpec.List.y, HudBachHoSpec.List.width + dw, HudBachHoSpec.List.height + dh);
            Panel(f, "List", listRect);
            RectTransform list = Scroll(f, "Rows", listRect, out ScrollRect scroll);
            void Fill(int tier)
            {
                list.ClearChildren();
                info.text = s.BachHo.TierInfo.Length > tier ? s.BachHo.TierInfo[tier] : "";
                List<BachHoState.BossRow> rows = s.BachHo.Tiers.Length > tier ? s.BachHo.Tiers[tier] : new List<BachHoState.BossRow>();
                for (int i = 0; i < rows.Count; i++) BossRow(list, i, rows[i], dw);
                ContentHeight(list, Mathf.Max(listRect.height, BossRowSpec.Top + BossRowSpec.Step * rows.Count));
                scroll.verticalNormalizedPosition = 1;
            }
            new TabStrip(HudBachHoSpec.Tiers, (i, click) => Tab(f, L.F("bachho.tab.tier", ("tier", i + 1)), i == s.BachHo.Tier,
                HudBachHoSpec.TabX + HudBachHoSpec.TabStep * i, HudBachHoSpec.TabY, HudBachHoSpec.TabW, HudBachHoSpec.TabH, click), SetTab, Fill);
            Fill(s.BachHo.Tier);
            Rect mine = HudBachHoSpec.Mine, mineValue = HudBachHoSpec.MineValue, refresh = HudBachHoSpec.Refresh;
            UiKit.Txt(f, "Mine", s.BachHo.Mine, TextStyle.Body(HudBachHoSpec.MineSize, Ink, TextAnchor.MiddleLeft),
                new Rect(mine.x, mine.y + dh, mine.width + dw, mine.height));
            UiKit.Txt(f, "MineValue", s.BachHo.MineValue, TextStyle.Body(HudBachHoSpec.MineSize, Ink, TextAnchor.MiddleRight),
                new Rect(mineValue.x + dw, mineValue.y + dh, mineValue.width, mineValue.height));
            Btn(f, L.T("common.button.refresh"), true, new Rect(refresh.x + dw / 2, refresh.y + dh, refresh.width, refresh.height),
                () => UiKit.Toast(f, L.T("common.error.not_connected")));
        }

        /// <param name="dw">dọc: danh sách hẹp hơn ngang (<see cref="HudBachHoSpec.Portrait"/>); cột cấp và sát thương giữ khoảng cách tới mép phải.</param>
        static void BossRow(RectTransform list, int i, BachHoState.BossRow r, float dw = 0)
        {
            bool top3 = i < BossRowSpec.TopRanks;
            Image row = UiKit.Image("Row " + i, list, top3 ? UiColor.Of(HudColorSpec.BossTopRow) : UiColor.Of(HudColorSpec.BossRow));
            row.raycastTarget = false;
            UiKit.Put(row.rectTransform, BossRowSpec.X, BossRowSpec.Top + BossRowSpec.Step * i, BossRowSpec.W + dw, BossRowSpec.H);
            Color rank = i == 0 ? Color.red : i == 1 ? Color.blue : i == 2 ? UiColor.Of(Palette.Gdx.Orange) : Color.black;
            UiKit.Txt(row.transform, "Rank", (i + 1).ToString(), TextStyle.Heading(BossRowSpec.Size, rank, TextAnchor.MiddleCenter), BossRowSpec.Rank);
            UiKit.Txt(row.transform, "Name", r.Name, TextStyle.Body(BossRowSpec.Size, Color.black, TextAnchor.MiddleLeft), BossRowSpec.Name);
            Rect level = BossRowSpec.Level, damage = BossRowSpec.Damage;
            UiKit.Txt(row.transform, "Level", "Lv " + r.Level, TextStyle.Body(BossRowSpec.Size, Color.black, TextAnchor.MiddleLeft),
                new Rect(level.x + dw, level.y, level.width, level.height));
            UiKit.Txt(row.transform, "Damage", Dots(r.Damage), TextStyle.Body(BossRowSpec.Size, Color.black, TextAnchor.MiddleRight),
                new Rect(damage.x + dw, damage.y, damage.width, damage.height));
        }
    }
}
