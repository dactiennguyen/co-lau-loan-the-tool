using Games.UI;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class UiKitTests
    {
        static void Near(float[] want, float[] got)
        {
            Assert.AreEqual(want.Length, got.Length);
            for (int i = 0; i < want.Length; i++) Assert.AreEqual(want[i], got[i], 1e-3, "toast " + i);
        }

        [Test]
        public void Toast_stack_matches_sqv_a5()
        {
            Near(new[] { 268f }, UiKit.ToastBottoms(500, new[] { 44f }));
            Near(new[] { 257f }, UiKit.ToastBottoms(500, new[] { 66f }));
            Near(new[] { 310f, 260f }, UiKit.ToastBottoms(500, new[] { 44f, 44f }));
            Near(new[] { 310f, 260f, 210f }, UiKit.ToastBottoms(500, new[] { 44f, 44f, 44f }));
            Near(new[] { 8f }, UiKit.ToastBottoms(500, new[] { 400f }));
            Near(new[] { 18f }, UiKit.ToastBottoms(500, new[] { 44f }, ToastSpec.LowFromBottom));
            Near(new[] { 8f }, UiKit.ToastBottoms(500, new[] { 100f }, ToastSpec.LowFromBottom)); // toast hạ thấp cao: đẩy lên, không lọt mép dưới
            Near(new[] { 320f, 164f, 8f }, UiKit.ToastBottoms(500, new[] { 150f, 150f, 150f }));
            Near(new[] { 341.2f, 291.2f }, UiKit.ToastBottoms(540, new[] { 44f, 44f }));
            Near(new[] { 320f, 164f, 8f }, UiKit.ToastBottoms(540, new[] { 150f, 150f, 150f }));
            Assert.AreEqual(291.2f, UiKit.ToastBottoms(540, new[] { 44f })[0], 1e-3);
            float[] three = UiKit.ToastBottoms(540, new[] { 44f, 44f, 44f });
            Assert.AreEqual(350f, three[0], 1e-3);
            Assert.AreEqual(300f, three[1], 1e-3);
            Assert.AreEqual(250f, three[2], 1e-3);
            Assert.AreEqual(194f, UiKit.ToastBottoms(540, new[] { 200f })[0], 1e-3);
        }

        /// <summary>Hộp hỏi, hộp thông báo chồng nhau: chỉ hộp trên cùng nhận Enter, không trả lời hai hộp cùng một lần bấm.</summary>
        [Test]
        public void Only_the_top_modal_takes_the_keys()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var host = new GameObject("Host", typeof(RectTransform));
            ((RectTransform)host.transform).sizeDelta = new Vector2(HudStageSpec.Width, HudStageSpec.Height) * HudStageSpec.Scale;
            try
            {
                GameObject notice = UiKit.Notice(host.transform, "a");
                Assert.IsTrue(UiKit.TopModal(notice));
                GameObject ask = UiKit.Ask(host.transform, "b", () => { });
                Assert.IsFalse(UiKit.TopModal(notice), "hộp hỏi mở sau đè lên");
                Assert.IsTrue(UiKit.TopModal(ask));
                UnityEngine.Object.DestroyImmediate(ask);
                Assert.IsTrue(UiKit.TopModal(notice), "hộp trên đóng: Enter về hộp dưới");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}
