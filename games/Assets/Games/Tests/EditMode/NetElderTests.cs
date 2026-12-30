using System;
using System.Linq;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.RegularExpressions;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Daily;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Welfare;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Già Làng Trần Bá trên game server thật (bước 6; game-server/docs/rules/activity.md, npc-menu.md): Đổi Kim, Nhiệm vụ hàng
    /// ngày và Điểm năng động là menu con server gửi bằng NpcSay qua TalkNpc / NpcChoose như mọi menu NPC; Mã quà tặng là
    /// GiftCodeOpen rồi NpcClose, nhiệm vụ vừa nhận đến bằng DailyQuest. Cần cổng quản trị
    /// (<c>GAME_ADMIN_URI</c>, <c>GAME_ADMIN_USER</c>, <c>GAME_ADMIN_PASSWORD</c>) để đặt nhân vật mới cấp 31 cạnh Già Làng
    /// (M1, 336, 576) với 100 Kim; thiếu thì bỏ qua.
    /// </summary>
    public class NetElderTests
    {
        const string Pass = "matkhau-12345";

        [Test]
        public void Exchange_kim_and_read_activity_points_on_a_live_server()
        {
            ServerUri uri = NetKit.LiveUri();
            HttpClient http = NetSmithTests.Admin();
            string user = NetKit.NewUser();
            using (var net = new NetClient(uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult reg = NetKit.Run(net, () => auth.Register(new RegisterForm
                {
                    Username = user, Password = Pass, Confirm = Pass, FullName = "Nguyễn Văn An", BirthDate = new DateTime(2000, 1, 31), Email = user + "@gmail.com",
                }));
                Assert.IsTrue(reg.Ok, reg.Error);
                var c = new CharacterRecord
                {
                    name = "Lao" + user.Substring(1, 6).ToUpperInvariant(), serverId = "s1",
                    appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
                };
                Assert.IsNull(NetKit.Run(net, () => auth.CreateCharacter(reg.Session, c)));
            }
            Match m = Regex.Match(NetSmithTests.Send(http, HttpMethod.Get, "players?q=" + user), "\"id\"\\s*:\\s*(\\d+)");
            Assert.IsTrue(m.Success, "không thấy nhân vật vừa tạo");
            NetSmithTests.Send(http, new HttpMethod("PATCH"), $"players/{m.Groups[1].Value}",
                "{\"map\":1,\"x\":336,\"y\":576,\"level\":31,\"kim\":100,\"xu\":0,\"kick\":true}");

            using (var net = new NetClient(uri))
            {
                var ch = new RemoteCharacter(net);
                var world = new RemoteWorld(net);
                var daily = new RemoteDaily(net);
                var welfare = new RemoteWelfare(net);
                int giftOpened = 0, closed = 0;
                welfare.GiftCodeOpened += () => giftOpened++;
                world.NpcClosed += () => closed++;
                var notices = new List<string>();
                var says = new List<(string text, NpcRow[] rows)>();
                world.Noticed += notices.Add;
                world.NpcSaid += (npc, name, text, rows) =>
                {
                    Assert.AreEqual((102u, "Già Làng Trần Bá"), (npc, name));
                    says.Add((text, rows));
                };
                var auth = new RemoteAuthService(net, "s1");
                AuthResult login = NetKit.Run(net, () => auth.Login(user, Pass));
                Assert.IsTrue(login.Ok, login.Error);
                Assert.AreEqual(1, NetKit.Run(net, () => auth.Characters(login.Session)).Count);
                NetKit.Until(net, () => ch.Info != null, "CharacterInfo sau EnterGame");
                notices.Clear();

                // Menu gốc (việc mỗi ngày đứng trước, chủ game 29/12: mã dòng 0 Nhiệm vụ hàng ngày, 1 Điểm năng động, 2 Đổi Kim,
                // 3 Mã quà tặng), rồi Đổi Kim: menu con trong cùng hộp thoại.
                Assert.IsTrue(world.TalkNpc(102));
                NetKit.Until(net, () => says.Count == 1 || notices.Count > 0, "NpcSay menu gốc");
                Assert.AreEqual(1, says.Count, notices.Count > 0 ? notices[0] : "");
                CollectionAssert.AreEqual(new[] { "Nhiệm vụ hàng ngày", "Điểm năng động", "Đổi Kim", "Mã quà tặng" }, Labels(says[0].rows));
                Assert.IsTrue(world.ChooseNpc(102, 2));
                NetKit.Until(net, () => says.Count == 2 || notices.Count > 0, "NpcSay Đổi Kim");
                Assert.AreEqual(2, says.Count, notices.Count > 0 ? notices[0] : "");
                Assert.AreEqual("Con muốn đổi gì.", says[1].text);
                CollectionAssert.AreEqual(new[] { "10 Kim nhận 100.000 Xu" }, Labels(says[1].rows), "Đổi Kim chỉ có một dòng: nhận Xu");

                // Chọn là đổi ngay: Notice rồi CharacterInfo mới.
                Assert.IsTrue(world.ChooseNpc(102, says[1].rows[0].Id));
                NetKit.Until(net, () => notices.Count > 0 && ch.Info.Kim == 90, "Notice và CharacterInfo sau khi đổi");
                Assert.AreEqual("Bạn vừa nhận được 100.000 Xu", notices[0]);
                Assert.AreEqual((90ul, 100_000ul), (ch.Info.Kim, ch.Info.Xu));

                // Điểm năng động: lời theo tuần; nút đổi vật phẩm từ mã dòng 0, rồi Cách tính điểm, Đóng (không còn Đổi Xu).
                Assert.IsTrue(world.TalkNpc(102));
                NetKit.Until(net, () => says.Count == 3, "NpcSay menu gốc lần hai");
                Assert.IsTrue(world.ChooseNpc(102, 1));
                NetKit.Until(net, () => says.Count == 4 || notices.Count > 1, "NpcSay Điểm năng động");
                Assert.AreEqual(4, says.Count, notices.Count > 1 ? notices[1] : "");
                // world.toml có [[activity.items]] (Đá cấp 5): thêm dòng điểm còn để đổi và một nút đổi vật phẩm mỗi món.
                StringAssert.IsMatch(@"^Điểm năng động tuần này: \d+/100\nHết tuần lúc 00:00 thứ Hai\.\nĐiểm còn để đổi vật phẩm: \d+$", says[3].text);
                string[] rows = Labels(says[3].rows);
                CollectionAssert.DoesNotContain(rows, "Đổi Xu");
                Assert.AreEqual(0, says[3].rows[0].Id, "vật phẩm từ mã dòng 0");
                StringAssert.StartsWith("Đổi 100 Đá cấp 5 (", rows[0]);
                CollectionAssert.AreEqual(new[] { "Cách tính điểm", "Đóng" }, rows.Skip(rows.Length - 2).ToArray());
                // Nhân vật mới chưa có điểm: đổi vật phẩm bị từ chối.
                Assert.IsTrue(world.ChooseNpc(102, 0));
                NetKit.Until(net, () => notices.Count > 1, "Notice đổi vật phẩm");
                StringAssert.StartsWith("Không đủ điểm để đổi (cần ", notices[1]);

                // Mã quà tặng: GiftCodeOpen (như s2c/1224) rồi NpcClose.
                Assert.IsTrue(world.TalkNpc(102));
                NetKit.Until(net, () => says.Count == 5, "NpcSay menu gốc lần ba");
                Assert.IsTrue(world.ChooseNpc(102, 3));
                NetKit.Until(net, () => giftOpened == 1 && closed == 1, "GiftCodeOpen và NpcClose");

                // Nhiệm vụ hàng ngày: menu con trong cùng hộp thoại, Nhận thì Notice và DailyQuest.
                Assert.IsTrue(world.TalkNpc(102));
                NetKit.Until(net, () => says.Count == 6, "NpcSay menu gốc lần bốn");
                Assert.IsTrue(world.ChooseNpc(102, 0));
                NetKit.Until(net, () => says.Count == 7 || notices.Count > 2, "NpcSay Nhiệm vụ hàng ngày");
                Assert.AreEqual(7, says.Count, notices.Count > 2 ? notices[2] : "");
                Assert.AreEqual("Hôm nay con đã nhận 0/3 nhiệm vụ hàng ngày.", says[6].text);
                CollectionAssert.AreEqual(new[] { "Nhận nhiệm vụ" }, Labels(says[6].rows));
                Assert.IsTrue(world.ChooseNpc(102, 0));
                NetKit.Until(net, () => notices.Count > 2 && daily.Quest != null, "Notice và DailyQuest sau khi nhận");
                Assert.AreEqual("Nhận nhiệm vụ hàng ngày thành công.", notices[2]);
                StringAssert.Contains("%d", daily.Quest.Text);
                Assert.IsTrue(net.Connected);
            }
        }

        static string[] Labels(NpcRow[] rows) => Array.ConvertAll(rows, r => r.Label);
    }
}
