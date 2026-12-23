using System.Collections.Generic;
using Games.Core.Battle.Rules;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class BagDialogTests
    {
        [Test]
        public void Battle_bag_focus_crops_12_of_28_like_the_skill_tab()
        {
            Assert.AreEqual((12f, 28f), (BattleUiSpec.Bag.FocusSrc, BattleUiSpec.Bag.FocusImage), "sqco.draw → sqbv.a(…, 48, …): 24 × 24 px của tệp 56 px (bv48.out)");
        }

        // docs/app/battle-ui.md#phím-trong-túi-đồ-trận
        [Test]
        public void Enter_uses_the_selected_item_and_the_first_one_is_selected_on_open()
        {
            var root = new GameObject("Root", typeof(RectTransform));
            try
            {
                var used = new List<int>();
                var items = new List<BattleItem> { new BattleItem { Slot = 3, ItemId = 1, Quantity = 2 }, new BattleItem { Slot = 7, ItemId = 2, Quantity = 1 } };
                GameObject go = BagDialog.Open(root.transform, items, slot => { used.Add(slot); return true; });
                BagDialog.BagDialogKeys keys = go.GetComponent<BagDialog.BagDialogKeys>();
                Assert.IsNotNull(keys, "sqq.keyDown gắn vào hộp");
                keys.Use();
                Assert.AreEqual(new[] { 3 }, used.ToArray(), "Enter → sqm.d(): dùng ô đang chọn, mở hộp chọn sẵn ô đầu");
                Assert.IsTrue(go != null, "dùng không tự đóng hộp (sqm.d7 chỉ gọi listener)");
                Assert.AreEqual(new[] { KeyCode.Return }, GameInputSpec.BagUse, "chỉ mã 66; 160 và SPACE rơi vào nhánh mặc định");

                GameObject empty = BagDialog.Open(root.transform, new List<BattleItem>(), slot => { used.Add(slot); return true; });
                empty.GetComponent<BagDialog.BagDialogKeys>().Use();
                Assert.AreEqual(1, used.Count, "túi rỗng thì Enter không làm gì");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
