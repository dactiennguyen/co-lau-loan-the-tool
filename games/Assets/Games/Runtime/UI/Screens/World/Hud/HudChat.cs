using System;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudChatSpec;

namespace Games.UI.Screens
{
    sealed class HudChat
    {
        static readonly Color NameColor = UiColor.Of(Palette.Chat.Name), NearColor = UiColor.Of(Palette.Chat.Near);

        readonly GameObject _button, _panel;
        readonly RectTransform _list;
        readonly ScrollRect _scroll;
        readonly InputField _input;
        readonly Transform _toastHost;

        /// <summary>Gửi một tin: trả câu lỗi (giữ chữ đã gõ, báo bằng toast) hay "" khi đã gửi (xoá ô nhập).</summary>
        public Func<string, string> Send;
        public GameObject Root { get; }

        public HudChat(RectTransform parent)
        {
            _toastHost = parent;
            RectTransform root = UiKit.Stretch(UiKit.Node("Chat", parent));
            Root = root.gameObject;

            RectTransform outside = UiKit.Stretch(UiKit.Node("Outside", root));
            _panel = outside.gameObject;
            Image bg = UiKit.Nine(outside, "Panel", Spec.Panel, Spec.PanelSlice, Spec.PanelRect, Edge.BL);
            bg.raycastTarget = true;
            _bg = bg.transform;

            RectTransform view = UiKit.Node(bg.transform, "Messages", Spec.Messages);
            view.gameObject.AddComponent<RectMask2D>();
            _list = UiKit.Node("Content", view);
            _list.anchorMin = new Vector2(0, 0);
            _list.anchorMax = new Vector2(1, 0);
            _list.pivot = new Vector2(0.5f, 0);
            _list.sizeDelta = Vector2.zero;
            VerticalLayoutGroup layout = _list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = Spec.LineSpacing * HudStageSpec.Scale;
            _list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.content = _list;
            _scroll.viewport = view;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);

            Image expand = UiKit.Img(bg.transform, "Expand", Spec.Expand, Spec.ExpandRect);
            UiKit.Click(expand, () => Expand?.Invoke());

            Image channel = UiKit.Nine(bg.transform, "Channel", Spec.Channel, Spec.ChannelSlice, Spec.ChannelRect);
            UiKit.Txt(channel.transform, "Label", L.T("chat.channel.near"), TextStyle.Heading(Spec.ChannelSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, Spec.ChannelRect.width, Spec.ChannelRect.height);
            var style = new InputStyle
            {
                Sprite = UiKit.Sliced(Spec.Input, Spec.InputSlice),
                PixelsPerUnitMultiplier = HudArt.Density(Spec.Input) / HudStageSpec.Scale,
                Font = HudArt.Current != null ? HudArt.Current.body : null,
                FontSize = Mathf.RoundToInt(Spec.InputFontSize * HudStageSpec.Scale),
                Text = Color.white,
                Placeholder = HudColorSpec.Gdx.LightGray,
                Caret = Color.white,
                Padding = new Vector2(Spec.InputPadX * HudStageSpec.Scale, Spec.InputPadY * HudStageSpec.Scale),
                Transition = Selectable.Transition.None,
            };
            _input = UiKit.Input("Input", bg.transform, L.T("chat.bar.input_hint"), InputKind.Text, Spec.MaxChars, style);
            UiKit.Put((RectTransform)_input.transform, Spec.InputRect);
            _input.onEndEdit.AddListener(_ => { if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Submit(); });
            Image send = UiKit.Img(bg.transform, "Send", Spec.Send, Spec.SendRect);
            UiKit.Click(send, Submit);
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                Rect panel = Spec.Portrait.Panel(sw, sh);
                UiKit.PutPortrait(bg.rectTransform, Edge.BL, panel);
                UiKit.Put(view, Spec.Portrait.Messages(panel.width, panel.height));
                UiKit.Put(expand.rectTransform, Spec.Portrait.Expand(panel.width));
                UiKit.Put(channel.rectTransform, Spec.Portrait.Channel(panel.height));
                UiKit.Put((RectTransform)_input.transform, Spec.Portrait.Input(panel.width, panel.height));
                UiKit.Put(send.rectTransform, Spec.Portrait.Send(panel.width, panel.height));
            }

