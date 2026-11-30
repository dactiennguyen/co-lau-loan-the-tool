using System.Collections.Generic;
using Games.Core.Items;
using UnityEngine;

namespace Games.UI
{
    /// <summary>
    /// Hình mọi vật phẩm (GameAssets/items/i&lt;icon&gt;.png, ảnh 96 × 96 có sẵn khung màu) theo số icon, và bảng vật phẩm
    /// <c>Resources/ItemCatalog.txt</c>. Sinh bằng <c>npm run export:items</c> (src/cli/export-item-art.ts), không sửa tay.
    /// </summary>
    public sealed class ItemArt : ScriptableObject
    {
        /// <summary>Hình theo số icon (ô thứ N là i&lt;N&gt;.png; null khi thiếu file).</summary>
        public List<Sprite> icons = new List<Sprite>();
        public TextAsset catalog;

        static ItemArt loaded;
        static bool tried;
        static ItemCatalog parsed;

        public static ItemArt Load()
        {
            if (loaded == null && !tried)
            {
                tried = true;
                loaded = Resources.Load<ItemArt>("ItemArt");
            }
            return loaded;
        }

        /// <summary>Bảng vật phẩm (rỗng khi thiếu asset).</summary>
        public static ItemCatalog Catalog
        {
            get
            {
                if (parsed != null) return parsed;
                ItemArt art = Load();
                parsed = ItemCatalog.Parse(art != null && art.catalog != null ? art.catalog.text : "");
                return parsed;
            }
        }

        public static Sprite Icon(int icon)
        {
            ItemArt art = Load();
            return art != null && icon >= 0 && icon < art.icons.Count ? art.icons[icon] : null;
        }

        /// <summary>Hình của món theo mã vật phẩm.</summary>
        public static Sprite ForItem(int itemId) => Catalog.Get(itemId) is ItemDef d ? Icon(d.icon) : null;

        /// <summary>Khoá kiểu HudArt <c>items/i&lt;icon&gt;</c> → hình; null khi khoá không có dạng đó.</summary>
        public static Sprite ForKey(string key)
        {
            if (key == null || !key.StartsWith("items/i")) return null;
            return int.TryParse(key.Substring(7), out int icon) ? Icon(icon) : null;
        }
    }
}
