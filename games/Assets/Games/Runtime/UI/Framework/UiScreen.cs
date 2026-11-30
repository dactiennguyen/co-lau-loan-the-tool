using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>Một màn hình: dựng giao diện một lần trong <see cref="Build"/>, hiện/ẩn khi chuyển màn.</summary>
    public abstract class UiScreen
    {
        public RectTransform Root { get; private set; }
        protected GameApp App { get; private set; }
        protected Theme Theme => UiKit.Theme;

        readonly List<InputField> tabOrder = new List<InputField>();
        Action submit;

        internal void Create(GameApp app, Transform parent)
        {
            App = app;
            Root = UiKit.Stretch(UiKit.Node(GetType().Name, parent));
            Build(Root);
            Root.gameObject.SetActive(false);
        }

        protected abstract void Build(RectTransform root);

        /// <summary>Gọi mỗi lần màn hiện ra (sau khi chuyển tới).</summary>
        public virtual void OnShow() { }

        public virtual void OnHide() { }

        /// <summary>Thứ tự ô nhập cho phím Tab, và việc làm khi bấm Enter.</summary>
        protected void Keyboard(Action onSubmit, params InputField[] inputs)
        {
            submit = onSubmit;
            tabOrder.Clear();
            tabOrder.AddRange(inputs);
        }

        protected void Focus(InputField input)
        {
            if (input == null) return;
            input.Select();
            input.ActivateInputField();
        }

        internal void Tick()
        {
            // Hộp thoại/màn chờ đang mở thì Tab/Enter không chạm tới form phía dưới.
            if (UiKit.ModalOpen(Root))
            {
                Update();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab) && tabOrder.Count > 0)
            {
                int at = tabOrder.FindIndex(i => i.isFocused);
                bool back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                int next = at < 0 ? 0 : (at + (back ? tabOrder.Count - 1 : 1)) % tabOrder.Count;
                Focus(tabOrder[next]);
            }
            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && submit != null)
                submit();
            Update();
        }

        protected virtual void Update() { }

        /// <summary>Dòng chữ nổi tự mờ, xem <see cref="UiKit.Toast"/>.</summary>
        protected UiToast Toast(string text, float seconds = 0f) => UiKit.Toast(Root, text, seconds); // 0: thời gian theo game (UiKit.Duration)

        protected GameObject Notice(string title, string body, Action onClose = null) => UiKit.Notice(Root, title, body, onClose: onClose);

        /// <summary>Hỏi lại trước việc khó hoàn tác, xem <see cref="UiKit.Confirm"/>.</summary>
        protected GameObject Confirm(string title, string body, Action onYes, Action onNo = null) =>
            UiKit.Confirm(Root, title, body, onYes, onNo);

        /// <summary>Màn chờ chặn thao tác; gọi <c>Close()</c> khi xong (nên để trong finally).</summary>
        protected UiLoading Loading(string text = "Đang tải...") => UiKit.Loading(Root, text);

        /// <summary>Khung giữa màn có tiêu đề, dùng cho đăng nhập/đăng ký.</summary>
        protected RectTransform Card(RectTransform root, string title, string subtitle, float width = 460, float height = 560)
        {
            RectTransform panel = UiKit.Panel("Card", root, new Vector2(width, height), 36, 14);
            Text t = UiKit.Label("Title", panel, title, 34, Theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Size(t.gameObject, height: 46);
            if (!string.IsNullOrEmpty(subtitle))
            {
                Text s = UiKit.Label("Subtitle", panel, subtitle, 17, Theme.muted, TextAnchor.MiddleCenter);
                UiKit.Size(s.gameObject, height: 26);
            }
            UiKit.Spacer(panel, 4);
            return panel;
        }

        /// <summary>Dòng báo lỗi/thông báo dưới form.</summary>
        protected Text Message(Transform parent)
        {
            Text m = UiKit.Label("Message", parent, "", 17, Theme.danger, TextAnchor.MiddleCenter);
            UiKit.Size(m.gameObject, height: 24);
            return m;
        }

        protected void Say(Text message, string text, bool ok = false)
        {
            message.text = text ?? "";
            message.color = ok ? Theme.success : Theme.danger;
        }
    }
}
