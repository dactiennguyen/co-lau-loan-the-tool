using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    public class BattleBubbleViewTests
    {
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
        public void Battle_chat_bubble_shows_tags_as_plain_text()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var bubble = new BattleBubbleView(host.transform);
                bubble.Move(100, 200, 700, 80, 1068);
                bubble.Say("<size=200>to</size>", 1);
                Text text = host.transform.Find("Chat Bubble/Text").GetComponent<Text>();
                Assert.IsFalse(text.supportRichText, "câu chat của người khác không được đổi cỡ, màu chữ");
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
