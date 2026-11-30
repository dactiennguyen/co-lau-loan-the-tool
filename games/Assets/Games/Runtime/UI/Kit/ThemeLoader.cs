using System;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI
{
    public static class ThemeLoader
    {
        [Serializable]
        sealed class ThemeJson
        {
            public float[] panelBorder, buttonBorder, fieldBorder;
            public string background, panel, field, fieldOutline, text, muted, primary, primaryText, secondary, danger, success;
        }

        public static int Apply(Theme theme)
        {
            var json = new ThemeJson();
            TextAsset cfg = Resources.Load<TextAsset>(ThemeSpec.Folder + ThemeSpec.Config);
            if (cfg != null)
            {
                try { JsonUtility.FromJsonOverwrite(cfg.text, json); }
                catch (Exception e) { Debug.LogWarning($"theme.json lỗi: {e.Message}"); }
            }

            int n = 0;
            theme.backgroundSprite = Load(ThemeSpec.Background, null, ref n) ?? theme.backgroundSprite;
            theme.panelSprite = Load(ThemeSpec.Panel, json.panelBorder, ref n) ?? theme.panelSprite;
            theme.buttonSprite = Load(ThemeSpec.Button, json.buttonBorder, ref n) ?? theme.buttonSprite;
            theme.fieldSprite = Load(ThemeSpec.Field, json.fieldBorder, ref n) ?? theme.fieldSprite;
            theme.logo = Load(ThemeSpec.Logo, null, ref n) ?? theme.logo;
            Font font = Resources.Load<Font>(ThemeSpec.Folder + ThemeSpec.Font);
            if (font != null) { theme.font = font; n++; }

            if (theme.panelSprite != null && json.panel == null) theme.panel = Color.white;
            if (theme.fieldSprite != null && json.field == null) theme.field = Color.white;
            if (theme.buttonSprite != null && json.primary == null) theme.primary = Color.white;
            if (theme.buttonSprite != null && json.secondary == null) theme.secondary = ThemeSpec.SpriteSecondary;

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
            if (n > 0) Debug.Log($"Giao diện: dùng {n} hình/font trong Resources/{ThemeSpec.Folder}");
            return n;
        }

        static Sprite Load(string name, float[] border, ref int n)
        {
            Sprite sprite = Resources.Load<Sprite>(ThemeSpec.Folder + name);
            Texture2D tex = sprite != null ? sprite.texture : Resources.Load<Texture2D>(ThemeSpec.Folder + name);
            if (tex == null) return null;
            n++;
            bool hasBorder = border != null && border.Length == 4;
            if (sprite != null && (!hasBorder || sprite.border != Vector4.zero)) return sprite;
            UnityEngine.Rect rect = sprite != null ? sprite.rect : new UnityEngine.Rect(0, 0, tex.width, tex.height);
            Vector4 b = hasBorder ? new Vector4(border[0], border[1], border[2], border[3]) : Vector4.zero;
            var s = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), ThemeSpec.PixelsPerUnit, 0, SpriteMeshType.FullRect, b);
            s.name = name;
            return s;
        }

        static void Set(ref Color target, string hex)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color c)) target = c;
        }
    }
}
