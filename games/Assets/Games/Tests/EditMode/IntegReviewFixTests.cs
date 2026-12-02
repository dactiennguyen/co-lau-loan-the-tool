using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    public class IntegReviewFixTests
    {
        static BattleReward Reward() => new BattleReward { Now = new ResultStats { Hp = 1, HpMax = 2, PointsMax = 4 } };

        [Test]
        public void A_new_result_dialog_closes_the_one_still_open()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                int before = GameTicker.Main.Count(TickPhase.Fx);
                ResultDialogView first = ResultDialogView.Open(host.transform, Reward());
                ResultDialogView second = ResultDialogView.Open(host.transform, Reward());
                Assert.AreSame(second, ResultDialogView.Shown);
                Assert.IsTrue(first.Root == null, "hộp cũ đã huỷ");
                Assert.AreEqual(before + 1, GameTicker.Main.Count(TickPhase.Fx), "chỉ một bộ nghe tick");
                ResultDialogView.CloseShown();
                Assert.IsNull(ResultDialogView.Shown);
                Assert.AreEqual(before, GameTicker.Main.Count(TickPhase.Fx));
                Assert.AreEqual(0, host.transform.childCount);
            }
            finally
            {
                ResultDialogView.CloseShown();
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Opening_a_map_does_not_step_its_mobs_and_npcs_ahead()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            var go = new GameObject("World", typeof(RectTransform));
            try
            {
                var layer = new MapEntityLayer((RectTransform)go.transform, null, map, 1);
                Assert.AreEqual(0, layer.Ticks);
                layer.Update(123456);
                Assert.AreEqual(0, layer.Ticks, "tick đầu chỉ ghi mốc, không đuổi theo từ 0");
                layer.Update(123457);
                Assert.AreEqual(1, layer.Ticks);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Battle_chat_bubble_survives_a_relayout()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var bubble = new BattleBubbleView(host.transform);
                bubble.Move(100, 200, 700, 80, 1068);
                bubble.Say("xin chào", 0);
                GameObject node = host.transform.Find("Chat Bubble").gameObject;
                Assert.IsTrue(node.activeSelf);
                bubble.Move(120, 210, 720, 80, 1200);
                Assert.IsTrue(node.activeSelf, "đổi cỡ màn, thanh trượt cài đặt: bong bóng còn");
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void Hp_lag_trail_restarts_when_the_shown_character_changes()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var info = new HudInfo((RectTransform)host.transform, () => { });
                Image lag = host.transform.Find("Info/HpLag").GetComponent<Image>();
                var a = new CharacterRecord { name = "A", level = 10 };
                var b = new CharacterRecord { name = "B", level = 10 };
                info.Show(a, null, 1000, 1000, 0, false);
                info.Show(b, null, 300, 1000, 0, false);
                Assert.IsFalse(lag.enabled, "người khác: không có vệt rơi từ thanh của A");
                info.Show(b, null, 100, 1000, 0, false);
                Assert.IsTrue(lag.enabled, "cùng người mất máu: có vệt");
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
