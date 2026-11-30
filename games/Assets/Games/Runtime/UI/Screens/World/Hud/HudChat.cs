using System;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Nút chat com.g.t.sqci (Actor 44 × 44, ảnh iconchat) và khung chat nhỏ com.g.t.sqba (464 × 174, ẩn lúc đầu): nền
    /// chat_mini_bg 9 mảnh (4, 4, 4, 4); nút kênh chat_channel_btn 9 mảnh (12, 12, 0, 0) chữ "Lân cận"; ô nhập chat_input_bg
    /// 9 mảnh (6, 6, 0, 0), gợi ý "Nhập tin nhắn...", tối đa 100 ký tự; nút gửi chat_send 44; nút mở rộng chat_expand 36.
    /// Hằng sqba: 4, 3, 10, 44, 44, 36, 76, 24, 8, 24. Hàng dưới xếp từ trái: lề 10, kênh 76, cách 6, ô nhập, cách 6, gửi 44,
    /// lề 10 — cộng đúng 464 với ô nhập 312 đo trên 28-chat.png. Chỉ chạy trên máy: chưa gửi c2s/1174.
    /// </summary>
    sealed class HudChat
    {
        // Màu com.g.t.sqba (clinit 1665): o 9fd3ff = tên; sqba.a(kênh): 2 d6d6d6 (Lân cận), 3 ffb347, 4 8fe07a (Sứ quân, ảnh 28), 5 ff9ac1,
        // khác ff7a6e. Số kênh ↔ tên: com.mh.d.sqf.a(int) lúc chạy (0 Chung … 5 Hệ thống). [Đo code + Đo Frida]
        static readonly Color NameColor = Hu.Hex(0x9fd3ff), NearColor = Hu.Hex(0xd6d6d6);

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

            // Khung chat 302…766 × 317…491 (đo 28-chat; mép trái gần trùng nút chat). Chạm ra ngoài khung thì đóng: [Còn mở], chưa đọc listener.
            Image outside = UiKit.Image("Outside", root, new Color(0, 0, 0, 0));
            UiKit.Stretch(outside.rectTransform);
            Hu.Click(outside, Close).transition = Selectable.Transition.None;
            panel = outside.gameObject;
            Image bg = Hu.Nine(outside.transform, "Panel", "ui/chat_mini_bg", 4, 4, 4, 4, 302, 317, 464, 174, Edge.BL);
            bg.raycastTarget = true;

            // Danh sách dòng, mới nhất ở dưới: 311…708 × 322…432 (chữ dài xuống dòng ở ~706). [Đo-ảnh]
            RectTransform view = Hu.Node(bg.transform, "Messages", 9, 5, 404, 110);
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
            layout.spacing = 2 * Hu.S;
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = list;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);

            // Nút mở rộng chat_expand 36 ở (722, 324): mở khung Trò chuyện (com.g.e.sqkb, chưa làm).
            Image expand = Hu.Img(bg.transform, "Expand", "ui/chat_expand", 420, 7, 36, 36);
            Hu.Click(expand, () => Expand?.Invoke());

            // Hàng dưới, tâm y 459: kênh 76 × 24, ô nhập 312 × 42, gửi 44 × 44.
            Image channel = Hu.Nine(bg.transform, "Channel", "ui/chat_channel_btn", 12, 12, 0, 0, 10, 130, 76, 24);
            Hu.Txt(channel.transform, "Label", "Lân cận", 14, Color.white, true, TextAnchor.MiddleCenter, 0, 0, 76, 24, Edge.TL, 1);
            var style = new InputStyle
            {
                sprite = Hu.Art != null ? Hu.Art.Sliced("ui/chat_input_bg", 6, 6, 0, 0) : null,
                pixelsPerUnitMultiplier = HudArt.Density("ui/chat_input_bg") / Hu.S,
                font = Hu.Art != null ? Hu.Art.body : null,
                fontSize = Mathf.RoundToInt(15 * Hu.S),
                text = Color.white,
                placeholder = new Color(0.75f, 0.75f, 0.75f, 1), // com.g.t.sqba: messageFontColor = Color.LIGHT_GRAY (Java) [Đo code]
                caret = Color.white,
                padding = new Vector2(8 * Hu.S, 4 * Hu.S),
                transition = Selectable.Transition.None,
            };
            input = UiKit.Input("Input", bg.transform, "Nhập tin nhắn...", InputKind.Text, 100, style);
            Hu.Put((RectTransform)input.transform, 92, 121, 312, 42);
            input.onEndEdit.AddListener(_ => { if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Submit(); });
            Image send = Hu.Img(bg.transform, "Send", "ui/chat_send", 410, 120, 44, 44);
            Hu.Click(send, Submit);

            // Nút chat iconchat 44 ở (304,6; 438) (đo; sqci.g(W, H, …) đặt lúc chạy).
            Image open = Hu.Img(root, "ChatButton", "unclassified/iconchat", 304.6f, 438, 44, 44, Edge.BL);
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

        /// <summary>Gửi dòng đang gõ: rỗng thì báo "Chưa nhập nội dung chat." (com.g.t.sqbc), không thì thêm vào danh sách.</summary>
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

        /// <summary>Số dòng chat giữ lại trong khung (đặt tạm; game gốc chưa đo).</summary>
        public const int MaxLines = 100;

        /// <summary>
        /// Thêm một dòng "[Kênh] tên: chữ" vào khung. Như ảnh 28: ba cột, chữ dài xuống dòng thụt vào dưới phần nội dung (sau
        /// tên), cỡ chữ ~16, dòng cách ~16. [Đo-ảnh]
        /// </summary>
        public void Add(string channel, string name, string text, Color? channelColor = null)
        {
            // Giữ tối đa MaxLines dòng: bỏ dòng cũ nhất, để khung chat không lớn mãi khi nối chat của server.
            while (list.childCount >= MaxLines)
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
            h.spacing = 1.5f * Hu.S;
            Text Column(string n, string value, Color color, bool fill)
            {
                Text t = Hu.Txt(row, n, value, 16, color, false, TextAnchor.UpperLeft, 0, 0, 10, 18);
                t.supportRichText = false;
                t.lineSpacing = 0.88f; // dòng xuống trong cùng tin cách ~16 đơn vị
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
