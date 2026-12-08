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
        float _centerX, _frameTop;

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
            _name.color = Rgb(CharacterLabelLayout.NameColor(self));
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
            if (_clan == null) return;
            int width = Mathf.RoundToInt(_tagText.preferredWidth / _unit);
            int rowTop = CharacterLabelLayout.RowTop(nameTop, lh);
            float iconLeft = CharacterLabelLayout.IconLeft(0, width) + _centerX;
            _tagIcon.rectTransform.sizeDelta = Vector2.one * (LabelSpec.IconSize * _unit);
            _tagIcon.rectTransform.anchoredPosition =
                new Vector2(iconLeft, _frameTop - CharacterLabelLayout.IconTop(rowTop, lh)) * _unit;
            _tagFrame.rectTransform.sizeDelta = _tagIcon.rectTransform.sizeDelta;
            _tagFrame.rectTransform.anchoredPosition = _tagIcon.rectTransform.anchoredPosition;
            Put(_tagText.rectTransform, CharacterLabelLayout.TextLeft(0, width) + _centerX, _frameTop - CharacterLabelLayout.TextTop(rowTop, lh));
        }

        void Put(RectTransform rt, float x, float yAbove) => rt.anchoredPosition = new Vector2(x, yAbove + CharacterLabelSpec.TextRaise) * _unit;
    }
}
