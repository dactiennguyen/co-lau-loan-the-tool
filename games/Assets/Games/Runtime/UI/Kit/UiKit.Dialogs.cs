using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public static partial class UiKit
    {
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

        public static Transform Overlay(Transform any)
        {
            Canvas canvas = any.GetComponentInParent<Canvas>();
            return canvas != null ? canvas.rootCanvas.transform : any;
        }

        public static bool ModalOpen(Transform any) => Overlay(any).GetComponentInChildren<UiModal>() != null;

        public static GameObject Dialog(Transform parent, string title, string body, params DialogButton[] buttons)
        {
            Image dim = Image("Dialog", Overlay(parent), new Color(0, 0, 0, DialogSpec.DimAlpha));
            Stretch(dim.rectTransform);
            GameObject go = dim.gameObject;
            go.AddComponent<UiModal>();

            Vector2 size = UiSpec.Notice.Size, button = UiSpec.Notice.ButtonSize;
            Image box = Image("Box", dim.transform, Theme.panelSprite != null ? Color.white : UiColor.Of(DialogSpec.BoxColor),
                Theme.panelSprite != null ? Theme.panelSprite : Rounded);
            Center(box.rectTransform, size);
            var dark = UiColor.Of(DialogSpec.TextColor);
            Text t = Label("Title", box.transform, title, UiSpec.Notice.TitleFont, dark, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(t.rectTransform, new UnityEngine.Rect(0, DialogSpec.TitleTop, size.x, DialogSpec.TitleHeight));
            Text b = Label("Body", box.transform, body, UiSpec.Notice.BodyFont, dark, TextAnchor.UpperCenter);
            Place(b.rectTransform, new UnityEngine.Rect(DialogSpec.BodyLeft, DialogSpec.BodyTop, size.x - DialogSpec.BodyWidthTrim, DialogSpec.BodyHeight));

            const float gap = DialogSpec.ButtonGap;
            float x = (size.x - (buttons.Length * button.x + (buttons.Length - 1) * gap)) / 2;
            foreach (DialogButton d in buttons)
            {
                Action click = d.onClick;
                Button ok = Button(d.label, box.transform, d.label, () => { UnityEngine.Object.Destroy(go); click?.Invoke(); }, d.primary, button.y);
                Free(ok);
                Place((RectTransform)ok.transform, new UnityEngine.Rect(x, size.y - button.y - DialogSpec.ButtonBottom, button.x, button.y));
                ok.GetComponentInChildren<Text>().fontSize = UiSpec.Notice.ButtonFont;
                x += button.x + gap;
            }
            return go;
        }

        public static GameObject Notice(Transform parent, string title, string body, string button = DialogSpec.Notice.Close, Action onClose = null)
        {
            Image block = Image("Notice", Overlay(parent), new Color(0, 0, 0, 0));
            Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            const float Pad = DialogSpec.Notice.Pad, BodyW = DialogSpec.Notice.BodyW, ButtonW = DialogSpec.Notice.ButtonW, ButtonH = DialogSpec.Notice.ButtonH;
            Text t = Games.UI.Screens.Hu.Txt(block.transform, "Title", title, DialogSpec.Notice.TitleFont, UiColor.Of(DialogSpec.Notice.TitleColor), true, TextAnchor.UpperCenter, 0, 0, BodyW, DialogSpec.Notice.TitleHeight);
            float titleH = t.preferredHeight / Games.UI.Screens.Hu.S;
            Text b = Games.UI.Screens.Hu.Para(block.transform, "Body", body, DialogSpec.Notice.BodyFont, UiColor.Of(DialogSpec.Notice.BodyColor), false, TextAnchor.UpperCenter, 0, 0, BodyW, DialogSpec.Notice.BodyMaxHeight);
            float bodyH = b.preferredHeight / Games.UI.Screens.Hu.S;
            float w = BodyW + Pad * 2, h = Pad + titleH + DialogSpec.Notice.TitleGap + bodyH + DialogSpec.Notice.ButtonGap + ButtonH + Pad;
            float x = (Games.UI.Screens.Hu.W0 - w) / 2, y = (Games.UI.Screens.Hu.H0 - h) / 2;
            Image frame = Games.UI.Screens.Hu.Nine(block.transform, "Box", DialogSpec.Notice.Frame, DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder,
                DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder, x, y, w, h, Games.UI.Screens.Edge.C);
            frame.raycastTarget = true;
            frame.transform.SetAsFirstSibling();
            Games.UI.Screens.Hu.Put(t.rectTransform, Games.UI.Screens.Edge.C, x + Pad, y + Pad, BodyW, titleH);
            Games.UI.Screens.Hu.Put(b.rectTransform, Games.UI.Screens.Edge.C, x + Pad, y + Pad + titleH + DialogSpec.Notice.TitleGap, BodyW, bodyH);
            t.transform.SetAsLastSibling();
            b.transform.SetAsLastSibling();
            Image btn = Games.UI.Screens.Hu.Nine(block.transform, button, DialogSpec.Notice.Button, DialogSpec.Notice.ButtonBorder, DialogSpec.Notice.ButtonBorder,
                DialogSpec.Notice.ButtonBorder, DialogSpec.Notice.ButtonBorder, x + (w - ButtonW) / 2,
                y + Pad + titleH + DialogSpec.Notice.TitleGap + bodyH + DialogSpec.Notice.ButtonGap, ButtonW, ButtonH, Games.UI.Screens.Edge.C);
            Games.UI.Screens.Hu.Txt(btn.transform, "Label", button, DialogSpec.Notice.ButtonFont, UiColor.Of(DialogSpec.Notice.ButtonTextColor), true, TextAnchor.MiddleCenter, 0, 0, ButtonW, ButtonH,
                Games.UI.Screens.Edge.TL, DialogSpec.Notice.ButtonOutline, UiColor.Of(DialogSpec.Notice.ButtonOutlineColor));
            Games.UI.Screens.Hu.Click(btn, () => { UnityEngine.Object.Destroy(go); onClose?.Invoke(); });
            return go;
        }

        public static GameObject Confirm(Transform parent, string title, string body, Action onYes, Action onNo = null,
            string yes = DialogSpec.Yes, string no = DialogSpec.No) =>
            Dialog(parent, title, body, new DialogButton(no, onNo), new DialogButton(yes, onYes, true));

        public static UiToast Toast(Transform parent, string text, float seconds = 0f)
        {
            Transform overlay = Overlay(parent);
            var live = new System.Collections.Generic.List<UiToast>(overlay.GetComponentsInChildren<UiToast>());
            live.RemoveAll(x => x.closing);
            while (live.Count >= ToastSpec.MaxLive) { live[0].closing = true; UnityEngine.Object.Destroy(live[0].gameObject); live.RemoveAt(0); }
            text ??= "";
            var root = overlay as RectTransform;
            float stageW = root != null && root.rect.width > 0 ? root.rect.width / Games.UI.Screens.Hu.S : Games.UI.Screens.Hu.W0;
            float maxW = Mathf.Max(ToastSpec.MinWidth, Mathf.Min(ToastSpec.MaxWidth, stageW - ToastSpec.StageMargin));
            Image bg = Games.UI.Screens.Hu.Nine(overlay, "Toast", ToastSpec.Background, ToastSpec.BorderSide, ToastSpec.BorderSide, ToastSpec.BorderCap, ToastSpec.BorderCap,
                0, 0, ToastSpec.MinWidth, ToastSpec.MinHeight, Games.UI.Screens.Edge.C);
            bg.raycastTarget = false;
            Text t = Games.UI.Screens.Hu.Para(bg.transform, "Text", text, ToastSpec.Font, UiColor.Of(ToastSpec.TextColor), true, TextAnchor.MiddleCenter, 0, 0,
                maxW - ToastSpec.TextPad, ToastSpec.MeasureHeight);
            float textW = Mathf.Ceil(Mathf.Min(t.preferredWidth / Games.UI.Screens.Hu.S, maxW - ToastSpec.TextPad));
            float w = Mathf.Max(ToastSpec.MinWidth, Mathf.Min(maxW, textW + ToastSpec.TextPad));
            Games.UI.Screens.Hu.Put(t.rectTransform, Games.UI.Screens.Edge.TL, ToastSpec.TextLeft, 0, w - ToastSpec.TextPad, ToastSpec.InitialTextHeight);
            float textH = Mathf.Ceil(t.preferredHeight / Games.UI.Screens.Hu.S);
            float h = Mathf.Max(ToastSpec.MinHeight, textH + ToastSpec.HeightPad);
            Games.UI.Screens.Hu.Put(bg.rectTransform, Games.UI.Screens.Edge.C, (Games.UI.Screens.Hu.W0 - w) / 2, 0, w, h);
            Games.UI.Screens.Hu.Put(t.rectTransform, Games.UI.Screens.Edge.TL, ToastSpec.TextLeft, 0, w - ToastSpec.TextPad, h);

            var toast = bg.gameObject.AddComponent<UiToast>();
            toast.seconds = seconds > 0 ? seconds : Duration(text);
            toast.w = w;
            toast.h = h;
            live.Add(toast);
            float top = Games.UI.Screens.Hu.H0 * (1 - ToastSpec.CenterFromBottom) - h / 2;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (i < live.Count - 1) top -= live[i].h + ToastSpec.StackGap;
                Games.UI.Screens.Hu.Put((RectTransform)live[i].transform, Games.UI.Screens.Edge.C, (Games.UI.Screens.Hu.W0 - live[i].w) / 2, top,
                    live[i].w, live[i].h);
            }
            return toast;
        }

        public static float Duration(string text)
        {
            text ??= "";
            int lines = 1;
            foreach (char ch in text) if (ch == '\n') lines++;
            float cap = Mathf.Min(ToastSpec.Duration.Cap, ToastSpec.Duration.CapBase + ToastSpec.Duration.CapPerLine * (lines - 1));
            return Mathf.Max(ToastSpec.Duration.Min, Mathf.Min(cap, ToastSpec.Duration.Base + ToastSpec.Duration.PerChar * text.Length));
        }

        public static UiLoading Loading(Transform parent, string text = DialogSpec.Loading.Text)
        {
            Image dim = Image("Loading", Overlay(parent), new Color(0, 0, 0, DialogSpec.Loading.DimAlpha));
            Stretch(dim.rectTransform);

            RectTransform spinner = Center(Node("Spinner", dim.transform), DialogSpec.Loading.SpinnerSize, DialogSpec.Loading.SpinnerOffset);
            const int dots = DialogSpec.Loading.Dots;
            for (int i = 0; i < dots; i++)
            {
                float a = i * Mathf.PI * 2 / dots;
                Image dot = Image("Dot", spinner, new Color(1, 1, 1, DialogSpec.Loading.DotAlphaMin + DialogSpec.Loading.DotAlphaRange * i / (dots - 1)), Circle);
                Center(dot.rectTransform, DialogSpec.Loading.DotSize, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * DialogSpec.Loading.DotRadius);
                dot.raycastTarget = false;
            }
            Text t = Label("Text", dim.transform, text, DialogSpec.Loading.TextFont, UiColor.Of(DialogSpec.Loading.TextColor), TextAnchor.MiddleCenter);
            Center(t.rectTransform, DialogSpec.Loading.TextSize, DialogSpec.Loading.TextOffset);

            dim.gameObject.AddComponent<UiModal>();
            var loading = dim.gameObject.AddComponent<UiLoading>();
            loading.spinner = spinner;
            loading.label = t;
            return loading;
        }
    }

    public sealed class UiModal : MonoBehaviour { }

    public sealed class UiToast : MonoBehaviour
    {
        const float Fade = ToastSpec.Fade;
        public float seconds = ToastSpec.DefaultSeconds;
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

        void Update() => spinner.Rotate(0, 0, DialogSpec.Loading.DegreesPerSecond * Time.unscaledDeltaTime);
    }
}
