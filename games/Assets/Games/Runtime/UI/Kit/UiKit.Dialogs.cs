using System;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>Hộp thoại phủ lên màn: thông báo, xác nhận, toast, đang tải.</summary>
    public static partial class UiKit
    {
        /// <summary>Một nút của <see cref="Dialog"/>. Bấm thì đóng hộp rồi gọi <see cref="onClick"/>.</summary>
        public readonly struct DialogButton
        {
            public readonly string label;
            public readonly Action onClick;
            public readonly bool primary;

            public DialogButton(string label, Action onClick = null, bool primary = false)
            {
                this.label = label;
                this.onClick = onClick;
                this.primary = primary;
            }
        }

        /// <summary>Canvas gốc chứa <paramref name="any"/>, để hộp thoại luôn phủ cả màn dù gọi từ phần tử nào.</summary>
        public static Transform Overlay(Transform any)
        {
            Canvas canvas = any.GetComponentInParent<Canvas>();
            return canvas != null ? canvas.rootCanvas.transform : any;
        }

        /// <summary>Đang có hộp thoại hoặc màn chờ che màn chứa <paramref name="any"/> (bỏ qua Tab/Enter của màn dưới).</summary>
        public static bool ModalOpen(Transform any) => Overlay(any).GetComponentInChildren<UiModal>() != null;

        /// <summary>Hộp giữa màn có nền tối phía sau, chặn bấm xuống dưới. Các nút xếp giữa, cách nhau 24.</summary>
        public static GameObject Dialog(Transform parent, string title, string body, params DialogButton[] buttons)
        {
            Image dim = Image("Dialog", Overlay(parent), new Color(0, 0, 0, 0.45f));
            Stretch(dim.rectTransform);
            GameObject go = dim.gameObject;
            go.AddComponent<UiModal>();

            Vector2 size = UiSpec.Notice.Size, button = UiSpec.Notice.ButtonSize;
            Image box = Image("Box", dim.transform, Theme.panelSprite != null ? Color.white : (Color)new Color32(0xF2, 0xF5, 0xFA, 0xFF),
                Theme.panelSprite != null ? Theme.panelSprite : Rounded);
            Center(box.rectTransform, size);
            var dark = new Color32(0x1A, 0x24, 0x4A, 0xFF);
            Text t = Label("Title", box.transform, title, UiSpec.Notice.TitleFont, dark, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(t.rectTransform, new UnityEngine.Rect(0, 14, size.x, 32));
            Text b = Label("Body", box.transform, body, UiSpec.Notice.BodyFont, dark, TextAnchor.UpperCenter);
            Place(b.rectTransform, new UnityEngine.Rect(24, 50, size.x - 48, 60));

            const float gap = 24;
            float x = (size.x - (buttons.Length * button.x + (buttons.Length - 1) * gap)) / 2;
            foreach (DialogButton d in buttons)
            {
                Action click = d.onClick;
                Button ok = Button(d.label, box.transform, d.label, () => { UnityEngine.Object.Destroy(go); click?.Invoke(); }, d.primary, button.y);
                Free(ok);
                Place((RectTransform)ok.transform, new UnityEngine.Rect(x, size.y - button.y - 14, button.x, button.y));
                ok.GetComponentInChildren<Text>().fontSize = UiSpec.Notice.ButtonFont;
                x += button.x + gap;
            }
            return go;
        }

        /// <summary>Hộp thông báo một nút. Bấm nút thì đóng.</summary>
        public static GameObject Notice(Transform parent, string title, string body, string button = "Đóng", Action onClose = null) =>
            Dialog(parent, title, body, new DialogButton(button, onClose));

        /// <summary>Hỏi lại trước việc khó hoàn tác (xóa, bán, thoát): nút đồng ý bên phải, nút hủy bên trái.</summary>
        public static GameObject Confirm(Transform parent, string title, string body, Action onYes, Action onNo = null,
            string yes = "Đồng ý", string no = "Hủy") =>
            Dialog(parent, title, body, new DialogButton(no, onNo), new DialogButton(yes, onYes, true));

        /// <summary>Dòng chữ nổi ở dưới màn rồi tự mờ đi. Toast mới thay toast đang hiện.</summary>
        public static UiToast Toast(Transform parent, string text, float seconds = 2f)
        {
            Transform overlay = Overlay(parent);
            UiToast old = overlay.GetComponentInChildren<UiToast>();
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);

            Image pill = Image("Toast", overlay, new Color(0, 0, 0, 0.78f), Rounded);
            pill.raycastTarget = false;
            Text t = Label("Text", pill.transform, text, 19, Color.white, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(24, 0);
            t.rectTransform.offsetMax = new Vector2(-24, 0);
            float width = Mathf.Clamp(t.preferredWidth + 48, UiSpec.Native.Toast.x, UiSpec.Reference.x - 80);
            Corner(pill.rectTransform, new Vector2(0.5f, 0), new Vector2(width, UiSpec.Native.Toast.y), new Vector2(0, 72));

            var toast = pill.gameObject.AddComponent<UiToast>();
            toast.seconds = seconds;
            return toast;
        }

        /// <summary>Màn chờ chặn mọi thao tác (đang gọi server…). Gọi <see cref="UiLoading.Close"/> khi xong.</summary>
        public static UiLoading Loading(Transform parent, string text = "Đang tải...")
        {
            Image dim = Image("Loading", Overlay(parent), new Color(0, 0, 0, 0.35f));
            Stretch(dim.rectTransform);

            RectTransform spinner = Center(Node("Spinner", dim.transform), new Vector2(56, 56), new Vector2(0, 16));
            const int dots = 8;
            for (int i = 0; i < dots; i++)
            {
                float a = i * Mathf.PI * 2 / dots;
                Image dot = Image("Dot", spinner, new Color(1, 1, 1, 0.25f + 0.75f * i / (dots - 1)), Circle);
                Center(dot.rectTransform, new Vector2(10, 10), new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 22);
                dot.raycastTarget = false;
            }
            Text t = Label("Text", dim.transform, text, 19, Color.white, TextAnchor.MiddleCenter);
            Center(t.rectTransform, new Vector2(600, 30), new Vector2(0, -32));

            dim.gameObject.AddComponent<UiModal>();
            var loading = dim.gameObject.AddComponent<UiLoading>();
            loading.spinner = spinner;
            loading.label = t;
            return loading;
        }
    }

    /// <summary>Đánh dấu lớp phủ chặn thao tác (hộp thoại, màn chờ), xem <see cref="UiKit.ModalOpen"/>.</summary>
    public sealed class UiModal : MonoBehaviour { }

    /// <summary>Đếm giờ và mờ dần toast (theo giờ thật, không bị dừng khi Time.timeScale = 0).</summary>
    public sealed class UiToast : MonoBehaviour
    {
        const float Fade = 0.25f;
        public float seconds = 2f;
        float age;
        CanvasGroup group;

        void Awake() => group = gameObject.AddComponent<CanvasGroup>();

        void Update()
        {
            age += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(Mathf.Min(age / Fade, (seconds + Fade - age) / Fade));
            if (age >= seconds + Fade) Destroy(gameObject);
        }
    }

    /// <summary>Màn chờ đang hiện: đổi chữ bằng <see cref="Message"/>, đóng bằng <see cref="Close"/>.</summary>
    public sealed class UiLoading : MonoBehaviour
    {
        internal RectTransform spinner;
        internal Text label;

        public string Message
        {
            get => label.text;
            set => label.text = value ?? "";
        }

        public void Close()
        {
            if (this != null) Destroy(gameObject);
        }

        void Update() => spinner.Rotate(0, 0, -360 * Time.unscaledDeltaTime);
    }
}
