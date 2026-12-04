using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Specs;
using Games.UI.Screens;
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
    /// (<see cref="WaitSpinner"/>), bước mỗi 0,04 s.
    /// </summary>
    public sealed class UiWait : MonoBehaviour
    {
        Text _label;
        RectTransform _box;
        readonly WaitSpinner _spin = new WaitSpinner();
        readonly List<FxView> _stars = new List<FxView>();
        FxAction _action;

        public RectTransform Spinner { get; private set; }

        public static UiWait Current { get; private set; }

        public string Message
        {
            get => _label.text;
            set
            {
                _label.text = value ?? "";
                Layout();
            }
        }

        public static UiWait Show(Transform parent, string text = Spec.Text)
        {
            if (Current == null) Current = Build(parent);
            Current.Message = text;
            Current.transform.SetAsLastSibling();
            return Current;
        }

        public static void Hide()
        {
            if (Current != null)
            {
                if (Application.isPlaying) Destroy(Current.gameObject);
                else DestroyImmediate(Current.gameObject); // test EditMode, UiMock
            }
            Current = null;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        static UiWait Build(Transform parent)
        {
            // Modal nhưng không làm tối nền (Dialog của libGDX không có stageBackground ở kiểu default).
            Image block = UiKit.Image("Wait", UiKit.Overlay(parent), new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.gameObject.AddComponent<UiModal>();
            UiWait w = block.gameObject.AddComponent<UiWait>();
            Image frame = HudUi.Nine(block.transform, "Box", DialogSpec.Notice.Frame, DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder,
                DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder, 0, 0, 0, 0, Edge.C);
            frame.raycastTarget = true;
            w._box = frame.rectTransform;
            w.Spinner = HudUi.Node(frame.transform, "Spinner", 0, 0, Spec.Spinner, Spec.Spinner);
            w._label = HudUi.Para(frame.transform, "Label", "", Spec.LabelFont, UiColor.Of(Palette.Navy), true, TextAnchor.UpperCenter,
                0, 0, Spec.LabelWidth, 0);
            w.BuildSpinner();
            return w;
        }

        void BuildSpinner()
        {
            BattleArt art = BattleArt.Load();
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
            if (_stars.Count == 0 || GameClock.Frozen) return; // GameClock đóng băng: ảnh mock đứng yên ở bước 0
            _spin.Advance(GameClock.UnscaledDeltaTime);
            ShowSpinner();
        }

        /// <summary>Như <c>pack()</c>: rộng = 2 × (10 + 6) + max(45, 260), cao = 2 × (10 + 6) + 45 + 12 + cao chữ; đặt giữa màn.</summary>
        void Layout()
        {
            float inset = Spec.DialogPad + Spec.TablePad;
            float labelH = _label.preferredHeight / HudStageSpec.Scale; // cao chữ đo như pack() của libGDX
            float contentW = Mathf.Max(Spec.Spinner, Spec.LabelWidth);
            float w = contentW + inset * 2, h = Spec.Spinner + Spec.LabelTop + labelH + inset * 2;
            HudUi.Put(_box, Edge.C, Mathf.Round((HudStageSpec.Width - w) / 2), Mathf.Round((HudStageSpec.Height - h) / 2), w, h);
            HudUi.Put(Spinner, Edge.TL, inset + (contentW - Spec.Spinner) / 2, inset, Spec.Spinner, Spec.Spinner);
            HudUi.Put(_label.rectTransform, Edge.TL, inset + (contentW - Spec.LabelWidth) / 2, inset + Spec.Spinner + Spec.LabelTop, Spec.LabelWidth, labelH);
        }
    }
}
