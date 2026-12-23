using System;
using System.Collections.Generic;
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

            // Dòng đang vẽ, cùng thứ tự với các dòng hiện được của s.Chat.Lines: tin mới chỉ thêm dòng cuối, dòng bị bỏ (quá giới hạn,
            // chặn chat, lịch sử sứ quân thay) thì xoá riêng, không dựng lại mọi Text mỗi tin.
            var drawn = new List<DrawnLine>();
            float listEnd = 0;
            _refill = () => Append();

            void AddRow(ChatState.ChatLine line)
            {
                string ch = ChatState.ChatChannelName(line.Channel);
                string c = ColorUtility.ToHtmlStringRGB(ChannelColor(line.Channel));
                string who = string.IsNullOrEmpty(line.Name) ? "" : $"<color=#{Palette.Chat.Name:x6}>{NoTags(line.Name)}</color>: ";
                Text t = UiKit.Txt(rows, "Line " + drawn.Count, $"<color=#{c}>[{ch}]</color> {who}{NoTags(line.Text)}", TextStyle.Body(ChatSpec.FontSize, Ink, TextAnchor.UpperLeft).Wrapped(), ChatSpec.LineX, listEnd, lineW, ChatSpec.LineH);
                float hgt = WrapHeight(t, ChatSpec.LineX, listEnd, lineW);
                if (shown == ChatState.ChatPrivate && line.PeerId != 0)
                {
                    // "Chọn một tin riêng để trả lời": chạm tin thì mở hộp "Chat với X" (cách game gốc chọn tin: chưa đo).
                    long peer = line.PeerId;
                    string peerName = line.PeerName;
                    t.raycastTarget = true;
                    UiKit.Click(t, () => Host.WhisperBox(f, peer, peerName)).transition = Selectable.Transition.None;
                }
                drawn.Add(new DrawnLine { Line = line, Text = t, Height = hgt });
                listEnd += hgt + ChatSpec.LineGap;
            }

            void ShowRows()
            {
                empty.gameObject.SetActive(drawn.Count == 0);
                ContentHeight(rows, Mathf.Max(rowsH, listEnd));
                scroll.verticalNormalizedPosition = 0;
            }

            void Append()
            {
                List<ChatState.ChatLine> visible = Visible(s.Chat, shown);
                int kept = KeptPrefix(drawn, visible, out List<int> gone);
                if (kept < 0)
                {
                    Fill(shown, true);
                    return;
                }
                for (int i = gone.Count - 1; i >= 0; i--)
                {
                    GameObject row = drawn[gone[i]].Text.gameObject;
                    row.transform.SetParent(null, false);
                    UnityEngine.Object.Destroy(row);
                    drawn.RemoveAt(gone[i]);
                }
                if (gone.Count > 0)
                {
                    listEnd = 0;
                    for (int i = 0; i < drawn.Count; i++)
                    {
                        drawn[i].Text.name = "Line " + i;
                        UiKit.Put(drawn[i].Text.rectTransform, ChatSpec.LineX, listEnd, lineW, drawn[i].Height);
                        listEnd += drawn[i].Height + ChatSpec.LineGap;
                    }
                }
                for (int i = kept; i < visible.Count; i++) AddRow(visible[i]);
                ShowRows();
            }

            void Fill(int k, bool keepInput = false)
            {
                shown = k;
                rows.ClearChildren(detach: true);
                bar.ClearChildren(detach: true);
                drawn.Clear();
                listEnd = 0;
                foreach (ChatState.ChatLine line in Visible(s.Chat, k)) AddRow(line);
                ShowRows();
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

        sealed class DrawnLine
        {
            public ChatState.ChatLine Line;
            public Text Text;
            public float Height;
        }

        /// <summary>Có hiện dòng <paramref name="line"/> ở tab <paramref name="channel"/> không: tab Chung hiện mọi kênh trừ Thế giới khi
        /// đã ẩn chat thế giới.</summary>
        internal static bool Shows(int channel, ChatState.ChatLine line, bool hideWorld)
        {
            if (channel == ChatState.ChatAll) return !(hideWorld && line.Channel == ChatState.ChatWorld);
            return line.Channel == channel;
        }

        internal static List<ChatState.ChatLine> Visible(ChatState chat, int channel)
        {
            var list = new List<ChatState.ChatLine>();
            foreach (ChatState.ChatLine line in chat.Lines)
                if (Shows(channel, line, chat.HideWorld))
                    list.Add(line);
            return list;
        }

        /// <summary>
        /// So các dòng đang vẽ với các dòng hiện được bây giờ. <paramref name="gone"/>: chỉ số (tăng dần) các dòng đang vẽ đã bị bỏ khỏi
        /// lịch sử. Trả số dòng còn lại (đầu của <paramref name="visible"/>, chỉ cần vẽ thêm phần sau), hay −1 khi thứ tự đã khác (đổi ẩn
        /// chat thế giới, dòng chen giữa) thì phải dựng lại cả danh sách.
        /// </summary>
        static int KeptPrefix(List<DrawnLine> drawn, List<ChatState.ChatLine> visible, out List<int> gone)
        {
            var current = new List<ChatState.ChatLine>(drawn.Count);
            foreach (DrawnLine d in drawn) current.Add(d.Line);
            return KeptPrefix(current, visible, out gone);
        }

        internal static int KeptPrefix(IReadOnlyList<ChatState.ChatLine> drawn, IReadOnlyList<ChatState.ChatLine> visible, out List<int> gone)
        {
            var live = new HashSet<ChatState.ChatLine>(visible);
            gone = new List<int>();
            int kept = 0;
            for (int i = 0; i < drawn.Count; i++)
            {
                if (!live.Contains(drawn[i]))
                {
                    gone.Add(i);
                    continue;
                }
                if (kept >= visible.Count || !ReferenceEquals(visible[kept], drawn[i])) return -1;
                kept++;
            }
            return kept;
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
