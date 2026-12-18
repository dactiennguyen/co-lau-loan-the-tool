using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.DialogSpec.Wait;

namespace Games.UI
{
    /// <summary>
    /// Hộp chờ như <c>com.g.e.sqjk</c> của game gốc: màn Đăng nhập hiện "Đang kết nối máy chủ..." khi bấm Đăng nhập lúc chưa
    /// nối xong server. Một hộp dùng chung như <c>sqjk.m</c>: gọi <see cref="Show"/> khi đang có hộp thì chỉ đổi chữ.
    /// Vòng quay <c>com.g.t.sqbt</c> (docs/app/loading-screen.md#vòng-quay): 4 ngôi sao tấm 9212 chạy vòng 9 ô
    /// (<see cref="WaitSpinner"/>), bước mỗi 0,04 s. Hộp <c>com.g.e.sqav</c> (<see cref="Create"/>) cùng khung nhưng ô quay là búa
    /// đập đe <c>com.g.t.sqz</c> (<see cref="SmithSpinner"/>).
    /// </summary>
    public sealed class UiWait : MonoBehaviour
    {
        Text _label;
        RectTransform _box;
        readonly WaitSpinner _spin = new WaitSpinner();
        readonly List<FxView> _stars = new List<FxView>();
        FxAction _action;
        SmithSpinner _smith;
        FxView _hammer, _spark;
        FxAction _hammerAction, _sparkAction;
        float _cellW = Spec.Spinner, _cellH = Spec.Spinner;
        RectTransform _button;

        public RectTransform Spinner { get; private set; }

        /// <summary>Hộp chờ đang hiện (một hộp cho cả màn hình, như <c>com.f.sqa</c>); null khi không có.</summary>
        public static UiWait Current => _current;

        static UiWait _current;

        public string Message
        {
            get => _label.text;
            set
            {
                _label.text = value ?? "";
                Layout();
            }
        }

        public static UiWait Show(Transform parent, string text = null)
        {
            text ??= Spec.Text;
            if (_current == null) _current = Build(parent);
            _current.Message = text;
            _current.transform.SetAsLastSibling();
            return _current;
        }

        /// <summary>
        /// Một hộp riêng, không phải hộp chung <see cref="Current"/>: hộp chờ <c>com.g.e.sqav</c> (Sửa chữa, Rèn, Chế tạo,
        /// <see cref="UiLoading"/>) có cùng khung với <c>sqjk</c>, ô quay là búa đập đe <c>com.g.t.sqz</c> 60 × 65. Người gọi tự xoá nó.
        /// </summary>
        public static UiWait Create(Transform parent, string text)
        {
            UiWait w = Build(parent, true);
            w.Message = text ?? Spec.Text;
            return w;
        }

        /// <summary>Một hộp vòng sao riêng, không phải hộp chung: nơi khác gọi <see cref="Hide"/> không tắt nó. Người gọi tự xoá.</summary>
        public static UiWait Own(Transform parent, string text)
        {
            UiWait w = Build(parent);
            w.Message = text;
            return w;
        }

        /// <summary>Thêm một nút dưới chữ, kiểu nút hộp thông báo (game gốc không có hộp chờ có nút). Có rồi thì thôi.</summary>
        public void AddButton(string label, System.Action click)
        {
            if (_button != null) return;
            const int border = DialogSpec.Notice.ButtonBorder;
            Image btn = UiKit.Nine(_box, "Button", HudFrameSpec.Button.Gray, new Vector4(border, border, border, border), 0, 0, Spec.ButtonW, DialogSpec.Notice.ButtonH);
            UiKit.Txt(btn.transform, "Label", label, TextStyle.Heading(DialogSpec.Notice.ButtonFont, UiColor.Of(Palette.White), TextAnchor.MiddleCenter)
                .Outlined(DialogSpec.Notice.ButtonOutline, UiColor.Of(Palette.Black)), 0, 0, Spec.ButtonW, DialogSpec.Notice.ButtonH);
            UiKit.Click(btn, click);
            _button = btn.rectTransform;
            Layout();
        }

        public static void Hide()
        {
            if (_current != null)
            {
                if (Application.isPlaying) Destroy(_current.gameObject);
                else DestroyImmediate(_current.gameObject); // test EditMode, UiMock
            }
            _current = null;
        }

        void OnDestroy()
        {
            if (_current == this) _current = null;
        }

