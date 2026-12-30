using System;
using System.Collections.Generic;
using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.NpcDialogViewSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hộp thoại NPC (game-server/docs/rules/npc-menu.md#hộp-thoại-của-app): bảng ở đáy màn, chân dung và lời ở trên, mỗi nút là một ô có icon theo
    /// nhãn (<see cref="NpcTiles"/>); menu không có icon nào thì là các nút chữ. Menu con vẽ lại trong cùng hộp thoại, có mũi tên quay lại.
    /// </summary>
    sealed class NpcDialog
    {
        /// <summary>Một menu đã hiện: để quay lại menu cha và ghi tên nhóm trên bảng tên.</summary>
        sealed class Page
        {
            public MapEntityArt.Npc Npc;
            public IReadOnlyList<NpcRow> Rows;
            public Func<byte, bool> Choose;
            public Func<bool> Back;
            public string Title;
            public Page Parent;
        }

        enum Step { None, Pick, Back }

        readonly RectTransform _root;
        readonly MapEntityArt _art;
        RectTransform _content;
        Page _page;
        // Bước vừa bấm, chờ menu trả lời: menu tới sau đó là menu con (Pick) hay menu cha (Back) của trang đang giữ.
        Step _step;
        string _picked;
        // docs/app/hud-windows.md#phím-enter-ở-form-và-hộp-thoại-npc: nút đang vẽ (để chọn bằng phím) và nút đang chọn.
        readonly List<(Button button, Image face, Sprite up, Sprite down)> _options = new List<(Button, Image, Sprite, Sprite)>();
        int _focus, _shownFrame = -1;
        SelfWindow.SkillFocus _ring;
        float _pictureSize;

        public NpcDialog(RectTransform parent, MapEntityArt art)
        {
            _art = art;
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
        /// <summary>Các dòng server gửi của menu đang hiện (cả dòng gộp, dòng "Đóng" không vẽ).</summary>
        public IReadOnlyList<NpcRow> Rows => _page?.Rows ?? new NpcRow[0];
        /// <summary>Các nút đang vẽ, theo thứ tự "Option i".</summary>
        internal IReadOnlyList<NpcTile> Tiles { get; private set; } = new NpcTile[0];
        /// <summary>Tên nhóm của menu con đang hiện; null ở menu gốc.</summary>
        internal string Title => _page?.Title;
        internal bool CanGoBack => _page?.Parent != null;

        public string[] Options
        {
            get
            {
                IReadOnlyList<NpcRow> rows = Rows;
                var labels = new string[rows.Count];
                for (int i = 0; i < labels.Length; i++) labels[i] = rows[i].Label;
                return labels;
            }
        }

        public void Close() => _root.gameObject.SetActive(false);

        /// <summary>Người chơi vừa bắt chuyện lại: menu tới sau là menu gốc, không phải menu con của lần bấm trước.</summary>
        public void Fresh()
        {
            _step = Step.None;
            _page = null;
        }

        /// <summary>Lời và nút có sẵn của NPC (Offline): bấm nút nào cũng đóng hộp thoại.</summary>
        public void Show(MapEntityArt.Npc npc) => Show(npc, Indexed(npc.options), null);

        /// <summary>
        /// Hiện lời và các nút. <paramref name="choose"/> null: bấm nút thì đóng. Có: bấm nút thì gọi với mã dòng (Online:
        /// gửi NpcChoose, trả true khi đã gửi); server trả NpcSay mới thì gọi lại hàm này, các nút được vẽ lại trong cùng
        /// hộp thoại. Gọi hàm này cũng tắt hộp chờ của <see cref="Pick"/>, như <c>s2c/57</c> gọi <c>sqjk.a()</c> trước
        /// khi hiện hộp NPC. <paramref name="back"/>: mũi tên quay lại hỏi server menu cha (trả true khi đã gửi); null thì app tự
        /// hiện lại menu cha (menu app dựng, Offline).
        /// </summary>
        public void Show(MapEntityArt.Npc npc, IReadOnlyList<NpcRow> rows, Func<byte, bool> choose, Func<bool> back = null)
        {
            Replied();
            _page = Place(new Page { Npc = npc, Rows = rows ?? new NpcRow[0], Choose = choose, Back = back });
            _step = Step.None;
            Draw();
        }

        /// <summary>
        /// Trang mới đứng ở đâu: trùng nút với trang đang giữ hay một trang cha thì là chính trang đó (quay lại, hay server gửi lại cùng menu với
        /// lời mới); tới sau một lần bấm thì là menu con của trang đang giữ; còn lại là menu gốc.
        /// </summary>
        Page Place(Page next)
        {
            if (_page == null || _page.Npc.id != next.Npc.id) return next;
            // Hai gói NpcSay liền nhau trong một khung hình (báo cáo rồi giao bước mới): vẫn là một trang.
            if (_step == Step.None && _shownFrame != Time.frameCount) return next;
            for (Page p = _page; p != null; p = p.Parent)
                if (Same(p.Rows, next.Rows))
                {
                    next.Title = p.Title;
                    next.Parent = p.Parent;
                    return next;
                }
            if (_step == Step.Pick)
            {
                next.Title = _picked;
                next.Parent = _page;
            }
            else if (_step == Step.None)
            {
                next.Title = _page.Title;
                next.Parent = _page.Parent;
            }
            return next;
        }

        static bool Same(IReadOnlyList<NpcRow> a, IReadOnlyList<NpcRow> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (a[i].Id != b[i].Id || a[i].Label != b[i].Label) return false;
            return true;
        }

        void Draw()
        {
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

            MapEntityArt.Npc npc = _page.Npc;
            bool portrait = StageMode.Portrait;
            (int stageW, int stageH) = StageSize.Current();
            int lift = portrait ? HudActionButton.PortraitLift(stageH) : 0;
            int w = NpcDialogLayout.PanelW(stageW, portrait), pad = NpcDialogLayout.Pad(portrait), bottom = NpcDialogLayout.Bottom(portrait, lift);
            RectTransform box = UiKit.Node("Dialog", _content);
            Image panel = UiKit.Nine(box, "Box", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, 0, 0, w, 0);
            panel.raycastTarget = true; // chạm vào bảng không đóng hộp thoại

            Texture2D face = _art != null ? _art.Picture(npc.portrait) : null;
            Vector2 faceSize = face != null ? new Vector2(face.width, face.height) * FxViewSpec.PixelScale : Vector2.zero;
            RawImage img = null;
            if (face != null)
            {
                img = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                img.rectTransform.SetParent(box, false);
                img.texture = face;
                img.raycastTarget = false;
            }

            float stripX = pad + (face != null ? faceSize.x + NpcDialogSpec.PortraitGap : 0);
            // Dải lời dài hết khung, chân dung đứng trên mép dưới của dải.
            float stripW = w - 2 * pad, textX = stripX - pad + NpcDialogSpec.StripPad;
            Image strip = UiKit.Nine(box, "Strip", HudFrameSpec.Panel.Key, HudFrameSpec.Panel.Slice, pad, NpcDialogSpec.StripTop, stripW, 0);
            float textW = stripW - textX - NpcDialogSpec.StripPad;
            Text said = UiKit.Txt(strip.transform, "Text", (npc.text ?? "").Replace("\r", ""), TextStyle.Body(Spec.TextSize, Spec.TextColor, TextAnchor.UpperLeft).Wrapped(),
                textX, NpcDialogSpec.StripPad, textW, 0);
            said.supportRichText = false;
            said.verticalOverflow = VerticalWrapMode.Overflow;
            float stripH = Mathf.Max(NpcDialogSpec.StripMinH, UiKit.TextHeight(said) + 2 * NpcDialogSpec.StripPad);
            UiKit.Box(strip.rectTransform, pad, NpcDialogSpec.StripTop, stripW, stripH);

            const float corner = NpcDialogSpec.CornerButton;
            float right = w - corner;
            UiKit.Click(UiKit.Img(box, "Close", HudFrameSpec.Dialog.Close, right, 0, corner, corner), Close);
            if (CanGoBack) UiKit.Click(UiKit.Img(box, "Back", Spec.Back, right -= corner + NpcDialogSpec.CornerGap, 0, corner, corner), GoBack);
            TitlePlate(box, string.IsNullOrEmpty(_page.Title) ? npc.name : _page.Title, w, face != null ? stripX : 0, right);

            Tiles = NpcTiles.Of(_page.Rows);
            float top = NpcDialogSpec.StripTop + stripH + NpcDialogSpec.StripGap;
            float room = stageH - bottom - NpcDialogSpec.TopRoom - top - pad;
            float viewH = Grid(box, w, pad, top, room, portrait);

            float h = top + viewH + pad;
            UiKit.Put(box, Edge.BL, NpcDialogLayout.PanelX(stageW, portrait), HudStageSpec.Height - bottom - h, w, h);
            UiKit.Box(panel.rectTransform, 0, 0, w, h);
            const float ornament = HudFrameSpec.Corner.Size;
            UiKit.Img(panel.transform, "TL", HudFrameSpec.Corner.TL, 0, 0, ornament, ornament);
            UiKit.Img(panel.transform, "BL", HudFrameSpec.Corner.BL, 0, h - ornament, ornament, ornament);
            UiKit.Img(panel.transform, "BR", HudFrameSpec.Corner.BR, w - ornament, h - ornament, ornament, ornament);
            if (img != null)
            {
                UiKit.Put(img.rectTransform, pad, top - NpcDialogSpec.StripGap - faceSize.y, faceSize.x, faceSize.y);
                img.transform.SetAsLastSibling();
            }
        }

        /// <summary>Bảng tên như các cửa sổ của game: giữa khung, chật (màn dọc) thì dời vào giữa chân dung và các nút góc.</summary>
        static void TitlePlate(RectTransform box, string title, float w, float left, float right)
        {
            const float plateH = HudFrameSpec.Dialog.PlateH;
            Image plate = UiKit.Nine(box, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, 0, Spec.PlateTop, 0, plateH);
            Text text = UiKit.Txt(plate.transform, "Name", title,
                TextStyle.Heading(HudFrameSpec.Dialog.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, 0, plateH);
            float plateW = Mathf.Min(right - left, Mathf.Max(HudFrameSpec.Dialog.PlateW, UiKit.TextWidth(text, title) + 2 * Spec.PlatePad));
            float x = Mathf.Clamp((w - plateW) / 2, left, right - plateW);
            UiKit.Box(plate.rectTransform, x, Spec.PlateTop, plateW, plateH);
            UiKit.Box(text.rectTransform, 0, 0, plateW, plateH);
        }

        /// <summary>Vẽ các nút; trả chiều cao phần nhìn thấy.</summary>
        float Grid(RectTransform box, int w, int pad, float top, float room, bool portrait)
        {
            int n = Tiles.Count;
            bool icons = false;
            foreach (NpcTile t in Tiles) icons |= t.Icon != null;
            TextStyle caption = icons
                ? TextStyle.Heading(Spec.CaptionSize, Spec.TextColor, TextAnchor.UpperCenter).Wrapped()
                : TextStyle.Heading(Spec.ButtonText, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline).Wrapped();
            Text probe = UiKit.Txt(box, "Probe", "", caption, 0, 0, 0, 0);
            float widest = 0;
            foreach (NpcTile t in Tiles) widest = Mathf.Max(widest, UiKit.TextWidth(probe, t.Caption));
            if (Application.isPlaying) UnityEngine.Object.Destroy(probe.gameObject);
            else UnityEngine.Object.DestroyImmediate(probe.gameObject);

            bool twoLines = false;
            foreach (NpcTile t in Tiles) twoLines |= icons && t.Caption.Contains('\n');
            twoLines |= icons && widest > NpcDialogLayout.TileW(w, portrait);
            NpcDialogGrid grid = icons ? NpcDialogLayout.Tiles(w, n, portrait, twoLines) : NpcDialogLayout.Texts(w, n, portrait, widest + 2 * Spec.TextPad);
            float viewH = Mathf.Min(grid.ViewH, Mathf.Max(grid.CellH, room));
            RectTransform pane = Pane(box, pad, top, grid, viewH);
            for (int i = 0; i < n; i++) OptionButton(pane, i, Tiles[i], grid, icons, twoLines ? NpcDialogSpec.CaptionTwoLineH : NpcDialogSpec.CaptionH, caption);
            return viewH;
        }

        /// <summary>Khung chứa nút; nhiều hàng hơn phần nhìn thấy thì vuốt dọc.</summary>
        static RectTransform Pane(RectTransform box, float x, float y, NpcDialogGrid grid, float viewH)
        {
            RectTransform view = UiKit.Node(box, "Row", x, y, grid.Width, viewH);
            RectTransform pane = UiKit.Node(view, "Buttons", 0, 0, grid.Width, grid.FullH);
            // Vừa khung thì không gắn ScrollRect: kéo nhẹ quá ngưỡng kéo (10 px) sẽ nuốt cú bấm nút.
            if (grid.FullH <= viewH) return pane;
            UiKit.Stretch(UiKit.Image("Drag", view, new Color(0, 0, 0, 0)).rectTransform).SetAsFirstSibling();
            view.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = pane;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
            return pane;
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
            Func<byte, bool> choose = _page?.Choose;
            _picked = "";
            foreach (NpcTile t in Tiles)
                if (t.Row.Id == id) _picked = NpcTiles.Plain(t.Caption);
            _step = Step.Pick;
            Close();
            if (choose != null && choose(id)) UiWait.Show(_root.parent, DialogSpec.Wait.Text);
        }

        /// <summary>Mũi tên quay lại: menu server gửi thì hỏi server menu cha; menu app dựng hay Offline thì hiện lại menu cha đang giữ.</summary>
        internal void GoBack()
        {
            Page parent = _page?.Parent;
            if (parent == null) return;
            if (_page.Back == null)
            {
                _page = parent;
                _step = Step.None;
                Draw();
                return;
            }
            _step = Step.Back;
            Close();
            if (_page.Back()) UiWait.Show(_root.parent, DialogSpec.Wait.Text);
        }

        /// <summary>
        /// Server đã trả lời lựa chọn (NpcSay, Notice, NpcClose; game gốc: <c>s2c/57</c>, <c>s2c/1256</c>) hay mất kết
        /// nối: tắt hộp chờ.
        /// </summary>
        public static void Replied() => UiWait.Hide();

        void OptionButton(RectTransform parent, int i, NpcTile tile, NpcDialogGrid grid, bool icons, float captionH, TextStyle caption)
        {
            (float x, float y) = grid.Cell(i);
            float w = grid.CellW, h = grid.CellH;
            Image face, picture = null;
            if (icons)
            {
                // Vùng chạm là cả ô; hình là một ô đồ như trong Hành trang, tên ở dưới.
                face = UiKit.Node(parent, "Option " + i, x, y, w, h).gameObject.AddComponent<Image>();
                face.color = Color.clear;
                float size = _pictureSize = h - captionH - NpcDialogSpec.CaptionGap;
                picture = TileIcon(face.transform, tile.Icon, (w - size) / 2, size);
                UiKit.Txt(face.transform, "Text", tile.Caption, caption, 0, size + NpcDialogSpec.CaptionGap, w, captionH);
            }
            else
            {
                const float textPad = NpcDialogSpec.CaptionTextPad;
                face = UiKit.Nine(parent, "Option " + i, Spec.TextUp, HudFrameSpec.Button.Slice, x, y, w, h);
                UiKit.Txt(face.transform, "Text", tile.Caption, caption, textPad, 0, w - 2 * textPad, h);
            }
            byte id = tile.Row.Id;
            Button b = UiKit.Click(face, () => Pick(id));
            // Bấm thì hình tối đi, không phải vùng chạm trong suốt.
            if (picture != null) b.targetGraphic = picture;
            Sprite down = icons ? null : UiKit.Sliced(Spec.TextDown, HudFrameSpec.Button.Slice);
            if (down != null)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { pressedSprite = down };
            }
            _options.Add((b, face, face.sprite, down));
        }

        static Image TileIcon(Transform tile, string key, float x, float size)
        {
            if (key != null && key.StartsWith(ItemArtSpec.KeyPrefix, StringComparison.Ordinal))
            {
                return HudChrome.ItemIcon(tile, "Icon", int.Parse(key.Substring(ItemArtSpec.KeyPrefix.Length)), x, 0, size);
            }
            Image card = UiKit.Img(tile, "Card", Spec.Card, x, 0, size, size);
            if (key == null) return card;
            float side = size * (key.StartsWith(Spec.Composed, StringComparison.Ordinal) ? Spec.ComposedShare : Spec.IconShare), rim = (size - side) / 2;
            UiKit.Img(tile, "Icon", key, x + rim, rim, side, side).preserveAspect = true;
            return card;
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

        /// <summary>Dấu chọn ô của Hành trang quanh ô có icon.</summary>
        void Ring(RectTransform tile)
        {
            if (_ring == null) _ring = SelfWindow.SkillFocus.Make(tile);
            _ring.transform.SetParent(tile, false);
            _ring.At(new Rect((tile.rect.width - _pictureSize) / 2, 0, _pictureSize, _pictureSize));
        }

        internal void SetFocus(int focus)
        {
            _focus = focus;
            for (int i = 0; i < _options.Count; i++)
            {
                (Button _, Image face, Sprite up, Sprite down) = _options[i];
                if (face != null) face.sprite = i == focus && down != null ? down : up;
            }
            // Nhiều hàng hơn khung (ScrollRect): cuộn cho nút đang chọn vào giữa khung.
            RectTransform rt = (RectTransform)_options[focus].button.transform;
            if (_options[focus].down == null) Ring(rt);
            ScrollRect scroll = rt.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.content == null || scroll.viewport == null) return;
            float spare = scroll.content.rect.height - scroll.viewport.rect.height;
            if (spare <= 0) return;
            float centre = -rt.anchoredPosition.y + rt.rect.height / 2;
            scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01((centre - scroll.viewport.rect.height / 2) / spare);
        }
    }

    /// <summary>Gọi phím của <see cref="NpcDialog"/> sau Update của màn bản đồ (docs/app/hud-windows.md#phím-enter-ở-form-và-hộp-thoại-npc).</summary>
    sealed class NpcDialogKeys : MonoBehaviour
    {
        internal NpcDialog Dialog;

        void LateUpdate() => Dialog?.Keys();
    }
}