            Image open = UiKit.Img(root, "ChatButton", Spec.Button, Spec.ButtonRect, Edge.BL);
            UiKit.Click(open, Open);
            if (StageMode.Portrait) UiKit.PutPortrait(open.rectTransform, Edge.BL, Spec.PortraitButtonRect);
            else open.gameObject.AddComponent<HudLiveX>().x = HudLogic.ChatButtonX;
            _button = open.gameObject;
            _panel.SetActive(false);
            root.gameObject.AddComponent<OutsideTap>().Chat = this;
        }

        Transform _bg;

        // docs/app/hud-windows.md#chạm-ngoài-khung-chat
        public static bool ClosesOn(bool open, Transform target, Transform panel, Transform button)
        {
            if (!open) return false;
            if (target == null) return true;
            if (button != null && target.IsChildOf(button)) return false;
            return panel == null || !target.IsChildOf(panel);
        }

        public void TouchDown(Transform target)
        {
            if (ClosesOn(IsOpen, target, _bg, _button.transform)) Close();
        }

        sealed class OutsideTap : MonoBehaviour
        {
            static readonly System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> Hits =
                new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();

            public HudChat Chat;

            void Update()
            {
                if (Chat == null || !Chat.IsOpen) return;
                for (int i = 0; i < Input.touchCount; i++)
                    if (Input.GetTouch(i).phase == TouchPhase.Began) Down(Input.GetTouch(i).position);
                if (Input.touchCount == 0 && Input.GetMouseButtonDown(0)) Down(Input.mousePosition);
            }

            void Down(Vector2 screen)
            {
                UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
                Transform target = null;
                if (es != null)
                {
                    Hits.Clear();
                    es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = screen }, Hits);
                    if (Hits.Count > 0 && Hits[0].gameObject != null) target = Hits[0].gameObject.transform;
                }
                Chat.TouchDown(target);
            }
        }

        public event Action Expand;

        public bool IsOpen => _panel.activeSelf;

        public void Open()
        {
            _panel.SetActive(true);
            _button.SetActive(false);
        }

        public void Close()
        {
            _panel.SetActive(false);
            _button.SetActive(true);
        }

        void Submit()
        {
            string text = _input.text.Trim();
            if (text.Length == 0)
            {
                UiKit.Toast(_toastHost, L.T("chat.window.empty_input"));
                return;
            }
            // WorldHud.Say: Offline thì thêm dòng ngay, Online thì chờ server gửi lại. Gửi hỏng thì giữ chữ để gửi lại.
            string error = Send?.Invoke(text);
            if (!string.IsNullOrEmpty(error))
            {
                UiKit.Toast(_toastHost, error);
                return;
            }
            _input.text = "";
        }

        /// <summary>Xoá mọi dòng (dựng lại sau khi bỏ tin của người bị chặn chat).</summary>
        public void Clear() => _list.ClearChildren(detach: true, immediateOutsidePlay: true);

        /// <summary>Vào nhân vật khác: bỏ mọi dòng và chữ đang gõ dở, thu khung chat.</summary>
        public void Reset()
        {
            Clear();
            _input.text = "";
            Close();
        }

        public void Add(string channel, string name, string text, Color? channelColor = null)
        {
            while (_list.childCount >= HudChatSpec.MaxLines)
            {
                Transform oldest = _list.GetChild(0);
                oldest.SetParent(null);
                UnityEngine.Object.Destroy(oldest.gameObject);
            }
            RectTransform row = UiKit.Node("Line", _list);
            HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.UpperLeft;
            h.spacing = Spec.ColumnSpacing * HudStageSpec.Scale;
            Text Column(string n, string value, Color color, bool fill)
            {
                Text t = UiKit.Txt(row, n, value, TextStyle.Body(Spec.LineSize, color, TextAnchor.UpperLeft), Spec.Column);
                t.supportRichText = false;
                t.lineSpacing = Spec.WrapLineSpacing;
                LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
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
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content); // không ép vẽ cả canvas (WorldScreen.Place)
            _scroll.verticalNormalizedPosition = 0;
        }
    }
}
