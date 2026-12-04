using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class HudChatTests
    {
        [Test]
        public void Chat_closes_on_outside_touch_down_and_keeps_the_target()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                var panel = new GameObject("panel", typeof(RectTransform));
                panel.transform.SetParent(root.transform);
                var expand = new GameObject("expand", typeof(RectTransform));
                expand.transform.SetParent(panel.transform);
                var button = new GameObject("button", typeof(RectTransform));
                button.transform.SetParent(root.transform);
                var map = new GameObject("map", typeof(RectTransform));
                map.transform.SetParent(root.transform);
                Assert.IsTrue(HudChat.ClosesOn(true, map.transform, panel.transform, button.transform), "sqbb.touchDown 0x36ed7d4: sqba.b()");
                Assert.IsTrue(HudChat.ClosesOn(true, null, panel.transform, button.transform), "target null: still closes");
                Assert.IsFalse(HudChat.ClosesOn(true, expand.transform, panel.transform, button.transform), "isDescendantOf(chat) 0x36ed200");
                Assert.IsFalse(HudChat.ClosesOn(true, panel.transform, panel.transform, button.transform));
                Assert.IsFalse(HudChat.ClosesOn(true, button.transform, panel.transform, button.transform), "target == sqlf.r (chat button sqci)");
                Assert.IsFalse(HudChat.ClosesOn(false, map.transform, panel.transform, button.transform), "isVisible 0x36ed370");

                var hud = new GameObject("hud", typeof(RectTransform));
                hud.transform.SetParent(root.transform);
                var chat = new HudChat((RectTransform)hud.transform);
                Transform outside = hud.transform.Find("Chat/Outside");
                Assert.IsNotNull(outside);
                Assert.IsNull(outside.GetComponent<UnityEngine.UI.Graphic>(), "no full-screen catcher: the outside target gets the touch (listener returns false 0x36ec524)");
                chat.Open();
                chat.TouchDown(map.transform);
                Assert.IsFalse(chat.IsOpen);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Mini_chat_rects_follow_sqba_layout()
        {
            Assert.AreEqual(new Rect(92, 120, 312, 44), HudChatSpec.InputRect, "setBounds(92, 10, send.x − 98, 44) y-up 0x3701ed8");
            Assert.AreEqual(new Rect(10, 4, 404, 112), HudChatSpec.Messages, "setBounds(10, 58, W − 60, H − 62) 0x3702884");
            Assert.AreEqual(new Rect(420, 6, 36, 36), HudChatSpec.ExpandRect, "setBounds(W − 44, H − 42, 36, 36) 0x37023b0");
        }
    }
}
