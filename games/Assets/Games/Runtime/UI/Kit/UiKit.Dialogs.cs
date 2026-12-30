using System;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public static partial class UiKit
    {
        public static Transform Overlay(Transform any)
        {
            Canvas canvas = any.GetComponentInParent<Canvas>();
            return canvas != null ? canvas.rootCanvas.transform : any;
        }

        public static bool ModalOpen(Transform any) => Overlay(any).GetComponentInChildren<UiModal>() != null;

        /// <summary>
        /// <paramref name="dialog"/> (mang <see cref="UiModal"/>) là modal trên cùng: không modal nào đang hiện vẽ sau nó trong cùng canvas
        /// gốc (thứ tự cây = thứ tự vẽ). Nhiều hộp hỏi, hộp thông báo chồng nhau thì chỉ hộp trên cùng nhận phím, như chạm chuột chỉ
        /// trúng hộp trên cùng. Duyệt cả canvas: chỉ gọi khi đã bấm phím.
        /// </summary>
        internal static bool TopModal(GameObject dialog)
        {
            Canvas canvas = dialog.GetComponentInParent<Canvas>();
            Transform root = canvas != null ? canvas.rootCanvas.transform : dialog.transform.root;
            UiModal[] open = root.GetComponentsInChildren<UiModal>();
            return open.Length == 0 || open[open.Length - 1].gameObject == dialog;
        }

        // docs/app/hud-windows.md#phím-enter-ở-form-và-hộp-thoại-npc
        /// <summary>
        /// Enter (hay Enter bàn phím số) khi đang gõ ô chữ một dòng thì bấm <paramref name="submit"/> như chạm chuột (form gửi). Ô nhiều
        /// dòng (thân thư) Enter vẫn là xuống dòng nên không gắn. <paramref name="keepTyping"/>: bấm xong chọn lại ô để gõ tiếp (ô chat).
        /// Gắn sau các lắng nghe <c>onEndEdit</c> khác của ô (chốt số lượng) để nút đọc giá trị đã chốt. Quy ước bản làm lại 06/12.
        /// </summary>
        public static void EnterSubmits(InputField field, Button submit, bool keepTyping = false)
        {
            if (field == null || submit == null || field.multiLine) return;
            field.onEndEdit.AddListener(_ =>
            {
                if (!EnterKeyDown || !Submit(submit) || !keepTyping || !field.isActiveAndEnabled) return;
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(field.gameObject);
                field.ActivateInputField();
            });
        }

        internal static bool EnterKeyDown => UnityEngine.Input.GetKeyDown(DialogSpec.Ask.Enter) || UnityEngine.Input.GetKeyDown(DialogSpec.Ask.PadEnter);

        /// <summary>Bấm nút như chạm chuột nếu nút còn hiện và bật; trả true khi đã bấm.</summary>
        internal static bool Submit(Button button)
        {
            if (button == null || !button.IsActive() || !button.IsInteractable()) return false;
            button.onClick.Invoke();
            return true;
        }

        // docs/app/hud-windows.md#hộp-thông-báo-comgesqg
        /// <param name="button">Nhãn nút; null là <see cref="DialogSpec.Notice.Close"/>.</param>
        /// <param name="title">Tiêu đề; null hay rỗng là <see cref="DialogSpec.Notice.Title"/> ("Thông báo").</param>
        /// <param name="closable">false: không có nút, phím Enter/Esc không đóng; chỉ code đóng được (cảnh báo App nguy hiểm khi không cho
        /// vào game).</param>
        public static GameObject Notice(Transform parent, string body, string button = null, Action onClose = null, string title = null, bool closable = true)
        {
            button ??= DialogSpec.Notice.Close;
            if (string.IsNullOrEmpty(title)) title = DialogSpec.Notice.Title;
            Image block = Image("Notice", Overlay(parent), new Color(0, 0, 0, 0));
            Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            (float stageW, float stageH, Vector2 shift) = DialogStage();
            const Edge centre = Edge.C;
            float bodyW = AskLayout.BodyWidth(stageW);
            Text t = UiKit.Txt(block.transform, "Title", title, TextStyle.Heading(DialogSpec.Notice.TitleFont, UiColor.Of(Palette.Navy), TextAnchor.MiddleCenter),
                0, 0, bodyW, DialogSpec.Notice.TitleH);
            Text b = UiKit.Txt(block.transform, "Body", body, TextStyle.Body(DialogSpec.Notice.BodyFont, UiColor.Of(Palette.Black), TextAnchor.MiddleCenter).Wrapped(), 0, 0,
                bodyW, DialogSpec.Notice.BodyMaxHeight);
            NoticeBox box = AskLayout.Notice(stageW, stageH, AskLayout.BodyHeight(AskLayout.Lines(b, bodyW))).Shift(shift);
            const int frameBorder = DialogSpec.Notice.FrameBorder, buttonBorder = DialogSpec.Notice.ButtonBorder;
            Image frame = UiKit.Nine(block.transform, "Box", DialogSpec.Notice.Frame, frameBorder, frameBorder, frameBorder, frameBorder,
                box.Frame.x, box.Frame.y, box.Frame.width, box.Frame.height, centre);
            frame.raycastTarget = true;
            frame.transform.SetAsFirstSibling();
            UiKit.Put(t.rectTransform, centre, box.Title);
            UiKit.Put(b.rectTransform, centre, box.Body);
            if (!closable) return go;
            var slice = new Vector4(buttonBorder, buttonBorder, buttonBorder, buttonBorder);
            Image btn = UiKit.Nine(block.transform, button, HudFrameSpec.Button.Gray, slice, box.Button, centre);
            UiKit.Txt(btn.transform, "Label", button, TextStyle.Heading(DialogSpec.Notice.ButtonFont, UiColor.Of(Palette.White), TextAnchor.MiddleCenter).Outlined(DialogSpec.Notice.ButtonOutline, UiColor.Of(Palette.Black)),
                0, 0, box.Button.width, box.Button.height, Edge.TL);
            void Close()
            {
                UnityEngine.Object.Destroy(go);
                onClose?.Invoke();
            }
            UiKit.Click(btn, Close);
            go.AddComponent<UiNoticeKeys>().Close = Close;
            return go;
        }

        /// <summary>Stage mà hộp scene2d căn giữa (ngang: khung thiết kế 1068 × 500; dọc: stage thật) và độ dời từ đó về khung thiết kế
        /// của lớp phủ.</summary>
        static (float w, float h, Vector2 shift) DialogStage()
        {
            if (!StageMode.Portrait) return (HudStageSpec.Width, HudStageSpec.Height, Vector2.zero);
            (int realW, int realH) = StageSize.Current();
            return (realW, realH, new Vector2((HudStageSpec.Width - realW) / 2f, (HudStageSpec.Height - realH) / 2f));
        }

        // docs/app/battle-screen.md#hộp-đầu-hàng
        public static GameObject Ask(Transform parent, string body, Action onYes, Action onNo = null, string yes = null, string no = null)
        {
            yes ??= DialogSpec.Ask.Yes;
            no ??= DialogSpec.Ask.No;
            Image block = Image("Ask", Overlay(parent), new Color(0, 0, 0, 0));
            Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            (float stageW, float stageH, Vector2 shift) = DialogStage();
            const Edge centre = Edge.C;
            float bodyW = AskLayout.BodyWidth(stageW);
            Text b = UiKit.Txt(block.transform, "Body", body, TextStyle.Body(DialogSpec.Notice.BodyFont, UiColor.Of(Palette.Black), TextAnchor.MiddleCenter).Wrapped(), 0, 0,
                bodyW, DialogSpec.Notice.BodyMaxHeight);
            float bodyH = AskLayout.BodyHeight(AskLayout.Lines(b, bodyW));
            Text ButtonLabel(string text) => UiKit.Txt(block.transform, "Label", text, TextStyle.Heading(DialogSpec.Notice.ButtonFont, UiColor.Of(Palette.White), TextAnchor.MiddleCenter).Outlined(DialogSpec.Notice.ButtonOutline, UiColor.Of(Palette.Black)), 0, 0, 0, DialogSpec.Ask.ButtonH, Edge.TL);
            Text yesText = ButtonLabel(yes), noText = ButtonLabel(no);
            float yesW = AskLayout.ButtonWidth(TextWidth(yesText), DialogSpec.Ask.YesUp, DialogSpec.Ask.YesDown);
            float noW = AskLayout.ButtonWidth(TextWidth(noText), DialogSpec.Ask.NoUp, DialogSpec.Ask.NoDown);
            AskBox box = AskLayout.Layout(stageW, stageH, bodyH, yesW, noW);
            if (shift != Vector2.zero)
            {
                Rect Shift(Rect r) => new Rect(r.position + shift, r.size);
                box = new AskBox(Shift(box.Frame), Shift(box.Body), Shift(box.Yes), Shift(box.No));
            }
            const int frameBorder = DialogSpec.Notice.FrameBorder, buttonBorder = DialogSpec.Notice.ButtonBorder;
            Image frame = UiKit.Nine(block.transform, "Box", DialogSpec.Notice.Frame, frameBorder, frameBorder, frameBorder, frameBorder,
                box.Frame.x, box.Frame.y, box.Frame.width, box.Frame.height, centre);
            frame.raycastTarget = true;
            frame.transform.SetAsFirstSibling();
            UiKit.Put(b.rectTransform, centre, box.Body);
            b.transform.SetAsLastSibling();
            var slice = new Vector4(buttonBorder, buttonBorder, buttonBorder, buttonBorder);
            void Choose(bool pickYes)
            {
                UnityEngine.Object.Destroy(go);
                (pickYes ? onYes : onNo)?.Invoke();
            }
            Image MakeButton(string name, string key, string downKey, Rect r, Text label, bool pickYes)
            {
                Image btn = UiKit.Nine(block.transform, name, key, slice, r, centre);
                label.transform.SetParent(btn.transform, false);
                UiKit.Put(label.rectTransform, 0, 0, r.width, r.height);
                Button button = UiKit.Click(btn, () => Choose(pickYes));
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState { pressedSprite = UiKit.Sliced(downKey, slice) };
                return btn;
            }
            Image yesButton = MakeButton(yes, HudFrameSpec.Button.Blue, DialogSpec.Ask.YesDownKey, box.Yes, yesText, true);
            Image noButton = MakeButton(no, HudFrameSpec.Button.Gray, DialogSpec.Ask.NoDownKey, box.No, noText, false);
            UiAskKeys keys = go.AddComponent<UiAskKeys>();
            keys.Yes = yesButton;
            keys.No = noButton;
            keys.YesUp = yesButton.sprite;
            keys.NoUp = noButton.sprite;
            keys.YesDown = UiKit.Sliced(DialogSpec.Ask.YesDownKey, slice);
            keys.NoDown = UiKit.Sliced(DialogSpec.Ask.NoDownKey, slice);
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

        /// <param name="low">Đặt sát đáy màn thay vì giữa màn: bảng chi tiết món đang mở giữa màn (project đặt, xem <see cref="LowerToasts"/>).</param>
        public static UiToast Toast(Transform parent, string text, float seconds = 0f, bool low = false)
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
                if (low && !live[index].Low)
                {
                    live[index].Low = true;
                    PlaceToasts(live);
                }
                return live[index];
            }
            UiToast toast;
            if (how == ToastJoin.Append)
            {
                toast = live[index];
                toast.Append(text);
                toast.Low |= low;
                LayoutToast(overlay, toast, toast.Text);
            }
            else
            {
                while (live.Count >= ToastSpec.MaxLive) { live[0].Closing = true; UnityEngine.Object.Destroy(live[0].gameObject); live.RemoveAt(0); }
                Image bg = UiKit.Nine(overlay, "Toast", ToastSpec.Background, ToastSpec.BorderSide, ToastSpec.BorderSide, ToastSpec.BorderCap, ToastSpec.BorderCap,
                    0, 0, ToastSpec.MinWidth, ToastSpec.MinHeight, Edge.C);
                bg.raycastTarget = false;
                Text t = UiKit.Txt(bg.transform, "Text", text, TextStyle.Heading(ToastSpec.Font, UiColor.Of(Palette.White), TextAnchor.MiddleCenter).Wrapped(), 0, 0,
                    ToastSpec.MinWidth, ToastSpec.MeasureHeight);
                toast = bg.gameObject.AddComponent<UiToast>();
                toast.Label = t;
                toast.Text = text;
                toast.seconds = seconds > 0 ? seconds : Duration(text);
                toast.FixedSeconds = seconds > 0;
                toast.Low = low;
                LayoutToast(overlay, toast, text);
                live.Add(toast);
            }
            PlaceToasts(live);
            return toast;
        }

        /// <summary>
        /// Dời các toast đang hiện xuống sát đáy màn: bảng chi tiết món vừa mở giữa màn, toast giữa màn sẽ đè lên tên và chỉ số món
        /// (project đặt; toast mới khi bảng còn mở thì gọi <see cref="Toast"/> với <c>low</c>).
        /// </summary>
        public static void LowerToasts(Transform parent)
        {
            var live = new System.Collections.Generic.List<UiToast>(Overlay(parent).GetComponentsInChildren<UiToast>());
            live.RemoveAll(x => x.Closing);
            if (live.TrueForAll(x => x.Low)) return;
            foreach (UiToast t in live) t.Low = true;
            PlaceToasts(live);
        }

        /// <summary>Xếp chồng các toast: toast thường quanh <see cref="ToastSpec.CenterFromBottom"/>, toast thấp quanh <see cref="ToastSpec.LowFromBottom"/>.</summary>
        static void PlaceToasts(System.Collections.Generic.List<UiToast> live)
        {
            int sh = StageSize.Current().h;
            foreach (bool low in new[] { false, true })
            {
                var group = live.FindAll(x => x.Low == low);
                var heights = new float[group.Count];
                for (int i = 0; i < group.Count; i++) heights[i] = group[i].H;
                float[] bottom = ToastBottoms(sh, heights, low ? ToastSpec.LowFromBottom : ToastSpec.CenterFromBottom);
                for (int i = 0; i < group.Count; i++)
                {
                    float top = sh - bottom[i] - group[i].H;
                    UiKit.Put((RectTransform)group[i].transform, Edge.C, (HudStageSpec.Width - group[i].W) / 2,
                        top + (HudStageSpec.Height - sh) / 2f, group[i].W, group[i].H);
                }
            }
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
            UiKit.Put(t.rectTransform, Edge.TL, 0, 0, maxW - ToastSpec.TextPad, ToastSpec.MeasureHeight);
            float textW = Mathf.Ceil(Mathf.Min(TextWidth(t), maxW - ToastSpec.TextPad));
            // Chữ chưa chạm tối đa thì game gốc không ngắt (rộng = ceil(chữ) + 168): khi dọc giữ một dòng, khỏi ngắt vì làm tròn điểm ảnh.
            if (portrait && TextWidth(t) < maxW - ToastSpec.TextPad) t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = Mathf.Max(ToastSpec.MinWidth, Mathf.Min(maxW, textW + ToastSpec.TextPad));
            UiKit.Put(t.rectTransform, Edge.TL, ToastSpec.TextLeft, 0, w - ToastSpec.TextPad, ToastSpec.InitialTextHeight);
            float textH = Mathf.Ceil(t.preferredHeight / HudStageSpec.Scale);
            float h = Mathf.Max(ToastSpec.MinHeight, textH + ToastSpec.HeightPad);
            UiKit.Put((RectTransform)toast.transform, Edge.C, (HudStageSpec.Width - w) / 2, 0, w, h);
            UiKit.Put(t.rectTransform, Edge.TL, ToastSpec.TextLeft, 0, w - ToastSpec.TextPad, h);
            toast.W = w;
            toast.H = h;
        }

        // docs/app/hud-windows.md#toast-và-hộp-thông-báo
        public static float[] ToastBottoms(float stageHeight, System.Collections.Generic.IReadOnlyList<float> heights, float center = ToastSpec.CenterFromBottom)
        {
            int n = heights.Count;
            var bottom = new float[n];
            if (n == 0) return bottom;
            bottom[n - 1] = stageHeight * center - heights[n - 1] / 2;
            for (int i = n - 2; i >= 0; i--) bottom[i] = bottom[i + 1] + heights[i + 1] + ToastSpec.StackGap;
            float shift = Mathf.Min(bottom[0] + heights[0] - (stageHeight - ToastSpec.TopMargin), bottom[n - 1] - ToastSpec.BottomMargin);
            if (shift > 0)
                for (int i = 0; i < n; i++) bottom[i] -= shift;
            // Nhóm hạ thấp (LowFromBottom): toast cao thì đẩy lên, không để lọt dưới mép màn hình.
            float lift = ToastSpec.BottomMargin - bottom[n - 1];
            if (lift > 0)
                for (int i = 0; i < n; i++) bottom[i] += lift;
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

        /// <summary>
        /// Hộp chờ Sửa chữa, Rèn, Chế tạo như <c>com.g.e.sqav</c> của game gốc (docs/app/hud-windows.md#hình-búa-đập-đe-sqz):
        /// cùng khung <c>window_bg</c> và chữ navy rộng 260 với hộp "Vui lòng chờ..." (<see cref="UiWait"/>), không làm tối nền;
        /// ô quay là búa đập đe <c>com.g.t.sqz</c> (tấm 9205 + đốm lửa 9208) thay cho vòng sao.
        /// </summary>
        public static UiLoading Loading(Transform parent, string text = null)
        {
            UiWait box = UiWait.Create(parent, text ?? DialogSpec.Loading.Text);
            UiLoading loading = box.gameObject.AddComponent<UiLoading>();
            loading.Box = box;
            return loading;
        }
    }

    public sealed class UiModal : MonoBehaviour { }

    // docs/app/hud-windows.md#hộp-thông-báo-comgesqg
    public sealed class UiNoticeKeys : MonoBehaviour
    {
        internal Action Close;
        int _born = -1;

        void Awake() => _born = Time.frameCount;

        void Update()
        {
            // Hộp vừa mở bởi chính lần Enter này (Enter ở form gửi, server trả lời ngay) thì chưa nhận Enter.
            if (Time.frameCount == _born) return;
            if (!Input.GetKeyDown(DialogSpec.Ask.Enter) && !Input.GetKeyDown(DialogSpec.Ask.PadEnter)) return;
            // Hộp khác đè lên (hộp hỏi, hộp thông báo mở sau): Enter là của hộp đó.
            if (UiKit.TopModal(gameObject)) Close?.Invoke();
        }
    }

    // docs/app/hud-windows.md#phím-enter-ở-bảng-chi-tiết
    /// <summary>
    /// Enter (hay Enter bàn phím số) bấm nút này như chạm chuột, khi không đang chọn ô chữ và nút không bị gì che (chạm vào giữa nút
    /// thì trúng chính nút: hộp hỏi, hộp thông báo hay bảng khác đè lên thì Enter là của bảng trên cùng). Quy ước của bản làm lại
    /// (người dùng 06/12), game gốc chưa đọc.
    /// </summary>
    public sealed class UiEnterPress : MonoBehaviour
    {
        readonly System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> _hits =
            new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();

        int _born = -1;

        /// <summary>Phím bấm nút; null = Enter và Enter bàn phím số.</summary>
        public KeyCode[] Keys;

        /// <summary>Điều kiện thêm của cửa sổ gọi (ví dụ không có bảng chi tiết đang mở); null = luôn được.</summary>
        public System.Func<bool> When;

        void Awake() => _born = Time.frameCount;

        void Update()
        {
            if (Time.frameCount == _born) return; // bảng vừa mở bởi chính lần Enter này
            if (!KeyDown()) return;
            if (Games.Controls.GameInput.TextSelected) return;
            if (!Allowed) return;
            TryPress();
        }

        /// <summary>Điều kiện của cửa sổ gọi (<see cref="When"/>) cho bấm.</summary>
        internal bool Allowed => When == null || When();

        bool KeyDown()
        {
            if (Keys == null) return Input.GetKeyDown(DialogSpec.Ask.Enter) || Input.GetKeyDown(DialogSpec.Ask.PadEnter);
            foreach (KeyCode k in Keys)
                if (Input.GetKeyDown(k)) return true;
            return false;
        }

        /// <summary>Bấm nút nếu nút đang hiện, bật và không bị che; trả true khi đã bấm.</summary>
        internal bool TryPress()
        {
            Button button = GetComponent<Button>();
            return button != null && button.IsActive() && button.IsInteractable() && OnTop() && UiKit.Submit(button);
        }

        bool OnTop()
        {
            UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (es == null || canvas == null) return false;
            Canvas root = canvas.rootCanvas;
            Camera cam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            var rt = (RectTransform)transform;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            _hits.Clear();
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = screen }, _hits);
            return _hits.Count > 0 && _hits[0].gameObject != null && _hits[0].gameObject.transform.IsChildOf(transform);
        }
    }

    internal readonly struct NoticeBox
    {
        public readonly Rect Frame, Title, Body, Button;

        public NoticeBox(Rect frame, Rect title, Rect body, Rect button)
        {
            Frame = frame;
            Title = title;
            Body = body;
            Button = button;
        }

        public NoticeBox Shift(Vector2 d)
        {
            if (d == Vector2.zero) return this;
            Rect S(Rect r) => new Rect(r.position + d, r.size);
            return new NoticeBox(S(Frame), S(Title), S(Body), S(Button));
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

        // docs/app/hud-windows.md#hộp-thông-báo-comgesqg
        public static NoticeBox Notice(float stageW, float stageH, float bodyH)
        {
            float bodyW = BodyWidth(stageW);
            float column = Mathf.Max(bodyW, DialogSpec.Notice.ButtonW);
            float innerW = column + DialogSpec.Ask.TablePad * 2;
            float innerH = DialogSpec.Ask.TablePad + DialogSpec.Notice.TitleH + DialogSpec.Notice.TitleGap + bodyH + DialogSpec.Notice.ButtonGap +
                DialogSpec.Notice.ButtonH + DialogSpec.Ask.TablePad;
            float needW = DialogSpec.Ask.DialogPad + DialogSpec.Ask.Space + innerW + DialogSpec.Ask.DialogPad;
            float needH = DialogSpec.Ask.DialogPad + DialogSpec.Ask.Space + innerH + DialogSpec.Ask.DialogPad;
            float w = Mathf.Max(DialogSpec.Ask.FrameMin, needW), h = Mathf.Max(DialogSpec.Ask.FrameMin, needH);
            float x = Round((stageW - w) * 0.5f), top = stageH - Round((stageH - h) * 0.5f) - h;
            float innerX = Mathf.Floor(DialogSpec.Ask.DialogPad + (w - needW) / 2 + DialogSpec.Ask.Space);
            float innerTop = h - Mathf.Floor(h - (DialogSpec.Ask.DialogPad + (h - needH) / 2 + DialogSpec.Ask.Space) - innerH) - innerH;
            float left = x + innerX + DialogSpec.Ask.TablePad, titleTop = top + innerTop + DialogSpec.Ask.TablePad;
            float bodyTop = titleTop + DialogSpec.Notice.TitleH + DialogSpec.Notice.TitleGap, buttonTop = bodyTop + bodyH + DialogSpec.Notice.ButtonGap;
            return new NoticeBox(new Rect(x, top, w, h), new Rect(left, titleTop, column, DialogSpec.Notice.TitleH),
                new Rect(left + Mathf.Floor((column - bodyW) / 2), bodyTop, bodyW, bodyH),
                new Rect(left + Mathf.Floor((column - DialogSpec.Notice.ButtonW) / 2), buttonTop, DialogSpec.Notice.ButtonW, DialogSpec.Notice.ButtonH));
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

        int _born = -1;

        void Awake() => _born = Time.frameCount;

        void Update()
        {
            // Hộp hỏi vừa mở bởi chính lần Enter này (Enter ở ô Người nhận bấm Gửi thư rồi hỏi lại) thì lần Enter đó không trả lời luôn.
            if (Time.frameCount == _born) return;
            bool yes = Input.GetKeyDown(DialogSpec.Ask.FocusYes), no = Input.GetKeyDown(DialogSpec.Ask.FocusNo);
            bool enter = Input.GetKeyDown(DialogSpec.Ask.Enter) || Input.GetKeyDown(DialogSpec.Ask.PadEnter);
            // Hộp khác đè lên (hộp hỏi, hộp thông báo mở sau): phím là của hộp đó, không trả lời hai hộp cùng một lần Enter.
            if (!(yes || no || enter) || !UiKit.TopModal(gameObject)) return;
            if (yes) Focus(true);
            else if (no) Focus(false);
            else Confirm();
        }
    }

    public sealed class UiToast : MonoBehaviour
    {
        public float seconds = ToastSpec.DefaultSeconds;
        internal float W, H;
        internal bool Closing;
        internal UnityEngine.UI.Text Label;
        internal bool FixedSeconds;
        /// <summary>Đặt sát đáy màn (<see cref="UiKit.LowerToasts"/>).</summary>
        internal bool Low;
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
        internal UiWait Box;
        public float CloseAfter;
        float _age;

        public static bool Active => FindObjectOfType<UiLoading>() != null;

        public string Message
        {
            get => Box.Message;
            set => Box.Message = value;
        }

        public void Close()
        {
            if (this != null) Destroy(gameObject);
        }

        void Update()
        {
            _age += GameClock.UnscaledDeltaTime;
            if (CloseAfter > 0 && _age >= CloseAfter) Close();
        }
    }
}
