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

        /// <summary>
        /// Hộp thông báo một nút như <c>com.g.e.sqg</c> của game (jadx; skin trong <c>com.g.sqe.a()</c>) [Đo code]:
        /// Dialog kiểu "default" (nền NinePatch(ui/window_bg, 30, 30, 30, 30) = <c>com.d.sqk.aF</c>; không làm tối nền, chặn chạm),
        /// lề Dialog 10 + bảng 5; tiêu đề Label "lb-white-18" (chelthm 18) màu <c>sqb.p</c> 0b1b59 giữa; lời "lb-regular-16"
        /// (chelthm_regular 16) màu BLACK, giữa, xuống dòng, rộng 600, cách trên 6; nút "Đóng" "btn-gray-bd-16" (NinePatch(btn_gray,
        /// 14, 14, 14, 14), chữ chelthmbd16 trắng viền đen) 100 × 36, cách trên 10; Dialog đặt giữa màn. Đơn vị stage (cao 500).
        /// </summary>
        public static GameObject Notice(Transform parent, string title, string body, string button = "Đóng", Action onClose = null)
        {
            Image block = Image("Notice", Overlay(parent), new Color(0, 0, 0, 0));
            Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            const float Pad = 10 + 5, BodyW = 600, ButtonW = 100, ButtonH = 36;
            Text t = Games.UI.Screens.Hu.Txt(block.transform, "Title", title, 18, new Color32(0x0b, 0x1b, 0x59, 0xff), true, TextAnchor.UpperCenter, 0, 0, BodyW, 30);
            float titleH = t.preferredHeight / Games.UI.Screens.Hu.S;
            Text b = Games.UI.Screens.Hu.Para(block.transform, "Body", body, 16, Color.black, false, TextAnchor.UpperCenter, 0, 0, BodyW, 400);
            float bodyH = b.preferredHeight / Games.UI.Screens.Hu.S;
            float w = BodyW + Pad * 2, h = Pad + titleH + 6 + bodyH + 10 + ButtonH + Pad;
            float x = (Games.UI.Screens.Hu.W0 - w) / 2, y = (Games.UI.Screens.Hu.H0 - h) / 2;
            Image frame = Games.UI.Screens.Hu.Nine(block.transform, "Box", "ui/x1/window_bg", 30, 30, 30, 30, x, y, w, h, Games.UI.Screens.Edge.C);
            frame.raycastTarget = true;
            frame.transform.SetAsFirstSibling();
            Games.UI.Screens.Hu.Put(t.rectTransform, Games.UI.Screens.Edge.C, x + Pad, y + Pad, BodyW, titleH);
            Games.UI.Screens.Hu.Put(b.rectTransform, Games.UI.Screens.Edge.C, x + Pad, y + Pad + titleH + 6, BodyW, bodyH);
            t.transform.SetAsLastSibling();
            b.transform.SetAsLastSibling();
            Image btn = Games.UI.Screens.Hu.Nine(block.transform, button, "ui/x1/btn_gray", 14, 14, 14, 14, x + (w - ButtonW) / 2,
                y + Pad + titleH + 6 + bodyH + 10, ButtonW, ButtonH, Games.UI.Screens.Edge.C);
            Games.UI.Screens.Hu.Txt(btn.transform, "Label", button, 16, Color.white, true, TextAnchor.MiddleCenter, 0, 0, ButtonW, ButtonH,
                Games.UI.Screens.Edge.TL, 1, Color.black);
            Games.UI.Screens.Hu.Click(btn, () => { UnityEngine.Object.Destroy(go); onClose?.Invoke(); });
            return go;
        }

        /// <summary>Hỏi lại trước việc khó hoàn tác (xóa, bán, thoát): nút đồng ý bên phải, nút hủy bên trái.</summary>
        public static GameObject Confirm(Transform parent, string title, string body, Action onYes, Action onNo = null,
            string yes = "Đồng ý", string no = "Hủy") =>
            Dialog(parent, title, body, new DialogButton(no, onNo), new DialogButton(yes, onYes, true));

        /// <summary>
        /// Dòng thông báo nổi như hệ toast <c>com.g.o.sqt</c> / <c>sqy</c> / <c>squ</c> / <c>sqv</c> của game [Đo code]:
        /// nền NinePatch(ui/toast_bg, 110, 110, 11, 11) (<c>com.d.sqk.aa</c>, vẽ trong <c>squ.draw</c> 0x32f9598), chữ font
        /// <c>sqey.r</c> (chelthm 16) trắng, căn giữa (Align 1); rộng = max(220, min(600, rộng stage − 64, chữ + 168)) (<c>sqv.a1</c>,
        /// <c>sqv.a3</c>, chữ xuống dòng ở rộng − 168 <c>sqv.b2</c>); cao = max(44, chữ + 22) (<c>sqv.a4</c>); giữa ngang, tâm cụm toast ở
        /// 0,58 × cao stage tính từ dưới (<c>sqv.a5</c>: H × 0,58 − nửa tổng cao); thời gian = max(2, min(min(8, 4,5 + 0,75 × (số dòng − 1)),
        /// 1,8 + 0,035 × số ký tự)) giây (<c>sqy.a(String)</c> 0x3313c68). <paramref name="seconds"/> &gt; 0 thì dùng số đó.
        /// Nhiều toast cùng lúc: tối đa 3 (<c>sqy.a</c> = 3, toast cũ nhất bị bỏ); toast mới nhất có tâm ở 0,58 × cao, các toast cũ
        /// xếp lên trên, cách nhau 6 (<c>sqv.a5</c> 0x3309024: out[n−1] = H × 0,58 − h/2, out[i] = out[i+1] + h[i+1] + 6).
        /// Còn mở: phần kẹp mép trong <c>sqv.a5</c> (hằng 146 và −8) và đường mờ vào/ra (hằng 0,15 / 0,3 / 0,15 của <c>sqy</c> chưa đọc
        /// chỗ dùng): giữ mờ 0,25 giây như trước.
        /// </summary>
        public static UiToast Toast(Transform parent, string text, float seconds = 0f)
        {
            Transform overlay = Overlay(parent);
            var live = new System.Collections.Generic.List<UiToast>(overlay.GetComponentsInChildren<UiToast>());
            live.RemoveAll(x => x.closing);
            while (live.Count >= 3) { live[0].closing = true; UnityEngine.Object.Destroy(live[0].gameObject); live.RemoveAt(0); }
            text ??= "";
            var root = overlay as RectTransform;
            float stageW = root != null && root.rect.width > 0 ? root.rect.width / Games.UI.Screens.Hu.S : Games.UI.Screens.Hu.W0;
            float maxW = Mathf.Max(220, Mathf.Min(600, stageW - 64));
            Image bg = Games.UI.Screens.Hu.Nine(overlay, "Toast", "ui/x1/toast_bg", 110, 110, 11, 11, 0, 0, 220, 44, Games.UI.Screens.Edge.C);
            bg.raycastTarget = false;
            Text t = Games.UI.Screens.Hu.Para(bg.transform, "Text", text, 16, Color.white, true, TextAnchor.MiddleCenter, 0, 0, maxW - 168, 400);
            float textW = Mathf.Ceil(Mathf.Min(t.preferredWidth / Games.UI.Screens.Hu.S, maxW - 168));
            float w = Mathf.Max(220, Mathf.Min(maxW, textW + 168));
            Games.UI.Screens.Hu.Put(t.rectTransform, Games.UI.Screens.Edge.TL, 84, 0, w - 168, 10);
            float textH = Mathf.Ceil(t.preferredHeight / Games.UI.Screens.Hu.S);
            float h = Mathf.Max(44, textH + 22);
            Games.UI.Screens.Hu.Put(bg.rectTransform, Games.UI.Screens.Edge.C, (Games.UI.Screens.Hu.W0 - w) / 2, 0, w, h);
            Games.UI.Screens.Hu.Put(t.rectTransform, Games.UI.Screens.Edge.TL, 84, 0, w - 168, h);

            var toast = bg.gameObject.AddComponent<UiToast>();
            toast.seconds = seconds > 0 ? seconds : Duration(text);
            toast.w = w;
            toast.h = h;
            live.Add(toast);
            // Mới nhất ở dưới, tâm 0,58 × cao tính từ dưới (y xuống: 0,42 × cao); các toast cũ lên trên, cách 6.
            float top = Games.UI.Screens.Hu.H0 * (1 - 0.58f) - h / 2;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (i < live.Count - 1) top -= live[i].h + 6;
                Games.UI.Screens.Hu.Put((RectTransform)live[i].transform, Games.UI.Screens.Edge.C, (Games.UI.Screens.Hu.W0 - live[i].w) / 2, top,
                    live[i].w, live[i].h);
            }
            return toast;
        }

        /// <summary>Thời gian hiện toast của game, <c>com.g.o.sqy.a(String)</c> (0x3313c68): số dòng theo ký tự xuống dòng (<c>sqy.b</c>). [Đo code]</summary>
        public static float Duration(string text)
        {
            text ??= "";
            int lines = 1;
            foreach (char ch in text) if (ch == '\n') lines++;
            float cap = Mathf.Min(8f, 4.5f + 0.75f * (lines - 1));
            return Mathf.Max(2f, Mathf.Min(cap, 1.8f + 0.035f * text.Length));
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
        internal float w, h;
        internal bool closing;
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
