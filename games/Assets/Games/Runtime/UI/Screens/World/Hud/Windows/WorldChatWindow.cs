using System;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ChatSpec = Games.UI.Specs.HudWorldChatSpec;
using ChatPortrait = Games.UI.Specs.HudWorldChatSpec.Portrait;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class WorldChatWindow : HudWindowBase
    {
        Action _refill;

        public WorldChatWindow(HudWindows host) : base(host) { }

        /// <summary>Có tin mới (<see cref="WorldHud.Hear"/>): vẽ lại danh sách của cửa sổ Trò chuyện đang mở, giữ chữ đang gõ.</summary>
        public void Changed()
        {
            if (Current == "World") _refill?.Invoke();
        }

        public void Open(int channel)
        {
            HudState s = Hud.State;
            bool portrait = StageMode.Portrait;
            float stageH = StageSize.Current().h;
            RectTransform f;
            if (portrait)
            {
                (int sw, int sh) = StageSize.Current();
                f = Dialog("World", L.T("chat.window.title"), FromStage(HudPortraitDialogSpec.Box(ChatPortrait.W, ChatPortrait.H(stageH), sw, sh)));
            }
            else f = Dialog("World", L.T("chat.window.title"), ChatSpec.Box);
            ChatGeo g = ChatLayout(stageH);
            float l = g.X, w = g.W;
            float listH = g.ListH;
            Image list = Panel(f, "List", l, g.ListY, w, listH);
            float rowsW = g.RowsW;
            RectTransform rows = Scroll(list.transform, "Rows", g.RowsX, g.RowsY, rowsW, g.RowsH, out ScrollRect scroll);
            float rowsH = g.RowsH, lineW = rowsW - (ChatSpec.ListW - ChatSpec.RowsInset - (ChatSpec.ListW - ChatSpec.LineInset));
            Text empty = UiKit.Txt(list.transform, "Empty", L.T("chat.window.empty"), TextStyle.Body(ChatSpec.EmptySize, Color.black, TextAnchor.MiddleCenter),
                0, ChatSpec.EmptyY, w, listH);
            RectTransform bar = UiKit.Node(f, "Bar", g.BarX, g.BarY, w, g.BarH);
            InputField input = Field(f, "Input", "", ChatSpec.InputMax, l, g.InputY, g.InputW, g.InputH, HudCommonSpec.Field.Background,
                HudCommonSpec.Field.Slice);
            if (input.placeholder is Text phText) { phText.color = HudColorSpec.Gdx.DarkGray; phText.fontSize = Mathf.RoundToInt(ChatSpec.FontSize * HudStageSpec.Scale); }
            input.textComponent.fontSize = Mathf.RoundToInt(ChatSpec.FontSize * HudStageSpec.Scale);
            int shown = channel;
            UiKit.EnterSubmits(input, Btn(f, L.T("chat.window.send"), true, g.Send, () => Send()), keepTyping: true);

            _refill = () => Fill(shown, true);

            void Fill(int k, bool keepInput = false)
            {
                shown = k;
                rows.ClearChildren(detach: true);
                bar.ClearChildren(detach: true);
                float y = 0;
                int n = 0;
                foreach (ChatState.ChatLine line in s.Chat.Lines)
                {
                    if (k != ChatState.ChatAll && line.Channel != k) continue;
                    if (k == ChatState.ChatAll && s.Chat.HideWorld && line.Channel == ChatState.ChatWorld) continue;
                    string ch = ChatState.ChatChannelName(line.Channel);
                    string c = ColorUtility.ToHtmlStringRGB(ChannelColor(line.Channel));
                    string who = string.IsNullOrEmpty(line.Name) ? "" : $"<color=#{Palette.Chat.Name:x6}>{NoTags(line.Name)}</color>: ";
                    Text t = UiKit.Txt(rows, "Line " + n, $"<color=#{c}>[{ch}]</color> {who}{NoTags(line.Text)}", TextStyle.Body(ChatSpec.FontSize, Ink, TextAnchor.UpperLeft).Wrapped(), ChatSpec.LineX, y, lineW, ChatSpec.LineH);
                    float hgt = WrapHeight(t, ChatSpec.LineX, y, lineW);
                    if (k == ChatState.ChatPrivate && line.PeerId != 0)
                    {
                        // "Chọn một tin riêng để trả lời": chạm tin thì mở hộp "Chat với X" (cách game gốc chọn tin: chưa đo).
                        long peer = line.PeerId;
                        string peerName = line.PeerName;
                        t.raycastTarget = true;
                        UiKit.Click(t, () => Host.WhisperBox(f, peer, peerName)).transition = Selectable.Transition.None;
                    }
                    y += hgt + ChatSpec.LineGap;
                    n++;
                }
                empty.gameObject.SetActive(n == 0);
                ContentHeight(rows, Mathf.Max(rowsH, y));
                scroll.verticalNormalizedPosition = 0;
                string hint = k switch
                {
                    ChatState.ChatAll => L.T("chat.hint.all"),
                    ChatState.ChatNear => L.T("chat.hint.near"),
                    ChatState.ChatWorld => L.F("chat.hint.world", ("price", s.Chat.WorldPrice)),
                    ChatState.ChatClan => L.T("chat.hint.clan"),
                    ChatState.ChatPrivate => L.T("chat.hint.private"),
                    _ => L.T("chat.hint.system"),
                };
                if (!keepInput) input.text = "";
                if (input.placeholder is Text ph) ph.text = hint;
                input.interactable = k == ChatState.ChatNear || k == ChatState.ChatWorld || k == ChatState.ChatClan;
                if (k == ChatState.ChatWorld)
                {
                    float cs = g.CheckSize;
                    Image box = UiKit.Img(bar, "HideWorld", s.Chat.HideWorld ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, 0, g.CheckY, cs, cs);
                    // Dọc: nhãn của CheckBox là " Ẩn chat…" có dấu cách đầu (Frida P-chat-open.tw.log Label 44,169).
                    UiKit.Txt(bar, "HideWorldLabel", portrait ? " " + L.T("chat.window.hide_world") : L.T("chat.window.hide_world"), TextStyle.Heading(ChatSpec.CheckLabelSize, Ink, TextAnchor.MiddleLeft),
                        g.CheckLabel);
                    UiKit.Click(box, () => { s.Chat.HideWorld = !s.Chat.HideWorld; UiKit.SetSprite(box, s.Chat.HideWorld ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off); });
                }
            }

            void Send()
            {
                string text = input.text.Trim();
                if (!input.interactable) return;
                if (text.Length == 0) { UiKit.Toast(f, L.T("chat.window.empty_input")); return; }
                string error = Hud.Say(shown, text);
                if (!string.IsNullOrEmpty(error)) UiKit.Toast(f, error);
                else input.text = "";
            }

            string[] icons = ChatSpec.ChannelIcons;
            int count = ChatState.ChatChannels.Count;
            Transform tabParent = portrait ? TabScroll(f, l, ChatPortrait.TabsY, w, ChatPortrait.TabsH, ChatPortrait.TabStep * count - (ChatPortrait.TabStep - ChatPortrait.TabW)) : f;
            new TabStrip(count, (i, click) => IconTab(tabParent, ChatState.ChatChannels[i], icons[i], i == channel, g.TabX + g.TabStep * i, g.TabY, g.TabW, g.TabH,
                click), SetTab, k => Fill(k));
            Fill(channel);
        }

        /// <summary>Bố cục Trò chuyện theo hướng màn hình (<see cref="ChatLayout"/>); toạ độ trong khung cửa sổ.</summary>
        internal struct ChatGeo
        {
            public bool Portrait;
            public float X, W, ListY, ListH, RowsX, RowsY, RowsW, RowsH, BarX, BarY, BarH, InputY, InputW, InputH, CheckSize, CheckY;
            public Rect Send, CheckLabel;

            /// <summary>Tab kênh: khi dọc nằm trong hàng cuộn ngang (x từ 0), khi ngang thẳng trên khung.</summary>
            public float TabX, TabStep, TabY, TabW, TabH;
        }

        internal static ChatGeo ChatLayout(float stageH)
        {
            if (!StageMode.Portrait)
                return new ChatGeo
                {
                    X = ChatSpec.ListX, W = ChatSpec.ListW, ListY = ChatSpec.ListY, ListH = ChatSpec.ListH,
                    RowsX = ChatSpec.RowsX, RowsY = ChatSpec.RowsY, RowsW = ChatSpec.ListW - ChatSpec.RowsInset, RowsH = ChatSpec.RowsH,
                    BarX = ChatSpec.BarX, BarY = ChatSpec.BarY, BarH = ChatSpec.BarH, InputY = ChatSpec.InputY, InputW = ChatSpec.InputW, InputH = ChatSpec.InputH,
                    CheckSize = ChatSpec.CheckSize, CheckY = 0, Send = ChatSpec.Send, CheckLabel = ChatSpec.CheckLabel,
                    TabX = ChatSpec.TabX, TabStep = ChatSpec.TabStep, TabY = ChatSpec.TabY, TabW = ChatSpec.TabW, TabH = ChatSpec.TabH,
                };
            float l = ChatPortrait.X, w = ChatPortrait.ContentW, listH = ChatPortrait.ListH(stageH);
            float inputY = ChatPortrait.InputY(stageH), inputH = ChatPortrait.InputH;
            return new ChatGeo
            {
                Portrait = true, X = l, W = w, ListY = ChatPortrait.ListTop, ListH = listH,
                RowsX = ChatPortrait.RowsInset, RowsY = ChatPortrait.RowsInset, RowsW = w - 2 * ChatPortrait.RowsInset, RowsH = listH - 2 * ChatPortrait.RowsInset,
                BarX = l, BarY = ChatPortrait.BarY(stageH), BarH = ChatPortrait.BarH, InputY = inputY, InputW = w - ChatPortrait.SendW - ChatPortrait.SendGap,
                InputH = inputH, CheckSize = ChatPortrait.CheckSize, CheckY = ChatPortrait.CheckY,
                Send = new Rect(l + w - ChatPortrait.SendW, inputY, ChatPortrait.SendW, inputH), CheckLabel = ChatPortrait.CheckLabel,
                TabX = 0, TabStep = ChatPortrait.TabStep, TabY = ChatPortrait.TabY, TabW = ChatPortrait.TabW, TabH = ChatPortrait.TabH,
            };
        }

        /// <summary>Hàng tab cuộn ngang (ScrollPane của sqkb khi dọc: 6 tab 708 rộng trong 460).</summary>
        static RectTransform TabScroll(Transform parent, float x, float y, float w, float h, float contentW)
        {
            RectTransform view = UiKit.Node(parent, "Tabs", x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node(view, "Content", 0, 0, contentW, h);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        // docs/app/hud-windows.md#kênh-chat-đọc-tĩnh-0312
        internal static Color ChannelColor(int channel) => channel switch
        {
            ChatState.ChatWorld => UiColor.Of(Palette.Chat.World),
            ChatState.ChatClan => UiColor.Of(Palette.Chat.Clan),
            ChatState.ChatPrivate => UiColor.Of(Palette.Chat.Private),
            ChatState.ChatSystem => UiColor.Of(Palette.Chat.Other),
            _ => UiColor.Of(Palette.Chat.Near),
        };
    }
}
