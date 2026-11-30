using System;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using GuideBodySpec = Games.UI.Specs.HudGuideSpec.Body;
using GuideIconSpec = Games.UI.Specs.HudGuideSpec.Icon;
using GuideTopicSpec = Games.UI.Specs.HudGuideSpec.Topic;

namespace Games.UI.Screens
{
    [Serializable]
    public sealed class GuideData
    {
        public int version;
        public GuideTab[] tabs = new GuideTab[0];

        [Serializable] public sealed class GuideTab { public string name = ""; public GuideTopic[] topics = new GuideTopic[0]; }
        [Serializable] public sealed class GuideTopic { public string name = "", icon = ""; public GuideBlock[] blocks = new GuideBlock[0]; }
        [Serializable] public sealed class GuideIcon { public string icon = "", label = ""; }
        [Serializable] public sealed class GuideSide { public string heading = "", icon = "", text = ""; }

        [Serializable]
        public sealed class GuideBlock
        {
            public string text = "", figure = "", caption = "";
            public GuideIcon[] icons = new GuideIcon[0];
            public GuideSide[] side = new GuideSide[0];
        }

        static GuideData loaded;

        public static GuideData Load()
        {
            if (loaded != null) return loaded;
            try
            {
                TextAsset t = Resources.Load<TextAsset>(HudGuideSpec.Resource);
                loaded = t != null ? JsonUtility.FromJson<GuideData>(t.text) : null;
            }
            catch (Exception) { loaded = null; }
            return loaded ??= new GuideData();
        }

        public bool Empty => tabs == null || tabs.Length == 0;
    }

    sealed partial class HudWindows
    {
        public void Guide()
        {
            GuideData data = GuideData.Load();
            RectTransform screen = Begin("Guide", false);
            Image bg = Hu.Img(screen, "Background", HudFrameSpec.FullScreen.Background, 0, 0, HudStageSpec.Width, HudStageSpec.Height);
            bg.raycastTarget = true;
            UiKit.Stretch(bg.rectTransform);
            var cover = bg.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = HudFrameSpec.FullScreen.Aspect;
            RectTransform fitter = Hu.Fill(screen, "Fit");
            fitter.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
            RectTransform root = Hu.Node(fitter, "Page", 0, 0, HudStageSpec.Width, HudStageSpec.Height, Edge.C);
            const float W = HudStageSpec.Width;
            Image plate = Hu.Nine(root, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (W - HudGuideSpec.PlateW) / 2, HudGuideSpec.PlateTop,
                HudGuideSpec.PlateW, HudGuideSpec.PlateH);
            Hu.Txt(plate.transform, "Title", "Cẩm nang", HudGuideSpec.TitleSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, HudGuideSpec.PlateW,
                HudGuideSpec.PlateH, Edge.TL, HudFontSpec.Outline, Color.black);
            Image close = Hu.Img(root, "Close", HudFrameSpec.Dialog.Close, HudGuideSpec.CloseRect);
            Hu.Click(close, Close);

            if (data.Empty)
            {
                Panel(root, "Detail", HudGuideSpec.Empty);
                Label(root, "Empty", "Không có nội dung Cẩm nang.", HudGuideSpec.EmptySize, UiColor.Of(Palette.Gray), false, TextAnchor.MiddleCenter,
                    HudGuideSpec.Empty);
                return;
            }

            float listW = Mathf.Min(HudGuideSpec.ListMaxW, (int)(HudGuideSpec.ContentW * HudGuideSpec.ListRatio)),
                bodyW = HudGuideSpec.ContentW - listW - HudGuideSpec.Gap;
            const float top = HudGuideSpec.Top, h = HudGuideSpec.BodyH, pad = HudGuideSpec.Pad;
            Panel(root, "TopicsBg", pad, top, listW, h);
            Panel(root, "BodyBg", pad + listW + HudGuideSpec.Gap, top, bodyW, h);
            RectTransform topics = Scroll(root, "Topics", pad, top, listW, h, out ScrollRect topicScroll);
            RectTransform body = Scroll(root, "Body", pad + listW + HudGuideSpec.Gap, top, bodyW, h, out ScrollRect bodyScroll);

            int tab = 0;
            void ShowTopic(int k)
            {
                Clear(body);
                GuideData.GuideTopic topic = data.tabs[tab].topics[k];
                for (int i = 0; i < topics.childCount; i++)
                    if (topics.GetChild(i).GetComponent<Image>() is Image card)
                        card.sprite = Hu.Sliced(i == k ? HudGroupASpec.RowCardSelected : HudGroupASpec.RowCard, HudGroupASpec.RowCardSlice);
                float y = GuideBody(body, topic, bodyW - HudGuideSpec.BodyInset);
                ContentHeight(body, Mathf.Max(h, y + HudGuideSpec.BodyBottomPad));
                bodyScroll.verticalNormalizedPosition = 1;
            }

            void ShowTab(int t)
            {
                tab = t;
                Clear(topics);
                GuideData.GuideTopic[] list = data.tabs[t].topics;
                for (int i = 0; i < list.Length; i++)
                {
                    int k = i;
                    Image row = Card(topics, "Topic " + i, HudGroupASpec.RowCard, GuideTopicSpec.X, GuideTopicSpec.Top + GuideTopicSpec.Step * i,
                        listW - GuideTopicSpec.Inset, GuideTopicSpec.H);
                    GuideIconImage(row.transform, "Icon", list[i].icon, GuideTopicSpec.IconX, GuideTopicSpec.IconY, GuideTopicSpec.IconSize);
                    Label(row.transform, "Name", list[i].name, GuideTopicSpec.NameSize, Ink, true, TextAnchor.MiddleLeft, GuideTopicSpec.NameX, 0,
                        listW - GuideTopicSpec.Inset - GuideTopicSpec.NameInset, GuideTopicSpec.H);
                    Hu.Click(row, () => ShowTopic(k)).transition = Selectable.Transition.None;
                }
                ContentHeight(topics, Mathf.Max(h, GuideTopicSpec.ContentPad + GuideTopicSpec.Step * list.Length));
                topicScroll.verticalNormalizedPosition = 1;
                if (list.Length > 0) ShowTopic(0);
                else Clear(body);
            }

            string[] names = new string[data.tabs.Length];
            for (int i = 0; i < names.Length; i++) names[i] = data.tabs[i].name;
            float tabsW = HudGuideSpec.TabStep * names.Length - HudGuideSpec.TabGap;
            TabRow(root, "Tabs", names, 0, Mathf.Max(pad, (W - tabsW) / 2), HudGuideSpec.TabY, Mathf.Min(tabsW, HudGuideSpec.ContentW), HudGuideSpec.TabH,
                HudGuideSpec.TabW, HudGuideSpec.TabGap, ShowTab);
            ShowTab(0);
        }

