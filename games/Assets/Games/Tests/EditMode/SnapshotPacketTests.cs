using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Mail;
using Games.Core.Net;
using Games.Core.Players;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Gói ảnh chụp cả danh sách (Players, MailList) đọc hết rồi mới thay trạng thái: gói cụt hay thừa byte thì danh sách cũ,
    /// <see cref="RemotePlayers.Version"/> và event giữ nguyên, lỗi đi ra <see cref="PacketRouter.Failed"/>.
    /// </summary>
    public class SnapshotPacketTests
    {
        static PlayerInfo Player(ulong id, string name) => new PlayerInfo { Id = id, Name = name, Level = 20, X = 300, Y = 600, Hp = 90, HpMax = 100 };

        static byte[] Cut(byte[] payload, int drop)
        {
            var cut = new byte[payload.Length - drop];
            Array.Copy(payload, cut, cut.Length);
            return cut;
        }

        static byte[] Padded(byte[] payload)
        {
            var more = new byte[payload.Length + 1];
            Array.Copy(payload, more, payload.Length);
            return more;
        }

        [Test]
        public void Broken_players_snapshot_keeps_the_roster_and_version()
        {
            var router = new PacketRouter();
            int failed = 0;
            router.Failed += (f, e) => failed++;
            var players = new RemotePlayers(router, (op, payload) => true);
            router.Dispatch(new Frame(Opcodes.S2C.Players, PlayerMessages.Players(new[] { Player(1001, "A"), Player(1002, "B") })));
            Assert.AreEqual(2, players.Players.Count);
            int version = players.Version;

            // Gói mới có ba người nhưng cụt giữa người thứ ba: hai người đầu đọc được, không ai được đưa vào danh sách.
            byte[] next = PlayerMessages.Players(new[] { Player(2001, "C"), Player(2002, "D"), Player(2003, "E") });
            router.Dispatch(new Frame(Opcodes.S2C.Players, Cut(next, 5)));
            Assert.AreEqual(1, failed);
            CollectionAssert.AreEquivalent(new ulong[] { 1001, 1002 }, players.Players.Keys.ToArray());
            Assert.AreEqual(version, players.Version, "màn bản đồ không dựng lại theo một danh sách dở");

            // Thừa byte ở cuối cũng là gói sai.
            router.Dispatch(new Frame(Opcodes.S2C.Players, Padded(next)));
            Assert.AreEqual(2, failed);
            CollectionAssert.AreEquivalent(new ulong[] { 1001, 1002 }, players.Players.Keys.ToArray());
            Assert.AreEqual(version, players.Version);

            // Gói đúng thì thay cả danh sách.
            router.Dispatch(new Frame(Opcodes.S2C.Players, next));
            CollectionAssert.AreEquivalent(new ulong[] { 2001, 2002, 2003 }, players.Players.Keys.ToArray());
            Assert.AreEqual(version + 1, players.Version);
        }

        [Test]
        public void Broken_mail_list_keeps_the_old_list()
        {
            var router = new PacketRouter();
            int failed = 0, changed = 0;
            router.Failed += (f, e) => failed++;
            var mail = new RemoteMail(router, (op, payload) => true);
            mail.Changed += () => changed++;
            router.Dispatch(new Frame(Opcodes.S2C.MailList, MailMessages.MailList(new List<MailHeader>
            {
                new MailHeader { Id = 7, Title = "Quà", Sender = "Hệ thống", HasGift = true },
            })));
            Assert.AreEqual(1, mail.Mails.Count);
            Assert.AreEqual(1, changed);

            byte[] next = MailMessages.MailList(new List<MailHeader>
            {
                new MailHeader { Id = 8, Title = "Thư 8", Sender = "Hệ thống" },
                new MailHeader { Id = 9, Title = "Thư 9", Sender = "Hệ thống" },
            });
            router.Dispatch(new Frame(Opcodes.S2C.MailList, Cut(next, 3)));
            Assert.AreEqual(1, failed);
            CollectionAssert.AreEqual(new ulong[] { 7 }, mail.Mails.Select(m => m.Id).ToArray());
            Assert.AreEqual(1, changed, "cửa sổ Hòm thư không vẽ lại theo danh sách dở");

            router.Dispatch(new Frame(Opcodes.S2C.MailList, next));
            CollectionAssert.AreEqual(new ulong[] { 8, 9 }, mail.Mails.Select(m => m.Id).ToArray());
            Assert.AreEqual(2, changed);
        }
    }
}
