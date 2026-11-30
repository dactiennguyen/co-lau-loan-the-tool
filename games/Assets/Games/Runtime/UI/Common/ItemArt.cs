using System.Collections.Generic;
using Games.Core.Items;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI
{
    public sealed class ItemArt : ScriptableObject
    {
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
                loaded = Resources.Load<ItemArt>(ItemArtSpec.Resource);
            }
            return loaded;
        }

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

        public static Sprite ForItem(int itemId) => Catalog.Get(itemId) is ItemDef d ? Icon(d.icon) : null;

        public static Sprite ForKey(string key)
        {
            if (key == null || !key.StartsWith(ItemArtSpec.KeyPrefix)) return null;
            return int.TryParse(key.Substring(ItemArtSpec.KeyPrefix.Length), out int icon) ? Icon(icon) : null;
        }
    }
}