        static readonly Color GuideBodyInk = UiColor.Of(Palette.Hud.GuideBody);

        static float GuideBody(RectTransform body, GuideData.GuideTopic topic, float w)
        {
            const float x = GuideBodySpec.X;
            Hu.Txt(body, "Title", topic.name, GuideBodySpec.TitleSize, Ink, true, TextAnchor.MiddleLeft, x, GuideBodySpec.TitleY, w, GuideBodySpec.TitleH);
            Image line = UiKit.Image("Rule", body, UiColor.Of(HudColorSpec.GuideRule));
            line.raycastTarget = false;
            Hu.Put(line.rectTransform, x, GuideBodySpec.RuleY, w, GuideBodySpec.RuleH);
            Image diamond = UiKit.Image("RuleDiamond", body, UiColor.Of(HudColorSpec.GuideDiamond));
            diamond.raycastTarget = false;
            Hu.Put(diamond.rectTransform, x + w / 2 - GuideBodySpec.DiamondSize / 2, GuideBodySpec.DiamondY, GuideBodySpec.DiamondSize, GuideBodySpec.DiamondSize);
            diamond.rectTransform.localRotation = Quaternion.Euler(0, 0, GuideBodySpec.DiamondAngle);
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
                    const float cw = GuideBodySpec.IconCell;
                    y += GuideBodySpec.IconsTop;
                    for (int i = 0; i < block.icons.Length; i++)
                    {
                        float ix = GuideBodySpec.IconX0 - GuideBodySpec.IconLabelInset + cw * (i % perRow), iy = y + GuideBodySpec.IconRowStep * (i / perRow);
                        GuideIconImage(body, "Icon " + b + "." + i, block.icons[i].icon, ix + (cw - size) / 2, iy, size);
                        Hu.Txt(body, "IconLabel " + b + "." + i, block.icons[i].label, GuideBodySpec.IconLabelSize, Ink, true, TextAnchor.MiddleCenter,
                            ix + GuideBodySpec.IconLabelInset, iy + GuideBodySpec.IconLabelDy, GuideBodySpec.IconLabelW, GuideBodySpec.IconLabelH);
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
                                Hu.Txt(body, "SideHeading " + b + "." + i, side.heading, GuideBodySpec.SideHeadingSize, Ink, true, TextAnchor.MiddleLeft,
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
            Text t = Hu.Para(parent, name, text, GuideBodySpec.TextSize, GuideBodyInk, false, TextAnchor.UpperLeft, x, y, w, GuideBodySpec.LineH);
            return y + WrapHeight(t, x, y, w);
        }

        internal static float WrapHeight(Text t, float x, float y, float w)
        {
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Hu.Put(t.rectTransform, x, y, w * GuideBodySpec.WrapRatio, GuideBodySpec.LineH);
            float h = Mathf.Max(GuideBodySpec.LineH, t.preferredHeight / HudStageSpec.Scale + GuideBodySpec.WrapPad);
            Hu.Put(t.rectTransform, x, y, w, h);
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
            Sprite sprite = null;
            if (Hu.Art != null)
                switch (kind)
                {
                    case GuideIconSpec.Art: sprite = Hu.Art.Get(GuideIconSpec.ArtPrefix + arg); break;
                    case GuideIconSpec.Chess: sprite = Hu.Art.Cell(HudAutoSpec.Pieces.Prefix + arg, HudAutoSpec.Pieces.Cells, 0); break;
                    case GuideIconSpec.Element:
                        sprite = int.TryParse(arg, out int e) ? Hu.Art.Cell(HudGroupASpec.Elements, HudGroupASpec.ElementCells, e) : null; break;
                    case GuideIconSpec.Skill: sprite = Hu.Art.Get(GuideIconSpec.BattleSkill); break;
                }
            Image img = UiKit.Image(name, parent, sprite != null ? Color.white : new Color(1, 1, 1, 0), sprite);
            img.preserveAspect = true;
            img.raycastTarget = false;
            Hu.Put(img.rectTransform, x, y, size, size);
            return img;
        }
    }
}
