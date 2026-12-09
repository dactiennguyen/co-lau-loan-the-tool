using System;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Gói CharacterInfo (S2C 8): đuôi gói của giao thức 14 là thanh vàng và mức đầy.</summary>
    public class CharacterMessagesTests
    {
        static CharacterInfo Info() => new CharacterInfo
        {
            Character = new CharacterBlock { Name = "Kiếm Khách", Element = 1, Level = 12 },
            Exp = 1234, ExpNext = 5000, Hp = 150, MaxHp = 300, Xu = 98_765, Map = 1, X = 300, Y = 200, Potential = 3,
            Allocated = new[] { 4, 3, 2, 1 }, SkillPoints = 2, Attributes = new uint[] { 40, 11, 22, 33 },
            Attack = 70, Defense = 20, Accuracy = 15, Evasion = 9, Crit = 6, XuLock = 4_321, Luong = 55, Aura = 2, HideHat = true,
            Fame = 1234, Title = 726, TitleUntil = 1_800_000_000_000L, GoldBar = 8650, GoldBarCap = 10_000,
        };

        [Test]
        public void Character_info_round_trips_with_the_gold_bar_and_its_cap()
        {
            byte[] bytes = CharacterMessages.Info(Info());
            CharacterInfo c = CharacterMessages.Info(bytes);
            Assert.AreEqual(("Kiếm Khách", 1, 12), (c.Character.Name, c.Character.Element, c.Character.Level));
            Assert.AreEqual((1234ul, 5000ul, 150u, 300u, 98_765ul), (c.Exp, c.ExpNext, c.Hp, c.MaxHp, c.Xu));
            Assert.AreEqual((1, 300, 200, 3u, 2u), (c.Map, c.X, c.Y, c.Potential, c.SkillPoints));
            CollectionAssert.AreEqual(new[] { 4, 3, 2, 1 }, c.Allocated);
            CollectionAssert.AreEqual(new uint[] { 40, 11, 22, 33 }, c.Attributes);
            Assert.AreEqual((70u, 20u, 15u, 9u, 6u), (c.Attack, c.Defense, c.Accuracy, c.Evasion, c.Crit));
            Assert.AreEqual((4_321ul, 55ul, 2, true), (c.XuLock, c.Luong, c.Aura, c.HideHat));
            Assert.AreEqual((1234u, 726, 1_800_000_000_000L), (c.Fame, c.Title, c.TitleUntil));
            Assert.AreEqual((8650ul, 10_000ul), (c.GoldBar, c.GoldBarCap));
            CollectionAssert.AreEqual(bytes, CharacterMessages.Info(c), "mã hoá lại ra đúng byte");
        }

        [Test]
        public void The_gold_bar_and_its_cap_are_the_last_sixteen_bytes()
        {
            CharacterInfo info = Info();
            info.GoldBar = 0x0102030405060708;
            info.GoldBarCap = 0x1112131415161718;
            byte[] bytes = CharacterMessages.Info(info);
            var tail = new byte[16];
            Array.Copy(bytes, bytes.Length - 16, tail, 0, 16);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18 }, tail, "u64 thanh vàng rồi u64 mức đầy, sau u64 hạn danh hiệu");
        }

        [Test]
        public void A_bar_above_its_cap_is_kept_as_sent()
        {
            CharacterInfo info = Info();
            info.GoldBar = 10_050;
            CharacterInfo c = CharacterMessages.Info(CharacterMessages.Info(info));
            Assert.AreEqual((10_050ul, 10_000ul), (c.GoldBar, c.GoldBarCap), "server chưa đổi được thưởng: điểm lớn hơn mức đầy");
        }

        [Test]
        public void A_packet_of_the_previous_protocol_is_rejected()
        {
            byte[] bytes = CharacterMessages.Info(Info());
            var old = new byte[bytes.Length - 16];
            Array.Copy(bytes, old, old.Length);
            Assert.Throws<FormatException>(() => CharacterMessages.Info(old), "thiếu hai u64 của giao thức 14");
            var extra = new byte[bytes.Length + 1];
            Array.Copy(bytes, extra, bytes.Length);
            Assert.Throws<FormatException>(() => CharacterMessages.Info(extra));
        }
    }
}
