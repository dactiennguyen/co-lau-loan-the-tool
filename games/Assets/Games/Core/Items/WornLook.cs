using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Common;

namespace Games.Core.Items
{
    // docs/app/character-sprites.md#cánh-sau-lưng
    public static class WornLook
    {
        public static int Wing(IReadOnlyList<ItemStack> worn, ItemCatalog catalog)
        {
            if (worn == null || catalog == null) return WingSpec.None;
            foreach (ItemStack it in worn)
                if (it != null && catalog.Get(it.ItemId) is ItemDef d && d.type == WingSpec.ItemType)
                    return d.graphic;
            return WingSpec.None;
        }

        public static bool Flies(IReadOnlyList<ItemStack> worn, ItemCatalog catalog)
        {
            if (worn == null || catalog == null) return false;
            foreach (ItemStack it in worn)
                if (it != null && catalog.Get(it.ItemId) is ItemDef d && d.type == WingSpec.ItemType) return true;
            return false;
        }

        public static void ApplyWing(IReadOnlyList<ItemStack> worn, ItemCatalog catalog, CharacterRecord c)
        {
            if (c == null) return;
            c.wing = Wing(worn, catalog);
            c.flies = Flies(worn, catalog);
        }

        /// <summary>Mã tấm cải trang của món loại 6 đang mặc (<see cref="CostumeSpec"/>), 0 khi không mặc
        /// (docs/app/character-sprites.md#cải-trang).</summary>
        public static int Costume(IReadOnlyList<ItemStack> worn, ItemCatalog catalog)
        {
            if (worn == null || catalog == null) return CostumeSpec.None;
            foreach (ItemStack it in worn)
                if (it != null && catalog.Get(it.ItemId) is ItemDef d && d.type == CostumeSpec.ItemType && d.graphic > 0)
                    return d.graphic;
            return CostumeSpec.None;
        }

        // docs/app/character-sprites.md#thú-cưng-trên-bản-đồ
        public static int Pet(IReadOnlyList<ItemStack> worn, ItemCatalog catalog)
        {
            if (worn == null || catalog == null) return 0;
            foreach (ItemStack it in worn)
                if (it != null && catalog.Get(it.ItemId) is ItemDef d && d.type == PetSpec.ItemType && PetSpec.Valid(d.graphic))
                    return d.graphic;
            return 0;
        }
    }
}
