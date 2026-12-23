using System.Collections.Generic;
using System.Linq;
using Games.Core.Clan;
using Games.Core.Net;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    /// <summary>Bảng Hậu cần (docs/app/events/21-doanh-trai.md#bảng-hậu-cần): mất kết nối thì báo, vẽ lại sau Mua giữ chỗ cuộn, "Đang
    /// tải..." của thẻ Binh pháp theo khung của thẻ đó.</summary>
    public class LogisticsWindowTests
    {
        sealed class Rig
        {
            public GameObject Host;
            public WorldScreen World;
            public PacketRouter Router;
            public List<int> Sent = new List<int>();
            public LogisticsWindow Window => World.Hud.Windows.LogisticsWindow;
        }

        static Rig Make(bool connected)
        {
            var rig = new Rig { Host = new GameObject("Host", typeof(RectTransform)), Router = new PacketRouter() };
            rig.World = new WorldScreen();
            rig.World.Create(null, rig.Host.transform);
            rig.World.AttachClan(new RemoteClan(rig.Router, (op, payload) =>
            {
                rig.Sent.Add(op);
                return connected;
            }));
            return rig;
        }

        static void Done(Rig rig)
        {
            rig.World.AttachClan(null);
            Object.DestroyImmediate(rig.Host);
        }

        static Frame Supplies(ClanKind kind, int rows)
        {
            var s = new ClanSupplies { Merit = 1000 };
            for (int i = 0; i < rows; i++) s.Rows.Add(new ClanSupply { Row = (uint)i + 1, Item = 10_003, Price = 10, Week = 5, Open = true });
            return new Frame(Opcodes.S2C.Clan, ClanMessages.Write(new ClanReply { Kind = kind, Supplies = s }));
        }

        [Test]
        public void Lost_connection_toasts_not_connected()
        {
            Rig rig = Make(false);
            try
            {
                rig.World.Hud.OpenLogistics(LogisticsTab.Supplies);
                Assert.AreEqual(1, rig.Sent.Count, "Mine không gửi được thì không gửi lệnh của thẻ");
                Assert.IsTrue(rig.Host.GetComponentsInChildren<UiToast>(true).Any(t => t.Text == WorldHud.NotConnected));
            }
            finally { Done(rig); }
        }

        [Test]
        public void Redrawing_after_a_buy_keeps_the_scroll_position()
        {
            Rig rig = Make(true);
            try
            {
                rig.World.Hud.OpenLogistics(LogisticsTab.Supplies);
                rig.Router.Dispatch(Supplies(ClanKind.Supplies, 12));
                ScrollRect before = rig.Window.Rows;
                Assert.IsNotNull(before);
                before.verticalNormalizedPosition = 0.25f;
                rig.Router.Dispatch(Supplies(ClanKind.Buy, 12));
                ScrollRect after = rig.Window.Rows;
                Assert.AreNotSame(before, after, "trang vẽ lại");
                Assert.AreEqual(0.25f, after.verticalNormalizedPosition, 0.01f);
            }
            finally { Done(rig); }
        }

        [Test]
        public void Tactics_loading_text_sits_in_the_tactics_list()
        {
            Assert.AreNotEqual(HudLogisticsSpec.Supplies.Empty, HudLogisticsSpec.Tactics.Empty);
            Rig rig = Make(true);
            var probe = new GameObject("Probe", typeof(RectTransform));
            try
            {
                rig.World.Hud.OpenLogistics(LogisticsTab.Tactics);
                Text loading = rig.Window.Rows.GetComponentsInChildren<Text>(true).Single(t => t.name == "Loading");
                Text expected = UiKit.Txt(probe.transform, "Loading", "", TextStyle.Body(HudFontSpec.Size16, Color.gray, TextAnchor.MiddleCenter),
                    HudLogisticsSpec.Tactics.Empty);
                Assert.AreEqual(expected.rectTransform.anchoredPosition, loading.rectTransform.anchoredPosition);
                Assert.AreEqual(expected.rectTransform.sizeDelta, loading.rectTransform.sizeDelta);
            }
            finally
            {
                Object.DestroyImmediate(probe);
                Done(rig);
            }
        }
    }
}