        static UiWait Build(Transform parent, bool smith = false)
        {
            // Modal nhưng không làm tối nền (Dialog của libGDX không có stageBackground ở kiểu default).
            Image block = UiKit.Image("Wait", UiKit.Overlay(parent), new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.gameObject.AddComponent<UiModal>();
            UiWait w = block.gameObject.AddComponent<UiWait>();
            Image frame = UiKit.Nine(block.transform, "Box", DialogSpec.Notice.Frame, DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder,
                DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder, 0, 0, 0, 0, Edge.C);
            frame.raycastTarget = true;
            w._box = frame.rectTransform;
            w.Spinner = UiKit.Node(frame.transform, "Spinner", 0, 0, Spec.Spinner, Spec.Spinner);
            w._label = UiKit.Txt(frame.transform, "Label", "", TextStyle.Heading(Spec.LabelFont, UiColor.Of(Palette.Navy), TextAnchor.UpperCenter).Wrapped(),
                0, 0, Spec.LabelWidth, 0);
            if (smith) w.BuildSmith();
            else w.BuildSpinner();
            return w;
        }

        void BuildSpinner()
        {
            IFxArt art = UiArt.Battle as IFxArt;
            FxSheet sheet = art != null ? art.Fx(WaitSpinnerSpec.Sheet) : null;
            Texture2D tex = art != null ? art.Picture(WaitSpinnerSpec.Sheet) : null;
            _action = sheet?.Action(WaitSpinnerSpec.Action);
            if (_action == null || tex == null)
            {
                Debug.LogWarning($"Hộp chờ: thiếu tấm {WaitSpinnerSpec.Sheet} trong BattleArt, không có vòng quay");
                return;
            }
            for (int i = 0; i < _spin.Count; i++) _stars.Add(new FxView("Star " + i, Spinner, sheet, tex, HudStageSpec.Scale));
            ShowSpinner();
        }

        /// <summary>Búa tấm 9205 ở góc ô, đốm lửa 9208 ở <see cref="SmithSpinner.SparkOrigin"/>; ô = khung động tác búa / 2.</summary>
        void BuildSmith()
        {
            IFxArt art = UiArt.Battle as IFxArt;
            FxSheet hammer = art?.Fx(SmithSpinnerSpec.HammerSheet), spark = art?.Fx(SmithSpinnerSpec.SparkSheet);
            Texture2D hammerTex = art?.Picture(SmithSpinnerSpec.HammerSheet), sparkTex = art?.Picture(SmithSpinnerSpec.SparkSheet);
            _hammerAction = hammer?.Action(SmithSpinnerSpec.HammerAction);
            _sparkAction = spark?.Action(SmithSpinnerSpec.SparkAction);
            if (_hammerAction == null || hammerTex == null)
            {
                Debug.LogWarning($"Hộp chờ: thiếu tấm {SmithSpinnerSpec.HammerSheet} trong BattleArt, không có búa");
                return;
            }
            _smith = new SmithSpinner();
            _cellW = _hammerAction.Width / SmithSpinnerSpec.Divisor;
            _cellH = _hammerAction.Height / SmithSpinnerSpec.Divisor;
            _hammer = new FxView("Hammer", Spinner, hammer, hammerTex, HudStageSpec.Scale);
            _hammer.Place(0, 0);
            if (_sparkAction != null && sparkTex != null)
            {
                _spark = new FxView("Spark", Spinner, spark, sparkTex, HudStageSpec.Scale);
                (int x, int y) = SmithSpinner.SparkOrigin((int)_cellW, (int)_cellH, _sparkAction.Width / SmithSpinnerSpec.Divisor,
                    _sparkAction.Height / SmithSpinnerSpec.Divisor);
                _spark.Place(x, y);
            }
            ShowSmith();
        }

        void ShowSmith()
        {
            _hammer.Show(_hammerAction, _hammerAction.Ticks[_smith.Hammer % _hammerAction.Ticks.Length], false);
            if (_spark == null) return;
            int i = _smith.Spark;
            _spark.Show(_sparkAction, i >= 0 && i < _sparkAction.Ticks.Length ? _sparkAction.Ticks[i] : -1, false);
        }

        /// <summary>Cho ảnh mock: chạy búa đập đe thêm <paramref name="ticks"/> nhịp 0,04 s (đồng hồ mock đứng yên).</summary>
        internal void StepSmith(int ticks)
        {
            if (_smith == null) return;
            for (int i = 0; i < ticks; i++) _smith.Advance(SmithSpinnerSpec.Period);
            ShowSmith();
        }

        /// <summary>Ngôi sao i ở ô <c>(d + i) mod 9</c> quanh tâm, bước hình {0, 0, 1, 2}: sao cuối (to nhất) dẫn đầu.</summary>
        void ShowSpinner()
        {
            for (int i = 0; i < _stars.Count; i++)
            {
                (int dx, int dy, int step) = _spin.Piece(i);
                (int ox, int oy) = _action.Origin(Spec.SpinnerCentre + dx, Spec.SpinnerCentre + dy, Spec.SpinnerDivisor);
                _stars[i].Show(_action, step, false);
                _stars[i].Place(ox, oy);
            }
        }

        void Update()
        {
            if (GameClock.Frozen) return; // GameClock đóng băng: ảnh mock đứng yên ở bước 0
            if (_smith != null)
            {
                _smith.Advance(GameClock.UnscaledDeltaTime);
                ShowSmith();
                return;
            }
            if (_stars.Count == 0) return;
            _spin.Advance(GameClock.UnscaledDeltaTime);
            ShowSpinner();
        }

        /// <summary>Như <c>pack()</c>: rộng = 2 × (10 + 6) + max(ô, 260), cao = 2 × (10 + 6) + cao ô + 12 + cao chữ (ô 45 × 45, búa 60 × 65); đặt giữa màn.</summary>
        void Layout()
        {
            float inset = Spec.DialogPad + Spec.TablePad;
            float labelH = _label.preferredHeight / HudStageSpec.Scale; // cao chữ đo như pack() của libGDX
            float contentW = Mathf.Max(_cellW, Spec.LabelWidth);
            float w = contentW + inset * 2, h = _cellH + Spec.LabelTop + labelH + inset * 2;
            if (_button != null) h += Spec.ButtonTop + DialogSpec.Notice.ButtonH;
            UiKit.Put(_box, Edge.C, Mathf.Round((HudStageSpec.Width - w) / 2), Mathf.Round((HudStageSpec.Height - h) / 2), w, h);
            UiKit.Put(Spinner, Edge.TL, inset + (contentW - _cellW) / 2, inset, _cellW, _cellH);
            UiKit.Put(_label.rectTransform, Edge.TL, inset + (contentW - Spec.LabelWidth) / 2, inset + _cellH + Spec.LabelTop, Spec.LabelWidth, labelH);
            if (_button != null)
                UiKit.Put(_button, Edge.TL, Mathf.Round((w - Spec.ButtonW) / 2), inset + _cellH + Spec.LabelTop + labelH + Spec.ButtonTop, Spec.ButtonW, DialogSpec.Notice.ButtonH);
        }
    }
}
