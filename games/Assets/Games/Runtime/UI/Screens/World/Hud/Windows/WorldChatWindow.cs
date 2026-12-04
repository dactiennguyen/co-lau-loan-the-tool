using System;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ChatSpec = Games.UI.Specs.HudWorldChatSpec;
using ChatPortrait = Games.UI.Specs.HudWorldChatSpec.Portrait;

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
            bool portrait = StageMode.Portrait;
            float stageH = StageSize.Current().h;
            RectTransform f;
            if (portrait)
            {
                (int sw, int sh) = StageSize.Current();
                f = Dialog("World", L.T("chat.window.title"), FromStage(HudPortraitDialogSpec.Box(ChatPortrait.W, ChatPortrait.H(stageH), sw, sh)));
            }
            else f = Dialog("World", L.T("chat.window.title"), ChatSpec.Box);
            float l = portrait ? ChatPortrait.X : ChatSpec.ListX, w = portrait ? ChatPortrait.ContentW : ChatSpec.ListW;
            float listY = portrait ? ChatPortrait.ListTop : ChatSpec.ListY, listH = portrait ? ChatPortrait.ListH(stageH) : ChatSpec.ListH;
            Image list = Panel(f, "List", l, listY, w, listH);
            float rowsW = portrait ? w - 2 * ChatPortrait.RowsInset : w - ChatSpec.RowsInset;
            RectTransform rows = portrait
                ? Scroll(list.transform, "Rows", ChatPortrait.RowsInset, ChatPortrait.RowsInset, rowsW, listH - 2 * ChatPortrait.RowsInset, out ScrollRect scroll)
                : Scroll(list.transform, "Rows", ChatSpec.RowsX, ChatSpec.RowsY, rowsW, ChatSpec.RowsH, out scroll);
            float rowsH = portrait ? listH - 2 * ChatPortrait.RowsInset : ChatSpec.RowsH, lineW = rowsW - (ChatSpec.ListW - ChatSpec.RowsInset - (ChatSpec.ListW - ChatSpec.LineInset));
            Text empty = Label(list.transform, "Empty", L.T("chat.window.empty"), ChatSpec.EmptySize, Color.black, false, TextAnchor.MiddleCenter,
                0, ChatSpec.EmptyY, w, listH);
            RectTransform bar = portrait
                ? HudUi.Node(f, "Bar", l, ChatPortrait.BarY(stageH), w, ChatPortrait.BarH)
                : HudUi.Node(f, "Bar", ChatSpec.BarX, ChatSpec.BarY, w, ChatSpec.BarH);
            float inputY = portrait ? ChatPortrait.InputY(stageH) : ChatSpec.InputY, inputH = portrait ? ChatPortrait.InputH : ChatSpec.InputH;
            float inputW = portrait ? w - ChatPortrait.SendW - ChatPortrait.SendGap : ChatSpec.InputW;
            InputField input = Field(f, "Input", "", ChatSpec.InputMax, l, inputY, inputW, inputH, HudCommonSpec.Field.Background,
                HudCommonSpec.Field.Slice);
            if (input.placeholder is Text phText) { phText.color = HudColorSpec.Gdx.DarkGray; phText.fontSize = Mathf.RoundToInt(ChatSpec.FontSize * HudStageSpec.Scale); }
            input.textComponent.fontSize = Mathf.RoundToInt(ChatSpec.FontSize * HudStageSpec.Scale);
            int shown = channel;
            Btn(f, L.T("chat.window.send"), true, portrait ? new Rect(l + w - ChatPortrait.SendW, inputY, ChatPortrait.SendW, inputH) : ChatSpec.Send, () => Send());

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
                    string ch = HudState.ChatChannelName(line.Channel);
                    string c = ColorUtility.ToHtmlStringRGB(ChannelColor(line.Channel));
                    string who = string.IsNullOrEmpty(line.Name) ? "" : $"<color=#{Palette.Chat.Name:x6}>{NoTags(line.Name)}</color>: ";
                    Text t = HudUi.Para(rows, "Line " + n, $"<color=#{c}>[{ch}]</color> {who}{NoTags(line.Text)}", ChatSpec.FontSize, Ink, false,
                        TextAnchor.UpperLeft, ChatSpec.LineX, y, lineW, ChatSpec.LineH);
                    float hgt = WrapHeight(t, ChatSpec.LineX, y, lineW);
                    if (k == HudState.ChatPrivate && line.PeerId != 0)
                    {
                        // "Chọn một tin riêng để trả lời": chạm tin thì mở hộp "Chat với X" (cách game gốc chọn tin: chưa đo).
                        long peer = line.PeerId;
                        string peerName = line.PeerName;
                        t.raycastTarget = true;
                        HudUi.Click(t, () => WhisperBox(f, peer, peerName)).transition = Selectable.Transition.None;
                    }
                    y += hgt + ChatSpec.LineGap;
                    n++;
                }
                empty.gameObject.SetActive(n == 0);
                ContentHeight(rows, Mathf.Max(rowsH, y));
                scroll.verticalNormalizedPosition = 0;
                string hint = k switch
                {
                    HudState.ChatAll => L.T("chat.hint.all"),
                    HudState.ChatNear => L.T("chat.hint.near"),
                    HudState.ChatWorld => L.F("chat.hint.world", ("price", s.WorldChatPrice)),
                    HudState.ChatClan => L.T("chat.hint.clan"),
                    HudState.ChatPrivate => L.T("chat.hint.private"),
                    _ => L.T("chat.hint.system"),
                };
                if (!keepInput) input.text = "";
                if (input.placeholder is Text ph) ph.text = hint;
                input.interactable = k == HudState.ChatNear || k == HudState.ChatWorld || k == HudState.ChatClan;
                if (k == HudState.ChatWorld)
                {
                    float cs = portrait ? ChatPortrait.CheckSize : ChatSpec.CheckSize;
                    Image box = HudUi.Img(bar, "HideWorld", s.HideWorldChat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, 0, portrait ? ChatPortrait.CheckY : 0, cs, cs);
                    // Dọc: nhãn của CheckBox là " Ẩn chat…" có dấu cách đầu (Frida P-chat-open.tw.log Label 44,169).
                    HudUi.Txt(bar, "HideWorldLabel", portrait ? " " + L.T("chat.window.hide_world") : L.T("chat.window.hide_world"), ChatSpec.CheckLabelSize, Ink, true, TextAnchor.MiddleLeft,
                        portrait ? ChatPortrait.CheckLabel : ChatSpec.CheckLabel);
                    HudUi.Click(box, () => { s.HideWorldChat = !s.HideWorldChat; HudUi.SetSprite(box, s.HideWorldChat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off); });
                }
            }

            void Send()
            {
                string text = input.text.Trim();
                if (!input.interactable) return;
                if (text.Length == 0) { UiKit.Toast(f, L.T("chat.window.empty_input")); return; }
                string error = _hud.Say(shown, text);
                if (!string.IsNullOrEmpty(error)) UiKit.Toast(f, error);
                else input.text = "";
            }

            string[] icons = ChatSpec.ChannelIcons;
            var tabs = new Image[HudState.ChatChannels.Count];
            Transform tabParent = portrait ? TabStrip(f, l, ChatPortrait.TabsY, w, ChatPortrait.TabsH, ChatPortrait.TabStep * tabs.Length - (ChatPortrait.TabStep - ChatPortrait.TabW)) : f;
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                tabs[i] = IconTab(tabParent, HudState.ChatChannels[i], icons[i], i == channel,
                    portrait ? ChatPortrait.TabStep * i : ChatSpec.TabX + ChatSpec.TabStep * i, portrait ? ChatPortrait.TabY : ChatSpec.TabY,
                    portrait ? ChatPortrait.TabW : ChatSpec.TabW, portrait ? ChatPortrait.TabH : ChatSpec.TabH, () =>
                {
                    for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == k);
                    Fill(k);
                });
            }
            Fill(channel);
        }

        /// <summary>Hàng tab cuộn ngang (ScrollPane của sqkb khi dọc: 6 tab 708 rộng trong 460).</summary>
        static RectTransform TabStrip(Transform parent, float x, float y, float w, float h, float contentW)
        {
            RectTransform view = HudUi.Node(parent, "Tabs", x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = HudUi.Node(view, "Content", 0, 0, contentW, h);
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
            HudState.ChatWorld => UiColor.Of(Palette.Chat.World),
            HudState.ChatClan => UiColor.Of(Palette.Chat.Clan),
            HudState.ChatPrivate => UiColor.Of(Palette.Chat.Private),
            HudState.ChatSystem => UiColor.Of(Palette.Chat.Other),
            _ => UiColor.Of(Palette.Chat.Near),
        };
    }
}
