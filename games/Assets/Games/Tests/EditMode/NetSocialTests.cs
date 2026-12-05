using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using Games.Core.Social;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// <see cref="RemoteSocial"/> (Xem thông tin, Chặn chat, Báo cáo) với gói như server gửi; luật danh sách chặn cục bộ theo
    /// <c>com.g.d.sqh</c> của game gốc (docs/app/player-menu-ui.md#chặn-chat).
    /// </summary>
    public class NetSocialTests
    {
        static (RemoteSocial social, PacketRouter router, List<(int op, byte[] payload)> sent) Make()
        {
            var router = new PacketRouter();
            var sent = new List<(int, byte[])>();
            var social = new RemoteSocial(router, (op, payload) =>
            {
                sent.Add((op, payload));
                return true;
            });
            return (social, router, sent);
        }

        static void Blocks(PacketRouter r, bool ok, string text, params (ulong id, string name)[] list) =>
            r.Dispatch(new Frame(Opcodes.S2C.ChatBlocks, SocialMessages.ChatBlocks(new BlockReply
            {
                Op = BlockOp.Block, Ok = ok, Text = text, List = list.Select(p => new BlockedPlayer { Id = p.id, Name = p.name }).ToList(),
            })));

        [Test]
        public void Block_changes_the_local_list_before_the_server_answers()
        {
            (RemoteSocial social, _, List<(int op, byte[] payload)> sent) = Make();
            var fresh = new List<ulong>();
            social.BlocksChanged += l => fresh.AddRange(l.Select(p => p.Id));
            Assert.IsTrue(social.Block(7, "Tiểu Long"));
            Assert.IsTrue(social.IsBlocked(7));
            CollectionAssert.AreEqual(new[] { 7UL }, fresh);
            Assert.AreEqual((Opcodes.C2S.ChatBlock, (BlockOp.Block, 7UL)), (sent[0].op, SocialMessages.ChatBlock(sent[0].payload)));

            Assert.IsTrue(social.Unblock(7));
            Assert.IsFalse(social.IsBlocked(7));
            Assert.AreEqual((BlockOp.Unblock, 7UL), SocialMessages.ChatBlock(sent[1].payload));
        }

        [Test]
        public void Server_list_replaces_the_local_one_and_names_newcomers()
        {
            (RemoteSocial social, PacketRouter router, _) = Make();
            social.Block(7, "Tiểu Long");
            var fresh = new List<ulong>();
            social.BlocksChanged += l => fresh.AddRange(l.Select(p => p.Id));
            Blocks(router, true, "", (7, "Tiểu Long"), (9, "Ẩn Sĩ"));
            CollectionAssert.AreEqual(new[] { 9UL }, fresh);
            CollectionAssert.AreEqual(new[] { 7UL, 9UL }, social.Blocked.Select(p => p.Id).ToArray());
        }

        [Test]
        public void Refused_block_shows_the_server_text_and_asks_the_list_again()
        {
            (RemoteSocial social, PacketRouter router, List<(int op, byte[] payload)> sent) = Make();
            string refused = null;
            social.BlockRefused += t => refused = t;
            social.Block(7, "Tiểu Long");
            Blocks(router, false, "Không thể chặn chính mình");
            Assert.AreEqual("Không thể chặn chính mình", refused);
            Assert.AreEqual((Opcodes.C2S.ChatBlock, (BlockOp.List, 0UL)), (sent[1].op, SocialMessages.ChatBlock(sent[1].payload)));
            Assert.IsTrue(social.IsBlocked(7), "danh sách cục bộ chờ gói trả lời của lần xin lại");
        }

        [Test]
        public void Report_success_asks_the_server_list_instead_of_blocking_locally()
        {
            (RemoteSocial social, PacketRouter router, List<(int op, byte[] payload)> sent) = Make();
            ReportReply answer = null;
            social.ReportAnswered += a => answer = a;
            var fresh = new List<ulong>();
            social.BlocksChanged += l => fresh.AddRange(l.Select(p => p.Id));
            Assert.IsTrue(social.Report(7, "Tiểu Long", ReportReason.Scam));
            Assert.AreEqual(7UL, social.ReportPending);
            router.Dispatch(new Frame(Opcodes.S2C.ReportResult, SocialMessages.ReportResult(new ReportReply { Ok = true })));
            Assert.IsTrue(answer.Ok);
            Assert.AreEqual(0UL, social.ReportPending);
            Assert.AreEqual((7UL, ReportReason.Scam), SocialMessages.Report(sent[0].payload));
            // Server tự ghi chặn (danh sách chưa đầy): client chỉ xin lại danh sách, không gửi lệnh chặn.
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Report, Opcodes.C2S.ChatBlock }, sent.Select(s => s.op).ToArray());
            Assert.AreEqual((BlockOp.List, 0UL), SocialMessages.ChatBlock(sent[1].payload));
            Assert.IsFalse(social.IsBlocked(7), "chờ danh sách của server");
            Blocks(router, true, "", (7, "Tiểu Long"));
            Assert.IsTrue(social.IsBlocked(7));
            CollectionAssert.AreEqual(new[] { 7UL }, fresh);
        }

        [Test]
        public void Report_with_a_full_block_list_does_not_block()
        {
            (RemoteSocial social, PacketRouter router, _) = Make();
            social.Report(7, "Tiểu Long", ReportReason.Spam);
            router.Dispatch(new Frame(Opcodes.S2C.ReportResult, SocialMessages.ReportResult(new ReportReply { Ok = true })));
            // Danh sách đầy: server ghi báo cáo nhưng không chặn thêm, danh sách về không có người bị báo.
            Blocks(router, true, "", (9, "Ẩn Sĩ"));
            Assert.IsFalse(social.IsBlocked(7));
        }

        [Test]
        public void Refused_or_late_report_does_not_block()
        {
            (RemoteSocial social, PacketRouter router, List<(int op, byte[] payload)> sent) = Make();
            social.Report(7, "Tiểu Long", ReportReason.Spam);
            router.Dispatch(new Frame(Opcodes.S2C.ReportResult, SocialMessages.ReportResult(new ReportReply { Ok = false, Text = "x" })));
            Assert.IsFalse(social.IsBlocked(7));
            social.Report(8, "Ẩn Sĩ", ReportReason.Spam);
            social.ReportTimedOut();
            router.Dispatch(new Frame(Opcodes.S2C.ReportResult, SocialMessages.ReportResult(new ReportReply { Ok = true })));
            Assert.IsFalse(social.IsBlocked(8));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Report, Opcodes.C2S.Report }, sent.Select(s => s.op).ToArray());
        }

        [Test]
        public void Info_is_passed_on_and_reset_forgets_the_list()
        {
            (RemoteSocial social, PacketRouter router, List<(int op, byte[] payload)> sent) = Make();
            PlayerSheet got = null;
            social.InfoReceived += s => got = s;
            Assert.IsTrue(social.RequestInfo(7));
            Assert.AreEqual((Opcodes.C2S.PlayerInfo, (7UL, InfoFrom.Map)), (sent[0].op, SocialMessages.PlayerInfoRequest(sent[0].payload)));
            Assert.IsTrue(social.RequestInfo(8, InfoFrom.Ranking));
            Assert.AreEqual((8UL, InfoFrom.Ranking), SocialMessages.PlayerInfoRequest(sent[1].payload));
            router.Dispatch(new Frame(Opcodes.S2C.PlayerInfo, SocialMessages.PlayerInfo(new PlayerSheet { Id = 7 })));
            Assert.AreEqual((7UL, false), (got.Id, got.Found));
            social.Block(7, "Tiểu Long");
            social.Reset();
            Assert.IsEmpty(social.Blocked);
        }
    }
}
