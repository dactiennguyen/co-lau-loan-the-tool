using System;
using Games.Core.Items;
using Games.Core.Open;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hộp chọn số món khi mở trứng, rương có từ 2 món trở lên (và khi Sử dụng nhiều món cộng dồn được, <see cref="Use"/>) (luật bản làm lại, game gốc chỉ đập từng quả;
    /// game-server/docs/rules/open.md#mở-nhiều): câu hỏi, − số + và "Mở hết", dòng phí theo số đã chọn, "Mở" / "Hủy". Dựng như hộp
    /// "Chọn nhiều" của Pháp sư, căn giữa sân khấu nên dùng được cả màn dọc (rộng hộp nhỏ hơn 500).
    /// </summary>
    sealed class OpenQuantityWindow : HudWindowBase
    {
        /// <summary>Số đo của hộp (đơn vị sân khấu), không theo game gốc.</summary>
        static class Geo
        {
            public const float W = 440, H = 214, Font = 16;
            public const float LabelTop = 20, LabelH = 24;
            public const float RowTop = 60, FieldW = 110, RowH = 40, StepW = 40, Gap = 8, AllGap = 14, AllW = 100;
            public const float FeeTop = 108, FeeH = 22;
            public const float ButtonTop = 148, ButtonW = 110, ButtonH = 40, ButtonGap = 30;
        }

        GameObject _dialog;

        public OpenQuantityWindow(HudWindows host) : base(host) { }

        /// <summary>Hộp đang mở (test, mock).</summary>
        internal GameObject QuantityDialog => _dialog;

        /// <param name="item">Tên món.</param>
        /// <param name="have">Số món cùng mã trong túi.</param>
        /// <param name="max">Số "Mở hết" (<see cref="OpenBatch.Max"/>), ≥ 1.</param>
        /// <param name="fee">Phí mỗi món theo mã của client, −1 khi món không có trong bảng phí.</param>
        /// <param name="open">Gửi mở với số đã chọn.</param>
        public void Open(string item, int have, int max, int fee, int currency, Action<int> open) =>
            Show(OpenBatch.Ask(item, have), OpenBatch.All, ItemActionSpec.Open, max, v => OpenBatch.FeeLine(fee, currency, v), open);

        /// <summary>
        /// Hộp chọn số món khi Sử dụng nhiều (<see cref="ItemSlotRules.UsesMany"/>, game-server/docs/rules/items.md#dùng-nhiều): như hộp
        /// mở nhiều, "Dùng hết" là cả chồng, không có dòng phí.
        /// </summary>
        /// <param name="have">Số món của chồng đang chọn (≥ 2).</param>
        public void Use(string item, int have, Action<int> use) =>
            Show(ItemSlotRules.UseManyAsk(item, have), ItemSlotRules.UseManyAll, ItemActionSpec.Use, have, _ => "", use);

        void Show(string ask, string allLabel, string okLabel, int max, Func<int, string> line, Action<int> go)
        {
            Close();
            if (CurrentRoot == null) return;
            max = Math.Max(1, max);
            Image block = UiKit.Image("Open Quantity", CurrentRoot, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.gameObject.AddComponent<UiModal>();
            _dialog = block.gameObject;
            float x = (HudStageSpec.Width - Geo.W) / 2, y = (HudStageSpec.Height - Geo.H) / 2;
            int border = DialogSpec.Notice.FrameBorder;
            Image frame = UiKit.Nine(block.transform, "Box", DialogSpec.Notice.Frame, border, border, border, border, x, y, Geo.W, Geo.H, Edge.C);
            frame.raycastTarget = true;
            Transform fr = frame.transform;
            UiKit.Txt(fr, "Label", ask, TextStyle.Body(Geo.Font, Color.black, TextAnchor.MiddleCenter).Wrapped(), 0, Geo.LabelTop, Geo.W, Geo.LabelH);

            float rowW = Geo.StepW + Geo.Gap + Geo.FieldW + Geo.Gap + Geo.StepW + Geo.AllGap + Geo.AllW;
            float fx = (Geo.W - rowW) / 2 + Geo.StepW + Geo.Gap;
            InputField field = Field(fr, "Value", "", max.ToString().Length, fx, Geo.RowTop, Geo.FieldW, Geo.RowH);
            field.contentType = InputField.ContentType.IntegerNumber;
            field.text = "1";
            Button minus = Btn(fr, "-", true, fx - Geo.Gap - Geo.StepW, Geo.RowTop, Geo.StepW, Geo.RowH, null);
            Button plus = Btn(fr, "+", true, fx + Geo.FieldW + Geo.Gap, Geo.RowTop, Geo.StepW, Geo.RowH, null);
            Button all = Btn(fr, allLabel, true, fx + Geo.FieldW + Geo.Gap + Geo.StepW + Geo.AllGap, Geo.RowTop, Geo.AllW, Geo.RowH, null);
            Text feeLine = UiKit.Txt(fr, "Fee", "", TextStyle.Body(Geo.Font, Color.black, TextAnchor.MiddleCenter), 0, Geo.FeeTop, Geo.W, Geo.FeeH);

            int Value() => OpenBatch.Parse(field.text, max);
            void Sync()
            {
                int v = Value();
                minus.interactable = v > 1;
                plus.interactable = v < max;
                feeLine.text = line(v);
            }
            minus.onClick.AddListener(() => { field.text = Math.Max(1, Value() - 1).ToString(); Sync(); });
            plus.onClick.AddListener(() => { field.text = Math.Min(max, Value() + 1).ToString(); Sync(); });
            all.onClick.AddListener(() => { field.text = max.ToString(); Sync(); });
            field.onValueChanged.AddListener(_ => Sync());
            field.onEndEdit.AddListener(_ => field.text = Value().ToString());
            Sync();

            float bx = (Geo.W - 2 * Geo.ButtonW - Geo.ButtonGap) / 2;
            Button ok = Btn(fr, okLabel, true, bx, Geo.ButtonTop, Geo.ButtonW, Geo.ButtonH, () =>
            {
                int v = Value();
                Close();
                go?.Invoke(v);
            });
            UiKit.EnterSubmits(field, ok);
            Btn(fr, ItemActionSpec.ConfirmNo, false, bx + Geo.ButtonW + Geo.ButtonGap, Geo.ButtonTop, Geo.ButtonW, Geo.ButtonH, Close);
        }

        void Close()
        {
            if (_dialog != null) UnityEngine.Object.Destroy(_dialog);
            _dialog = null;
        }
    }
}
