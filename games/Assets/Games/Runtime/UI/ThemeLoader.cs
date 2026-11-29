using System;
using UnityEngine;

namespace Games.UI
{
    /// <summary>
    /// Nạp hình giao diện thật từ <c>Assets/Licensed/Resources/Theme/</c> (thư mục không lên git).
    /// Tên file (không cần đuôi): background, panel, button, field, logo; font chữ: font (.ttf/.otf).
    /// Tuỳ chọn <c>theme.json</c> cùng thư mục: viền cắt 9 mảnh và màu, ví dụ
    /// <code>{ "panelBorder": [40,40,40,40], "buttonBorder": [24,24,24,24], "fieldBorder": [16,16,16,16],
    ///   "text": "#F4E9D0", "primary": "#C8902E", "primaryText": "#2A1A08" }</code>
    /// Thiếu file nào thì phần đó giữ kiểu mặc định.
    /// </summary>
    public static class ThemeLoader
    {
        public const string Folder = "Theme/";

        [Serializable]
        sealed class ThemeJson
        {
            public float[] panelBorder, buttonBorder, fieldBorder;
            public string background, panel, field, fieldOutline, text, muted, primary, primaryText, secondary, danger, success;
        }

        /// <summary>Số phần giao diện đã thay bằng hình thật.</summary>
        public static int Apply(Theme theme)
        {
            var json = new ThemeJson();
            var cfg = Resources.Load<TextAsset>(Folder + "theme");
            if (cfg != null)
            {
                try { JsonUtility.FromJsonOverwrite(cfg.text, json); }
                catch (Exception e) { Debug.LogWarning($"theme.json lỗi: {e.Message}"); }
            }

            int n = 0;
            theme.backgroundSprite = Load("background", null, ref n) ?? theme.backgroundSprite;
            theme.panelSprite = Load("panel", json.panelBorder, ref n) ?? theme.panelSprite;
            theme.buttonSprite = Load("button", json.buttonBorder, ref n) ?? theme.buttonSprite;
            theme.fieldSprite = Load("field", json.fieldBorder, ref n) ?? theme.fieldSprite;
            theme.logo = Load("logo", null, ref n) ?? theme.logo;
            var font = Resources.Load<Font>(Folder + "font");
            if (font != null) { theme.font = font; n++; }

            // Có hình thật thì nền ô/khung để trắng cho hình hiện đúng màu, trừ khi theme.json đặt màu.
            if (theme.panelSprite != null && json.panel == null) theme.panel = Color.white;
            if (theme.fieldSprite != null && json.field == null) theme.field = Color.white;
            if (theme.buttonSprite != null && json.primary == null) theme.primary = Color.white;
            if (theme.buttonSprite != null && json.secondary == null) theme.secondary = new Color(0.82f, 0.82f, 0.82f, 1);

            Set(ref theme.background, json.background);
            Set(ref theme.panel, json.panel);
            Set(ref theme.field, json.field);
            Set(ref theme.fieldBorder, json.fieldOutline);
            Set(ref theme.text, json.text);
            Set(ref theme.muted, json.muted);
            Set(ref theme.primary, json.primary);
            Set(ref theme.primaryText, json.primaryText);
            Set(ref theme.secondary, json.secondary);
            Set(ref theme.danger, json.danger);
            Set(ref theme.success, json.success);
            if (n > 0) Debug.Log($"Giao diện: dùng {n} hình/font trong Resources/{Folder}");
            return n;
        }

        static Sprite Load(string name, float[] border, ref int n)
        {
            var sprite = Resources.Load<Sprite>(Folder + name);
            Texture2D tex = sprite != null ? sprite.texture : Resources.Load<Texture2D>(Folder + name);
            if (tex == null) return null;
            n++;
            bool hasBorder = border != null && border.Length == 4;
            if (sprite != null && (!hasBorder || sprite.border != Vector4.zero)) return sprite;
            UnityEngine.Rect rect = sprite != null ? sprite.rect : new UnityEngine.Rect(0, 0, tex.width, tex.height);
            Vector4 b = hasBorder ? new Vector4(border[0], border[1], border[2], border[3]) : Vector4.zero;
            Sprite s = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, b);
            s.name = name;
            return s;
        }

        static void Set(ref Color target, string hex)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color c)) target = c;
        }
    }
}
