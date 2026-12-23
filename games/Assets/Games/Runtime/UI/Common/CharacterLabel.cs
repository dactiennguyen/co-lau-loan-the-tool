using Games.Core.Art;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public sealed class CharacterLabel
    {
        readonly RectTransform _root;
        readonly Text _name, _tagText;
        readonly Image _tagIcon, _tagFrame;
        readonly CharacterFxArt _art;
        readonly float _unit;
        /// <summary>Có vật liệu tô đặc: không có thì bỏ viền (Image thường sẽ vẽ lại cờ màu nhân vàng).</summary>
        readonly bool _honorFrame;
        ClanTag _clan;
        bool _self;
        /// <summary>Màu tên thay màu thường (ARGB; tên đỏ / xanh ở chiến trường Tranh Bá); null là màu thường.</summary>
        uint? _nameColor;
        float _centerX, _frameTop;
        // Danh hiệu trên đầu (docs/app/character-sprites.md#danh-hiệu-trên-đầu): hình .fx của món danh hiệu, động tác 0.
        FxView _title;
        FxAction _titleAction;
        int _titleItem;
        long _titleSeed;

        public CharacterLabel(RectTransform parent, CharacterFxArt art, float unit)
        {
            _art = art;
            _unit = unit;
            _root = UiKit.Node("Label", parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0.5f, 0.5f);
            _root.sizeDelta = Vector2.zero;
            _name = MakeText("Name", TextAnchor.UpperCenter, new Vector2(0.5f, 1));
            // Viền vàng Uy danh dưới cờ: chính sprite cờ tô đặc vàng theo alpha, tám bản lệch HonorFrame quanh vòng (SilhouetteRing), nên
            // viền ôm theo hình khiên (docs/app/character-sprites.md#uy-danh-trên-thẻ-remake).
            _tagFrame = UiKit.Image("TagFrame", _root, Rgb(LabelSpec.HonorColor));
            _tagFrame.raycastTarget = false;
            Material silhouette = art != null ? art.Silhouette : null;
            _honorFrame = silhouette != null;
            _tagFrame.material = silhouette;
            _tagFrame.gameObject.AddComponent<SilhouetteRing>().Distance = LabelSpec.HonorFrame * unit;
            _tagFrame.rectTransform.anchorMin = _tagFrame.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _tagFrame.rectTransform.pivot = new Vector2(0, 1);
            _tagIcon = UiKit.Image("TagIcon", _root, Color.white);
            _tagIcon.raycastTarget = false;
            _tagIcon.rectTransform.anchorMin = _tagIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _tagIcon.rectTransform.pivot = new Vector2(0, 1);
            _tagText = MakeText("TagText", TextAnchor.UpperLeft, new Vector2(0, 1));
            Show("", true, null);
        }

        public RectTransform Root => _root;

        /// <summary>Đổi màu tên (ARGB), null về màu thường của mình / người khác; giữ qua các lần <see cref="Show"/> sau.</summary>
        public void SetNameColor(uint? argb)
        {
            _nameColor = argb;
            _name.color = Rgb(argb ?? CharacterLabelLayout.NameColor(_self));
        }

        /// <summary>Màu chữ tên đang vẽ (test).</summary>
        internal Color NameInk => _name.color;

        /// <summary>Mã món danh hiệu đang vẽ (0 khi không có hay thiếu hình).</summary>
        public int Title => _title != null ? _titleItem : 0;

        /// <summary>Đặt danh hiệu: <paramref name="item"/> là mã món danh hiệu (0 = không có), hình là <c>graphic</c> của món trong
        /// bảng vật phẩm (9400…9415); <paramref name="seed"/> là mã nhân vật (lệch nhịp nhấp nháy như <c>sqls.a</c>).</summary>
        public void ShowTitle(int item, long seed)
        {
            _titleSeed = seed;
            if (item == _titleItem) return;
            _titleItem = item;
            if (_title != null)
            {
                if (Application.isPlaying) Object.Destroy(_title.Root.gameObject);
                else Object.DestroyImmediate(_title.Root.gameObject);
            }
            _title = null;
            _titleAction = null;
            int graphic = item > 0 && ItemArt.Catalog?.Get(item) is Games.Core.Items.ItemDef d ? d.graphic : 0;
            CharacterExtraArt extra = graphic > 0 ? CharacterExtraArt.Load() : null;
            Texture2D image = null;
            FxSheet sheet = extra != null ? extra.Fx(graphic, out image) : null;
            if (sheet == null || image == null || sheet.Action(LabelSpec.TitleAction) is not FxAction action) return;
            _title = new FxView("Title", _root, sheet, image, _unit * LabelSpec.TitleScale);
            _title.Root.SetAsFirstSibling();
            _titleAction = action;
            Layout();
            Tick();
        }

        /// <summary>Bước hình danh hiệu theo tick 40 ms của game (gọi mỗi tick từ <see cref="CharacterRig"/>).</summary>
        public void Tick()
        {
            if (_title == null) return;
            _title.Show(_titleAction, CharacterLabelLayout.TitleStep(_titleAction, GameTicker.LogicTick, _titleSeed), false);
        }

        Text MakeText(string label, TextAnchor align, Vector2 pivot)
        {
            Text t = UiKit.Label(label, _root, "", TextStyle.Body(Mathf.RoundToInt(LabelSpec.NameFontSize * _unit), Color.white, align));
            if (_art != null && _art.nameFont != null) t.font = _art.nameFont;
            else t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.sizeDelta = new Vector2(0, CharacterLabelSpec.UnityTextBox * _unit);
            Shadow shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Rgb(LabelSpec.ShadowColor);
            shadow.effectDistance = new Vector2(CharacterLabelSpec.ShadowOffset, -CharacterLabelSpec.ShadowOffset) * _unit;
            return t;
        }

        static Color32 Rgb(uint argb) => new Color32((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, (byte)(argb >> 24));

        public void Show(string text, bool self, ClanTag t)
        {
            _name.text = text ?? "";
            _self = self;
            _name.color = Rgb(_nameColor ?? CharacterLabelLayout.NameColor(self));
            _clan = t != null && t.Visible ? t : null;
            Sprite icon = _clan != null && _art != null ? _art.Tag(_clan.icon) : null;
            _tagIcon.sprite = icon;
            _tagIcon.enabled = _clan != null && icon != null;
            _tagFrame.sprite = icon;
            _tagFrame.enabled = _honorFrame && _tagIcon.enabled && _clan.honor;
            _tagText.text = _clan != null ? CharacterLabelLayout.TagText(_clan) : "";
            _tagText.color = Rgb(_clan != null ? CharacterLabelLayout.TagColor(_clan) : LabelSpec.TagColor);
            _tagText.enabled = _clan != null;
            Layout();
        }

        public bool Visible
        {
            get => _root.gameObject.activeSelf;
            set => _root.gameObject.SetActive(value);
        }

        public void Place(float frameCenterX, float frameTopAbove)
        {
            _centerX = frameCenterX;
            _frameTop = frameTopAbove;
            Layout();
        }

        void Layout()
        {
            const int lh = LabelSpec.NameLineHeight;
            int nameTop = CharacterLabelLayout.NameTop(0, lh);
            Put(_name.rectTransform, _centerX, _frameTop - nameTop);
            int rowTop = CharacterLabelLayout.RowTop(nameTop, lh);
            PlaceTitle(CharacterLabelLayout.TitleBase(nameTop, rowTop, _clan != null));
            if (_clan == null) return;
            int width = Mathf.RoundToInt(_tagText.preferredWidth / _unit);
            float iconLeft = CharacterLabelLayout.IconLeft(0, width) + _centerX;
            _tagIcon.rectTransform.sizeDelta = Vector2.one * (LabelSpec.IconSize * _unit);
            _tagIcon.rectTransform.anchoredPosition =
                new Vector2(iconLeft, _frameTop - CharacterLabelLayout.IconTop(rowTop, lh)) * _unit;
            _tagFrame.rectTransform.sizeDelta = _tagIcon.rectTransform.sizeDelta;
            _tagFrame.rectTransform.anchoredPosition = _tagIcon.rectTransform.anchoredPosition;
            Put(_tagText.rectTransform, CharacterLabelLayout.TextLeft(0, width) + _centerX, _frameTop - CharacterLabelLayout.TextTop(rowTop, lh));
        }

        /// <summary>Hình danh hiệu căn 33 (giữa ngang + đáy) ở (cx, <paramref name="baseY"/>), nửa cỡ tấm (<see cref="LabelSpec.TitleDivisor"/>) × <see cref="LabelSpec.TitleScale"/>;
        /// <see cref="FxView"/> đã vẽ mỗi điểm ảnh tấm × 0,5 nên khung động tác cũng tính nửa cỡ. Hình không có hộp chữ nên không bù
        /// <c>TextRaise</c>.</summary>
        void PlaceTitle(int baseY)
        {
            if (_title == null) return;
            (int x, int y) = _titleAction.Origin(0, 0, LabelSpec.TitleDivisor);
            _title.Root.anchoredPosition = new Vector2(_centerX + x * LabelSpec.TitleScale, _frameTop - baseY - y * LabelSpec.TitleScale) * _unit;
        }

        void Put(RectTransform rt, float x, float yAbove) => rt.anchoredPosition = new Vector2(x, yAbove + CharacterLabelSpec.TextRaise) * _unit;
    }
}
