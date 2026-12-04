using System;
using System.Collections.Generic;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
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
            for (int i = 0; i < n; i++)
            {
                if (vertical) OptionButton(i, Rows[i], NpcDialogLayout.ButtonX(stageW, n, i), NpcDialogLayout.VerticalRowBottom(lift), 0);
                else OptionButton(i, Rows[i], -NpcDialogLayout.RowWidth(n) / 2f + NpcDialogSpec.ButtonPad + NpcDialogSpec.ButtonPitch * i);
            }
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

        void OptionButton(int i, NpcRow row, float x, float y = NpcDialogSpec.RowBottom, float anchorX = 0.5f)
        {
            string label = row.Label;
            Image outer = Patch("Option " + i, _content, _art != null ? _art.button : null, NpcDialogViewSpec.ButtonInset);
            Put(outer.rectTransform, x, y, Vector2.one * NpcDialogSpec.ButtonSize);
            outer.rectTransform.anchorMin = outer.rectTransform.anchorMax = new Vector2(anchorX, 0);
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
            Text t = UiKit.Label(name, parent, text, Mathf.RoundToInt(size * _unit), color, align,
                font == null && heavy ? FontStyle.Bold : FontStyle.Normal);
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
}
