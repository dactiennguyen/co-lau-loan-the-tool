using System;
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

        Action _chatRefill;

        /// <summary>Có tin mới (<see cref="WorldHud.Hear"/>): vẽ lại danh sách của cửa sổ Trò chuyện đang mở, giữ chữ đang gõ.</summary>
        public void ChatChanged()
        {
            if (Current == "World") _chatRefill?.Invoke();
        }

        public void Chat(int channel)
        {
            HudState s = _hud.State;
            RectTransform f = Dialog("World", "Trò chuyện", ChatSpec.Box);
            const float l = ChatSpec.ListX, w = ChatSpec.ListW;
            Image list = Panel(f, "List", l, ChatSpec.ListY, w, ChatSpec.ListH);
            RectTransform rows = Scroll(list.transform, "Rows", ChatSpec.RowsX, ChatSpec.RowsY, w - ChatSpec.RowsInset, ChatSpec.RowsH, out ScrollRect scroll);
            Text empty = Label(list.transform, "Empty", "Chưa có tin nhắn nào.", ChatSpec.EmptySize, Color.black, false, TextAnchor.MiddleCenter,
                0, ChatSpec.EmptyY, w, ChatSpec.ListH);
            RectTransform bar = Hu.Node(f, "Bar", ChatSpec.BarX, ChatSpec.BarY, w, ChatSpec.BarH);
            InputField input = Field(f, "Input", "", ChatSpec.InputMax, l, ChatSpec.InputY, ChatSpec.InputW, ChatSpec.InputH, HudCommonSpec.Field.Background,
                HudCommonSpec.Field.Slice);
            if (input.placeholder is Text phText) { phText.color = HudColorSpec.Gdx.DarkGray; phText.fontSize = Mathf.RoundToInt(ChatSpec.FontSize * HudStageSpec.Scale); }
            input.textComponent.fontSize = Mathf.RoundToInt(ChatSpec.FontSize * HudStageSpec.Scale);
            int shown = channel;
            Btn(f, "Gửi", true, ChatSpec.Send, () => Send());

            _chatRefill = () => Fill(shown, true);

            void Fill(int k, bool keepInput = false)
            {
                shown = k;
                Clear(rows);
                Clear(bar);
                float y = 0;
                int n = 0;
                foreach (HudState.ChatLine line in s.ChatLines)
                {
                    if (k != HudState.ChatAll && line.Channel != k) continue;
                    if (k == HudState.ChatAll && s.HideWorldChat && line.Channel == HudState.ChatWorld) continue;
                    string ch = line.Channel >= 0 && line.Channel < HudState.ChatChannels.Length ? HudState.ChatChannels[line.Channel] : "";
                    string c = ColorUtility.ToHtmlStringRGB(ChannelColor(line.Channel));
                    string who = string.IsNullOrEmpty(line.Name) ? "" : $"<color=#{Palette.Chat.Name:x6}>{NoTags(line.Name)}</color>: ";
                    Text t = Hu.Para(rows, "Line " + n, $"<color=#{c}>[{ch}]</color> {who}{NoTags(line.Text)}", ChatSpec.FontSize, Ink, false,
                        TextAnchor.UpperLeft, ChatSpec.LineX, y, w - ChatSpec.LineInset, ChatSpec.LineH);
                    float hgt = WrapHeight(t, ChatSpec.LineX, y, w - ChatSpec.LineInset);
                    if (k == HudState.ChatPrivate && line.PeerId != 0)
                    {
                        // "Chọn một tin riêng để trả lời": chạm tin thì mở hộp "Chat với X" (cách game gốc chọn tin: chưa đo).
                        long peer = line.PeerId;
                        string peerName = line.PeerName;
                        t.raycastTarget = true;
                        Hu.Click(t, () => WhisperBox(f, peer, peerName)).transition = Selectable.Transition.None;
                    }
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
                    HudState.ChatWorld => $"Chat thế giới mất {s.WorldChatPrice} lượng / tin",
                    HudState.ChatClan => "Nhập để chat sứ quân",
                    HudState.ChatPrivate => "Chọn một tin riêng để trả lời",
                    _ => "Kênh Hệ thống chỉ để xem; chọn một kênh để chat",
                };
                if (!keepInput) input.text = "";
                if (input.placeholder is Text ph) ph.text = hint;
                input.interactable = k == HudState.ChatNear || k == HudState.ChatWorld || k == HudState.ChatClan;
                if (k == HudState.ChatWorld)
                {
                    Image box = Hu.Img(bar, "HideWorld", s.HideWorldChat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, 0, 0, ChatSpec.CheckSize, ChatSpec.CheckSize);
                    Hu.Txt(bar, "HideWorldLabel", "Ẩn chat thế giới trên màn chơi", ChatSpec.CheckLabelSize, Ink, true, TextAnchor.MiddleLeft,
                        ChatSpec.CheckLabel);
                    Hu.Click(box, () => { s.HideWorldChat = !s.HideWorldChat; Hu.SetSprite(box, s.HideWorldChat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off); });
                }
            }

            void Send()
            {
                string text = input.text.Trim();
                if (!input.interactable) return;
                if (text.Length == 0) { UiKit.Toast(f, "Chưa nhập nội dung chat."); return; }
                string error = _hud.Say(shown, text);
                if (!string.IsNullOrEmpty(error)) UiKit.Toast(f, error);
                else input.text = "";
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

        internal static Color ChannelColor(int channel) => channel switch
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
