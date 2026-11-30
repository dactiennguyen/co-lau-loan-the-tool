using System;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Khung thông tin nhân vật góc trên-trái, như com.mh.o.sqv.a(sql, x, y, squ, boolean, TextureRegion) (native 0x1cfd974)
    /// gọi từ com.mh.o.sql.a(sql). Gốc (x, y) = (6, 4): vòng vàng vẽ ở x + 2 (add w8, w22, 2), nền chân dung và huy hiệu cấp
    /// căn giữa ở x + 38 (add w8, w22, 0x26; anchor 3), nền chân dung ở y + 36 (add w6, w20, 0x24), biểu tượng đồ hỏng ở
    /// (x + 60, y + 52). Giá trị gốc lấy từ ảnh 00-map.png: khung nền hud_panel 178 × 52 có mép phải ở 254, mép trên 24 (quét
    /// điểm ảnh), tức (x + 70, y + 20), và vòng vàng 4…76 tâm (44, 40) — khớp cả hai hằng của binary.
    /// Chạm khung mở Bản thân (com.g.e.sqca).
    /// </summary>
    sealed class HudInfo
    {
        // Gốc khung (sql.e()/f() + 4); mọi số dưới cộng vào gốc này. [Đo-ảnh khớp hằng Đo-bin]
        const float X = 6, Y = 4;

        readonly Image hpFill, lagFill, expFill, broken;
        readonly Text hpText, expText, nameText, levelText;
        readonly RectTransform portrait;
        CharacterRig rig;
        readonly Image fallback;

        public HudInfo(RectTransform parent, Action open)
        {
            RectTransform root = Hu.Node(parent, "Info", 0, 0, 260, 92);
            // 1. Khung nền N = hud_panel 178 × 52 ở (x + 70, y + 20). [Đo-bin tên ảnh; Đo-ảnh vị trí]
            Hu.Img(root, "Panel", "ui/hud_panel", X + 70, Y + 20, 178, 52);
            // 2. Rãnh HP O = hud_bar_trough 156 × 18: 89…245, 30…48. [Đo-ảnh]
            Hu.Img(root, "HpTrough", "ui/hud_bar_trough", X + 83, Y + 26, 156, 18);
            // 3. Thanh HP: P vẽ hai lần trong sqv.a → phần "trễ" R = hud_bar_fill_lag rồi P = hud_bar_fill_hp, 150 × 12, lùi 3 vào rãnh.
            lagFill = Bar(root, "HpLag", "ui/hud_bar_fill_lag", X + 86, Y + 29, 150, 12);
            hpFill = Bar(root, "Hp", "ui/hud_bar_fill_hp", X + 86, Y + 29, 150, 12);
            // 4. Rãnh EXP: O vẽ 9 mảnh 148 × 14 (mov w8, 0x94; mov w9, 0xe ngay trước lệnh vẽ), mép trái 89, mép trên 52. [Đo-bin cỡ, Đo-ảnh chỗ]
            Hu.Nine(root, "ExpTrough", "ui/hud_bar_trough", 9, 9, 0, 0, X + 83, Y + 48, 148, 14);
            // 5. Thanh EXP Q = hud_bar_fill_exp 142 × 8, lùi 3.
            expFill = Bar(root, "Exp", "ui/hud_bar_fill_exp", X + 86, Y + 51, 142, 8);
            // 6–7. Chữ HP "hp/max" và EXP "x,y%" căn giữa ở x + 160 (add w24, w22, 0xa0), font com.a.sqd.t, trắng viền tối. [Đo-bin + Đo-ảnh]
            hpText = Hu.Txt(root, "HpText", "", 14.2f, Color.white, true, TextAnchor.MiddleCenter, X + 110, Y + 26, 100, 18, Edge.TL, 1.3f, Color.black); // chelthmbd14: viền BLACK [Đo code com.mh.sqey; Đo ảnh 00: viền đen]
            expText = Hu.Txt(root, "ExpText", "", 14.2f, Color.white, true, TextAnchor.MiddleCenter, X + 110, Y + 48, 100, 14, Edge.TL, 1.3f, Color.black);
            // 8. Nền chân dung K = hud_portrait_bg 56 × 56, anchor 3 ở (x + 38, y + 36).
            Hu.Img(root, "PortraitBg", "ui/hud_portrait_bg", X + 38 - 28, Y + 36 - 28, 56, 56);
            // 9. Chân dung: com.mh.o.sqr dựng sẵn đầu nhân vật; ở đây là CharacterRig cắt theo vòng tròn nền chân dung.
            Image mask = UiKit.Image("Portrait", root, Color.white, UiKit.Circle);
            Hu.Put(mask.rectTransform, X + 38 - 29, Y + 36 - 29, 58, 58);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            mask.raycastTarget = false;
            portrait = mask.rectTransform;
            // 12. L = hud_portrait_fallback 60 × 60 khi chưa có chân dung.
            fallback = Hu.Img(portrait, "Fallback", "ui/hud_portrait_fallback", -1, -1, 60, 60);
            // 10. Vòng vàng J = hud_portrait_ring 72 × 72 ở x + 2.
            Hu.Img(root, "Ring", "ui/hud_portrait_ring", X + 2, Y, 72, 72);
            // 11. Huy hiệu cấp M = hud_level_badge 64 × 26, anchor 3 tâm (x + 38, y + 72) (add w23, w22, 0x26; mov w8, 3). [Đo-bin x, Đo-ảnh y]
            Hu.Img(root, "LevelBadge", "ui/hud_level_badge", X + 38 - 32, Y + 72 - 13, 64, 26);
            levelText = Hu.Txt(root, "Level", "", 13, Color.white, true, TextAnchor.MiddleCenter, X + 38 - 20, Y + 72 - 9, 40, 18, Edge.TL, 1, Color.black);
            // Số cấp vẽ bằng azukibd16 (azuki, trắng viền BLACK) [Đo Frida 30/11 com.a.sqd a11].
            if (Hu.Art != null && Hu.Art.title != null) levelText.font = Hu.Art.title;
            // 13. Tên, font com.a.sqd.n, trắng: mép trái 92, dòng 8…20. [Đo-ảnh]
            nameText = Hu.Txt(root, "Name", "", 14, Color.white, true, TextAnchor.MiddleLeft, X + 86, Y + 2, 150, 18, Edge.TL, 1, Color.black); // chelthmbd14 trắng viền BLACK [Đo Frida 30/11 com.a.sqd a10]
            // 14. S = hud_broken_equip 20 × 18 ở (x + 60, y + 52) khi có đồ hết độ bền.
            broken = Hu.Img(root, "Broken", "ui/hud_broken_equip", X + 60, Y + 52, 20, 18);
            broken.gameObject.SetActive(false);

            Image hit = Hu.Hit(root, "Tap", X, Y, 248, 86);
            Hu.Click(hit, open);
        }

        static Image Bar(RectTransform root, string name, string key, float x, float y, float w, float h)
        {
            Image img = Hu.Img(root, name, key, x, y, w, h);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            return img;
        }

        public void Show(CharacterRecord c, CharacterOptionSet options, HudState s)
        {
            nameText.text = c != null ? c.name : "";
            levelText.text = c != null ? c.level.ToString() : "";
            float hp = s.maxHp > 0 ? Mathf.Clamp01((float)s.hp / s.maxHp) : 0;
            hpFill.fillAmount = hp;
            lagFill.fillAmount = hp;
            hpText.text = $"{s.hp}/{s.maxHp}";
            expFill.fillAmount = Mathf.Clamp01(s.expPercent / 100f);
            expText.text = Percent(s.expPercent);
            broken.gameObject.SetActive(s.brokenEquip);

            if (c != null && CharacterSheets.Load() != null)
            {
                if (rig == null)
                {
                    rig = new CharacterRig(portrait, CharacterSheets.Load(), PortraitZoom * Hu.S);
                    rig.Root.anchoredPosition = PortraitFoot * Hu.S;
                    rig.FacingRight = true;
                }
                rig.Show(c, options ?? CharacterOptionSet.Default());
                fallback.gameObject.SetActive(false);
            }
            else fallback.gameObject.SetActive(true);
        }

        /// <summary>
        /// Cỡ và chỗ chân của nhân vật trong vòng chân dung (đầu nhân vật phóng như com.mh.o.sqr). [Đo-ảnh 00-map: đầu rộng gần
        /// hết vòng 58, mắt hơi dưới tâm; ước lượng]
        /// </summary>
        const float PortraitZoom = 1.0f;
        static readonly Vector2 PortraitFoot = new Vector2(12, -96);

        /// <summary>EXP một chữ số thập phân, dấu phẩy, như "56,5%" (com.mh.o.sqh có chuỗi "%" và ","). [Đo-bin + Đo-ảnh]</summary>
        public static string Percent(float p) => (Mathf.Floor(p * 10) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
    }
}
