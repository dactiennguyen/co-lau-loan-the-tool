using System;
using System.Collections.Generic;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ChatSpec = Games.UI.Specs.HudWorldChatSpec;
using CommunitySpec = Games.UI.Specs.HudCommunitySpec;
using RankSpec = Games.UI.Specs.HudRankingSpec;
using MarketSpec = Games.UI.Specs.HudMarketSpec;
using GroupB = Games.UI.Specs.HudGroupBSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        const string Offline = "Chưa nối máy chủ";

        static readonly Color SqbGray = UiColor.Of(Palette.Gray), SqbRed = UiColor.Of(Palette.Red), SqbOrange = UiColor.Of(Palette.Orange),
            SqbTeal = UiColor.Of(Palette.DarkGreen), SqbPale = UiColor.Of(Palette.PaleBlue);
        static readonly Color GdxRed = Color.red;

        public bool OpenB(string name)
        {
            string[] welfare = { "welfare-online", "welfare-thanks", "welfare-groupbuy", null, "welfare-giftcode", "welfare-firstcharge" };
            string[] welfareTabs = { "Online", "Tri ân", "Mua chung", "Điểm danh", "Giftcode", "Nạp đầu" };
            int w = Array.IndexOf(welfare, name);
            if (w >= 0) { Welfare(); return Press("Fit/Window/" + welfareTabs[w]); }
            switch (name)
            {
                case "world": World(); return true;
                case "world-empty": hud.State.chatLines.Clear(); World(); return true;
                case "firstcharge": FirstCharge(); return true;
                case "welfare-calendar": Welfare(); return ScrollToEnd("Fit/Window/Page/Scroll");
                case "welfare-online-end": Welfare(); Press("Fit/Window/Online"); return ScrollToEnd("Fit/Window/Page/Scroll");
                case "chat-near": Chat(HudState.ChatNear); return true;
                case "community": Community(); return true;
                case "market": Market(); return true;
                case "market-sell": Market(); return Press("Frame/Content/Bán");
                case "market-selling": Market(); return Press("Frame/Content/Đang bán");
                case "ranking": Ranking(); return true;
                case "guide": Guide(); return true;
            }
            if (name.StartsWith("ranking-") && int.TryParse(name.Substring("ranking-".Length), out int r))
            {
                hud.State.rankTab = r;
                Ranking();
                return true;
            }
            if (name.StartsWith("guide-") && int.TryParse(name.Substring("guide-".Length), out int g) && g >= 0)
            {
                Guide();
                Transform tabs = current != null ? current.transform.Find("Fit/Page/Tabs/Content") : null;
                return tabs != null && g < tabs.childCount && Press(tabs.GetChild(g));
            }
            return false;
        }

        bool Press(string path) => current != null && Press(current.transform.Find(path));

        bool ScrollToEnd(string path)
        {
            int cut = path.LastIndexOf('/');
            Transform parent = current != null ? current.transform.Find(path.Substring(0, cut)) : null;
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

        static InputField Field(Transform parent, string name, string placeholder, int max, float x, float y, float w, float h,
            string bgKey = HudGroupASpec.Field.Background, float slice = HudGroupASpec.Field.Slice)
        {
            var style = new InputStyle
            {
                sprite = Hu.Art != null ? Hu.Art.Sliced(bgKey, slice, slice, slice, slice) : null,
                pixelsPerUnitMultiplier = HudArt.Density(bgKey) / HudStageSpec.Scale,
                font = Hu.Art != null ? Hu.Art.body : null,
                fontSize = Mathf.RoundToInt(HudGroupASpec.Field.FontSize * HudStageSpec.Scale),
                text = Ink,
                placeholder = HudColorSpec.Gdx.DarkGray,
                caret = Ink,
                padding = new Vector2(HudGroupASpec.Field.PadX * HudStageSpec.Scale, HudGroupASpec.Field.PadY * HudStageSpec.Scale),
                transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input(name, parent, placeholder, InputKind.Text, max, style);
            Hu.Put((RectTransform)input.transform, x, y, w, h);
            return input;
        }

        static Image[] TabRow(Transform parent, string name, string[] labels, int active, float x, float y, float w, float h,
            float tabW, float gap, Action<int> pick)
        {
            RectTransform view = Hu.Node(parent, name, x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            float total = labels.Length * tabW + (labels.Length - 1) * gap;
            content.sizeDelta = new Vector2(Mathf.Max(total, w) * HudStageSpec.Scale, h * HudStageSpec.Scale);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = total > w;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var tabs = new Image[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(content, labels[i], i == active, (tabW + gap) * i, 0, tabW, h, () =>
                {
                    for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == k);
                    pick?.Invoke(k);
                });
            }
            return tabs;
        }

        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject child = t.GetChild(i).gameObject;
                child.transform.SetParent(null, false);
                UnityEngine.Object.Destroy(child);
            }
        }

        static void VBar(ScrollRect scroll, float viewW, float viewH)
        {
            Transform view = scroll.transform;
            const float barW = GroupB.VScroll.Width;
            Image track = Hu.Nine(view, "VScroll", GroupB.VScroll.Track, GroupB.VScroll.Slice, viewW - barW, 0, barW, viewH);
            track.raycastTarget = true;
            Image knob = Hu.Nine(track.transform, "Knob", GroupB.VScroll.Knob, GroupB.VScroll.Slice, 0, 0, barW, GroupB.VScroll.KnobH);
            var rt = knob.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 1); rt.offsetMin = rt.offsetMax = Vector2.zero;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = rt;
            bar.targetGraphic = knob;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.transition = Selectable.Transition.None;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        static Text Azuki(Text t)
        {
            if (Hu.Art != null && Hu.Art.title != null) t.font = Hu.Art.title;
            return t;
        }

        static string NoTags(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("<", "<​");

        static void ItemCell(Transform parent, string name, int icon, string label, int quantity, bool locked, float x, float y, float size)
        {
            Image cell = Card(parent, name, HudGroupASpec.RowCard, x, y, size, size);
            if (icon >= 0)
                Hu.Img(cell.transform, "Icon", ItemArtSpec.KeyPrefix + icon, size * GroupB.ItemCell.IconInset, size * GroupB.ItemCell.IconInset,
                    size * GroupB.ItemCell.IconScale, size * GroupB.ItemCell.IconScale);
            else
                Hu.Para(cell.transform, "Name", label, GroupB.ItemCell.NameSize, Muted, false, TextAnchor.MiddleCenter, GroupB.ItemCell.NamePad,
                    GroupB.ItemCell.NamePad, size - 2 * GroupB.ItemCell.NamePad, size - 2 * GroupB.ItemCell.NamePad);
            if (quantity > 1)
                Hu.Txt(cell.transform, "Qty", Dots(quantity), GroupB.ItemCell.QuantitySize, Color.white, true, TextAnchor.LowerRight, 0, 0,
                    size - GroupB.ItemCell.QuantityInsetX, size - GroupB.ItemCell.QuantityInsetY, Edge.TL, HudFontSpec.Outline, Color.black);
            if (locked) Hu.Img(cell.transform, "Lock", GroupB.ItemCell.Lock, GroupB.ItemCell.LockRect);
        }

        static Image IconTab(Transform parent, string label, string icon, bool active, float x, float y, float w, float h, Action click,
            float iconSize = GroupB.IconTab.IconSize)
        {
            Image tab = Tab(parent, label, active, x, y, w, h, click);
            Text t = tab.transform.Find("Label").GetComponent<Text>();
            float tw = t.preferredWidth / HudStageSpec.Scale, total = iconSize + GroupB.IconTab.Gap + tw, x0 = (w - total) / 2;
            Hu.Img(tab.transform, "Icon", icon, x0, (h - iconSize) / 2, iconSize, iconSize);
            Hu.Put(t.rectTransform, x0 + iconSize + GroupB.IconTab.Gap, 0, tw + GroupB.IconTab.LabelPad, h);
            t.alignment = TextAnchor.MiddleLeft;
            return tab;
        }

        public void World() => Chat(HudState.ChatWorld);

        public void Chat(int channel)
        {
            HudState s = hud.State;
            RectTransform f = Dialog("World", "Trò chuyện", ChatSpec.Box);
            const float L = ChatSpec.ListX, W = ChatSpec.ListW;
            Image list = Panel(f, "List", L, ChatSpec.ListY, W, ChatSpec.ListH);
            RectTransform rows = Scroll(list.transform, "Rows", ChatSpec.RowsX, ChatSpec.RowsY, W - ChatSpec.RowsInset, ChatSpec.RowsH, out ScrollRect scroll);
            Text empty = Label(list.transform, "Empty", "Chưa có tin nhắn nào.", ChatSpec.EmptySize, Color.black, false, TextAnchor.MiddleCenter,
                0, ChatSpec.EmptyY, W, ChatSpec.ListH);
            RectTransform bar = Hu.Node(f, "Bar", ChatSpec.BarX, ChatSpec.BarY, W, ChatSpec.BarH);
            InputField input = Field(f, "Input", "", ChatSpec.InputMax, L, ChatSpec.InputY, ChatSpec.InputW, ChatSpec.InputH, HudGroupASpec.Field.Background,
                HudGroupASpec.Field.Slice);
            if (input.placeholder is Text phText) { phText.color = HudColorSpec.Gdx.DarkGray; phText.fontSize = Mathf.RoundToInt(ChatSpec.FontSize * HudStageSpec.Scale); }
            input.textComponent.fontSize = Mathf.RoundToInt(ChatSpec.FontSize * HudStageSpec.Scale);
            int shown = channel;
            Btn(f, "Gửi", true, ChatSpec.Send, () => Send());

            void Fill(int k)
            {
                shown = k;
                Clear(rows);
                Clear(bar);
                float y = 0;
                int n = 0;
                foreach (HudState.ChatLine line in s.chatLines)
                {
                    if (k != HudState.ChatAll && line.channel != k) continue;
                    if (k == HudState.ChatAll && s.hideWorldChat && line.channel == HudState.ChatWorld) continue;
                    string ch = line.channel >= 0 && line.channel < HudState.ChatChannels.Length ? HudState.ChatChannels[line.channel] : "";
                    string c = ColorUtility.ToHtmlStringRGB(ChannelColor(line.channel));
                    string who = string.IsNullOrEmpty(line.name) ? "" : $"<color=#{Palette.Chat.Name:x6}>{NoTags(line.name)}</color>: ";
                    Text t = Hu.Para(rows, "Line " + n, $"<color=#{c}>[{ch}]</color> {who}{NoTags(line.text)}", ChatSpec.FontSize, Ink, false,
                        TextAnchor.UpperLeft, ChatSpec.LineX, y, W - ChatSpec.LineInset, ChatSpec.LineH);
                    float hgt = WrapHeight(t, ChatSpec.LineX, y, W - ChatSpec.LineInset);
                    y += hgt + ChatSpec.LineGap;
                    n++;
                }
                empty.gameObject.SetActive(n == 0);
                ContentHeight(rows, Mathf.Max(ChatSpec.RowsH, y));
                scroll.verticalNormalizedPosition = 0;
                string hint = k switch
                {
                    HudState.ChatAll => "Tab Chung chỉ để xem; chọn một kênh để chat",
                    HudState.ChatNear => "Nhập để chat lân cận",
                    HudState.ChatWorld => $"Chat thế giới mất {s.worldChatPrice} lượng / tin",
                    HudState.ChatClan => "Nhập để chat sứ quân",
                    HudState.ChatPrivate => "Chọn một tin riêng để trả lời",
                    _ => "Kênh Hệ thống chỉ để xem; chọn một kênh để chat",
                };
                input.text = "";
                if (input.placeholder is Text ph) ph.text = hint;
                input.interactable = k == HudState.ChatNear || k == HudState.ChatWorld || k == HudState.ChatClan;
                if (k == HudState.ChatWorld)
                {
                    Image box = Hu.Img(bar, "HideWorld", s.hideWorldChat ? HudGroupASpec.Check.On : HudGroupASpec.Check.Off, 0, 0, ChatSpec.CheckSize, ChatSpec.CheckSize);
                    Hu.Txt(bar, "HideWorldLabel", "Ẩn chat thế giới trên màn chơi", ChatSpec.CheckLabelSize, Ink, true, TextAnchor.MiddleLeft,
                        ChatSpec.CheckLabel);
                    Hu.Click(box, () => { s.hideWorldChat = !s.hideWorldChat; Hu.SetSprite(box, s.hideWorldChat ? HudGroupASpec.Check.On : HudGroupASpec.Check.Off); });
                }
            }

            void Send()
            {
                string text = input.text.Trim();
                if (!input.interactable) return;
                if (text.Length == 0) { UiKit.Toast(f, "Chưa nhập nội dung chat."); return; }
                if (shown == HudState.ChatNear)
                {
                    s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatNear, name = hud.Character != null ? hud.Character.name : "", text = text });
                    hud.AddChat("Lân cận", hud.Character != null ? hud.Character.name : "", text);
                    Fill(shown);
                }
                else UiKit.Toast(f, Offline);
            }

            string[] icons = ChatSpec.ChannelIcons;
            var tabs = new Image[HudState.ChatChannels.Length];
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                tabs[i] = IconTab(f, HudState.ChatChannels[i], icons[i], i == channel, ChatSpec.TabX + ChatSpec.TabStep * i, ChatSpec.TabY,
                    ChatSpec.TabW, ChatSpec.TabH, () =>
                {
                    for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == k);
                    Fill(k);
                });
            }
            Fill(channel);
        }

        static Color ChannelColor(int channel) => channel switch
        {
            HudState.ChatAll => UiColor.Of(Palette.Chat.Near),
            HudState.ChatNear => UiColor.Of(Palette.Chat.Near),
            HudState.ChatWorld => UiColor.Of(Palette.Chat.World),
            HudState.ChatClan => UiColor.Of(Palette.Chat.Clan),
            HudState.ChatPrivate => UiColor.Of(Palette.Chat.Private),
            _ => UiColor.Of(Palette.Chat.Other),
        };

        public void Community()
        {
            HudState s = hud.State;
            const int cols = CommunitySpec.Columns;
            int rows = Mathf.Max(1, (s.socialLinks.Count + cols - 1) / cols);
            float h = CommunitySpec.BaseH + (rows - 1) * CommunitySpec.RowStep;
            RectTransform f = Dialog("Community", "Cộng đồng", CommunitySpec.BoxX, (HudStageSpec.Height - h) / 2 - CommunitySpec.BoxRaise,
                CommunitySpec.BoxW, h);
            for (int i = 0; i < s.socialLinks.Count; i++)
            {
                HudState.SocialLink link = s.socialLinks[i];
                float cx = CommunitySpec.FirstCenterX + CommunitySpec.CellW * (i % cols), y = CommunitySpec.FirstY + CommunitySpec.RowStep * (i / cols);
                Image hit = Hu.Hit(f, "Link " + i, cx - CommunitySpec.CellW / 2, y, CommunitySpec.CellW, CommunitySpec.CellH);
                (string label, string icon) = SocialStyle(link.type);
                Hu.Img(hit.transform, "Icon", icon, CommunitySpec.Icon);
                Label(hit.transform, "Label", string.IsNullOrEmpty(link.name) ? label : link.name, CommunitySpec.LabelSize, Ink, true,
                    TextAnchor.MiddleCenter, CommunitySpec.Label);
                string url = link.url;
                Hu.Click(hit, () => { if (!string.IsNullOrEmpty(url)) Application.OpenURL(url); }).transition = Selectable.Transition.None;
            }
        }

        static (string, string) SocialStyle(int type) => type switch
        {
            CommunitySpec.TypeFanpage => ("Fanpage", CommunitySpec.FanpageIcon),
            CommunitySpec.TypeGroup => ("Nhóm Facebook", CommunitySpec.GroupIcon),
            CommunitySpec.TypeZalo => ("Zalo", CommunitySpec.ZaloIcon),
            _ => ("Cộng đồng", CommunitySpec.OtherIcon),
        };

        public void Ranking()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("Ranking", "Bảng xếp hạng", RankSpec.Box);
            Panel(f, "List", RankSpec.List);
            Label(f, "HeadRank", "Hạng", RankSpec.HeadSize, Ink, true, TextAnchor.MiddleCenter, RankSpec.HeadRank);
            Label(f, "HeadName", "Tên nhân vật", RankSpec.HeadSize, Ink, true, TextAnchor.MiddleCenter, RankSpec.HeadName);
            Text headValue = Label(f, "HeadValue", "", RankSpec.HeadSize, Ink, true, TextAnchor.MiddleCenter, RankSpec.HeadValue);
            RectTransform rows = Scroll(f, "Rows", RankSpec.Rows, out ScrollRect scroll);
            VBar(scroll, RankSpec.Rows.width, RankSpec.Rows.height);
            Text empty = Label(f, "Empty", "Chưa có dữ liệu xếp hạng.", RankSpec.EmptySize, Ink, false, TextAnchor.MiddleCenter, RankSpec.Empty);
            Image mine = Card(f, "Mine", HudGroupASpec.RowCardSelected, RankSpec.Mine);

            void Fill(int k)
            {
                s.rankTab = k;
                Clear(rows);
                Clear(mine.transform);
                HudState.RankTab tab = k < s.rankTabs.Count ? s.rankTabs[k] : null;
                headValue.text = tab != null ? tab.column : "";
                HudState.RankList data = k < s.rankLists.Count ? s.rankLists[k] : null;
                int n = data != null ? data.rows.Count : 0;
                for (int i = 0; i < n; i++)
                {
                    Image row = Card(rows, "Row " + i, HudGroupASpec.RowCard, 0, RankSpec.RowTop + RankSpec.RowStep * i, RankSpec.RowW, RankSpec.RowH);
                    RankCells(row.transform, data.rows[i].rank, data.rows[i].name, data.rows[i].reachedAt, data.rows[i].value);
                }
                empty.gameObject.SetActive(n == 0);
                ContentHeight(rows, Mathf.Max(RankSpec.Rows.height, RankSpec.ContentPad + RankSpec.RowStep * n));
                scroll.verticalNormalizedPosition = 1;
                if (data == null || data.myRank < 0)
                    Label(mine.transform, "None", "Bạn chưa có tên trong bảng", RankSpec.EmptySize, Ink, false, TextAnchor.MiddleCenter, 0, 0,
                        RankSpec.RowW, RankSpec.RowH);
                else
                    RankCells(mine.transform, data.myRank, hud.Character != null ? hud.Character.name : "", data.myReachedAt, data.myValue);
            }

            string[] names = new string[s.rankTabs.Count];
            for (int i = 0; i < names.Length; i++) names[i] = s.rankTabs[i].name;
            int start = Mathf.Clamp(s.rankTab, 0, Mathf.Max(0, names.Length - 1));
            Rect tabs = RankSpec.Tabs;
            TabRow(f, "Tabs", names, start, tabs.x, tabs.y, tabs.width, tabs.height, RankSpec.TabW, RankSpec.TabGap, Fill);
            Fill(start);
        }

        static void RankCells(Transform row, int rank, string name, long reachedAt, int value)
        {
            bool medal = rank >= 1 && rank <= RankSpec.Row.MedalCount;
            if (medal)
            {
                Hu.Img(row, "Medal", RankSpec.Row.MedalPrefix + rank, RankSpec.Row.Medal);
                Azuki(Hu.Txt(row, "Rank", rank.ToString(), RankSpec.Row.MedalRankSize, Color.white, true, TextAnchor.MiddleCenter, RankSpec.Row.MedalRank,
                    Edge.TL, HudFontSpec.Outline, Color.black));
            }
            else Azuki(Label(row, "Rank", rank.ToString(), RankSpec.Row.RankSize, Color.black, false, TextAnchor.MiddleCenter, RankSpec.Row.Rank));
            bool time = reachedAt > 0;
            Label(row, "Name", NoTags(name), RankSpec.Row.NameSize, Ink, false, TextAnchor.MiddleCenter, RankSpec.Row.NameX,
                time ? RankSpec.Row.NameTimedY : 0, RankSpec.Row.NameW, time ? RankSpec.Row.NameTimedH : RankSpec.RowH);
            if (time) Label(row, "At", "Đạt lúc " + AtText(reachedAt), RankSpec.Row.AtSize, HudColorSpec.Gdx.Gray, false, TextAnchor.MiddleCenter, RankSpec.Row.At);
            Label(row, "Value", value.ToString(), RankSpec.Row.ValueSize, HudColorSpec.Gdx.DarkGray, false, TextAnchor.MiddleCenter, RankSpec.Row.Value);
        }

        static string AtText(long ms) =>
            DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(TimeSpan.FromHours(RankSpec.UtcOffsetHours)).ToString(RankSpec.AtFormat);

        public void Market()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("Market", "Chợ trời", MarketSpec.Box);
            RectTransform page = Hu.Node(f, "Page", 0, 0, MarketSpec.Box.width, MarketSpec.Box.height);

            void Show(int tab)
            {
                Clear(page);
                if (tab == 0) MarketBuy(page, s);
                else if (tab == 1) MarketSell(page, s);
                else MarketSelling(page, s);
                Money(page, HudGroupASpec.Xu, Dots(s.xu), MarketSpec.Money.XuX);
                Money(page, HudGroupASpec.XuLock, Dots(s.xuLock), MarketSpec.Money.XuLockX);
                Money(page, HudGroupASpec.Gold, Dots(s.luong), MarketSpec.Money.GoldX);
            }

            string[] names = { "Mua", "Bán", "Đang bán" };
            var tabs = new Image[names.Length];
            string[] icons = MarketSpec.TabIcons;
            float[] tw = MarketSpec.TabW;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                tabs[i] = IconTab(f, names[i], icons[i], i == 0, MarketSpec.TabX + MarketSpec.TabStep * i, MarketSpec.TabY, tw[i], MarketSpec.TabH,
                    () => { for (int j = 0; j < names.Length; j++) SetTab(tabs[j], j == k); Show(k); }, MarketSpec.TabIconSize);
            }
            Show(0);
        }

        static void Money(Transform parent, string icon, string value, float x)
        {
            Image pill = Hu.Nine(parent, "Money " + icon, HudGroupASpec.MoneyBox, HudGroupASpec.MoneyBoxSlice, x, MarketSpec.Money.Y, MarketSpec.Money.W,
                MarketSpec.Money.H);
            Hu.Img(pill.transform, "Icon", icon, MarketSpec.Money.Icon);
            Hu.Txt(pill.transform, "Value", value, MarketSpec.Money.ValueSize, Color.black, false, TextAnchor.MiddleLeft, MarketSpec.Money.Value);
        }

        static void ChipRow(Transform parent, string[] labels, int active, float x, float y, float w, float h, float chipW, float step, Action<int> pick)
        {
            RectTransform view = Hu.Node(parent, "Categories", x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            float total = step * (labels.Length - 1) + chipW;
            content.sizeDelta = new Vector2(Mathf.Max(total, w) * HudStageSpec.Scale, h * HudStageSpec.Scale);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = total > w;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var chips = new Image[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                chips[i] = Hu.Nine(content, labels[i], i == active ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Gray, HudFrameSpec.Button.Slice, step * i, 0, chipW, h);
                Hu.Txt(chips[i].transform, "Label", labels[i], MarketSpec.Chips.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, chipW, h,
                    Edge.TL, HudFontSpec.Outline, Color.black);
                Hu.Click(chips[i], () =>
                {
                    for (int j = 0; j < chips.Length; j++)
                        chips[j].sprite = Hu.Sliced(j == k ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Gray, HudFrameSpec.Button.Slice);
                    pick?.Invoke(k);
                });
            }
        }

        void MarketBuy(RectTransform page, HudState s)
        {
            var cats = new string[s.marketCategories.Count];
            for (int i = 0; i < cats.Length; i++) cats[i] = s.marketCategories[i].name;
            if (cats.Length > 0)
            {
                Rect r = MarketSpec.Chips.Row;
                ChipRow(page, cats, Mathf.Clamp(s.marketCategory, 0, cats.Length - 1), r.x, r.y, r.width, r.height, MarketSpec.Chips.ChipW,
                    MarketSpec.Chips.Step, k => { s.marketCategory = k; UiKit.Toast(page, Offline); });
            }
            MarketList(page, s.marketItems, MarketSpec.BuyTop, MarketSpec.BuyH, "Chưa có vật phẩm nào.");
            PageRow(page, s);
        }

        void PageRow(RectTransform page, HudState s)
        {
            Label(page, "PageNo", $"Trang {s.marketPage}/{Mathf.Max(1, s.marketPages)}", MarketSpec.Pages.NumberSize, GdxRed, false,
                TextAnchor.MiddleCenter, MarketSpec.Pages.Number);
            if (s.marketPage > 1)
            {
                Image prev = Hu.Img(page, "Prev", MarketSpec.Pages.Arrow, MarketSpec.Pages.Prev);
                Hu.FlipX(prev.rectTransform);
                Hu.Click(prev, () => UiKit.Toast(page, Offline));
            }
            if (s.marketPage < s.marketPages)
                Hu.Click(Hu.Img(page, "Next", MarketSpec.Pages.Arrow, MarketSpec.Pages.Next), () => UiKit.Toast(page, Offline));
            Btn(page, "Làm mới", true, MarketSpec.Pages.Refresh, () => UiKit.Toast(page, Offline));
        }

        void MarketSell(RectTransform page, HudState s)
        {
            Label(page, "Prompt", "Chọn vật phẩm trong hành trang để rao bán", MarketSpec.Sell.PromptSize, GroupInk, false, TextAnchor.MiddleLeft,
                MarketSpec.Sell.Prompt);
            Panel(page, "Bag", MarketSpec.Sell.Bag);
            const float cell = MarketSpec.Sell.Cell, step = MarketSpec.Sell.Step;
            int cols = (int)((MarketSpec.Sell.GridW - 2 * MarketSpec.Sell.GridPad + MarketSpec.Sell.CellGap) / step);
            int slots = Mathf.Max(s.bagOpen, MarketSpec.Sell.MinSlots);
            for (int i = 0; i < slots; i++)
            {
                float x = MarketSpec.Sell.GridX + MarketSpec.Sell.GridPad + step * (i % cols),
                    y = MarketSpec.Sell.GridY + MarketSpec.Sell.GridTopPad + step * (i / cols);
                if (i < s.bagOpen) Card(page, "Slot " + i, HudGroupASpec.RowCard, x, y, cell, cell);
                else Hu.Img(page, "Slot " + i, GroupB.SlotLocked, x, y, cell, cell);
            }
        }

        void MarketSelling(RectTransform page, HudState s)
        {
            MarketList(page, s.marketSelling, MarketSpec.SellingTop, MarketSpec.SellingH, "Bạn chưa ký gửi vật phẩm nào.", true);
            PageRow(page, s);
        }

        void MarketList(RectTransform page, List<HudState.MarketItem> items, float top, float h, string emptyText, bool mine = false)
        {
            const float x = MarketSpec.List.X, w = MarketSpec.List.W;
            const int cols = MarketSpec.List.Columns;
            Panel(page, "List", x, top, w, h);
            RectTransform rows = Scroll(page, "Rows", x, top, w, h, out ScrollRect listScroll);
            VBar(listScroll, w, h);
            listScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            if (items.Count == 0) Label(page, "Empty", emptyText, MarketSpec.List.EmptySize, Color.black, false, TextAnchor.MiddleCenter, x, top, w, h);
            for (int i = 0; i < items.Count; i++)
            {
                HudState.MarketItem it = items[i];
                Image row = Card(rows, "Item " + i, HudGroupASpec.RowCard, i % cols == 0 ? MarketSpec.List.LeftX : MarketSpec.List.RightX,
                    MarketSpec.List.Top + MarketSpec.List.Step * (i / cols), MarketSpec.List.CardW, MarketSpec.List.CardH);
                ItemCell(row.transform, "Cell", it.icon, it.name, it.quantity, false, MarketSpec.List.CellX, MarketSpec.List.CellY, MarketSpec.List.CellSize);
                Label(row.transform, "Name", it.name, MarketSpec.List.TextSize, Ink, false, TextAnchor.MiddleLeft, MarketSpec.List.Name);
                Text price = Label(row.transform, "Price", "Giá: " + Dots(it.price), MarketSpec.List.TextSize, GdxRed, false, TextAnchor.MiddleLeft,
                    MarketSpec.List.Price);
                Hu.Img(row.transform, "Xu", HudGroupASpec.Xu, MarketSpec.List.Price.x + price.preferredWidth / HudStageSpec.Scale + MarketSpec.List.XuGap,
                    MarketSpec.List.XuY, MarketSpec.List.XuW, MarketSpec.List.XuH);
                string time = mine && string.IsNullOrEmpty(it.timeLeft) ? "Hết hạn, sẽ về hộp thư" : it.timeLeft;
                Label(row.transform, "Time", time, MarketSpec.List.TextSize, SqbOrange, false, TextAnchor.MiddleRight, MarketSpec.List.Time);
                if (mine) Btn(row.transform, "Rút về", false, MarketSpec.List.Withdraw, () => UiKit.Toast(page, Offline));
            }
            ContentHeight(rows, Mathf.Max(h, MarketSpec.List.ContentPad + MarketSpec.List.Step * ((items.Count + cols - 1) / cols)));
        }
    }
}
