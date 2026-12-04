using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Specs;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.TimedWaitSpec;

namespace Games.UI
{
    /// <summary>
    /// Hộp chờ có hẹn giờ như <c>com.g.e.sqjk(sqjp)</c> của game gốc (<see cref="TimedWaitSpec"/>): nút Mở (đập trứng, mở
    /// rương) hiện nó sau khi gửi gói. Tắt khi <c>answered</c> đúng (server đã trả lời); quá <see cref="TimedWaitSpec.Seconds"/>
    /// giây thì tắt và gọi <c>timeout</c> (game gốc: toast "Máy chủ chưa phản hồi. Vui lòng thử lại!"). Một hộp một lúc.
    /// </summary>
    public sealed class UiTimedWait : MonoBehaviour
    {
        readonly WaitSpinner _spin = new WaitSpinner();
        readonly List<FxView> _stars = new List<FxView>();
        FxAction _action;
        Func<bool> _answered;
        Action _timeout;
        float _elapsed;
        bool _done;

        /// <summary>Hộp chờ có giờ đang hiện (một hộp một lúc); null khi không có.</summary>
        public static UiTimedWait Current => _current;

        static UiTimedWait _current;

        public RectTransform Box { get; private set; }
        public RectTransform Spinner { get; private set; }
        public Text Label { get; private set; }

        /// <summary>Thời gian đã chờ (giây), như <c>sqjk.h</c>.</summary>
        public float Elapsed => _elapsed;

        public static UiTimedWait Show(Transform parent, Func<bool> answered, Action timeout)
        {
            Hide();
            Image block = UiKit.Image("TimedWait", UiKit.Overlay(parent), new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.raycastTarget = true;
            block.gameObject.AddComponent<UiModal>();
            UiTimedWait w = block.gameObject.AddComponent<UiTimedWait>();
            w._answered = answered;
            w._timeout = timeout;
            w.Build(block.transform);
            _current = w;
            return w;
        }

        public static void Hide()
        {
            if (_current == null) return;
            UiTimedWait w = _current;
            _current = null;
            w._done = true;
            if (Application.isPlaying) Destroy(w.gameObject);
            else DestroyImmediate(w.gameObject);
        }

        void OnDestroy()
        {
            if (_current == this) _current = null;
        }

        /// <summary>
        /// Bố cục như <c>pack()</c> của libGDX: Dialog 294 × 115 giữa màn (<c>Math.round</c>); bảng ở (16, 16); vòng quay ở ô
        /// 268 × 53 pad 4, căn giữa rồi <c>floor</c> (16 + 111, 16 + 4); chữ rộng 260 ở (16 + 4, 16 + 53 + 12), cao 20.
        /// </summary>
        void Build(Transform root)
        {
            float w = Spec.Width, h = Spec.Height;
            float x = JavaRound((HudStageSpec.Width - w) / 2);
            float top = HudStageSpec.Height - JavaRound((HudStageSpec.Height - h) / 2) - h;
            Image frame = HudUi.Nine(root, "Box", DialogSpec.Notice.Frame, DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder,
                DialogSpec.Notice.FrameBorder, DialogSpec.Notice.FrameBorder, x, top, w, h, Edge.C);
            frame.raycastTarget = true;
            Box = frame.rectTransform;
            float inset = Spec.DialogPad + Spec.DialogSpace;
            float spinX = inset + Mathf.Floor(Spec.CellPad + (Spec.TableW - 2 * Spec.CellPad - Spec.Spinner) / 2);
            Spinner = HudUi.Node(frame.transform, "Spinner", spinX, inset + Spec.CellPad, Spec.Spinner, Spec.Spinner);
            Label = HudUi.Txt(frame.transform, "Label", Spec.Text, Spec.LabelSize, Color.white, true, TextAnchor.MiddleCenter,
                inset + Spec.CellPad, inset + Spec.Spinner + 2 * Spec.CellPad + Spec.LabelTop, Spec.LabelWidth, Spec.LabelH, Edge.TL,
                HudFontSpec.Outline, Color.black);
            BuildSpinner();
        }

        static float JavaRound(float v) => Mathf.Floor(v + 0.5f);

        void BuildSpinner()
        {
            BattleArt art = BattleArt.Load();
            FxSheet sheet = art != null ? art.Fx(WaitSpinnerSpec.Sheet) : null;
            Texture2D tex = art != null ? art.Picture(WaitSpinnerSpec.Sheet) : null;
            _action = sheet?.Action(WaitSpinnerSpec.Action);
            if (_action == null || tex == null) return;
            for (int i = 0; i < _spin.Count; i++) _stars.Add(new FxView("Star " + i, Spinner, sheet, tex, HudStageSpec.Scale));
            ShowSpinner();
        }

        void ShowSpinner()
        {
            for (int i = 0; i < _stars.Count; i++)
            {
                (int dx, int dy, int step) = _spin.Piece(i);
                (int ox, int oy) = _action.Origin(DialogSpec.Wait.SpinnerCentre + dx, DialogSpec.Wait.SpinnerCentre + dy, DialogSpec.Wait.SpinnerDivisor);
                _stars[i].Show(_action, step, false);
                _stars[i].Place(ox, oy);
            }
        }

        void Update()
        {
            if (GameClock.Frozen) return; // ảnh mock đứng yên
            Tick(GameClock.UnscaledDeltaTime);
        }

        /// <summary>Một khung: server trả lời thì tắt; không thì cộng thời gian, đủ <see cref="TimedWaitSpec.Seconds"/> thì tắt và gọi
        /// timeout (<c>sqjk.g()</c>: ẩn hộp rồi chạy Runnable).</summary>
        public void Tick(float dt)
        {
            if (_done) return;
            if (_answered != null && _answered())
            {
                Close(null);
                return;
            }
            if (_stars.Count > 0)
            {
                _spin.Advance(dt);
                ShowSpinner();
            }
            _elapsed += Mathf.Max(0, dt);
            if (_elapsed >= Spec.Seconds) Close(_timeout);
        }

        void Close(Action then)
        {
            if (_done) return;
            _done = true;
            if (_current == this) _current = null;
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
            then?.Invoke();
        }
    }
}
