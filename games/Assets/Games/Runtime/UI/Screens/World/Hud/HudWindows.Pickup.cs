using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Map;
using UnityEngine;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    // docs/app/map-entities.md#đồ-rơi-trên-bản-đồ
    sealed partial class HudWindows
    {
        const string PickupName = "Pickup";

        public bool PickupOpen => _current != null && _currentName == PickupName;

        public void Pickup(ItemStack it, Action pick)
        {
            if (it == null) return;
            Begin(PickupName, true);
            ItemInfo(it, -1, -1, new List<(string label, Action act)>
            {
                (DropSpec.Pick, () => { Close(); pick?.Invoke(); }),
                (DropSpec.Skip, Close),
            });
        }

        void ClosePopup(GameObject popup)
        {
            if (popup != null) UnityEngine.Object.Destroy(popup);
            if (_currentName == PickupName) Close();
        }
    }
}
