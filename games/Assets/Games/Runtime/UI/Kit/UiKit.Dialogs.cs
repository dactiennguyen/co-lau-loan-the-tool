using System;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public static partial class UiKit
    {
        public readonly struct DialogButton
        {
            public readonly string Label;
            public readonly Action OnClick;
            public readonly bool Primary;

            public DialogButton(string label, Action onClick = null, bool primary = false)
            {
                Label = label;
                OnClick = onClick;
                Primary = primary;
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

            Vector2 size = DialogSpec.Size, button = DialogSpec.ButtonSize;
            Image box = Image("Box", dim.transform, Theme.panelSprite != null ? Color.white : UiColor.Of(DialogSpec.BoxColor),
                Theme.panelSprite != null ? Theme.panelSprite : Rounded);
            Center(box.rectTransform, size);
            Color dark = UiColor.Of(DialogSpec.TextColor);
            Text t = Label("Title", box.transform, title, DialogSpec.TitleFont, dark, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(t.rectTransform, new UnityEngine.Rect(0, DialogSpec.TitleTop, size.x, DialogSpec.TitleHeight));
            Text b = Label("Body", box.transform, body, DialogSpec.BodyFont, dark, TextAnchor.UpperCenter);
            Place(b.rectTransform, new UnityEngine.Rect(DialogSpec.BodyLeft, DialogSpec.BodyTop, size.x - DialogSpec.BodyWidthTrim, DialogSpec.BodyHeight));

            const float gap = DialogSpec.ButtonGap;
            float x = (size.x - (buttons.Length * button.x + (buttons.Length - 1) * gap)) / 2;
            foreach (DialogButton d in buttons)
            {
                Action click = d.OnClick;
                Button ok = Button(d.Label, box.transform, d.Label, () => { UnityEngine.Object.Destroy(go); click?.Invoke(); }, d.Primary, button.y);
                Free(ok);
                Place((RectTransform)ok.transform, new UnityEngine.Rect(x, size.y - button.y - DialogSpec.ButtonBottom, button.x, button.y));
                ok.GetComponentInChildren<Text>().fontSize = DialogSpec.ButtonFont;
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
            const float pad = DialogSpec.Notice.Pad, bodyW = DialogSpec.Notice.BodyW, buttonW = DialogSpec.Notice.ButtonW, buttonH = DialogSpec.Notice.ButtonH;
            Text t = Games.UI.Screens.Hu.Txt(block.transform, "Title", title, DialogSpec.Notice.TitleFont, UiColor.Of(Palette.Navy), true, TextAnchor.UpperCenter, 0, 0, bodyW, DialogSpec.Notice.TitleHeight);
            float titleH = t.preferredHeight / HudStageSpec.Scale;
            Text b = Games.UI.Screens.Hu.Para(block.transform, "Body", body, DialogSpec.Notice.BodyFont, UiColor.Of(Palette.Black), false, TextAnchor.UpperCenter, 0, 0, bodyW, DialogSpec.Notice.BodyMaxHeight);
            float bodyH = b.preferredHeight / HudStageSpec.Scale;
            float w = bodyW + pad * 2, h = pad + titleH + DialogSpec.Notice.TitleGap + bodyH + DialogSpec.Notice.ButtonGap + buttonH + pad;
            float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
            Image frame = Games.UI.Screens.Hu.Nine(block.transform, "Box", DialogSpec.Notice.Frame, DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder,
                DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder, x, y, w, h, Games.UI.Screens.Edge.C);
            frame.raycastTarget = true;
            frame.transform.SetAsFirstSibling();
            Games.UI.Screens.Hu.Put(t.rectTransform, Games.UI.Screens.Edge.C, x + pad, y + pad, bodyW, titleH);
            Games.UI.Screens.Hu.Put(b.rectTransform, Games.UI.Screens.Edge.C, x + pad, y + pad + titleH + DialogSpec.Notice.TitleGap, bodyW, bodyH);
            t.transform.SetAsLastSibling();
            b.transform.SetAsLastSibling();
            Image btn = Games.UI.Screens.Hu.Nine(block.transform, button, HudFrameSpec.Button.Gray, DialogSpec.Notice.ButtonBorder, DialogSpec.Notice.ButtonBorder,
                DialogSpec.Notice.ButtonBorder, DialogSpec.Notice.ButtonBorder, x + (w - buttonW) / 2,
                y + pad + titleH + DialogSpec.Notice.TitleGap + bodyH + DialogSpec.Notice.ButtonGap, buttonW, buttonH, Games.UI.Screens.Edge.C);
            Games.UI.Screens.Hu.Txt(btn.transform, "Label", button, DialogSpec.Notice.ButtonFont, UiColor.Of(Palette.White), true, TextAnchor.MiddleCenter, 0, 0, buttonW, buttonH,
                Games.UI.Screens.Edge.TL, DialogSpec.Notice.ButtonOutline, UiColor.Of(Palette.Black));
            Games.UI.Screens.Hu.Click(btn, () => { UnityEngine.Object.Destroy(go); onClose?.Invoke(); });
            return go;
        }

        public static GameObject Confirm(Transform parent, string title, string body, Action onYes, Action onNo = null,
            string yes = DialogSpec.Yes, string no = DialogSpec.No) =>
            Dialog(parent, title, body, new DialogButton(yes, onYes, true), new DialogButton(no, onNo));

        public static GameObject Ask(Transform parent, string body, Action onYes, Action onNo = null, string yes = DialogSpec.Ask.Yes,
            string no = DialogSpec.Ask.No)
        {
            Image block = Image("Ask", Overlay(parent), new Color(0, 0, 0, 0));
            Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            const float pad = DialogSpec.Notice.Pad, bodyW = DialogSpec.Notice.BodyW, buttonW = DialogSpec.Notice.ButtonW, buttonH = DialogSpec.Notice.ButtonH;
            const float side = DialogSpec.Ask.ButtonSide;
            Text b = Games.UI.Screens.Hu.Para(block.transform, "Body", body, DialogSpec.Notice.BodyFont, UiColor.Of(Palette.Black), false, TextAnchor.UpperCenter, 0, 0,
                bodyW, DialogSpec.Notice.BodyMaxHeight);
            float bodyH = b.preferredHeight / HudStageSpec.Scale;
            float w = bodyW + pad * 2, h = pad + bodyH + DialogSpec.Notice.ButtonGap + buttonH + pad;
            float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
            Image frame = Games.UI.Screens.Hu.Nine(block.transform, "Box", DialogSpec.Notice.Frame, DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder,
                DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder, x, y, w, h, Games.UI.Screens.Edge.C);
            frame.raycastTarget = true;
            frame.transform.SetAsFirstSibling();
            Games.UI.Screens.Hu.Put(b.rectTransform, Games.UI.Screens.Edge.C, x + pad, y + pad, bodyW, bodyH);
            float by = y + pad + bodyH + DialogSpec.Notice.ButtonGap, bx = x + (w - (buttonW * 2 + side * 2)) / 2;
            void Button(string label, string key, float left, Action click)
            {
                Image btn = Games.UI.Screens.Hu.Nine(block.transform, label, key, DialogSpec.Notice.ButtonBorder, DialogSpec.Notice.ButtonBorder,
                    DialogSpec.Notice.ButtonBorder, DialogSpec.Notice.ButtonBorder, left, by, buttonW, buttonH, Games.UI.Screens.Edge.C);
                Games.UI.Screens.Hu.Txt(btn.transform, "Label", label, DialogSpec.Notice.ButtonFont, UiColor.Of(Palette.White), true, TextAnchor.MiddleCenter, 0, 0,
                    buttonW, buttonH, Games.UI.Screens.Edge.TL, DialogSpec.Notice.ButtonOutline, UiColor.Of(Palette.Black));
                Games.UI.Screens.Hu.Click(btn, () => { UnityEngine.Object.Destroy(go); click?.Invoke(); });
            }
            Button(yes, HudFrameSpec.Button.Blue, bx, onYes);
            Button(no, HudFrameSpec.Button.Gray, bx + buttonW + side * 2, onNo);
            return go;
        }

        public static UiToast Toast(Transform parent, string text, float seconds = 0f)
        {
            Transform overlay = Overlay(parent);
            var live = new System.Collections.Generic.List<UiToast>(overlay.GetComponentsInChildren<UiToast>());
            live.RemoveAll(x => x.Closing);
            while (live.Count >= ToastSpec.MaxLive) { live[0].Closing = true; UnityEngine.Object.Destroy(live[0].gameObject); live.RemoveAt(0); }
            text ??= "";
            var root = overlay as RectTransform;
            float stageW = root != null && root.rect.width > 0 ? root.rect.width / HudStageSpec.Scale : HudStageSpec.Width;
            float maxW = Mathf.Max(ToastSpec.MinWidth, Mathf.Min(ToastSpec.MaxWidth, stageW - ToastSpec.StageMargin));
            Image bg = Games.UI.Screens.Hu.Nine(overlay, "Toast", ToastSpec.Background, ToastSpec.BorderSide, ToastSpec.BorderSide, ToastSpec.BorderCap, ToastSpec.BorderCap,
                0, 0, ToastSpec.MinWidth, ToastSpec.MinHeight, Games.UI.Screens.Edge.C);
            bg.raycastTarget = false;
            Text t = Games.UI.Screens.Hu.Para(bg.transform, "Text", text, ToastSpec.Font, UiColor.Of(Palette.White), true, TextAnchor.MiddleCenter, 0, 0,
                maxW - ToastSpec.TextPad, ToastSpec.MeasureHeight);
            float textW = Mathf.Ceil(Mathf.Min(t.preferredWidth / HudStageSpec.Scale, maxW - ToastSpec.TextPad));
            float w = Mathf.Max(ToastSpec.MinWidth, Mathf.Min(maxW, textW + ToastSpec.TextPad));
            Games.UI.Screens.Hu.Put(t.rectTransform, Games.UI.Screens.Edge.TL, ToastSpec.TextLeft, 0, w - ToastSpec.TextPad, ToastSpec.InitialTextHeight);
            float textH = Mathf.Ceil(t.preferredHeight / HudStageSpec.Scale);
            float h = Mathf.Max(ToastSpec.MinHeight, textH + ToastSpec.HeightPad);
            Games.UI.Screens.Hu.Put(bg.rectTransform, Games.UI.Screens.Edge.C, (HudStageSpec.Width - w) / 2, 0, w, h);
            Games.UI.Screens.Hu.Put(t.rectTransform, Games.UI.Screens.Edge.TL, ToastSpec.TextLeft, 0, w - ToastSpec.TextPad, h);

            UiToast toast = bg.gameObject.AddComponent<UiToast>();
            toast.seconds = seconds > 0 ? seconds : Duration(text);
            toast.W = w;
            toast.H = h;
            live.Add(toast);
            float top = HudStageSpec.Height * (1 - ToastSpec.CenterFromBottom) - h / 2;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (i < live.Count - 1) top -= live[i].H + ToastSpec.StackGap;
                Games.UI.Screens.Hu.Put((RectTransform)live[i].transform, Games.UI.Screens.Edge.C, (HudStageSpec.Width - live[i].W) / 2, top,
                    live[i].W, live[i].H);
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
            Text t = Label("Text", dim.transform, text, DialogSpec.Loading.TextFont, UiColor.Of(Palette.White), TextAnchor.MiddleCenter);
            Center(t.rectTransform, DialogSpec.Loading.TextSize, DialogSpec.Loading.TextOffset);

            dim.gameObject.AddComponent<UiModal>();
            UiLoading loading = dim.gameObject.AddComponent<UiLoading>();
            loading.Spinner = spinner;
            loading.Label = t;
            return loading;
        }
    }

    public sealed class UiModal : MonoBehaviour { }

    public sealed class UiToast : MonoBehaviour
    {
        public float seconds = ToastSpec.DefaultSeconds;
        internal float W, H;
        internal bool Closing;
        float _age;
        CanvasGroup _group;

        void Awake() => _group = gameObject.AddComponent<CanvasGroup>();

        void Update()
        {
            _age += GameClock.UnscaledDeltaTime;
            _group.alpha = Mathf.Clamp01(Mathf.Min(_age / ToastSpec.Fade, (seconds + ToastSpec.Fade - _age) / ToastSpec.Fade));
            if (_age >= seconds + ToastSpec.Fade) Destroy(gameObject);
        }
    }

    public sealed class UiLoading : MonoBehaviour
    {
        internal RectTransform Spinner;
        internal Text Label;
        public float CloseAfter;
        float _age;

        public static bool Active => FindObjectOfType<UiLoading>() != null;

        public string Message
        {
            get => Label.text;
            set => Label.text = value ?? "";
        }

        public void Close()
        {
            if (this != null) Destroy(gameObject);
        }

        void Update()
        {
            Spinner.Rotate(0, 0, DialogSpec.Loading.DegreesPerSecond * GameClock.UnscaledDeltaTime);
            _age += GameClock.UnscaledDeltaTime;
            if (CloseAfter > 0 && _age >= CloseAfter) Close();
        }
    }
}
