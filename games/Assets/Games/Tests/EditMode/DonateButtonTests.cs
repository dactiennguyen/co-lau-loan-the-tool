using Games.Core.Donate;
using Games.Core.Net;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Nút Nạp Kim trên HUD (docs/app/hud-windows.md#nút-nạp-kim): công tắc từng nền tảng của server, chỗ đứng, bấm.</summary>
    public class DonateButtonTests
    {
        [Test]
        public void Server_switches_are_kept_until_the_session_resets()
        {
            var router = new PacketRouter();
            var donate = new RemoteDonate(router, (_, _) => true);
            int changed = 0;
            donate.Changed += () => changed++;
            Assert.AreEqual(DonatePlatforms.None, donate.Shown, "chưa nhận gói: ẩn");
            router.Dispatch(new Frame(Opcodes.S2C.DonateButton, new byte[] { 5 }));
            Assert.AreEqual(DonatePlatforms.Android | DonatePlatforms.Pc, donate.Shown);
            router.Dispatch(new Frame(Opcodes.S2C.DonateButton, new byte[] { 5 }));
            Assert.AreEqual(2, changed, "quản trị lưu cấu hình mà công tắc giữ nguyên: vẫn báo để cửa sổ hỏi lại ngân hàng, mức tiền");
            donate.Reset();
            Assert.AreEqual(DonatePlatforms.None, donate.Shown);
            Assert.AreEqual(3, changed);
        }

        [Test]
        public void Each_build_follows_its_own_switch()
        {
            Assert.AreEqual(DonatePlatforms.Android, WorldScreen.DonatePlatform(RuntimePlatform.Android));
            Assert.AreEqual(DonatePlatforms.Ios, WorldScreen.DonatePlatform(RuntimePlatform.IPhonePlayer));
            Assert.AreEqual(DonatePlatforms.Pc, WorldScreen.DonatePlatform(RuntimePlatform.WindowsPlayer));
            Assert.AreEqual(DonatePlatforms.Pc, WorldScreen.DonatePlatform(RuntimePlatform.OSXPlayer));
        }

        [Test]
        public void The_button_takes_the_topup_slot_and_opens_on_release()
        {
            Assert.AreEqual(HudClusterSpec.Round.TopupX, HudLogic.DonateX(false));
            Assert.AreEqual(668f, HudLogic.DonateX(true));
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                int hits = 0;
                var cluster = new HudCluster((RectTransform)host.transform, new HudCluster.Actions { Donate = () => hits++ });
                GameObject button = host.transform.Find("Cluster/Donate").gameObject;
                var s = new HudState();
                cluster.Show("M", s);
                float X(string path) => ((RectTransform)host.transform.Find("Cluster/" + path)).anchoredPosition.x;
                float free = X("Mail");
                Assert.IsFalse(button.activeSelf, "mặc định ẩn");
                s.DonateButton = true;
                cluster.Show("M", s);
                Assert.IsTrue(button.activeSelf);
                Assert.AreEqual(free, X("Donate"), 0.01f, "Donate lấy ô Thư đang đứng");
                Assert.AreEqual(free - HudClusterSpec.Round.Step * HudStageSpec.Scale, X("Mail"), 0.01f, "Thư lùi một ô");
                var press = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
                ExecuteEvents.Execute(button, press, ExecuteEvents.pointerDownHandler);
                Assert.AreEqual(0, hits, "chạm chưa mở");
                button.GetComponent<Button>().OnPointerClick(press);
                Assert.AreEqual(1, hits);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
