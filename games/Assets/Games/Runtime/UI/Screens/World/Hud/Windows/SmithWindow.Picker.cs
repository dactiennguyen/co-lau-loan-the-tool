using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Pick = Games.UI.Specs.HudSmithSpec.Picker;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bảng chọn của mọi cửa sổ Pháp sư (game-server/docs/rules/smith.md#đồ-đang-mặc): cửa sổ không có tab Hành trang, ô trống có dấu "+"
    /// (ô trang bị, ô bùa, ô bảo thạch có chữ "Chọn …" ở trên; lưới có chữ trên viền) mở bảng của nó (<see cref="SmithPick"/>). Ô trang bị:
    /// trang bị đang mặc đứng đầu (thứ tự ô trang bị, có dấu đang mặc) khi cửa sổ nhận, rồi trang bị trong túi. Đá, bùa của Ghép bùa và món
    /// đặt được nhiều viên thì chạm hỏi số viên (mặc định lấp hết chỗ trống). Bảng là một lưới, ô trống lấp kín khung; chạm ngoài khung hay
    /// nút đóng thì đóng. Chế tạo dùng chung bảng (<see cref="PickerBoard"/>).
    /// </summary>
    sealed partial class SmithWindow
    {
        /// <summary>Bảng chọn đang mở; null khi đóng.</summary>
        GameObject _picker;

        /// <summary>Bảng đang mở (<see cref="_picker"/>): cửa sổ vẽ lại (báo giá, túi đổi, Tự chọn đá) thì mở lại bảng này với số mới.</summary>
        SmithPick _pickerKind;

        internal bool PickerOpen => _picker != null;

        /// <summary>Món của bảng <paramref name="pick"/>: mã ô (<see cref="SmithWorn"/> cho đồ đang mặc, ô túi cho đồ trong túi), món, có đang mặc.</summary>
        internal List<(int slot, ItemStack item, bool worn)> PickerChoices(SmithPick pick)
        {
            var list = new List<(int, ItemStack, bool)>();
            if (_smith == null) return list;
            ItemState items = Hud.State.Items;
            if (ServerTakesWorn && _smith.TakesWorn)
                foreach ((int code, int kind) in SmithWorn.Slots(ServerTakesWornGear))
                    if (kind < items.Equipped.Length && items.Equipped[kind] is ItemStack it && _smith.Pickable(pick, it) && _smith.Shown(code, it) != null)
                        list.Add((code, it, true));
            int open = Math.Min(Math.Max(0, items.BagOpen), items.Bag.Count);
            for (int i = 0; i < open; i++)
                if (_smith.Pickable(pick, items.Bag[i]) && _smith.Shown(i, items.Bag[i]) != null)
                    list.Add((i, items.Bag[i], false));
            return list;
        }

        /// <summary>Tiêu đề bảng: ô bảo thạch của Khảm là "Chọn bảo thạch".</summary>
        string PickerTitle(SmithPick pick) => pick == SmithPick.Other && _smith != null && _smith.IsInlay ? SmithSpec.Picker.GemTitle
            : pick is SmithPick.Other or SmithPick.Any && _smith != null ? SmithSpec.Picker.Grid(_smith.Mode) : SmithSpec.Picker.Title(pick);

        /// <summary>Dấu "+" mảnh giữa ô trống (chạm mở bảng chọn).</summary>
        internal static void PickerPlus(Transform cell, float size) =>
            UiKit.Txt(cell, "Plus", "+", TextStyle.Body(Pick.PlusFont, Pick.PlusInk, TextAnchor.MiddleCenter), 0, 0, size, size).raycastTarget = false;

        /// <summary>Ô của hàng trên (trang bị, bùa, bảo thạch): trống thì dấu "+" trong ô và chữ "Chọn …" ngay trên ô; đã chọn thì không còn chữ.</summary>
        internal static Image TopSlot(Transform stack, string name, ItemStack it, float x, float y, float size, string label, Action tap)
        {
            Image cell = SmithSlot(stack, name, it, x, y, size, tap);
            if (it != null) return cell;
            PickerPlus(cell.transform, size);
            Text t = UiKit.Txt(stack, name + " Label", label, TextStyle.Body(Pick.LabelFont, Ink, TextAnchor.MiddleCenter), x - Pick.LabelOut, y - Pick.LabelGap - Pick.LabelH,
                size + 2 * Pick.LabelOut, Pick.LabelH);
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return cell;
        }

        /// <summary>Ảnh viền bo góc của lưới đá (trong suốt ở giữa) và ba mảnh của nó, tạo một lần.</summary>
        static Texture2D _fieldsetLine;
        static readonly Dictionary<string, Sprite> _fieldsetPieces = new Dictionary<string, Sprite>();

        /// <summary>
        /// Lưới kiểu fieldset: bỏ nền khung, vẽ đường viền bo góc thành ba mảnh (trái, giữa chỉ có viền dưới, phải) để viền trên đứt
        /// sau chữ <paramref name="legend"/> ("Chọn đá", "Chọn vật phẩm"…); chữ nằm giữa đường viền. <paramref name="box"/> là cỡ khung lưới (đơn vị sân khấu).
        /// </summary>
        internal static void Fieldset(Image panel, Vector2 box, string legend)
        {
            panel.enabled = false;
            Text label = UiKit.Txt(panel.transform, "Legend", legend, TextStyle.Body(Pick.LegendFont, Ink, TextAnchor.MiddleCenter), 0, 0, 0, Pick.LegendH);
            label.raycastTarget = false;
            float w = Mathf.Ceil(label.preferredWidth) + 2 * Pick.LegendPad;
            UiKit.Put(label.rectTransform, Edge.TL, Pick.LegendX, Pick.LineW / 2 - Pick.LegendH / 2, w, Pick.LegendH);

            Texture2D tex = FieldsetLine();
            float t = tex.width, e = Pick.Radius * Pick.LineDensity, r = Pick.Radius, right = Pick.LegendX + w;
            FieldsetPiece(panel, "Fieldset Right", tex, new Rect(e, 0, t - e, t), new Vector4(0, e, e, e), right, 0, box.x - right, box.y);
            FieldsetPiece(panel, "Fieldset Gap", tex, new Rect(e, 0, t - 2 * e, t - e), new Vector4(0, e, 0, 0), Pick.LegendX, r, w, box.y - r);
            FieldsetPiece(panel, "Fieldset Left", tex, new Rect(0, 0, t - e, t), new Vector4(e, e, 0, e), 0, 0, Pick.LegendX, box.y);
        }

        /// <summary>Một mảnh của ảnh viền: <paramref name="px"/> tính từ dưới lên theo pixel ảnh, <paramref name="border"/> trái, dưới, phải, trên.</summary>
        static void FieldsetPiece(Image panel, string name, Texture2D tex, Rect px, Vector4 border, float x, float y, float w, float h)
        {
            if (!_fieldsetPieces.TryGetValue(name, out Sprite sprite) || sprite == null)
            {
                sprite = Sprite.Create(tex, px, new Vector2(0.5f, 0.5f), Pick.LinePpu, 0, SpriteMeshType.FullRect, border);
                sprite.name = name;
                _fieldsetPieces[name] = sprite;
            }
            Image img = UiKit.Image(name, panel.transform, Color.white, sprite);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Pick.LineDensity / HudStageSpec.Scale;
            img.raycastTarget = false;
            UiKit.Put(img.rectTransform, Edge.TL, x, y, w, h);
            img.transform.SetSiblingIndex(0);
        }

        /// <summary>Viền bo góc khử răng cưa: hình vuông cạnh 2 bán kính + 2 pixel, alpha theo khoảng cách tới đường viền.</summary>
        static Texture2D FieldsetLine()
        {
            if (_fieldsetLine != null) return _fieldsetLine;
            _fieldsetPieces.Clear();
            int k = Pick.LineDensity, size = Mathf.RoundToInt(2 * Pick.Radius * k) + 2;
            float half = size / 2f, line = Pick.LineW * k, radius = Pick.Radius * k - line / 2, inner = half - line / 2 - radius;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            Color32 ink = Pick.Line;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - inner, 0), dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - inner, 0);
                    float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - radius);
                    if (Mathf.Abs(x + 0.5f - half) <= inner && Mathf.Abs(y + 0.5f - half) <= inner) d = radius;
                    float a = Mathf.Clamp01(line / 2 - d + 0.5f);
                    px[y * size + x] = new Color32(ink.r, ink.g, ink.b, (byte)Mathf.RoundToInt(a * ink.a));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return _fieldsetLine = tex;
        }

        /// <summary>Ô bùa bảo vệ ở hàng trên của Nâng cấp: trống thì "+" mở bảng bùa, có bùa thì chạm xem (Đổi, Bỏ ra, Bắt đầu).</summary>
        void CharmSlot(RectTransform stack, float x, float y, float size)
        {
            SmithPlaced charm = _smith.Grid.Find(p => p.Role == SmithRole.Charm);
            Action tap = charm != null ? () => SmithPlacedInfo(charm) : (Action)(() => OpenPicker(SmithPick.Charm));
            TopSlot(stack, "Charm", charm?.Item, x, y, size, SmithSpec.Picker.CharmLabel, tap);
        }

        internal void OpenPicker(SmithPick pick)
        {
            ClosePicker();
            if (_smith == null || _batch != null) return;
            Host.ClosePopupNamed(ItemInfoWindow.PopupName);
            List<(int slot, ItemStack item, bool worn)> choices = PickerChoices(pick);
            var cells = new List<(string, ItemStack, bool)>(choices.Count);
            foreach ((int slot, ItemStack raw, bool worn) in choices) cells.Add(((worn ? "Pick worn " : "Pick bag ") + slot, _smith.Shown(slot, raw), worn));
            _picker = PickerBoard(CurrentRoot, PickerTitle(pick), SmithSpec.Picker.Empty(pick), cells, i => Picked(pick, choices[i].slot, choices[i].item), ClosePicker);
            _pickerKind = pick;
        }

        /// <summary>
        /// Dựng bảng chọn trên <paramref name="root"/>: khung hộp thoại, một lưới ô (cuộn khi nhiều), ô trống lấp kín khung; không có món thì lời
        /// <paramref name="empty"/>. Chạm ô thứ i gọi <paramref name="picked"/>(i); chạm ngoài khung hay nút đóng gọi <paramref name="close"/>.
        /// </summary>
        internal static GameObject PickerBoard(Transform root, string title, string empty, IReadOnlyList<(string name, ItemStack shown, bool worn)> cells,
            Action<int> picked, Action close)
        {
            Image block = UiKit.Image("Picker", root, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.gameObject.AddComponent<UiModal>();
            UiKit.Click(block, close).transition = Selectable.Transition.None;
            // Lớp tối như dưới khung Pháp sư: bảng nổi lên trên cửa sổ đang mở.
            Image dim = UiKit.Nine(block.transform, "Dim", HudSmithSpec.Dim, HudSmithSpec.DimSlice, 0, 0, HudStageSpec.Width, HudStageSpec.Height);
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = false;
            float w = Pick.W;
            if (StageMode.Portrait) w = Mathf.Min(w, StageSize.Current().w - 2 * Pick.Margin);
            const float h = Pick.H;
            RectTransform box = UiKit.Node(block.transform, "Box", (HudStageSpec.Width - w) / 2, (HudStageSpec.Height - h) / 2, w, h, Edge.C);
            DialogFrame(box, new Rect(0, 0, w, h), title, close);
            Rect panel = new Rect(Pick.PanelX, Pick.PanelTop, w - 2 * Pick.PanelX, h - Pick.PanelTop - Pick.PanelBottom);
            Panel(box, "Panel", panel);
            if (cells.Count == 0)
            {
                UiKit.Txt(box, "Empty", empty, TextStyle.Body(Pick.EmptyFont, Ink, TextAnchor.MiddleCenter).Wrapped(), panel);
                return block.gameObject;
            }
            float inner = panel.width - 2 * Pick.Inset, visible = panel.height - 2 * Pick.Inset;
            RectTransform list = SlotScroll(box, "List", panel.x + Pick.Inset, panel.y + Pick.Inset, inner, visible);
            int cols = Pick.ColumnsFor(inner);
            float x0 = (inner - (cols * Pick.Step - (Pick.Step - Pick.Size))) / 2;
            // Món đang mặc đứng đầu danh sách: có món đang mặc thì chia hai phần có tiêu đề "Đang mặc" / "Hành trang".
            int wornCount = 0;
            while (wornCount < cells.Count && cells[wornCount].worn) wornCount++;
            float y = 0;
            int blank = 0;
            void Section(string text)
            {
                UiKit.Txt(list, "Section " + text, text, TextStyle.Body(Pick.SectionFont, Ink, TextAnchor.MiddleLeft), x0, y, inner - x0, Pick.SectionH)
                    .raycastTarget = false;
                y += Pick.SectionH;
            }
            // Ô từ <from> tới trước <to>, ít nhất <minRows> hàng (ô thừa là ô trống).
            void Rows(int from, int to, int minRows)
            {
                int rows = Math.Max((to - from + cols - 1) / cols, minRows);
                for (int k = 0; k < rows * cols; k++)
                {
                    float x = x0 + Pick.Step * (k % cols), cy = y + Pick.Step * (k / cols);
                    int i = from + k;
                    if (i >= to)
                    {
                        SmithSlot(list, "Pick empty " + blank++, null, x, cy, Pick.Size, null);
                        continue;
                    }
                    (string name, ItemStack shown, bool worn) = cells[i];
                    Image cell = SmithSlot(list, name, shown, x, cy, Pick.Size, () => picked(i));
                    if (worn) WornMark(cell.transform);
                }
                y += Pick.Step * rows;
            }
            // Ô trống lấp kín phần còn lại của khung.
            int Fill() => Math.Max(1, Mathf.FloorToInt((visible - y + Pick.Step - Pick.Size) / Pick.Step));
            if (wornCount > 0)
            {
                Section(SmithSpec.Picker.SectionWorn);
                Rows(0, wornCount, 1);
                Section(SmithSpec.Picker.SectionBag);
            }
            Rows(wornCount, cells.Count, Fill());
            ContentHeight(list, Mathf.Max(visible, y - (Pick.Step - Pick.Size)));
            return block.gameObject;
        }

        /// <summary>Đặt món vừa chạm: món đặt từng viên (đá, bùa của Ghép bùa) đặt được hơn 1 viên thì hỏi số viên, món khác đặt luôn.</summary>
        void Picked(SmithPick pick, int slot, ItemStack raw)
        {
            ClosePicker();
            if (!SmithBench.IsGearPick(pick) && _smith != null && _smith.CanPickMany(slot, raw)) SmithAskQuantity(slot, raw, fill: true);
            else SmithPut(slot, raw, 1);
        }

        /// <summary>Cửa sổ vừa vẽ lại: bảng đang mở vẽ lại theo món, số lượng mới, giữ chỗ đang cuộn.</summary>
        void RedrawPicker()
        {
            if (_picker == null) return;
            Vector2 at = PickerScroll(_picker);
            OpenPicker(_pickerKind);
            if (_picker != null) PickerScroll(_picker, at);
        }

        /// <summary>Chỗ đang cuộn của lưới trong bảng chọn (zero khi bảng trống).</summary>
        internal static Vector2 PickerScroll(GameObject picker) =>
            picker.GetComponentInChildren<ScrollRect>() is ScrollRect r && r.content != null ? r.content.anchoredPosition : Vector2.zero;

        /// <summary>Cuộn lưới của bảng chọn vừa dựng lại về chỗ cũ (bảng ngắn hơn thì ScrollRect tự kéo về trong khung).</summary>
        internal static void PickerScroll(GameObject picker, Vector2 at)
        {
            if (picker.GetComponentInChildren<ScrollRect>() is ScrollRect r && r.content != null) r.content.anchoredPosition = at;
        }

        internal void ClosePicker()
        {
            if (_picker == null) return;
            DropPicker(_picker);
            _picker = null;
        }

        /// <summary>Gỡ bảng chọn khỏi cây ngay (Destroy chờ hết khung hình; mock, test không có khung hình) rồi huỷ.</summary>
        internal static void DropPicker(GameObject picker)
        {
            picker.transform.SetParent(null, false);
            UnityEngine.Object.Destroy(picker);
        }
    }
}
