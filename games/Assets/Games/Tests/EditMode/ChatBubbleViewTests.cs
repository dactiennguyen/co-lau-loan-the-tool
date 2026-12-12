using Games.Core.Map;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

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

        /// <summary>Chữ người chơi khác gõ thẻ rich text: bóng vẽ nguyên văn, không phóng chữ phủ màn.</summary>
        [Test]
        public void Chat_bubble_draws_tags_as_plain_text()
        {
            var go = new GameObject("root", typeof(RectTransform));
            try
            {
                var view = new ChatBubbleView((RectTransform)go.transform, 1);
                view.Bubble.Say("<size=300>XXXX</size>");
                view.Bubble.Tick();
                view.Place(0, 0, 0);
                Assert.IsNotEmpty(view.Lines);
                foreach (Text t in view.Lines) Assert.IsFalse(t.supportRichText, t.name + ": tắt rich text");
                Assert.AreEqual("<size=300>XXXX</size>", string.Join("", System.Linq.Enumerable.Select(view.Lines, t => t.text)).Replace(" ", ""),
                    "thẻ là chữ thường, không mất");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
