using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ChatSpec = Games.UI.Specs.HudWorldChatSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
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
            InputField input = Field(f, "Input", "", ChatSpec.InputMax, L, ChatSpec.InputY, ChatSpec.InputW, ChatSpec.InputH, HudCommonSpec.Field.Background,
                HudCommonSpec.Field.Slice);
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
                    Image box = Hu.Img(bar, "HideWorld", s.hideWorldChat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, 0, 0, ChatSpec.CheckSize, ChatSpec.CheckSize);
                    Hu.Txt(bar, "HideWorldLabel", "Ẩn chat thế giới trên màn chơi", ChatSpec.CheckLabelSize, Ink, true, TextAnchor.MiddleLeft,
                        ChatSpec.CheckLabel);
                    Hu.Click(box, () => { s.hideWorldChat = !s.hideWorldChat; Hu.SetSprite(box, s.hideWorldChat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off); });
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
    }
}
