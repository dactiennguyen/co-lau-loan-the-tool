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

        static ItemArt _loaded;
        static bool _tried;
        static ItemCatalog _parsed;

        public static ItemArt Load()
        {
            if (_loaded == null && !_tried)
            {
                _tried = true;
                _loaded = GameContent.Load<ItemArt>(ItemArtSpec.Resource);
            }
            return _loaded;
        }

        public static ItemCatalog Catalog
        {
            get
            {
                if (_parsed != null) return _parsed;
                ItemArt art = Load();
                _parsed = ItemCatalog.Parse(art != null && art.catalog != null ? art.catalog.text : "");
                return _parsed;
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
