using System.Collections.Generic;
using Games.Core.Clan;
using Games.Core.Net;
using Games.Dev;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>
    /// Sứ quân đợt 2b (giao thức 10): lệnh 2 / Detail và ClanChat qua <see cref="RemoteClan"/>, hộp chi tiết <c>sqbg</c> trên một HUD thật với
    /// server giả <see cref="MockClanServer"/>, lịch sử kênh sứ quân vào cửa sổ chat (game-server/docs/rules/clan.md).
    /// </summary>
    public class ClanDetailChatTests
    {
        static string Hex(byte[] b) => System.BitConverter.ToString(b);

        [Test]
        public void Detail_request_and_reply_bytes()
        {
            Assert.AreEqual("02-00-00-03-E9", Hex(ClanMessages.Write(ClanRequest.Detail(1001))));
            Assert.AreEqual(1001u, ClanMessages.ReadRequest(ClanMessages.Write(ClanRequest.Detail(1001))).ClanId);
            var d = new ClanDetail
            {
                Id = 1001, Name = "SuQuanA", Flag = 3, Level = 5, Prestige = 20062, Members = 34, Capacity = 40, Admission = ClanAdmission.Auto, MinLevel = 100,
                Leader = "NguoiChoiA", Notice = "Cáo thị", Applied = true, Rank = 3,
            };
            byte[] bytes = ClanMessages.Write(new ClanReply { Kind = ClanKind.Detail, Detail = d });
            ClanDetail back = ClanMessages.Read(bytes).Detail;
            Assert.AreEqual(Hex(bytes), Hex(ClanMessages.Write(new ClanReply { Kind = ClanKind.Detail, Detail = back })));
            Assert.AreEqual((1001u, "SuQuanA", 20062ul, 34, 40, ClanAdmission.Auto, 100, "NguoiChoiA", "Cáo thị", true, 3),
                (back.Id, back.Name, back.Prestige, back.Members, back.Capacity, back.Admission, back.MinLevel, back.Leader, back.Notice, back.Applied, back.Rank));
        }

        [Test]
        public void Remote_clan_keeps_detail_and_history()
        {
            var router = new PacketRouter();
            var clan = new RemoteClan(router, (op, data) => true);
            var heard = new List<ClanChatHistory>();
            clan.ChatHistory += heard.Add;
            router.Dispatch(new Frame(Opcodes.S2C.Clan, ClanMessages.Write(new ClanReply { Kind = ClanKind.Detail, Detail = new ClanDetail { Id = 7 } })));
            Assert.AreEqual(7u, clan.Detail.Id);
            var h = new ClanChatHistory { Replace = true };
            h.Lines.Add(new ClanChatLine { AtMs = 5, SenderId = 9, Name = "NguoiChoiB", Role = ClanRole.Elite, Text = "chào" });
            router.Dispatch(new Frame(Opcodes.S2C.ClanChat, ClanInfoMessages.WriteChat(h)));
            Assert.AreEqual(1, heard.Count);
            Assert.AreEqual(("NguoiChoiB", "chào"), (clan.History.Lines[0].Name, clan.History.Lines[0].Text));
            clan.Reset();
            Assert.IsNull(clan.Detail);
            Assert.IsNull(clan.History);
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform f)
                    return f;
            return null;
        }

        static string TextOf(Transform root, string name) => Find(root, name).GetComponent<Text>().text;

        static void Click(Transform root, string name) => Find(root, name).GetComponent<Button>().onClick.Invoke();

        [Test]
        public void Tapping_a_row_opens_the_detail_box_with_the_original_texts_and_buttons()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            // Cửa sổ vẽ lại bằng Object.Destroy (lúc chơi); EditMode báo lỗi "Destroy may not be called from edit mode".
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                MockClanServer server = MockClanServer.NotJoined();
                hud.ClanService = server.Client;
                Assert.IsTrue(hud.Open("clan"));
                ClanDialogs dialogs = hud.Windows.ClanWindow.Dialogs;

                // Dòng 1 (Tự duyệt, chưa xin): Xin vào + Đóng; ", hạng 1"; chưa có cáo thị.
                Click(Find(root.transform, "Rows"), "Row 0");
                Assert.AreEqual(1001u, dialogs.DetailId);
                Transform box = dialogs.Current.transform;
                Assert.AreEqual("SuQuanA", TextOf(box, "Name"));
                Assert.AreEqual("Cấp 5, hạng 1", TextOf(box, "Level"));
                Assert.AreEqual("Chủ soái: NguoiChoiA", TextOf(box, "Leader"));
                Assert.AreEqual("Quân số: 11 / 40", TextOf(box, "Members"));
                Assert.AreEqual("Cách nhận người: Tự duyệt, từ cấp 10", TextOf(box, "Admission"));
                Assert.AreEqual("Cáo thị: (chưa có)", TextOf(box, "Notice"));
                Assert.IsNotNull(Find(box, "Xin vào"));
                Assert.IsNotNull(Find(box, "Đóng"));

                // Xin vào: hộp giữ, Mine mới đổi nút thành Huỷ đơn.
                Click(box, "Xin vào");
                box = dialogs.Current.transform;
                Assert.AreEqual(1001u, dialogs.DetailId);
                Assert.IsNotNull(Find(box, "Huỷ đơn"));
                Assert.IsNull(Find(box, "Xin vào"));

                // Dòng 5 (Đóng cửa, chưa xin): chỉ nút Đóng.
                Click(Find(root.transform, "Rows"), "Row 4");
                box = dialogs.Current.transform;
                Assert.AreEqual(1005u, dialogs.DetailId);
                Assert.IsNull(Find(box, "Xin vào"));
                Assert.IsNull(Find(box, "Huỷ đơn"));
                Click(box, "Đóng");
                Assert.AreEqual(0u, dialogs.DetailId);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        static void Reply(PacketRouter router, ClanReply reply) => router.Dispatch(new Frame(Opcodes.S2C.Clan, ClanMessages.Write(reply)));

        static void SendMine(PacketRouter router, params uint[] applied)
        {
            var m = new ClanMine { Joined = false };
            m.Applied.AddRange(applied);
            Reply(router, new ClanReply { Kind = ClanKind.Mine, Mine = m });
        }

        /// <summary>
        /// Danh sách khi chưa vào: nút theo đơn trong Mine (Huỷ đơn chỉ được trả Mine, cờ Applied của dòng danh sách cũ còn true), chữ đang
        /// gõ trong ô tìm giữ qua lần vẽ lại, Mine y hệt (ClanTags của mã lạ xin Mine) thì không dựng lại danh sách.
        /// </summary>
        [Test]
        public void Clan_list_follows_mine_and_keeps_the_typed_search()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                var router = new PacketRouter();
                hud.ClanService = new RemoteClan(router, (op, data) => true);
                Assert.IsTrue(hud.Open("clan"));
                SendMine(router, 1001);
                var page = new ClanListPage();
                page.Rows.Add(new ClanListRow
                {
                    Id = 1001, Name = "SuQuanA", Level = 5, Members = 11, Capacity = 40, Admission = ClanAdmission.Auto, Leader = "NguoiChoiA", Applied = true,
                });
                Reply(router, new ClanReply { Kind = ClanKind.List, List = page });
                Assert.IsNotNull(Find(Find(root.transform, "Rows"), "Huỷ đơn"));

                Find(root.transform, "Search").GetComponent<InputField>().text = "Su";
                SendMine(router);
                Assert.IsNull(Find(Find(root.transform, "Rows"), "Huỷ đơn"), "đã huỷ đơn: Mine không còn 1001");
                Assert.IsNotNull(Find(Find(root.transform, "Rows"), "Xin vào"));
                InputField search = Find(root.transform, "Search").GetComponent<InputField>();
                Assert.AreEqual("Su", search.text, "vẽ lại vẫn giữ chữ đang gõ");

                SendMine(router);
                Assert.AreSame(search, Find(root.transform, "Search").GetComponent<InputField>(), "Mine như cũ: không dựng lại ô tìm");
                Assert.AreEqual("Su", search.text);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void History_replaces_the_clan_channel_of_the_chat_window()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                hud.Hear(ChatState.ChatWorld, "NguoiChoiC", "kênh thế giới");
                hud.Hear(ChatState.ChatClan, "", "dòng cũ của sứ quân");
                var h = new ClanChatHistory { Replace = true };
                h.Lines.Add(new ClanChatLine { AtMs = 1, SenderId = 9, Name = "NguoiChoiB", Text = "chào cả nhà" });
                h.Lines.Add(new ClanChatLine { AtMs = 2, Text = "NguoiChoiD đã gia nhập sứ quân" });
                hud.HearClanHistory(h);
                List<ChatState.ChatLine> lines = hud.State.Chat.Lines;
                Assert.AreEqual(3, lines.Count);
                Assert.AreEqual((ChatState.ChatWorld, "kênh thế giới"), (lines[0].Channel, lines[0].Text));
                Assert.AreEqual((ChatState.ChatClan, "NguoiChoiB", "chào cả nhà", 9L), (lines[1].Channel, lines[1].Name, lines[1].Text, lines[1].SenderId));
                Assert.AreEqual((ChatState.ChatClan, 0L), (lines[2].Channel, lines[2].SenderId));

                hud.HearClanHistory(new ClanChatHistory { Replace = true });
                Assert.AreEqual(1, hud.State.Chat.Lines.Count, "rời sứ quân: kênh sứ quân trống");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
