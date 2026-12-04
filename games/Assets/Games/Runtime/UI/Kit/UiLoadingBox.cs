using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.LoadingBoxSpec;

namespace Games.UI
{
    /// <summary>
    /// Khung tải giữa màn như màn tải của game gốc (<c>com.d.sqa</c>): nền <c>dim_overlay</c> 9 mảnh, chữ trạng thái azuki
    /// viền đen rộng 560, pad 18, khung ôm chữ và nằm giữa màn. Lúc tải dữ liệu (<see cref="Progress"/>) có thêm thanh
    /// tiến trình và chữ phần trăm màu cam bên dưới (<c>sqa.i()</c>, <c>sqa.j()</c>).
    /// </summary>
    public sealed class UiLoadingBox : MonoBehaviour
    {
        Text _status, _percent;
        RectTransform _box, _bar;
        Image _knob, _after;
        bool _progress;
        float _value;

        public string Status
        {
            get => _status.text;
            set
            {
                _status.text = value ?? "";
                Layout();
            }
        }

        /// <summary>Hiện hay ẩn cả khung (game gốc ẩn khung ở bước kiểm tra, <c>sqb.a</c>; chỉ còn nền).</summary>
        public bool Visible
        {
            get => gameObject.activeSelf;
            set => gameObject.SetActive(value);
        }

        public static UiLoadingBox Build(Transform parent, string status = "")
        {
            Image box = HudUi.Nine(parent, "LoadingBox", Spec.Box, Spec.BoxBorder, Spec.BoxBorder, Spec.BoxBorder, Spec.BoxBorder, 0, 0, 0, 0, Edge.C);
            UiLoadingBox b = box.gameObject.AddComponent<UiLoadingBox>();
            b._box = box.rectTransform;
            b._status = Label(box.transform, "Status", Color.white);
            b._status.horizontalOverflow = HorizontalWrapMode.Wrap;

            b._bar = HudUi.Node(box.transform, "Bar", 0, 0, Spec.BarWidth, Spec.BarHeight);
            HudUi.Nine(b._bar, "Back", Spec.BarBack, Spec.BarLeft, Spec.BarRight, Spec.BarCapTop, Spec.BarCapBottom, 0, 0, Spec.BarWidth, Spec.BarHeight);
            b._after = HudUi.Nine(b._bar, "After", Spec.BarKnob, Spec.BarLeft, Spec.BarRight, Spec.BarCapTop, Spec.BarCapBottom, 0, 0, 0, Spec.BarHeight);
            b._knob = HudUi.Nine(b._bar, "Knob", Spec.BarKnob, Spec.BarLeft, Spec.BarRight, Spec.BarCapTop, Spec.BarCapBottom, 0, 0, Spec.BarKnobWidth, Spec.BarHeight);
            b._percent = Label(box.transform, "Percent", Spec.Percent);
            b.HideProgress();
            b.Status = status;
            return b;
        }

        static Text Label(Transform parent, string name, Color color)
        {
            Text t = HudUi.Txt(parent, name, "", Spec.LabelSize, color, false, TextAnchor.MiddleCenter, 0, 0, Spec.LabelWidth, Spec.LabelLine);
            if (HudUi.Art != null && HudUi.Art.title != null) t.font = HudUi.Art.title;
            Outline o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Color.black;
            o.effectDistance = new Vector2(Spec.LabelOutline, -Spec.LabelOutline) * HudStageSpec.Scale;
            return t;
        }

        /// <summary>
        /// Hiện thanh tiến trình và chữ phần trăm (<c>render</c> mỗi khung: <c>setValue(sqb.h())</c> rồi <c>j()</c>).
        /// <paramref name="percent"/> là số nguyên 0–100 (âm hiện 0), <paramref name="text"/> là cả chữ dưới thanh.
        /// </summary>
        public void Progress(int percent, string text)
        {
            _value = Mathf.Clamp(percent, 0, 100) / 100f;
            _percent.text = text ?? "";
            if (!_progress)
            {
                _progress = true;
                _bar.gameObject.SetActive(true);
                _percent.gameObject.SetActive(true);
                Layout();
            }
            DrawBar();
        }

        public void HideProgress()
        {
            _progress = false;
            _bar.gameObject.SetActive(false);
            _percent.gameObject.SetActive(false);
            if (_status != null) Layout();
        }

        /// <summary>
        /// Như <c>ProgressBar.draw</c> ngang của libGDX: nền phủ cả 360; vùng chạy trừ lề trái/phải của nền (8 + 8); núm 24 ở
        /// <c>(vùng chạy − núm) × phần trăm</c>; knobAfter từ giữa núm tới hết vùng chạy. Không có knobBefore nên phần đã chạy
        /// là màu nền (xanh đậm), phần còn lại xanh nhạt.
        /// </summary>
        void DrawBar()
        {
            float total = Spec.BarWidth - Spec.BarLeft - Spec.BarRight;
            float pos = Mathf.Min(total - Spec.BarKnobWidth, (total - Spec.BarKnobWidth) * _value);
            float half = Spec.BarKnobWidth * 0.5f;
            HudUi.Put(_after.rectTransform, Mathf.Round(Spec.BarLeft + pos + half), 0, total - Mathf.Round(pos + half), Spec.BarHeight);
            HudUi.Put(_knob.rectTransform, Mathf.Round(Spec.BarLeft + pos), 0, Spec.BarKnobWidth, Spec.BarHeight);
        }

        /// <summary>
        /// Bảng <c>pad(18)</c> giữa màn: chữ trạng thái rộng 560; lúc tải thêm thanh rộng 360 cách trên 14 và chữ phần trăm cách
        /// trên 6, cùng căn giữa. Khung ôm cả bảng.
        /// </summary>
        void Layout()
        {
            float h = Mathf.Max(Spec.LabelLine, _status.preferredHeight / HudStageSpec.Scale);
            float w = Spec.LabelWidth + Spec.Pad * 2;
            float y = Spec.Pad;
            HudUi.Put(_status.rectTransform, Edge.TL, Spec.Pad, y, Spec.LabelWidth, h);
            y += h;
            if (_progress)
            {
                y += Spec.BarTop;
                HudUi.Put(_bar, Edge.TL, (w - Spec.BarWidth) / 2, y, Spec.BarWidth, Spec.BarHeight);
                y += Spec.BarHeight + Spec.PercentTop;
                HudUi.Put(_percent.rectTransform, Edge.TL, Spec.Pad, y, Spec.LabelWidth, Spec.LabelLine);
                y += Spec.LabelLine;
            }
            float boxH = y + Spec.Pad;
            HudUi.Put(_box, Edge.C, (HudStageSpec.Width - w) / 2, (HudStageSpec.Height - boxH) / 2, w, boxH);
        }
    }
}
