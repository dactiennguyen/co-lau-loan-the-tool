using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class NpcDialog
    {
        static readonly Color TextColor = UiColor.Of(Palette.Black);

        readonly RectTransform _root;
        readonly MapEntityArt _art;
        readonly Font _bold, _regular;
        readonly float _unit;
        RectTransform _content;
        Func<byte, bool> _choose;
        // docs/app/hud-windows.md#phím-enter-ở-form-và-hộp-thoại-npc: nút đang vẽ (để chọn bằng phím) và nút đang chọn.
        readonly List<(Button button, Image face, Sprite up, Sprite down)> _options = new List<(Button, Image, Sprite, Sprite)>();
        int _focus, _shownFrame = -1;

        public NpcDialog(RectTransform parent, MapEntityArt art, float unit)
        {
            _art = art;
            _unit = unit;
            var fonts = HudArt.Load();
            _bold = fonts != null ? fonts.heading : null;
            _regular = fonts != null ? fonts.body : null;
            Clear(parent);
            _root = UiKit.Stretch(UiKit.Node("NpcDialog", parent));
            _root.SetAsLastSibling();
            Image catcher = UiKit.Image("Catcher", _root, new Color(0, 0, 0, 0));
            UiKit.Stretch(catcher.rectTransform);
            catcher.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            _root.gameObject.AddComponent<NpcDialogKeys>().Dialog = this;
            _root.gameObject.SetActive(false);
        }

        public static void Clear(Transform parent)
        {
            if (parent == null) return;
            foreach (Transform old in parent)
            {
                if (old.name != "NpcDialog") continue;
                old.name = "NpcDialog (cũ)";
                old.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(old.gameObject);
            }
        }

        public bool Open => _root.gameObject.activeSelf;
        public RectTransform Root => _root;
        /// <summary>Các nút đang hiện (mã dòng, chữ).</summary>
        public IReadOnlyList<NpcRow> Rows { get; private set; } = new NpcRow[0];

        public string[] Options
        {
            get
            {
                var labels = new string[Rows.Count];
                for (int i = 0; i < labels.Length; i++) labels[i] = Rows[i].Label;
                return labels;
            }
        }

        public void Close() => _root.gameObject.SetActive(false);

        /// <summary>Lời và nút có sẵn của NPC (Offline): bấm nút nào cũng đóng hộp thoại.</summary>
        public void Show(MapEntityArt.Npc npc) => Show(npc, Indexed(npc.options), null);

        /// <summary>
        /// Hiện lời và các nút. <paramref name="choose"/> null: bấm nút thì đóng. Có: bấm nút thì gọi với mã dòng (Online:
        /// gửi NpcChoose, trả true khi đã gửi); server trả NpcSay mới thì gọi lại hàm này, các nút được vẽ lại trong cùng
        /// hộp thoại. Gọi hàm này cũng tắt hộp chờ của <see cref="Pick"/>, như <c>s2c/57</c> gọi <c>sqjk.a()</c> trước
        /// khi hiện hộp NPC.
        /// </summary>
        public void Show(MapEntityArt.Npc npc, IReadOnlyList<NpcRow> rows, Func<byte, bool> choose)
        {
            Replied();
            _choose = choose;
            if (_content != null)
            {
                // Vẽ lại nút trong cùng hộp thoại (menu con): bỏ nút cũ ngay để không bấm nhầm trong khung này.
                _content.gameObject.SetActive(false);
                if (Application.isPlaying) UnityEngine.Object.Destroy(_content.gameObject);
                else UnityEngine.Object.DestroyImmediate(_content.gameObject);
            }
            _root.SetAsLastSibling();
            _root.gameObject.SetActive(true);
            _content = UiKit.Stretch(UiKit.Node("Content", _root));
            _options.Clear();
            _focus = 0;
            _shownFrame = Time.frameCount;

            string[] lines = (npc.text ?? "").Replace("\r", "").Split('\n');
            // Màn dọc: hộp (8, sqg.b() + 114, W − 16), lời ngắt dòng ở W − 56, hàng nút ở sqg.b() (NpcDialogSpec.Vertical*).
            bool vertical = StageMode.Portrait;
            (int stageW, int stageH) = StageSize.Current();
            int lift = HudActionButton.PortraitLift(stageH);
            if (vertical) lines = Wrap(lines, NpcDialogLayout.VerticalWrapWidth(stageW));
            int j = NpcDialogLayout.BoxHeight(NpcDialogViewSpec.NameLine, NpcDialogViewSpec.TextLine, lines.Length);
            int bottom = vertical ? NpcDialogLayout.VerticalBoxBottom(lift) : NpcDialogLayout.BoxBottom;

            RectTransform box = UiKit.Node("Dialog", _content);
            if (vertical)
            {
                box.anchorMin = box.anchorMax = Vector2.zero;
                box.pivot = Vector2.zero;
                box.anchoredPosition = new Vector2(NpcDialogSpec.VerticalBoxX, bottom) * _unit;
                box.sizeDelta = new Vector2(NpcDialogLayout.VerticalBoxWidth(stageW), j) * _unit;
            }
            else
            {
                box.anchorMin = new Vector2(NpcDialogViewSpec.BoxAnchorLeft, 0);
                box.anchorMax = new Vector2(NpcDialogViewSpec.BoxAnchorLeft + NpcDialogViewSpec.BoxAnchorWidth, 0);
                box.pivot = Vector2.zero;
                box.anchoredPosition = new Vector2(0, bottom) * _unit;
                box.sizeDelta = new Vector2(0, j) * _unit;
            }

            Texture2D portrait = _art != null ? _art.Picture(npc.portrait) : null;
            if (portrait != null)
            {
                RawImage img = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                img.rectTransform.SetParent(box, false);
                img.texture = portrait;
                img.raycastTarget = false;
                Vector2 size = new Vector2(portrait.width, portrait.height) * FxViewSpec.PixelScale;
                Put(img.rectTransform, NpcDialogSpec.PortraitLeft, j - NpcDialogSpec.PortraitSink, size);
            }

            Image panel = Patch("Box", box, _art != null ? _art.talkBox : null, NpcDialogViewSpec.BoxInset);
            UiKit.Stretch(panel.rectTransform);

            Text name = Label("Name", box, npc.name, NpcDialogViewSpec.NameSize, TextAnchor.UpperLeft, false, TextColor);
            Put(name.rectTransform, NpcDialogSpec.TextInset, j - NpcDialogSpec.TextInset - NpcDialogViewSpec.NameLine, new Vector2(0, NpcDialogViewSpec.NameLine));
            for (int i = 0; i < lines.Length; i++)
            {
                Text t = Label("Line " + i, box, lines[i], NpcDialogViewSpec.TextSize, TextAnchor.UpperCenter, false, TextColor);
                RectTransform rt = t.rectTransform;
                rt.anchorMin = new Vector2(0, 0);
                rt.anchorMax = new Vector2(1, 0);
                rt.pivot = Vector2.zero;
                int lineTop = j - NpcDialogSpec.TextInset - NpcDialogViewSpec.NameLine - i * NpcDialogViewSpec.TextLine;
                rt.offsetMin = new Vector2(NpcDialogSpec.TextInset, lineTop - NpcDialogViewSpec.TextLine) * _unit;
                rt.offsetMax = new Vector2(-NpcDialogSpec.TextInset, lineTop) * _unit;
            }

            Rows = rows ?? new NpcRow[0];
            int n = Rows.Count;
            RectTransform row = ButtonRow(stageW, n, vertical ? NpcDialogLayout.VerticalRowBottom(lift) : NpcDialogSpec.RowBottom);
            for (int i = 0; i < n; i++) OptionButton(row, i, Rows[i], NpcDialogLayout.ButtonX(stageW, n, i));
        }

        /// <summary>
        /// Hàng nút là ScrollPane <c>(0, sqg.b(), W, 114)</c> (<c>sqg.layout</c> 0x304ab80): hàng rộng hơn màn (màn dọc 500, menu
        /// Chế tạo 6 nút) thì vuốt ngang để thấy các nút sau. Trả khung chứa nút, rộng bằng hàng hay bằng màn.
        /// </summary>
        RectTransform ButtonRow(int stageW, int buttons, int bottom)
        {
            RectTransform view = UiKit.Node("Row", _content);
            view.anchorMin = view.anchorMax = view.pivot = Vector2.zero;
            view.anchoredPosition = new Vector2(0, bottom) * _unit;
            view.sizeDelta = new Vector2(stageW, NpcDialogSpec.ButtonRow) * _unit;
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform pane = UiKit.Node("Buttons", view);
            pane.anchorMin = pane.anchorMax = pane.pivot = Vector2.zero;
            pane.anchoredPosition = Vector2.zero;
            pane.sizeDelta = new Vector2(Mathf.Max(stageW, NpcDialogLayout.RowWidth(buttons)), NpcDialogSpec.ButtonRow) * _unit;
            // Hàng vừa màn thì không gắn ScrollRect: kéo nhẹ quá ngưỡng kéo (10 px) sẽ nuốt cú bấm nút.
            if (NpcDialogLayout.RowWidth(buttons) <= stageW) return pane;
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = pane;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
            return pane;
        }

        /// <summary>Ngắt từng dòng ở <paramref name="width"/> (stage) bằng phông lời (regular16), như số dòng <c>sqey.a()</c> tính theo <c>i</c>.</summary>
        string[] Wrap(string[] lines, int width)
        {
            Text probe = Label("Probe", _root, "", NpcDialogViewSpec.TextSize, TextAnchor.UpperCenter, false, TextColor);
            TextGenerationSettings set = probe.GetGenerationSettings(new Vector2(width * _unit, 0));
            set.horizontalOverflow = HorizontalWrapMode.Wrap;
            set.verticalOverflow = VerticalWrapMode.Overflow;
            set.scaleFactor = 1;
            var gen = new TextGenerator();
            var output = new List<string>();
            foreach (string line in lines)
            {
                gen.Populate(line, set);
                IList<UILineInfo> info = gen.lines;
                if (line.Length == 0 || info.Count <= 1) { output.Add(line); continue; }
                for (int k = 0; k < info.Count; k++)
                {
                    int start = info[k].startCharIdx, end = k + 1 < info.Count ? info[k + 1].startCharIdx : line.Length;
                    output.Add(line.Substring(start, Mathf.Max(0, Mathf.Min(line.Length, end) - start)).Trim());
                }
            }
            if (Application.isPlaying) UnityEngine.Object.Destroy(probe.gameObject);
            else UnityEngine.Object.DestroyImmediate(probe.gameObject);
            return output.ToArray();
        }

        static NpcRow[] Indexed(string[] labels)
        {
            labels ??= new string[0];
            var rows = new NpcRow[labels.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = new NpcRow((byte)i, labels[i]);
            return rows;
        }

        /// <summary>
        /// Bấm nút có mã dòng <paramref name="id"/>, như <c>com.mh.sqlf.g</c>: ẩn hộp thoại trước, gửi lựa chọn, rồi hiện
        /// hộp "Vui lòng chờ..." (<c>com.g.e.sqjk</c>, không hẹn giờ) tới khi server trả lời (<see cref="Replied"/>).
        /// Offline (không có hàm gửi) hay không gửi được thì chỉ đóng.
        /// </summary>
        public void Pick(byte id)
        {
            Func<byte, bool> choose = _choose;
            Close();
            if (choose != null && choose(id)) UiWait.Show(_root.parent, DialogSpec.Wait.Text);
        }

        /// <summary>
        /// Server đã trả lời lựa chọn (NpcSay, Notice, NpcClose; game gốc: <c>s2c/57</c>, <c>s2c/1256</c>) hay mất kết
        /// nối: tắt hộp chờ.
        /// </summary>
        public static void Replied() => UiWait.Hide();

        void OptionButton(RectTransform parent, int i, NpcRow row, float x)
        {
            string label = row.Label;
            Image outer = Patch("Option " + i, parent, _art != null ? _art.button : null, NpcDialogViewSpec.ButtonInset);
            Put(outer.rectTransform, x, 0, Vector2.one * NpcDialogSpec.ButtonSize);
            outer.raycastTarget = true;
            Text t = Label("Text", outer.rectTransform, label.Replace("\r", ""), NpcDialogViewSpec.ButtonText, TextAnchor.MiddleCenter, true, UiColor.Of(Palette.White));
            t.rectTransform.SetParent(outer.rectTransform, false);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Stretch(t.rectTransform, NpcDialogViewSpec.ButtonTextInset * _unit);
            Button b = outer.gameObject.AddComponent<Button>();
            b.targetGraphic = outer;
            Sprite pressed = _art != null ? _art.NinePatch(_art.buttonPressed, NpcDialogViewSpec.ButtonInset) : null;
            if (pressed != null)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { pressedSprite = pressed };
            }
            byte id = row.Id;
            b.onClick.AddListener(() => Pick(id));
            _options.Add((b, outer, outer.sprite, pressed));
        }

        /// <summary>Nút đang chọn bằng phím (mặc định nút đầu).</summary>
        internal int Focus => _focus;

        /// <summary>
        /// Phím của hộp thoại (gọi trong LateUpdate, sau khi màn bản đồ đã đọc phím trong khung này, nên Enter chọn dòng không thành
        /// Enter chém/nói chuyện lại): mũi tên trái/phải đổi nút đang chọn (vẽ như nút đang bấm), Enter (hay Enter bàn phím số) chọn
        /// nút đó như chạm chuột. Bỏ qua khung vừa hiện hộp (chính lần Enter nói chuyện với NPC), khi đang gõ ô chữ hay có hộp
        /// hỏi/thông báo/chờ đè lên. Quy ước bản làm lại 06/12.
        /// </summary>
        internal void Keys()
        {
            if (!Open || _options.Count == 0 || Time.frameCount == _shownFrame) return;
            if (Games.Controls.GameInput.TextSelected || UiKit.ModalOpen(_root)) return;
            if (Input.GetKeyDown(GameInputSpec.NpcPrev)) SetFocus(FocusStep(_focus, _options.Count, -1));
            else if (Input.GetKeyDown(GameInputSpec.NpcNext)) SetFocus(FocusStep(_focus, _options.Count, 1));
            else if (UiKit.EnterKeyDown) UiKit.Submit(_options[Mathf.Clamp(_focus, 0, _options.Count - 1)].button);
        }

        /// <summary>Nút kế bên theo hướng <paramref name="dir"/> (−1 trái, 1 phải), dừng ở hai đầu hàng.</summary>
        internal static int FocusStep(int focus, int count, int dir) => count <= 0 ? 0 : Mathf.Clamp(focus + dir, 0, count - 1);

        void SetFocus(int focus)
        {
            _focus = focus;
            for (int i = 0; i < _options.Count; i++)
            {
                (Button _, Image face, Sprite up, Sprite down) = _options[i];
                if (face != null) face.sprite = i == focus && down != null ? down : up;
            }
            // Hàng dài hơn màn (ScrollRect): cuộn cho nút đang chọn vào giữa khung.
            RectTransform rt = (RectTransform)_options[focus].button.transform;
            ScrollRect scroll = rt.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.content == null || scroll.viewport == null) return;
            float spare = scroll.content.rect.width - scroll.viewport.rect.width;
            if (spare <= 0) return;
            float centre = rt.anchoredPosition.x + rt.rect.width / 2;
            scroll.horizontalNormalizedPosition = Mathf.Clamp01((centre - scroll.viewport.rect.width / 2) / spare);
        }

        Image Patch(string name, Transform parent, Texture2D texture, int inset)
        {
            Image img = UiKit.Image(name, parent, Color.white);
            Sprite sprite = _art != null ? _art.NinePatch(texture, inset) : null;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f / _unit;
            }
            img.raycastTarget = false;
            return img;
        }

        Text Label(string name, Transform parent, string text, float size, TextAnchor align, bool heavy, Color color)
        {
            Font font = heavy ? _bold : _regular;
            Text t = UiKit.Label(name, parent, text, new TextStyle(Mathf.RoundToInt(size * _unit), color, font == null && heavy, align));
            if (font != null) t.font = font;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        void Put(RectTransform rt, float x, float y, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y) * _unit;
            rt.sizeDelta = size * _unit;
        }
    }

    /// <summary>Gọi phím của <see cref="NpcDialog"/> sau Update của màn bản đồ (docs/app/hud-windows.md#phím-enter-ở-form-và-hộp-thoại-npc).</summary>
    sealed class NpcDialogKeys : MonoBehaviour
    {
        internal NpcDialog Dialog;

        void LateUpdate() => Dialog?.Keys();
    }
}
