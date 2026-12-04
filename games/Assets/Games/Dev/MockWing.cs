using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Items;
using Games.UI;
using Games.UI.Screens;

namespace Games.Dev
{
    // docs/app/events/06-map-mobs.md#cánh-lúc-vào-bản-đồ
    public static class MockWing
    {
        public static void Undress(HudState s, CharacterRecord c)
        {
            if (s == null) return;
            for (int i = 0; i < s.Items.Equipped.Length; i++)
                if (s.Items.Equipped[i] != null && ItemArt.Catalog.Get(s.Items.Equipped[i].ItemId) is ItemDef d && d.type == WingSpec.ItemType) s.Items.Equipped[i] = null;
            MockWorld.Dress(s, c);
        }
    }
}
