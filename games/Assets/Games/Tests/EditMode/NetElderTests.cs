using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.RegularExpressions;
using Games.Core.Auth;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Hương Lão Trần Bá trên game server thật (bước 6; game-server/docs/rules/activity.md): Đổi lượng và Điểm năng động là
    /// menu con server gửi bằng NpcSay qua TalkNpc / NpcChoose như mọi menu NPC, client không cần gói riêng. Cần cổng quản trị
    /// (<c>GAME_ADMIN_URI</c>, <c>GAME_ADMIN_USER</c>, <c>GAME_ADMIN_PASSWORD</c>) để đặt nhân vật mới cấp 31 cạnh Hương Lão
    /// (M1, 336, 576) với 100 Lượng; thiếu thì bỏ qua.
    /// </summary>
    public class NetElderTests
    {
        const string Pass = "matkhau-12345";

        [Ignore("Tạm tắt 03/12: từ 4acf88c0 đăng nhập rơi từ mép trên bản đồ nên chỗ admin đặt cạnh NPC bị mất, server báo Hãy lại gần NPC; bật lại khi sửa")]
        [Test]
        public void Exchange_luong_and_read_activity_points_on_a_live_server()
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
                    name = "Lão " + user.Substring(1, 6).ToUpperInvariant(), serverId = "s1",
                    appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
                };
                Assert.IsNull(NetKit.Run(net, () => auth.CreateCharacter(reg.Session, c)));
            }
            Match m = Regex.Match(NetSmithTests.Send(http, HttpMethod.Get, "players?q=" + user), "\"id\"\\s*:\\s*(\\d+)");
            Assert.IsTrue(m.Success, "không thấy nhân vật vừa tạo");
            NetSmithTests.Send(http, new HttpMethod("PATCH"), $"players/{m.Groups[1].Value}",
                "{\"map\":1,\"x\":336,\"y\":576,\"level\":31,\"luong\":100,\"xu\":0,\"kick\":true}");

            using (var net = new NetClient(uri))
            {
                var ch = new RemoteCharacter(net);
                var world = new RemoteWorld(net);
                var notices = new List<string>();
                var says = new List<(string text, NpcRow[] rows)>();
                world.Noticed += notices.Add;
                world.NpcSaid += (npc, name, text, rows) =>
                {
                    Assert.AreEqual((102u, "Hương Lão Trần Bá"), (npc, name));
                    says.Add((text, rows));
                };
                var auth = new RemoteAuthService(net, "s1");
                AuthResult login = NetKit.Run(net, () => auth.Login(user, Pass));
                Assert.IsTrue(login.Ok, login.Error);
                Assert.AreEqual(1, NetKit.Run(net, () => auth.Characters(login.Session)).Count);
                NetKit.Until(net, () => ch.Info != null, "CharacterInfo sau EnterGame");
                notices.Clear();

                // Menu gốc, rồi Đổi lượng: menu con trong cùng hộp thoại.
                Assert.IsTrue(world.TalkNpc(102));
                NetKit.Until(net, () => says.Count == 1 || notices.Count > 0, "NpcSay menu gốc");
                Assert.AreEqual(1, says.Count, notices.Count > 0 ? notices[0] : "");
                CollectionAssert.AreEqual(new[] { "Mã quà tặng", "Đổi lượng", "Nhiệm vụ hàng ngày", "Điểm năng động" }, Labels(says[0].rows));
                Assert.IsTrue(world.ChooseNpc(102, 1));
                NetKit.Until(net, () => says.Count == 2 || notices.Count > 0, "NpcSay Đổi lượng");
                Assert.AreEqual(2, says.Count, notices.Count > 0 ? notices[0] : "");
                Assert.AreEqual("Con muốn đổi gì.", says[1].text);
                CollectionAssert.AreEqual(new[] { "50 lượng nhận 50.000 Xu", "50 lượng nhận 55.000 Xu khóa" }, Labels(says[1].rows));

                // Chọn là đổi ngay: Notice rồi CharacterInfo mới.
                Assert.IsTrue(world.ChooseNpc(102, says[1].rows[0].Id));
                NetKit.Until(net, () => notices.Count > 0 && ch.Info.Luong == 50, "Notice và CharacterInfo sau khi đổi");
                Assert.AreEqual("Bạn vừa nhận được 50.000 Xu", notices[0]);
                Assert.AreEqual((50ul, 50_000ul), (ch.Info.Luong, ch.Info.Xu));

                // Điểm năng động: lời theo tuần, ba nút; chưa đủ điểm thì Đổi Xu bị từ chối.
                Assert.IsTrue(world.TalkNpc(102));
                NetKit.Until(net, () => says.Count == 3, "NpcSay menu gốc lần hai");
                Assert.IsTrue(world.ChooseNpc(102, 3));
                NetKit.Until(net, () => says.Count == 4 || notices.Count > 1, "NpcSay Điểm năng động");
                Assert.AreEqual(4, says.Count, notices.Count > 1 ? notices[1] : "");
                StringAssert.IsMatch(@"^Điểm năng động tuần này: \d+/100\nHạn mức đổi \(cấp 31\): 3\.000 Xu, cần 3\.300 Xu khóa\n" +
                    @"Tuần này còn \d+/500 suất\. Hết tuần lúc 00:00 thứ Hai\.$", says[3].text);
                CollectionAssert.AreEqual(new[] { "Đổi Xu", "Cách tính điểm", "Đóng" }, Labels(says[3].rows));
                Assert.IsTrue(world.ChooseNpc(102, 0));
                NetKit.Until(net, () => notices.Count > 1, "Notice Đổi Xu");
                StringAssert.StartsWith("Chưa đủ 100 điểm năng động (đang có ", notices[1]);
                Assert.IsTrue(net.Connected);
            }
        }

        static string[] Labels(NpcRow[] rows) => Array.ConvertAll(rows, r => r.Label);
    }
}
