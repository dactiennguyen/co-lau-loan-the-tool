using System;
using System.Collections.Generic;
using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hình của HUD bản đồ và các cửa sổ mở từ HUD, tra theo đường dẫn trong GameAssets bỏ đuôi (ví dụ <c>ui/hud_panel</c>,
    /// <c>unclassified/iconmenu</c>, <c>ui/x1/btn_attack</c>). Tên là tên ảnh game đọc trong com.mh.q.sqh (images.js,
    /// captures/cc1-2026-11-29/sqh-images.txt) hoặc trong skin scene2d (thư mục ui/x1). Resources/HudArt.asset do script
    /// scratchpad/agents/hudwork/hud-art.py sinh từ các chuỗi khoá trong mã thư mục Hud/, đừng sửa tay.
    /// <para>
    /// Ảnh trong ui/ và unclassified/ là bản CDN ×2 (2 điểm ảnh = 1 đơn vị stage); ảnh ui/x1 là ×1. <see cref="Density"/> trả
    /// số điểm ảnh của một đơn vị stage, dùng để cắt 9 mảnh theo số của game (đơn vị gốc).
    /// </para>
    /// </summary>
    public sealed class HudArt : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string key;
            public Sprite sprite;
        }

        public List<Entry> sprites = new List<Entry>();
        [Tooltip("chelthm: chữ đậm (nhãn icon, tiêu đề, số HP)")]
        public Font heading;
        [Tooltip("chelthm_regular: chữ thường (tên, tên map, nội dung)")]
        public Font body;
        [Tooltip("azuki: tên vùng trên Bản đồ thế giới")]
        public Font title;

        Dictionary<string, Sprite> byKey;
        readonly Dictionary<string, Sprite> sliced = new Dictionary<string, Sprite>();

        static HudArt loaded;

        public static HudArt Load() => loaded != null ? loaded : loaded = Resources.Load<HudArt>("HudArt");

        public Sprite Get(string key)
        {
            if (byKey == null)
            {
                byKey = new Dictionary<string, Sprite>();
                foreach (Entry e in sprites)
                    if (e != null && e.sprite != null) byKey[e.key] = e.sprite;
            }
            return key != null && byKey.TryGetValue(key, out Sprite s) ? s : null;
        }

        /// <summary>Điểm ảnh trên một đơn vị stage: ảnh ui/x1 là 1, ảnh CDN (ui/, unclassified/) là 2.</summary>
        public static float Density(string key) => key != null && key.StartsWith("ui/x1/") ? 1 : 2;

        /// <summary>
        /// Bản 9 mảnh của ảnh <paramref name="key"/> với lề trái/phải/trên/dưới theo đơn vị gốc của game (như NinePatch(l, r, t, b)
        /// của libgdx), đổi sang điểm ảnh theo <see cref="Density"/>. Tạo một lần rồi giữ.
        /// </summary>
        public Sprite Sliced(string key, float left, float right, float top, float bottom)
        {
            string id = $"{key}|{left}|{right}|{top}|{bottom}";
            if (sliced.TryGetValue(id, out Sprite s)) return s;
            Sprite src = Get(key);
            if (src == null) return null;
            float d = Density(key);
            s = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect,
                new Vector4(left * d, bottom * d, right * d, top * d));
            s.name = src.name + " (9)";
            sliced[id] = s;
            return s;
        }

        /// <summary>Cắt ảnh dải ngang <paramref name="key"/> thành <paramref name="count"/> ô bằng nhau, lấy ô <paramref name="index"/>.</summary>
        public Sprite Cell(string key, int count, int index)
        {
            string id = $"{key}#{count}#{index}";
            if (sliced.TryGetValue(id, out Sprite s)) return s;
            Sprite src = Get(key);
            if (src == null || count <= 0) return null;
            Rect r = src.rect;
            float w = r.width / count;
            s = Sprite.Create(src.texture, new Rect(r.x + w * index, r.y, w, r.height), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            s.name = src.name + "#" + index;
            sliced[id] = s;
            return s;
        }
    }
}
