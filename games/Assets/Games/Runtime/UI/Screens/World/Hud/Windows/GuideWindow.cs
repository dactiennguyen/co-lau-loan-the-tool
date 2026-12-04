using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using GuideBodySpec = Games.UI.Specs.HudGuideSpec.Body;
using GuideIconSpec = Games.UI.Specs.HudGuideSpec.Icon;
using GuideTopicSpec = Games.UI.Specs.HudGuideSpec.Topic;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Guide()
        {
            _hud.WorldSource?.OpenedPanel(Games.Core.Quest.Panels.Guide);
            var data = GuideData.Load();
            RectTransform screen = Begin("Guide", false);
            Image bg = UiKit.Img(screen, "Background", HudFrameSpec.FullScreen.Background, 0, 0, HudStageSpec.Width, HudStageSpec.Height);
            bg.raycastTarget = true;
            UiKit.Stretch(bg.rectTransform);
            AspectRatioFitter cover = bg.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = HudFrameSpec.FullScreen.Aspect;
            (int sw, int sh) = StageSize.Current();
            bool portrait = StageMode.Portrait;
            float inset = portrait ? 0 : StageSize.SafeInset();
            RectTransform fitter = UiKit.Fill(screen, "Fit");
            fitter.gameObject.AddComponent<HudFitWidth>().width = sw;
            RectTransform root = UiKit.Node(fitter, "Page", 0, 0, sw, sh);
            float w = sw;
            Image plate = UiKit.Nine(root, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (w - HudGuideSpec.PlateW) / 2, HudGuideSpec.PlateTop,
                HudGuideSpec.PlateW, HudGuideSpec.PlateH);
            UiKit.Txt(plate.transform, "Title", L.T("guide.window.title"), TextStyle.Heading(HudGuideSpec.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, HudGuideSpec.PlateW,
                HudGuideSpec.PlateH);
            Image close = UiKit.Img(root, "Close", HudFrameSpec.Dialog.Close, portrait ? HudGuideSpec.Portrait.CloseRect(w) : HudGuideSpec.CloseRect(w));
            UiKit.Click(close, Close);

            if (data.Empty)
            {
                Rect empty = HudGuideSpec.Empty(w, sh, inset);
                Panel(root, "Detail", empty);
                UiKit.Txt(root, "Empty", L.T("guide.window.empty"), TextStyle.Body(HudGuideSpec.EmptySize, UiColor.Of(Palette.Gray), TextAnchor.MiddleCenter),
                    empty);
                return;
            }

            float contentW = HudGuideSpec.ContentW(w, inset), listW = HudGuideSpec.ListW(contentW),
                bodyW = contentW - listW - HudGuideSpec.Gap, h = HudGuideSpec.BodyH(sh), pad = inset + HudGuideSpec.Pad;
            const float top = HudGuideSpec.Top;
            // Dọc (HudGuideSpec.Portrait): danh sách trên (W − 24) × 240, nội dung dưới cùng rộng; ngang: hai cột cạnh nhau.
            float listH = h, bodyX = pad + listW + HudGuideSpec.Gap, bodyY = top;
            if (portrait)
            {
                listW = bodyW = HudGuideSpec.Portrait.ContentW(w);
                listH = HudGuideSpec.Portrait.ListH;
                h = HudGuideSpec.Portrait.BodyH(sh);
                bodyX = pad;
                bodyY = HudGuideSpec.Portrait.BodyY;
            }
            Panel(root, "TopicsBg", pad, top, listW, listH);
            Panel(root, "BodyBg", bodyX, bodyY, bodyW, h);
            RectTransform topics = Scroll(root, "Topics", pad, top, listW, listH, out ScrollRect topicScroll);
            RectTransform body = Scroll(root, "Body", bodyX, bodyY, bodyW, h, out ScrollRect bodyScroll);

            int tab = 0;
            void ShowTopic(int k)
            {
                body.ClearChildren(detach: true);
                GuideData.GuideTopic topic = data.tabs[tab].topics[k];
                for (int i = 0; i < topics.childCount; i++)
                    if (topics.GetChild(i).GetComponent<Image>() is Image card)
                        card.sprite = UiKit.Sliced(i == k ? HudCommonSpec.RowCardSelected : HudCommonSpec.RowCard, HudCommonSpec.RowCardSlice);
                float y = GuideBody(body, topic, bodyW - HudGuideSpec.BodyInset);
                ContentHeight(body, Mathf.Max(h, y + HudGuideSpec.BodyBottomPad));
                bodyScroll.verticalNormalizedPosition = 1;
            }

            void ShowTab(int t)
            {
                tab = t;
                topics.ClearChildren(detach: true);
                GuideData.GuideTopic[] list = data.tabs[t].topics;
                for (int i = 0; i < list.Length; i++)
                {
                    int k = i;
                    Image row = Card(topics, "Topic " + i, HudCommonSpec.RowCard, GuideTopicSpec.X, GuideTopicSpec.Top + GuideTopicSpec.Step * i,
                        listW - GuideTopicSpec.Inset, GuideTopicSpec.H);
                    GuideIconImage(row.transform, "Icon", list[i].icon, GuideTopicSpec.IconX, GuideTopicSpec.IconY, GuideTopicSpec.IconSize);
                    UiKit.Txt(row.transform, "Name", list[i].name, TextStyle.Heading(GuideTopicSpec.NameSize, Ink, TextAnchor.MiddleLeft), GuideTopicSpec.NameX, 0,
                        listW - GuideTopicSpec.Inset - GuideTopicSpec.NameInset, GuideTopicSpec.H);
                    UiKit.Click(row, () => ShowTopic(k)).transition = Selectable.Transition.None;
                }
                ContentHeight(topics, Mathf.Max(listH, GuideTopicSpec.ContentPad + GuideTopicSpec.Step * list.Length));
                topicScroll.verticalNormalizedPosition = 1;
                if (list.Length > 0) ShowTopic(0);
                else body.ClearChildren(detach: true);
            }

            string[] names = new string[data.tabs.Length];
            for (int i = 0; i < names.Length; i++) names[i] = data.tabs[i].name;
            float tabsW = HudGuideSpec.TabStep * names.Length - HudGuideSpec.TabGap;
            if (portrait)
                TabRow(root, "Tabs", names, 0, HudGuideSpec.Portrait.TabX(w, tabsW), HudGuideSpec.TabY, Mathf.Min(tabsW, w), HudGuideSpec.TabH,
                    HudGuideSpec.TabW, HudGuideSpec.TabGap, ShowTab);
            else
                TabRow(root, "Tabs", names, 0, Mathf.Max(HudGuideSpec.Pad, (w - tabsW) / 2), HudGuideSpec.TabY, Mathf.Min(tabsW, w - 2 * HudGuideSpec.Pad), HudGuideSpec.TabH,
                    HudGuideSpec.TabW, HudGuideSpec.TabGap, ShowTab);
            ShowTab(0);
        }

        static readonly Color GuideBodyInk = UiColor.Of(Palette.Hud.GuideBody);

        static float GuideBody(RectTransform body, GuideData.GuideTopic topic, float w)
        {
            const float x = GuideBodySpec.X;
            UiKit.Txt(body, "Title", topic.name, TextStyle.Heading(GuideBodySpec.TitleSize, Ink, TextAnchor.MiddleLeft), x, GuideBodySpec.TitleY, w, GuideBodySpec.TitleH);
            UiKit.Img(body, "Rule", GuideBodySpec.Rule, x, GuideBodySpec.RuleY + (GuideBodySpec.RuleH - GuideBodySpec.RuleImageH) / 2, w,
                GuideBodySpec.RuleImageH).raycastTarget = false;
            UiKit.Img(body, "RuleGem", GuideBodySpec.Gem, Mathf.Floor(x + w / 2 - GuideBodySpec.GemW / 2 + 0.5f),
                GuideBodySpec.RuleY + (GuideBodySpec.RuleH - GuideBodySpec.GemH) / 2, GuideBodySpec.GemW, GuideBodySpec.GemH).raycastTarget = false;
            float y = GuideBodySpec.Start;
            for (int b = 0; b < topic.blocks.Length; b++)
            {
                GuideData.GuideBlock block = topic.blocks[b];
                if (!string.IsNullOrEmpty(block.text))
                    y = GuideText(body, "Text " + b, block.text, x, y, w + GuideBodySpec.TextExtra) + GuideBodySpec.BlockGap;
                if (block.icons != null && block.icons.Length > 0)
                {
                    const int perRow = GuideBodySpec.IconsPerRow;
                    const float size = GuideBodySpec.IconSize;
                    float cw = StageMode.Portrait ? HudGuideSpec.Portrait.IconCell(w) : GuideBodySpec.IconCell;
                    float labelW = GuideBodySpec.IconLabelW - (GuideBodySpec.IconCell - cw);
                    y += GuideBodySpec.IconsTop;
                    for (int i = 0; i < block.icons.Length; i++)
                    {
                        float ix = GuideBodySpec.IconX0 - GuideBodySpec.IconLabelInset + cw * (i % perRow), iy = y + GuideBodySpec.IconRowStep * (i / perRow);
                        GuideIconImage(body, "Icon " + b + "." + i, block.icons[i].icon, ix + (cw - size) / 2, iy, size);
                        UiKit.Txt(body, "IconLabel " + b + "." + i, block.icons[i].label, TextStyle.Heading(GuideBodySpec.IconLabelSize, Ink, TextAnchor.MiddleCenter),
                            ix + GuideBodySpec.IconLabelInset, iy + GuideBodySpec.IconLabelDy, labelW, GuideBodySpec.IconLabelH);
                    }
                    y += GuideBodySpec.IconRowStep * ((block.icons.Length + perRow - 1) / perRow) + GuideBodySpec.BlockGap;
                }
                if (!string.IsNullOrEmpty(block.figure))
                {
                    const float fig = GuideBodySpec.Figure;
                    float fy = y;
                    GuideIconImage(body, "Figure " + b, block.figure, x, fy, fig);
                    float cy = fy + fig + GuideBodySpec.FigureGap;
                    if (!string.IsNullOrEmpty(block.caption))
                        cy = GuideText(body, "Caption " + b, block.caption, x, cy, fig) + GuideBodySpec.BlockGap;
                    float sy = fy, sx = x + fig + GuideBodySpec.SideGap, sw = w - fig - GuideBodySpec.SideGap;
                    if (block.side != null)
                        for (int i = 0; i < block.side.Length; i++)
                        {
                            GuideData.GuideSide side = block.side[i];
                            if (!string.IsNullOrEmpty(side.heading))
                            {
                                GuideIconImage(body, "SideIcon " + b + "." + i, side.icon, sx, sy, GuideBodySpec.SideIcon);
                                UiKit.Txt(body, "SideHeading " + b + "." + i, side.heading, TextStyle.Heading(GuideBodySpec.SideHeadingSize, Ink, TextAnchor.MiddleLeft),
                                    sx + GuideBodySpec.SideHeadingDx, sy, sw - GuideBodySpec.SideHeadingDx, GuideBodySpec.SideIcon);
                                sy += GuideBodySpec.SideStep;
                            }
                            if (!string.IsNullOrEmpty(side.text)) sy = GuideText(body, "Side " + b + "." + i, side.text, sx, sy, sw) + GuideBodySpec.BlockGap;
                        }
                    y = Mathf.Max(cy, sy) + GuideBodySpec.FigureBottomGap;
                }
            }
            return y;
        }

        static float GuideText(RectTransform parent, string name, string text, float x, float y, float w)
        {
            bool bullet = text.StartsWith("- ");
            if (bullet && text.StartsWith("- **")) text = "**- " + text.Substring(4);
            text = Bold(text);
            Text t = UiKit.Txt(parent, name, text, TextStyle.Body(GuideBodySpec.TextSize, GuideBodyInk, TextAnchor.UpperLeft).Wrapped(), x, y, w, GuideBodySpec.LineH);
            return y + WrapHeight(t, x, y, w);
        }

        internal static float WrapHeight(Text t, float x, float y, float w)
        {
            t.verticalOverflow = VerticalWrapMode.Overflow;
            UiKit.Put(t.rectTransform, x, y, w * GuideBodySpec.WrapRatio, GuideBodySpec.LineH);
            float h = Mathf.Max(GuideBodySpec.LineH, t.preferredHeight / HudStageSpec.Scale + GuideBodySpec.WrapPad);
            UiKit.Put(t.rectTransform, x, y, w, h);
            return h;
        }

        static string Bold(string s)
        {
            var sb = new System.Text.StringBuilder();
            bool open = false;
            for (int i = 0; i < s.Length; i++)
            {
                if (i + 1 < s.Length && s[i] == '*' && s[i + 1] == '*') { sb.Append(open ? GuideBodySpec.BoldClose : GuideBodySpec.BoldOpen); open = !open; i++; }
                else sb.Append(s[i]);
            }
            if (open) sb.Append(GuideBodySpec.BoldClose);
            return sb.ToString();
        }

        static Image GuideIconImage(Transform parent, string name, string reference, float x, float y, float size)
        {
            string kind = reference ?? "", arg = "";
            int colon = kind.IndexOf(':');
            if (colon >= 0) { arg = kind.Substring(colon + 1); kind = kind.Substring(0, colon); }
            if (kind == GuideIconSpec.Chess && int.TryParse(arg, out int piece) && piece >= 0 && piece < GuideIconSpec.ChessCount)
                return PieceIcon.Put(parent, name, piece, x, y, size);
            Sprite sprite = HudArt.Current != null ? GuideIconSprite(HudArt.Current, kind, arg) : null;
            Image img = UiKit.Image(name, parent, sprite != null ? Color.white : new Color(1, 1, 1, 0), sprite);
            img.preserveAspect = true;
            img.raycastTarget = false;
            UiKit.Put(img.rectTransform, x, y, size, size);
            return img;
        }

        // docs/app/hud-windows.md#cẩm-nang
        internal static Sprite GuideIconSprite(HudArt art, string kind, string arg)
        {
            if (kind == GuideIconSpec.Art)
            {
                string key = GuideIconSpec.ArtKey(arg);
                return key != null ? art.Get(key) : null;
            }
            if (!int.TryParse(arg, out int n) || n < 0) return null;
            switch (kind)
            {
                case GuideIconSpec.Skill: return n < GuideIconSpec.SkillCells ? art.Cell(GuideIconSpec.Skills, GuideIconSpec.SkillCells, n) : null;
                case GuideIconSpec.Element: return n < GuideIconSpec.ElementCount ? art.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, n) : null;
                default: return null;
            }
        }
    }
}
