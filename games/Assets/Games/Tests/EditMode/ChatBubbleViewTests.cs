using Games.Core.Specs;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class ChatBubbleViewTests
    {
        [Test]
        public void Chat_bubble_sits_on_the_frame_top_without_name_rows()
        {
            var go = new GameObject("root", typeof(RectTransform));
            try
            {
                var rig = new CharacterRig((RectTransform)go.transform, null, 1);
                Assert.AreEqual(rig.FrameTopAbove, ChatBubbleView.AnchorAbove(rig), "sqlp.a_(sql,II) 0x1237ff4: bóng ở (x + C/2, y) như thân");
                Assert.AreEqual(PhysicsSpec.Height, ChatBubbleView.AnchorAbove(null));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
