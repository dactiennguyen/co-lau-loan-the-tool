using Games.Core.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>
    /// Tên và thẻ sứ quân trên đầu nhân vật bản đồ, như <c>sqlp.b(sql, x, y)</c> 0x1292fa4 và <c>sqlp.c</c> 0x1296694 của game
    /// (toạ độ: <see cref="CharacterLabelLayout"/>; docs/app/character-sprites.md#tên-và-thẻ). Phông "chelthmsd14" (chelthm cỡ 14,
    /// bóng đen 75 %), tên màu CYAN với nhân vật của mình, trắng với người khác; thẻ sứ quân là cờ 20 × 20 rồi tên sứ quân màu
    /// (255, 214, 96), cả hàng căn giữa trên tên (<see cref="ClanTag"/>).
    /// <para>
    /// Gốc của <c>parent</c> là chân nhân vật (giữa hitbox, ở mặt đất), cùng gốc với <see cref="CharacterRig"/>. Không nằm trong
    /// khung của rig nên không bị lật khi nhân vật quay phải.
    /// </para>
    /// </summary>
    public sealed class CharacterLabel
    {
        /// <summary>
        /// Bù riêng của Unity: phông TTF chelthm của Unity đặt nét chữ trong hộp khác chữ msdf của libGDX. Không phải số của game, nên
        /// đo trên ảnh chụp (đỉnh nét chữ tên cách viên ngọc băng đô 99 điểm ảnh ở bước thở 0, captures/ui1-2026-11-29/00-map.png và
        /// captures/ui2-2026-11-30/p21-end.png). Còn mở: chưa đọc cách sqg.a(batch, font, chuỗi, x, y, căn) đặt nét chữ theo y.
        /// </summary>
        public const float TextRaise = -0.5f;
        /// <summary>Cao hộp Text của Unity (đơn vị stage), riêng cho cách Unity xếp dòng; không phải cao dòng của game.</summary>
        const float UnityTextBox = 20f;
        /// <summary>
        /// Độ lệch bóng chữ, đơn vị stage. Đọc được Vector2(2, 2) (com.a.sqc 0x6c1b34) và tỉ lệ phông <c>scaleY</c> = 0,2917 = 14/48
        /// (Frida 30/11). Còn mở: chưa đọc shader msdf có nhân lệch bóng với tỉ lệ phông không; Unity dùng 2 × 14/48.
        /// </summary>
        public const float ShadowOffset = 2f * 14f / 48f;

        readonly RectTransform root;
        readonly Text name, tagText;
        readonly Image tagIcon;
        readonly CharacterFxArt art;
        readonly float unit;
        ClanTag clan;
        float centerX, frameTop;

        /// <param name="unit">Đơn vị giao diện cho một đơn vị stage của game (MapView.Scale).</param>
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
            // Hộp chữ Unity cao 20 đơn vị: hộp thấp hơn một dòng TTF cỡ 17 thì Unity dời nét chữ xuống; TextRaise đo với hộp này.
            rt.sizeDelta = new Vector2(0, UnityTextBox * unit);
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Rgb(CharacterLabelLayout.ShadowColor);
            shadow.effectDistance = new Vector2(ShadowOffset, -ShadowOffset) * unit;
            return t;
        }

        static Color32 Rgb(uint argb) => new Color32((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, (byte)(argb >> 24));

        /// <summary>Tên, màu theo <paramref name="self"/> (của mình CYAN, người khác trắng), và sứ quân (null là chưa vào).</summary>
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

        /// <summary>
        /// Đặt theo khung nhân vật: <paramref name="frameCenterX"/> là giữa khung so với chân (đơn vị stage, sang phải dương),
        /// <paramref name="frameTopAbove"/> là đỉnh khung cao hơn chân bao nhiêu (đơn vị stage).
        /// </summary>
        public void Place(float frameCenterX, float frameTopAbove)
        {
            centerX = frameCenterX;
            frameTop = frameTopAbove;
            Layout();
        }

        void Layout()
        {
            const int lh = CharacterLabelLayout.NameLineHeight;
            // Toạ độ game y hướng xuống; ở đây lấy đỉnh khung = 0 rồi đổi sang y hướng lên so với chân.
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

        void Put(RectTransform rt, float x, float yAbove) => rt.anchoredPosition = new Vector2(x, yAbove + TextRaise) * unit;
    }
}
