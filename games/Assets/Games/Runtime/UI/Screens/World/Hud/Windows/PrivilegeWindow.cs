using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Privilege;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using InfoSpec = Games.UI.Specs.HudPrivilegeSpec.Info;
using RowSpec = Games.UI.Specs.HudPrivilegeSpec.Row;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class PrivilegeWindow : HudWindowBase
    {
        public PrivilegeWindow(HudWindows host) : base(host) { }

        // docs/app/hud-windows.md#đặc-quyền-comgesqfn
        public void Open()
        {
            RectTransform screen = Begin("Privilege", false);
            Image bg = UiKit.Img(screen, "Background", HudFrameSpec.FullScreen.Background, 0, 0, HudStageSpec.Width, HudStageSpec.Height);
            bg.raycastTarget = true;
            UiKit.Stretch(bg.rectTransform);
            AspectRatioFitter cover = bg.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = HudFrameSpec.FullScreen.Aspect;
            // Dọc (HudPrivilegeSpec.Portrait, HudBaoDienSpec.Portrait): trang cỡ stage dọc thật, không thu cả trang ngang 1068 × 500.
            bool portrait = StageMode.Portrait;
            (int sw, int sh) = portrait ? StageSize.Current() : ((int)HudStageSpec.Width, (int)HudStageSpec.Height);
            RectTransform fitter = UiKit.Fill(screen, "Fit");
            fitter.gameObject.AddComponent<HudFitWidth>().width = sw;
            RectTransform root = portrait ? UiKit.Node(fitter, "Page", 0, 0, sw, sh) : UiKit.Node(fitter, "Page", 0, 0, sw, sh, Edge.C);
            Rect plateRect = portrait
                ? new Rect(HudBaoDienSpec.Portrait.PlateX(sw), HudBaoDienSpec.PlateRect.y, HudBaoDienSpec.PlateRect.width, HudBaoDienSpec.PlateRect.height)
                : HudBaoDienSpec.PlateRect;
            Image plate = UiKit.Nine(root, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, plateRect);
            UiKit.Txt(plate.transform, "Title", PrivilegeSpec.Title, TextStyle.Heading(HudBaoDienSpec.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline, UiColor.Of(Palette.Hud.TitleStroke)), HudBaoDienSpec.Title);
            string[] names = { PrivilegeSpec.TabRecharge, PrivilegeSpec.TabBaoDien };
            float tab0 = portrait ? HudBaoDienSpec.Portrait.Tab0X(sw) : HudBaoDienSpec.TabX;
            for (int i = 0; i < names.Length; i++)
            {
                bool bao = i == 1;
                Tab(root, names[i], i == 0, tab0 + HudBaoDienSpec.TabStep * i, HudBaoDienSpec.TabY, HudBaoDienSpec.TabW, HudBaoDienSpec.TabH,
                    () => { if (bao) Host.BaoDien(); });
            }
            Image close = UiKit.Img(root, "Close", HudFrameSpec.Dialog.Close, portrait ? HudBaoDienSpec.Portrait.Close(sw) : HudBaoDienSpec.CloseRect);
            UiKit.Click(close, Close);
            PrivilegePanel(root, Hud.State.Privilege.Program, portrait, sw, sh);
        }

        static void PrivilegePanel(RectTransform root, PrivilegeState.PrivilegeProgram p, bool portrait = false, float sw = 0, float sh = 0)
        {
            const float pad = HudPrivilegeSpec.Pad, top = HudPrivilegeSpec.Top;
            float h = HudPrivilegeSpec.BodyH, contentW = HudPrivilegeSpec.ContentW;
            float infoW = HudPrivilegeSpec.InfoW(contentW), infoH = h;
            float listX = pad + infoW + HudPrivilegeSpec.Gap, listY = top, listW = contentW - infoW - HudPrivilegeSpec.Gap, listH = h;
            if (portrait)
            {
                contentW = infoW = listW = HudPrivilegeSpec.Portrait.ContentW(sw);
                h = HudPrivilegeSpec.Portrait.BodyH(sh);
                infoH = HudPrivilegeSpec.Portrait.InfoH;
                listX = pad;
                listY = HudPrivilegeSpec.Portrait.ListY;
                listH = HudPrivilegeSpec.Portrait.ListH(sh);
            }
            Image info = Panel(root, "Info", pad, top, infoW, infoH);
            Panel(root, "ListBg", listX, listY, listW, listH);
            const float inset = HudPrivilegeSpec.PanelInset;
            RectTransform list = Scroll(root, "List", listX + inset, listY + inset, listW - 2 * inset, listH - 2 * inset, out ScrollRect scroll);
            float bottomY = top + h + HudPrivilegeSpec.BottomGap;
            bool loaded = p != null && p.Open && p.ProgressLoaded;
            Button all = Btn(root, PrivilegeSpec.ClaimAll, true, pad + contentW - HudPrivilegeSpec.ClaimAllW, bottomY,
                HudPrivilegeSpec.ClaimAllW, HudPrivilegeSpec.BottomH, null);
            all.gameObject.SetActive(loaded);
            if (p == null || !p.Open || p.Milestones.Count == 0)
            {
                string message = p == null ? PrivilegeSpec.Loading : !p.Open ? PrivilegeSpec.NoProgram : PrivilegeSpec.NoMilestones;
                UiKit.Txt(list, "Empty", message, TextStyle.Body(HudPrivilegeSpec.EmptySize, UiColor.Of(Palette.Gray), TextAnchor.MiddleCenter), 0, 0,
                    listW - 2 * inset, listH - 2 * inset);
                if (p != null && p.Open) PrivilegeInfo(info.rectTransform, p, infoW - 2 * inset);
                return;
            }
            var states = new List<int>();
            foreach (WelfareState.Milestone m in p.Milestones) states.Add(m.State);
            all.interactable = PrivilegeRules.AnyClaimable(states);
            PrivilegeInfo(info.rectTransform, p, infoW - 2 * inset);
            float rowW = listW - 2 * inset, y = 0;
            for (int i = 0; i < p.Milestones.Count; i++)
            {
                PrivilegeRow(list, i, p.Milestones[i], loaded, 0, y, rowW);
                y += RowSpec.H + RowSpec.Gap;
            }
            ContentHeight(list, Mathf.Max(listH - 2 * inset, y));
            scroll.verticalNormalizedPosition = 1;
        }

        static void PrivilegeInfo(RectTransform info, PrivilegeState.PrivilegeProgram p, float w)
        {
            const float x = HudPrivilegeSpec.PanelInset;
            float y = HudPrivilegeSpec.PanelInset;
            y = PrivilegeLine(info, "Name", p.Name, InfoSpec.TitleSize, UiColor.Of(Palette.Navy), true, x, y, w);
            y += InfoSpec.DescGap;
            y = PrivilegeLine(info, "Progress", PrivilegeRules.Progress(p.Progress), InfoSpec.DescSize, UiColor.Of(Palette.Orange), true, x, y, w);
            var needs = new List<int>();
            var states = new List<int>();
            foreach (WelfareState.Milestone m in p.Milestones) { needs.Add(m.Need); states.Add(m.State); }
            if (needs.Count > 0)
            {
                y += InfoSpec.BarGap;
                (float fill, string text) bar = PrivilegeRules.Bar(p.Progress, needs);
                UiKit.Img(info, "BarTrough", InfoSpec.Trough, x, y, InfoSpec.BarW, InfoSpec.BarH);
                Image f = UiKit.Img(info, "BarFill", InfoSpec.Fill, x, y + InfoSpec.FillDy, InfoSpec.BarW, InfoSpec.BarH - 2 * InfoSpec.FillDy);
                f.type = Image.Type.Filled;
                f.fillMethod = Image.FillMethod.Horizontal;
                f.fillAmount = bar.fill;
                UiKit.Txt(info, "BarText", bar.text, TextStyle.Heading(InfoSpec.BarTextSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), x, y, InfoSpec.BarW, InfoSpec.BarH);
                y += InfoSpec.BarH;
            }
            y += InfoSpec.EndGap;
            y = PrivilegeLine(info, "EndsAt", PrivilegeRules.EndsAt(p.EndsAt), InfoSpec.EndSize, UiColor.Of(Palette.Gray), false, x, y, w);
            y += InfoSpec.StatusGap;
            bool claimable = PrivilegeRules.AnyClaimable(states);
            PrivilegeLine(info, "Status", PrivilegeRules.Status(claimable), InfoSpec.StatusSize, UiColor.Of(claimable ? Palette.DarkGreen : Palette.Gray), false,
                x, y, w);
        }

        static float PrivilegeLine(RectTransform parent, string name, string text, float size, Color color, bool azuki, float x, float y, float w)
        {
            Text t = UiKit.Txt(parent, name, text, TextStyle.Body(size, color, TextAnchor.UpperLeft).Wrapped(), x, y, w, InfoSpec.LineH);
            if (azuki) Azuki(t);
            t.verticalOverflow = VerticalWrapMode.Overflow;
            float lh = Mathf.Max(InfoSpec.LineH, t.preferredHeight / HudStageSpec.Scale);
            UiKit.Put(t.rectTransform, x, y, w, lh);
            return y + lh;
        }

        static void PrivilegeRow(RectTransform list, int index, WelfareState.Milestone m, bool loaded, float x, float y, float w)
        {
            Image card = UiKit.Nine(list, "Row " + index, RowSpec.Card, RowSpec.Slice, x, y, w, RowSpec.H);
            Transform t = card.transform;
            float inner = RowSpec.H - 2 * RowSpec.PadY;
            UiKit.Txt(t, "Need", PrivilegeRules.RowTitle(m.Need), TextStyle.Heading(RowSpec.TitleSize, UiColor.Of(Palette.Navy), TextAnchor.MiddleLeft), RowSpec.PadX,
                RowSpec.PadY, RowSpec.TitleW, inner);
            float stripX = RowSpec.PadX + RowSpec.TitleW, stripW = w - 2 * RowSpec.PadX - RowSpec.TitleW - RowSpec.StatusW;
            RectTransform strip = UiKit.Node(t, "Rewards", stripX, RowSpec.PadY + (inner - RowSpec.Cell) / 2, stripW, RowSpec.Cell);
            strip.gameObject.AddComponent<RectMask2D>();
            bool claimed = m.State == PrivilegeSpec.StateClaimed;
            for (int i = 0; i < m.Rewards.Count; i++)
            {
                WelfareState.Reward r = m.Rewards[i];
                ItemDef d = Items.Get(r.ItemId);
                RectTransform cell = UiKit.Node(strip, "Reward " + i, (RowSpec.Cell + RowSpec.CellGap) * i, 0, RowSpec.Cell, RowSpec.Cell);
                ItemCell(cell, "Item", r.Icon, r.Name, r.Quantity, d != null && d.stack > 1, r.Locked, 0, 0, RowSpec.Cell);
                if (claimed) Tint(cell, RowSpec.Dim);
            }
            if (!loaded) return;
            float sx = w - RowSpec.PadX - RowSpec.StatusW, sy = RowSpec.PadY + (inner - RowSpec.StatusH) / 2;
            if (m.State == PrivilegeSpec.StateReady)
                Btn(t, PrivilegeSpec.Claim, true, sx, sy, RowSpec.StatusW, RowSpec.StatusH, null);
            else if (claimed && HudArt.Current != null && HudArt.Current.Get(RowSpec.Stamp) != null)
                UiKit.Img(t, "Claimed", RowSpec.Stamp, sx + (RowSpec.StatusW - RowSpec.StampW) / 2, sy + (RowSpec.StatusH - RowSpec.StampH) / 2,
                    RowSpec.StampW, RowSpec.StampH).raycastTarget = false;
            else if (claimed)
                UiKit.Txt(t, "Status", PrivilegeSpec.Claimed, TextStyle.Body(RowSpec.NotReachedSize, UiColor.Of(Palette.DarkGreen), TextAnchor.MiddleCenter), sx, sy,
                    RowSpec.StatusW, RowSpec.StatusH);
            else
                UiKit.Txt(t, "Status", PrivilegeSpec.NotReached, TextStyle.Body(RowSpec.NotReachedSize, UiColor.Of(Palette.Gray), TextAnchor.MiddleCenter), sx, sy,
                    RowSpec.StatusW, RowSpec.StatusH);
        }
    }
}
