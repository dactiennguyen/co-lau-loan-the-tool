using System.Collections.Generic;
using System.Linq;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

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

        /// <summary>Lịch sử chat giữ qua đổi bản đồ: quá <see cref="HudChatSpec.HistoryLines"/> thì bỏ dòng cũ nhất.</summary>
        [Test]
        public void Chat_history_keeps_the_newest_lines_only()
        {
            var chat = new ChatState();
            for (int i = 0; i < HudChatSpec.HistoryLines + 5; i++) chat.Add(new ChatState.ChatLine { Channel = ChatState.ChatNear, Text = "t" + i });
            Assert.AreEqual(HudChatSpec.HistoryLines, chat.Lines.Count);
            Assert.AreEqual("t5", chat.Lines[0].Text, "bỏ 5 dòng cũ nhất");
            Assert.AreEqual("t" + (HudChatSpec.HistoryLines + 4), chat.Lines.Last().Text);
        }

        [Test]
        public void Hear_caps_the_history()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true; // khung chat nhỏ bỏ dòng cũ bằng Object.Destroy (EditMode báo lỗi)
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                for (int i = 0; i < HudChatSpec.HistoryLines + 3; i++) hud.Hear(ChatState.ChatNear, "A", "t" + i);
                Assert.AreEqual(HudChatSpec.HistoryLines, hud.State.Chat.Lines.Count);
                Assert.AreEqual("t3", hud.State.Chat.Lines[0].Text);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        /// <summary>Cửa sổ Trò chuyện chỉ vẽ thêm tin mới và xoá dòng bị bỏ; thứ tự đổi (dòng chen giữa) thì dựng lại cả danh sách.</summary>
        [Test]
        public void Chat_window_appends_new_lines_and_drops_removed_ones()
        {
            ChatState.ChatLine Line(int channel, string text) => new ChatState.ChatLine { Channel = channel, Text = text };
            ChatState.ChatLine a = Line(ChatState.ChatNear, "a"), b = Line(ChatState.ChatWorld, "b"), c = Line(ChatState.ChatNear, "c"),
                d = Line(ChatState.ChatClan, "d");

            Assert.AreEqual(2, WorldChatWindow.KeptPrefix(new[] { a, b }, new[] { a, b, c }, out List<int> gone), "giữ a, b; vẽ thêm c");
            CollectionAssert.IsEmpty(gone);

            Assert.AreEqual(2, WorldChatWindow.KeptPrefix(new[] { a, b, c }, new[] { b, c, d }, out gone), "a bị bỏ (quá giới hạn): xoá a, vẽ thêm d");
            CollectionAssert.AreEqual(new[] { 0 }, gone);

            Assert.AreEqual(2, WorldChatWindow.KeptPrefix(new[] { a, b, c }, new[] { a, c }, out gone), "chặn chat người nói b");
            CollectionAssert.AreEqual(new[] { 1 }, gone);

            Assert.AreEqual(-1, WorldChatWindow.KeptPrefix(new[] { a, c }, new[] { a, b, c }, out _), "dòng chen giữa (bỏ ẩn chat thế giới): dựng lại");

            var chat = new ChatState { HideWorld = true };
            chat.Lines.AddRange(new[] { a, b, c, d });
            CollectionAssert.AreEqual(new[] { a, c, d }, WorldChatWindow.Visible(chat, ChatState.ChatAll), "tab Chung ẩn Thế giới khi đã ẩn");
            CollectionAssert.AreEqual(new[] { b }, WorldChatWindow.Visible(chat, ChatState.ChatWorld), "tab Thế giới vẫn hiện tin thế giới");
            CollectionAssert.AreEqual(new[] { a, c }, WorldChatWindow.Visible(chat, ChatState.ChatNear));
        }
    }
}
