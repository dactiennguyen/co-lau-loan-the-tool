using System;
using Games.Core.Common;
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

        /// <param name="button">Nhãn nút; null là <see cref="DialogSpec.Notice.Close"/>.</param>
        public static GameObject Notice(Transform parent, string title, string body, string button = null, Action onClose = null)
        {
            button ??= DialogSpec.Notice.Close;
            Image block = Image("Notice", Overlay(parent), new Color(0, 0, 0, 0));
            Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            const float pad = DialogSpec.Notice.Pad, bodyW = DialogSpec.Notice.BodyW, buttonW = DialogSpec.Notice.ButtonW, buttonH = DialogSpec.Notice.ButtonH;
            Text t = Games.UI.Screens.HudUi.Txt(block.transform, "Title", title, DialogSpec.Notice.TitleFont, UiColor.Of(Palette.Navy), true, TextAnchor.UpperCenter, 0, 0, bodyW, DialogSpec.Notice.TitleHeight);
            float titleH = t.preferredHeight / HudStageSpec.Scale;
            Text b = Games.UI.Screens.HudUi.Para(block.transform, "Body", body, DialogSpec.Notice.BodyFont, UiColor.Of(Palette.Black), false, TextAnchor.UpperCenter, 0, 0, bodyW, DialogSpec.Notice.BodyMaxHeight);
            Image frame = Games.UI.Screens.HudUi.Nine(block.transform, "Box", DialogSpec.Notice.Frame, DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder,
                DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder, 0, 0, bodyW, buttonH, Games.UI.Screens.Edge.C);
            frame.raycastTarget = true;
            frame.transform.SetAsFirstSibling();
            t.transform.SetAsLastSibling();
            b.transform.SetAsLastSibling();
            Image btn = Games.UI.Screens.HudUi.Nine(block.transform, button, HudFrameSpec.Button.Gray, DialogSpec.Notice.ButtonBorder, DialogSpec.Notice.ButtonBorder,
                DialogSpec.Notice.ButtonBorder, DialogSpec.Notice.ButtonBorder, 0, 0, buttonW, buttonH, Games.UI.Screens.Edge.C);
            Games.UI.Screens.HudUi.Txt(btn.transform, "Label", button, DialogSpec.Notice.ButtonFont, UiColor.Of(Palette.White), true, TextAnchor.MiddleCenter, 0, 0, buttonW, buttonH,
                Games.UI.Screens.Edge.TL, DialogSpec.Notice.ButtonOutline, UiColor.Of(Palette.Black));
            Games.UI.Screens.HudUi.Click(btn, () => { UnityEngine.Object.Destroy(go); onClose?.Invoke(); });

            // Khung, chữ và nút theo chiều cao thân chữ; xếp lại khi chữ vẽ thật cao hơn lúc đo (UiNoticeFit).
            void Layout(float bodyH)
            {
                float w = bodyW + pad * 2, h = pad + titleH + DialogSpec.Notice.TitleGap + bodyH + DialogSpec.Notice.ButtonGap + buttonH + pad;
                float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
                Games.UI.Screens.HudUi.Put(frame.rectTransform, Games.UI.Screens.Edge.C, x, y, w, h);
                Games.UI.Screens.HudUi.Put(t.rectTransform, Games.UI.Screens.Edge.C, x + pad, y + pad, bodyW, titleH);
                Games.UI.Screens.HudUi.Put(b.rectTransform, Games.UI.Screens.Edge.C, x + pad, y + pad + titleH + DialogSpec.Notice.TitleGap, bodyW, bodyH);
                Games.UI.Screens.HudUi.Put(btn.rectTransform, Games.UI.Screens.Edge.C, x + (w - buttonW) / 2,
                    y + pad + titleH + DialogSpec.Notice.TitleGap + bodyH + DialogSpec.Notice.ButtonGap, buttonW, buttonH);
            }
            float measured = BodyHeight(b);
            Layout(measured);
            UiNoticeFit fit = go.AddComponent<UiNoticeFit>();
            fit.Body = b;
            fit.Height = measured;
            fit.Layout = Layout;
            return go;
        }

        /// <summary>Chiều cao thân chữ của hộp thông báo (đơn vị sân khấu), không quá <see cref="DialogSpec.Notice.BodyMaxHeight"/>.</summary>
        internal static float BodyHeight(Text body) =>
            Mathf.Min(Mathf.Ceil(body.preferredHeight / HudStageSpec.Scale), DialogSpec.Notice.BodyMaxHeight);

        public static GameObject Confirm(Transform parent, string title, string body, Action onYes, Action onNo = null,
            string yes = null, string no = null) =>
            Dialog(parent, title, body, new DialogButton(yes ?? DialogSpec.Yes, onYes, true), new DialogButton(no ?? DialogSpec.No, onNo));

        // docs/app/battle-screen.md#hộp-đầu-hàng
        public static GameObject Ask(Transform parent, string body, Action onYes, Action onNo = null, string yes = null, string no = null)
        {
            yes ??= DialogSpec.Ask.Yes;
            no ??= DialogSpec.Ask.No;
            Image block = Image("Ask", Overlay(parent), new Color(0, 0, 0, 0));
            Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            (int realW, int realH) = StageSize.Current();
            bool portrait = StageMode.Portrait;
            float stageW = portrait ? realW : HudStageSpec.Width, stageH = portrait ? realH : HudStageSpec.Height;
            const Games.UI.Screens.Edge centre = Games.UI.Screens.Edge.C;
            float bodyW = AskLayout.BodyWidth(stageW);
            Text b = Games.UI.Screens.HudUi.Para(block.transform, "Body", body, DialogSpec.Notice.BodyFont, UiColor.Of(Palette.Black), false, TextAnchor.MiddleCenter, 0, 0,
                bodyW, DialogSpec.Notice.BodyMaxHeight);
            float bodyH = AskLayout.BodyHeight(AskLayout.Lines(b, bodyW));
            Text ButtonLabel(string text) => Games.UI.Screens.HudUi.Txt(block.transform, "Label", text, DialogSpec.Notice.ButtonFont, UiColor.Of(Palette.White), true,
                TextAnchor.MiddleCenter, 0, 0, 0, DialogSpec.Ask.ButtonH, Games.UI.Screens.Edge.TL, DialogSpec.Notice.ButtonOutline, UiColor.Of(Palette.Black));
            Text yesText = ButtonLabel(yes), noText = ButtonLabel(no);
            float yesW = AskLayout.ButtonWidth(yesText.preferredWidth / HudStageSpec.Scale, DialogSpec.Ask.YesUp, DialogSpec.Ask.YesDown);
            float noW = AskLayout.ButtonWidth(noText.preferredWidth / HudStageSpec.Scale, DialogSpec.Ask.NoUp, DialogSpec.Ask.NoDown);
            AskBox box = AskLayout.Layout(stageW, stageH, bodyH, yesW, noW);
            if (portrait)
            {
                Vector2 d = new Vector2((HudStageSpec.Width - realW) / 2f, (HudStageSpec.Height - realH) / 2f);
                Rect Shift(Rect r) => new Rect(r.position + d, r.size);
                box = new AskBox(Shift(box.Frame), Shift(box.Body), Shift(box.Yes), Shift(box.No));
            }
            const int frameBorder = DialogSpec.Notice.FrameBorder, buttonBorder = DialogSpec.Notice.ButtonBorder;
            Image frame = Games.UI.Screens.HudUi.Nine(block.transform, "Box", DialogSpec.Notice.Frame, frameBorder, frameBorder, frameBorder, frameBorder,
                box.Frame.x, box.Frame.y, box.Frame.width, box.Frame.height, centre);
            frame.raycastTarget = true;
            frame.transform.SetAsFirstSibling();
            Games.UI.Screens.HudUi.Put(b.rectTransform, centre, box.Body);
            b.transform.SetAsLastSibling();
            var slice = new Vector4(buttonBorder, buttonBorder, buttonBorder, buttonBorder);
            void Choose(bool pickYes)
            {
                UnityEngine.Object.Destroy(go);
                (pickYes ? onYes : onNo)?.Invoke();
            }
            Image MakeButton(string name, string key, string downKey, Rect r, Text label, bool pickYes)
            {
                Image btn = Games.UI.Screens.HudUi.Nine(block.transform, name, key, slice, r, centre);
                label.transform.SetParent(btn.transform, false);
                Games.UI.Screens.HudUi.Put(label.rectTransform, 0, 0, r.width, r.height);
                Button button = Games.UI.Screens.HudUi.Click(btn, () => Choose(pickYes));
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState { pressedSprite = Games.UI.Screens.HudUi.Sliced(downKey, slice) };
                return btn;
            }
            Image yesButton = MakeButton(yes, HudFrameSpec.Button.Blue, DialogSpec.Ask.YesDownKey, box.Yes, yesText, true);
            Image noButton = MakeButton(no, HudFrameSpec.Button.Gray, DialogSpec.Ask.NoDownKey, box.No, noText, false);
            UiAskKeys keys = go.AddComponent<UiAskKeys>();
            keys.Yes = yesButton;
            keys.No = noButton;
            keys.YesUp = yesButton.sprite;
            keys.NoUp = noButton.sprite;
            keys.YesDown = Games.UI.Screens.HudUi.Sliced(DialogSpec.Ask.YesDownKey, slice);
            keys.NoDown = Games.UI.Screens.HudUi.Sliced(DialogSpec.Ask.NoDownKey, slice);
            keys.Choose = Choose;
            return go;
        }

        public enum ToastJoin { Skip, Repeat, Append, New }

        // docs/app/hud-windows.md#toast-trùng-lời
        public static (ToastJoin how, int index) JoinToast(System.Collections.Generic.IReadOnlyList<(string text, bool closing, float sinceChange)> live, string text)
        {
            if (string.IsNullOrEmpty(text) || JavaTrim(text).Length == 0) return (ToastJoin.Skip, -1);
            int last = live.Count - 1;
            if (last >= 0 && !live[last].closing && live[last].sinceChange < ToastSpec.Join.Within && Lines(live[last].text) + Lines(text) <= ToastSpec.Join.MaxLines)
                return (ToastJoin.Append, last);
            for (int i = 0; i < live.Count; i++)
                if (!live[i].closing && live[i].text == text) return (ToastJoin.Repeat, i);
            return (ToastJoin.New, -1);
        }

        static string JavaTrim(string s)
        {
            int a = 0, b = s.Length;
            while (a < b && s[a] <= ' ') a++;
            while (b > a && s[b - 1] <= ' ') b--;
            return s.Substring(a, b - a);
        }

        static int Lines(string text)
        {
            int lines = 1;
            foreach (char ch in text ?? "") if (ch == '\n') lines++;
            return lines;
        }

        public static UiToast Toast(Transform parent, string text, float seconds = 0f)
        {
            Transform overlay = Overlay(parent);
            var live = new System.Collections.Generic.List<UiToast>(overlay.GetComponentsInChildren<UiToast>());
            live.RemoveAll(x => x.Closing);
            var states = live.ConvertAll(x => (x.Text, x.Fading, x.SinceChange));
            (ToastJoin how, int index) = JoinToast(states, text);
            if (how == ToastJoin.Skip) return null;
            if (how == ToastJoin.Repeat)
            {
                live[index].Repeat();
                return live[index];
            }
            UiToast toast;
            if (how == ToastJoin.Append)
            {
                toast = live[index];
                toast.Append(text);
                LayoutToast(overlay, toast, toast.Text);
            }
            else
            {
                while (live.Count >= ToastSpec.MaxLive) { live[0].Closing = true; UnityEngine.Object.Destroy(live[0].gameObject); live.RemoveAt(0); }
                Image bg = Games.UI.Screens.HudUi.Nine(overlay, "Toast", ToastSpec.Background, ToastSpec.BorderSide, ToastSpec.BorderSide, ToastSpec.BorderCap, ToastSpec.BorderCap,
                    0, 0, ToastSpec.MinWidth, ToastSpec.MinHeight, Games.UI.Screens.Edge.C);
                bg.raycastTarget = false;
                Text t = Games.UI.Screens.HudUi.Para(bg.transform, "Text", text, ToastSpec.Font, UiColor.Of(Palette.White), true, TextAnchor.MiddleCenter, 0, 0,
                    ToastSpec.MinWidth, ToastSpec.MeasureHeight);
                toast = bg.gameObject.AddComponent<UiToast>();
                toast.Label = t;
                toast.Text = text;
                toast.seconds = seconds > 0 ? seconds : Duration(text);
                toast.FixedSeconds = seconds > 0;
                LayoutToast(overlay, toast, text);
                live.Add(toast);
            }
            int sh = StageSize.Current().h;
            var heights = new float[live.Count];
            for (int i = 0; i < live.Count; i++) heights[i] = live[i].H;
            float[] bottom = ToastBottoms(sh, heights);
            for (int i = 0; i < live.Count; i++)
            {
                float top = sh - bottom[i] - live[i].H;
                Games.UI.Screens.HudUi.Put((RectTransform)live[i].transform, Games.UI.Screens.Edge.C, (HudStageSpec.Width - live[i].W) / 2,
                    top + (HudStageSpec.Height - sh) / 2f, live[i].W, live[i].H);
            }
            return toast;
        }

        static void LayoutToast(Transform overlay, UiToast toast, string text)
        {
            var root = overlay as RectTransform;
            float stageW = root != null && root.rect.width > 0 ? root.rect.width / HudStageSpec.Scale : HudStageSpec.Width;
            // Dọc: lớp phủ vẫn theo khung thiết kế ngang, nên lấy rộng stage thật (sqv.a1: tối đa max(220, min(600, W − 64))).
            bool portrait = StageMode.Portrait;
            if (portrait) stageW = StageSize.Current().w;
            float maxW = Mathf.Max(ToastSpec.MinWidth, Mathf.Min(ToastSpec.MaxWidth, stageW - ToastSpec.StageMargin));
            Text t = toast.Label;
            t.text = text;
            if (portrait) t.horizontalOverflow = HorizontalWrapMode.Wrap;
            Games.UI.Screens.HudUi.Put(t.rectTransform, Games.UI.Screens.Edge.TL, 0, 0, maxW - ToastSpec.TextPad, ToastSpec.MeasureHeight);
            float textW = Mathf.Ceil(Mathf.Min(t.preferredWidth / HudStageSpec.Scale, maxW - ToastSpec.TextPad));
            // Chữ chưa chạm tối đa thì game gốc không ngắt (rộng = ceil(chữ) + 168): khi dọc giữ một dòng, khỏi ngắt vì làm tròn điểm ảnh.
            if (portrait && t.preferredWidth / HudStageSpec.Scale < maxW - ToastSpec.TextPad) t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = Mathf.Max(ToastSpec.MinWidth, Mathf.Min(maxW, textW + ToastSpec.TextPad));
            Games.UI.Screens.HudUi.Put(t.rectTransform, Games.UI.Screens.Edge.TL, ToastSpec.TextLeft, 0, w - ToastSpec.TextPad, ToastSpec.InitialTextHeight);
            float textH = Mathf.Ceil(t.preferredHeight / HudStageSpec.Scale);
            float h = Mathf.Max(ToastSpec.MinHeight, textH + ToastSpec.HeightPad);
            Games.UI.Screens.HudUi.Put((RectTransform)toast.transform, Games.UI.Screens.Edge.C, (HudStageSpec.Width - w) / 2, 0, w, h);
            Games.UI.Screens.HudUi.Put(t.rectTransform, Games.UI.Screens.Edge.TL, ToastSpec.TextLeft, 0, w - ToastSpec.TextPad, h);
            toast.W = w;
            toast.H = h;
        }

        // docs/app/hud-windows.md#toast-và-hộp-thông-báo
        public static float[] ToastBottoms(float stageHeight, System.Collections.Generic.IReadOnlyList<float> heights)
        {
            int n = heights.Count;
            var bottom = new float[n];
            if (n == 0) return bottom;
            bottom[n - 1] = stageHeight * ToastSpec.CenterFromBottom - heights[n - 1] / 2;
            for (int i = n - 2; i >= 0; i--) bottom[i] = bottom[i + 1] + heights[i + 1] + ToastSpec.StackGap;
            float shift = Mathf.Min(bottom[0] + heights[0] - (stageHeight - ToastSpec.TopMargin), bottom[n - 1] - ToastSpec.BottomMargin);
            if (shift > 0)
                for (int i = 0; i < n; i++) bottom[i] -= shift;
            return bottom;
        }

        public static float Duration(string text)
        {
            text ??= "";
            int lines = 1;
            foreach (char ch in text) if (ch == '\n') lines++;
            float cap = Mathf.Min(ToastSpec.Duration.Cap, ToastSpec.Duration.CapBase + ToastSpec.Duration.CapPerLine * (lines - 1));
            return Mathf.Max(ToastSpec.Duration.Min, Mathf.Min(cap, ToastSpec.Duration.Base + ToastSpec.Duration.PerChar * text.Length));
        }

        public static UiLoading Loading(Transform parent, string text = null)
        {
            text ??= DialogSpec.Loading.Text;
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

    /// <summary>
    /// Hộp <see cref="UiKit.Notice"/>: đo lại thân chữ vài khung hình đầu và xếp lại khung, nút khi chữ thật cao hơn lúc dựng
    /// (chữ tiếng Việt dài: lúc dựng đo ra ít dòng hơn lúc vẽ, dòng cuối bị nút đè; mock 04/12).
    /// </summary>
    internal sealed class UiNoticeFit : MonoBehaviour
    {
        public Text Body;
        public float Height;
        public Action<float> Layout;
        int _frames;

        void LateUpdate()
        {
            if (Body == null || Layout == null || ++_frames > 3)
            {
                enabled = false;
                return;
            }
            float h = UiKit.BodyHeight(Body);
            if (Mathf.Abs(h - Height) < 0.5f) return;
            Height = h;
            Layout(h);
        }
    }

    internal readonly struct AskBox
    {
        public readonly Rect Frame, Body, Yes, No;

        public AskBox(Rect frame, Rect body, Rect yes, Rect no)
        {
            Frame = frame;
            Body = body;
            Yes = yes;
            No = no;
        }
    }

    // docs/app/battle-screen.md#hộp-đầu-hàng
    internal static class AskLayout
    {
        public static float BodyWidth(float stageW) =>
            Mathf.Max(DialogSpec.Ask.BodyMin, Mathf.Min(DialogSpec.Ask.BodyMax, stageW - DialogSpec.Ask.BodyMargin));

        public static float BodyHeight(int lines)
        {
            float scale = DialogSpec.Ask.Font.Size / DialogSpec.Ask.Font.Base;
            float cap = DialogSpec.Ask.Font.CapHeight * scale, descent = DialogSpec.Ask.Font.Descent * scale, step = DialogSpec.Ask.Font.LineHeight * scale;
            float y = 0;
            for (int i = 1; i < lines; i++) y -= step;
            float glyphs = Mathf.Abs(y) + cap;
            float twice = descent * 2f;
            return Mathf.Ceil(glyphs - twice);
        }

        public static float ButtonWidth(float labelW, float up, float down) =>
            Mathf.Max(DialogSpec.Ask.ButtonMin, Mathf.Max(Mathf.Ceil(labelW) + DialogSpec.Ask.ButtonPad * 2, Mathf.Max(up, down)) + DialogSpec.Ask.ButtonExtra);

        static float Round(float v) => Mathf.Floor(v + 0.5f);

        public static AskBox Layout(float stageW, float stageH, float bodyH, float yesW, float noW)
        {
            float bodyW = BodyWidth(stageW);
            float row = yesW + noW + DialogSpec.Ask.ButtonSide * 2;
            float column = Mathf.Max(bodyW, row);
            float innerW = column + DialogSpec.Ask.TablePad * 2;
            float innerH = DialogSpec.Ask.TablePad + bodyH + DialogSpec.Ask.ButtonTop + DialogSpec.Ask.ButtonH + DialogSpec.Ask.TablePad;
            float needW = DialogSpec.Ask.DialogPad + DialogSpec.Ask.Space + innerW + DialogSpec.Ask.DialogPad;
            float needH = DialogSpec.Ask.DialogPad + DialogSpec.Ask.Space + innerH + DialogSpec.Ask.DialogPad;
            float w = Mathf.Max(DialogSpec.Ask.FrameMin, needW), h = Mathf.Max(DialogSpec.Ask.FrameMin, needH);
            float x = Round((stageW - w) * 0.5f), top = stageH - Round((stageH - h) * 0.5f) - h;
            float innerX = Mathf.Floor(DialogSpec.Ask.DialogPad + (w - needW) / 2 + DialogSpec.Ask.Space);
            float innerTop = h - Mathf.Floor(h - (DialogSpec.Ask.DialogPad + (h - needH) / 2 + DialogSpec.Ask.Space) - innerH) - innerH;
            float bodyX = innerX + Mathf.Floor(DialogSpec.Ask.TablePad + (column - bodyW) / 2), bodyTop = innerTop + DialogSpec.Ask.TablePad;
            float rowX = innerX + Mathf.Floor(DialogSpec.Ask.TablePad + (column - row) / 2), rowTop = bodyTop + bodyH + DialogSpec.Ask.ButtonTop;
            return new AskBox(new Rect(x, top, w, h), new Rect(x + bodyX, top + bodyTop, bodyW, bodyH),
                new Rect(x + rowX, top + rowTop, yesW, DialogSpec.Ask.ButtonH),
                new Rect(x + rowX + yesW + DialogSpec.Ask.ButtonSide * 2, top + rowTop, noW, DialogSpec.Ask.ButtonH));
        }

        public static int Lines(Text t, float width)
        {
            if (string.IsNullOrEmpty(t.text) || t.font == null) return 1;
            TextGenerationSettings settings = t.GetGenerationSettings(new Vector2(width * HudStageSpec.Scale, 0));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            TextGenerator gen = t.cachedTextGeneratorForLayout;
            gen.Populate(t.text, settings);
            return Mathf.Max(1, gen.lineCount);
        }
    }

    // docs/app/battle-screen.md#hộp-đầu-hàng
    public sealed class UiAskKeys : MonoBehaviour
    {
        internal Image Yes, No;
        internal Sprite YesUp, YesDown, NoUp, NoDown;
        internal Action<bool> Choose;
        internal bool Focused;
        internal bool OnYes = true;

        internal void Focus(bool yes)
        {
            Focused = true;
            OnYes = yes;
            if (Yes != null && YesDown != null) Yes.sprite = OnYes ? YesDown : YesUp;
            if (No != null && NoDown != null) No.sprite = OnYes ? NoUp : NoDown;
        }

        internal void Confirm() => Choose?.Invoke(OnYes);

        void Update()
        {
            if (Input.GetKeyDown(DialogSpec.Ask.FocusYes)) Focus(true);
            else if (Input.GetKeyDown(DialogSpec.Ask.FocusNo)) Focus(false);
            else if (Input.GetKeyDown(DialogSpec.Ask.Enter) || Input.GetKeyDown(DialogSpec.Ask.PadEnter)) Confirm();
        }
    }

    public sealed class UiToast : MonoBehaviour
    {
        public float seconds = ToastSpec.DefaultSeconds;
        internal float W, H;
        internal bool Closing;
        internal UnityEngine.UI.Text Label;
        internal bool FixedSeconds;
        public string Text { get; internal set; } = "";
        public int Count { get; private set; } = 1;
        public float SinceChange { get; private set; }
        public bool Fading => _age >= seconds;
        float _age;
        CanvasGroup _group;

        void Awake() => _group = gameObject.AddComponent<CanvasGroup>();

        // docs/app/hud-windows.md#toast-trùng-lời
        internal void Repeat()
        {
            Count++;
            _age = Mathf.Min(_age, ToastSpec.Fade);
        }

        internal void Append(string text)
        {
            Text = Text + "\n" + text;
            if (!FixedSeconds) seconds = UiKit.Duration(Text);
            SinceChange = 0;
            _age = Mathf.Min(_age, ToastSpec.Fade);
        }

        internal float Age => _age;

        internal void Advance(float dt)
        {
            _age += dt;
            SinceChange += dt;
        }

        void Update()
        {
            Advance(GameClock.UnscaledDeltaTime);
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
