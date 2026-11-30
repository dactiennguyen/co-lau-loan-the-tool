using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public sealed class CharacterLabel
    {
        public const float TextRaise = CharacterLabelSpec.TextRaise;
        public const float ShadowOffset = CharacterLabelSpec.ShadowOffset;

        readonly RectTransform root;
        readonly Text name, tagText;
        readonly Image tagIcon;
        readonly CharacterFxArt art;
        readonly float unit;
        ClanTag clan;
        float centerX, frameTop;

        public CharacterLabel(RectTransform parent, CharacterFxArt art, float unit)
        {
            this.art = art;
            this.unit = unit;
            root = UiKit.Node("Label", parent);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;
            name = MakeText("Name", TextAnchor.UpperCenter, new Vector2(0.5f, 1));
            tagIcon = UiKit.Image("TagIcon", root, Color.white);
            tagIcon.raycastTarget = false;
            tagIcon.rectTransform.anchorMin = tagIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            tagIcon.rectTransform.pivot = new Vector2(0, 1);
            tagText = MakeText("TagText", TextAnchor.UpperLeft, new Vector2(0, 1));
            tagText.color = Rgb(CharacterLabelLayout.TagColor);
            Show("", true, null);
        }

        public RectTransform Root => root;

        Text MakeText(string label, TextAnchor align, Vector2 pivot)
        {
            Text t = UiKit.Label(label, root, "", Mathf.RoundToInt(CharacterLabelLayout.NameFontSize * unit), Color.white, align);
            if (art != null && art.nameFont != null) t.font = art.nameFont;
            else t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.sizeDelta = new Vector2(0, CharacterLabelSpec.UnityTextBox * unit);
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Rgb(CharacterLabelLayout.ShadowColor);
            shadow.effectDistance = new Vector2(CharacterLabelSpec.ShadowOffset, -CharacterLabelSpec.ShadowOffset) * unit;
            return t;
        }

        static Color32 Rgb(uint argb) => new Color32((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, (byte)(argb >> 24));

        public void Show(string text, bool self, ClanTag t)
        {
            name.text = text ?? "";
            name.color = Rgb(CharacterLabelLayout.NameColor(self));
            clan = t != null && t.Visible ? t : null;
            Sprite icon = clan != null && art != null ? art.Tag(clan.icon) : null;
            tagIcon.sprite = icon;
            tagIcon.enabled = clan != null && icon != null;
            tagText.text = clan != null ? clan.name : "";
            tagText.enabled = clan != null;
            Layout();
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        public void Place(float frameCenterX, float frameTopAbove)
        {
            centerX = frameCenterX;
            frameTop = frameTopAbove;
            Layout();
        }

        void Layout()
        {
            const int lh = CharacterLabelLayout.NameLineHeight;
            int nameTop = CharacterLabelLayout.NameTop(0, lh);
            Put(name.rectTransform, centerX, frameTop - nameTop);
            if (clan == null) return;
            int width = Mathf.RoundToInt(tagText.preferredWidth / unit);
            int rowTop = CharacterLabelLayout.RowTop(nameTop, lh);
            float iconLeft = CharacterLabelLayout.IconLeft(0, width) + centerX;
            tagIcon.rectTransform.sizeDelta = Vector2.one * (CharacterLabelLayout.IconSize * unit);
            tagIcon.rectTransform.anchoredPosition =
                new Vector2(iconLeft, frameTop - CharacterLabelLayout.IconTop(rowTop, lh)) * unit;
            Put(tagText.rectTransform, CharacterLabelLayout.TextLeft(0, width) + centerX, frameTop - CharacterLabelLayout.TextTop(rowTop, lh));
        }

        void Put(RectTransform rt, float x, float yAbove) => rt.anchoredPosition = new Vector2(x, yAbove + CharacterLabelSpec.TextRaise) * unit;
    }
}
