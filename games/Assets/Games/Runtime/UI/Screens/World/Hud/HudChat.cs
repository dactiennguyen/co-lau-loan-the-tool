using Games.Core.Specs;
using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudChatSpec;

namespace Games.UI.Screens
{
    sealed class HudChat
    {
        static readonly Color NameColor = UiColor.Of(Palette.Chat.Name), NearColor = UiColor.Of(Palette.Chat.Near);

        readonly GameObject button, panel;
        readonly RectTransform list;
        readonly ScrollRect scroll;
        readonly InputField input;
        readonly Func<string> speaker;
        readonly Transform toastHost;

        public event Action<string> Send;

        public HudChat(RectTransform parent, Func<string> speaker)
        {
            this.speaker = speaker;
            toastHost = parent;
            RectTransform root = UiKit.Stretch(UiKit.Node("Chat", parent));

            Image outside = UiKit.Image("Outside", root, new Color(0, 0, 0, 0));
            UiKit.Stretch(outside.rectTransform);
            Hu.Click(outside, Close).transition = Selectable.Transition.None;
            panel = outside.gameObject;
            Image bg = Hu.Nine(outside.transform, "Panel", Spec.Panel, Spec.PanelSlice, Spec.PanelRect, Edge.BL);
            bg.raycastTarget = true;

            RectTransform view = Hu.Node(bg.transform, "Messages", Spec.Messages);
            view.gameObject.AddComponent<RectMask2D>();
            list = UiKit.Node("Content", view);
            list.anchorMin = new Vector2(0, 0);
            list.anchorMax = new Vector2(1, 0);
            list.pivot = new Vector2(0.5f, 0);
            list.sizeDelta = Vector2.zero;
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = Spec.LineSpacing * HudStageSpec.Scale;
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = list;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);

            Image expand = Hu.Img(bg.transform, "Expand", Spec.Expand, Spec.ExpandRect);
            Hu.Click(expand, () => Expand?.Invoke());

            Image channel = Hu.Nine(bg.transform, "Channel", Spec.Channel, Spec.ChannelSlice, Spec.ChannelRect);
            Hu.Txt(channel.transform, "Label", "Lân cận", Spec.ChannelSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, Spec.ChannelRect.width, Spec.ChannelRect.height, Edge.TL, HudFontSpec.Outline);
            var style = new InputStyle
            {
                sprite = Hu.Sliced(Spec.Input, Spec.InputSlice),
                pixelsPerUnitMultiplier = HudArt.Density(Spec.Input) / HudStageSpec.Scale,
                font = Hu.Art != null ? Hu.Art.body : null,
                fontSize = Mathf.RoundToInt(Spec.InputFontSize * HudStageSpec.Scale),
                text = Color.white,
                placeholder = HudColorSpec.Gdx.LightGray,
                caret = Color.white,
                padding = new Vector2(Spec.InputPadX * HudStageSpec.Scale, Spec.InputPadY * HudStageSpec.Scale),
                transition = Selectable.Transition.None,
            };
            input = UiKit.Input("Input", bg.transform, "Nhập tin nhắn...", InputKind.Text, Spec.MaxChars, style);
            Hu.Put((RectTransform)input.transform, Spec.InputRect);
            input.onEndEdit.AddListener(_ => { if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Submit(); });
            Image send = Hu.Img(bg.transform, "Send", Spec.Send, Spec.SendRect);
            Hu.Click(send, Submit);

            Image open = Hu.Img(root, "ChatButton", Spec.Button, Spec.ButtonRect, Edge.BL);
            Hu.Click(open, Open);
            button = open.gameObject;
            panel.SetActive(false);
        }

        public event Action Expand;

        public bool IsOpen => panel.activeSelf;

        public void Open()
        {
            panel.SetActive(true);
            button.SetActive(false);
        }

        public void Close()
        {
            panel.SetActive(false);
            button.SetActive(true);
        }

        void Submit()
        {
            string text = input.text.Trim();
            if (text.Length == 0)
            {
                UiKit.Toast(toastHost, "Chưa nhập nội dung chat.");
                return;
            }
            input.text = "";
            Add("Lân cận", speaker?.Invoke() ?? "", text);
            Send?.Invoke(text);
        }

        public void Add(string channel, string name, string text, Color? channelColor = null)
        {
            while (list.childCount >= HudChatSpec.MaxLines)
            {
                Transform oldest = list.GetChild(0);
                oldest.SetParent(null);
                UnityEngine.Object.Destroy(oldest.gameObject);
            }
            RectTransform row = UiKit.Node("Line", list);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.UpperLeft;
            h.spacing = Spec.ColumnSpacing * HudStageSpec.Scale;
            Text Column(string n, string value, Color color, bool fill)
            {
                Text t = Hu.Txt(row, n, value, Spec.LineSize, color, false, TextAnchor.UpperLeft, Spec.Column);
                t.supportRichText = false;
                t.lineSpacing = Spec.WrapLineSpacing;
                var le = t.gameObject.AddComponent<LayoutElement>();
                if (fill)
                {
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;
                    le.flexibleWidth = 1;
                    le.preferredWidth = 1;
                }
                else le.minWidth = t.preferredWidth;
                return t;
            }
            Column("Channel", "[" + channel + "]", channelColor ?? NearColor, false);
            if (name.Length > 0) Column("Name", name + ":", NameColor, false);
            Column("Text", text, Color.white, true);
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0;
        }
    }
}
