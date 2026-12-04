using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public abstract class UiScreen
    {
        public RectTransform Root { get; private set; }
        protected GameApp App { get; private set; }
        protected Theme Theme => UiKit.Theme;

        readonly List<InputField> _tabOrder = new List<InputField>();
        Action _submit;

        internal void Create(GameApp app, Transform parent)
        {
            App = app;
            Root = UiKit.Stretch(UiKit.Node(GetType().Name, parent));
            Build(Root);
            Root.gameObject.SetActive(false);
        }

        protected abstract void Build(RectTransform root);

        public virtual void OnShow() { }

        public virtual void OnHide() { }

        protected void Keyboard(Action onSubmit, params InputField[] inputs)
        {
            _submit = onSubmit;
            _tabOrder.Clear();
            _tabOrder.AddRange(inputs);
        }

        /// <summary>
        /// Đặt con trỏ vào ô nhập (máy tính: gõ ngay, Tab chuyển ô). Điện thoại thì không: bàn phím ảo sẽ tự bật và che gần
        /// hết màn hình ngay khi mở màn; người chơi chạm vào ô mới gõ, như game gốc.
        /// </summary>
        protected void Focus(InputField input)
        {
            if (input == null || Application.isMobilePlatform) return;
            input.Select();
            input.ActivateInputField();
        }

        internal void Tick()
        {
            if (UiKit.ModalOpen(Root))
            {
                Update();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab) && _tabOrder.Count > 0)
            {
                int at = _tabOrder.FindIndex(i => i.isFocused);
                bool back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                int next = at < 0 ? 0 : (at + (back ? _tabOrder.Count - 1 : 1)) % _tabOrder.Count;
                Focus(_tabOrder[next]);
            }
            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && _submit != null)
                _submit();
            Update();
        }

        protected virtual void Update() { }

        protected UiToast Toast(string text, float seconds = 0f) => UiKit.Toast(Root, text, seconds);

        protected GameObject Notice(string title, string body, Action onClose = null) => UiKit.Notice(Root, title, body, onClose: onClose);

        protected GameObject Confirm(string title, string body, Action onYes, Action onNo = null) =>
            UiKit.Confirm(Root, title, body, onYes, onNo);

        protected UiLoading Loading(string text = null) => UiKit.Loading(Root, text);

        protected RectTransform Card(RectTransform root, string title, string subtitle, float width = UiScreenSpec.Card.Width, float height = UiScreenSpec.Card.Height)
        {
            RectTransform panel = UiKit.Panel("Card", root, new Vector2(width, height), UiScreenSpec.Card.Padding, UiScreenSpec.Card.Spacing);
            Text t = UiKit.Label("Title", panel, title, TextStyle.Heading(UiScreenSpec.Card.TitleFont, Theme.text, TextAnchor.MiddleCenter));
            UiKit.Size(t.gameObject, height: UiScreenSpec.Card.TitleHeight);
            if (!string.IsNullOrEmpty(subtitle))
            {
                Text s = UiKit.Label("Subtitle", panel, subtitle, TextStyle.Body(UiScreenSpec.Card.SubtitleFont, Theme.muted, TextAnchor.MiddleCenter));
                UiKit.Size(s.gameObject, height: UiScreenSpec.Card.SubtitleHeight);
            }
            UiKit.Spacer(panel, UiScreenSpec.Card.Spacer);
            return panel;
        }

        protected Text Message(Transform parent)
        {
            Text m = UiKit.Label("Message", parent, "", TextStyle.Body(UiScreenSpec.Message.Font, Theme.danger, TextAnchor.MiddleCenter));
            UiKit.Size(m.gameObject, height: UiScreenSpec.Message.Height);
            return m;
        }

        protected void Say(Text message, string text, bool ok = false)
        {
            message.text = text ?? "";
            message.color = ok ? Theme.success : Theme.danger;
        }
    }
}
