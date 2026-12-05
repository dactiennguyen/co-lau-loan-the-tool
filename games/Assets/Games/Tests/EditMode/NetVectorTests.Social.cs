using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Social;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Gói Xem thông tin, Chặn chat, Báo cáo (c2s 230–232, s2c 230–232) so với vector của vectors.rs.</summary>
    public partial class NetVectorTests
    {
        [Test]
        public void Player_info_packets()
        {
            byte[] ask = V("c2s PlayerInfo", Opcodes.C2S.PlayerInfo).Bytes;
            Assert.AreEqual((1001UL, InfoFrom.Map), SocialMessages.PlayerInfoRequest(ask));
            Same(ask, SocialMessages.PlayerInfoRequest(1001, InfoFrom.Map), "PlayerInfo gửi");
            byte[] fromRanking = V("c2s PlayerInfo(ranking)", Opcodes.C2S.PlayerInfo).Bytes;
            Assert.AreEqual((1001UL, InfoFrom.Ranking), SocialMessages.PlayerInfoRequest(fromRanking));
            Same(fromRanking, SocialMessages.PlayerInfoRequest(1001, InfoFrom.Ranking), "PlayerInfo gửi từ Bảng xếp hạng");

            byte[] info = V("s2c PlayerInfo", Opcodes.S2C.PlayerInfo).Bytes;
            PlayerSheet s = SocialMessages.PlayerInfo(info);
            Assert.AreEqual((7UL, true, CharName, 1, 12), (s.Id, s.Found, s.Character.Name, s.Character.Element, s.Character.Level));
            Assert.AreEqual((132u, 132u, 1234UL, 700UL), (s.Hp, s.MaxHp, s.Exp, s.ExpNext));
            CollectionAssert.AreEqual(new uint[] { 24, 13, 12, 22 }, s.Base);
            CollectionAssert.AreEqual(new uint[] { 0, 0, 0, 0 }, s.Gear);
            Assert.AreEqual((27u, 6u, 39u, 26u, 6u), (s.Attack, s.Defense, s.Accuracy, s.Evasion, s.Crit));
            Assert.AreEqual((1, 2, false), (s.Look.WeaponPlus, s.Look.WeaponElement, s.Look.HideHat));
            Assert.AreEqual(1, s.Equipment.Count);
            Assert.AreEqual((0, 3u), (s.Equipment[0].Slot, s.Equipment[0].ItemId));
            Assert.AreEqual(1, s.Durability.Count);
            Assert.AreEqual((DurabilityRow.Worn, 0, 55u, 60u), (s.Durability[0].Place, s.Durability[0].Slot, s.Durability[0].Current, s.Durability[0].Max));
            Assert.AreEqual(1, s.Bonus.Count);
            GearBonusRow b = s.Bonus[0];
            Assert.AreEqual((0, 0, 2, 5, false, 0), (b.Place, b.Slot, b.Element, b.MatchPercent, b.MatchActive, b.ActiveNeed));
            Assert.AreEqual(2, b.Tiers.Count);
            Assert.AreEqual((4, 8, 8, 0), (b.Tiers[0].Need, b.Tiers[0].Attack, b.Tiers[0].Hp, b.Tiers[0].Count));
            Assert.AreEqual((6, 15, 15, 0), (b.Tiers[1].Need, b.Tiers[1].Attack, b.Tiers[1].Hp, b.Tiers[1].Count));
            Same(info, SocialMessages.PlayerInfo(s), "PlayerInfo nhận");

            byte[] missing = V("s2c PlayerInfo(missing)", Opcodes.S2C.PlayerInfo).Bytes;
            PlayerSheet none = SocialMessages.PlayerInfo(missing);
            Assert.AreEqual((1001UL, false), (none.Id, none.Found));
            Same(missing, SocialMessages.PlayerInfo(none), "PlayerInfo không có");
        }

        [Test]
        public void Chat_block_packets()
        {
            byte[] list = V("c2s ChatBlock(list)", Opcodes.C2S.ChatBlock).Bytes;
            Assert.AreEqual((BlockOp.List, 0UL), SocialMessages.ChatBlock(list));
            Same(list, SocialMessages.ChatBlock(BlockOp.List), "ChatBlock danh sách");
            byte[] block = V("c2s ChatBlock", Opcodes.C2S.ChatBlock).Bytes;
            Assert.AreEqual((BlockOp.Block, 1001UL), SocialMessages.ChatBlock(block));
            Same(block, SocialMessages.ChatBlock(BlockOp.Block, 1001), "ChatBlock chặn");
            Same(V("c2s ChatBlock(unblock)", Opcodes.C2S.ChatBlock).Bytes, SocialMessages.ChatBlock(BlockOp.Unblock, 1001), "ChatBlock bỏ chặn");

            byte[] ok = V("s2c ChatBlocks", Opcodes.S2C.ChatBlocks).Bytes;
            BlockReply b = SocialMessages.ChatBlocks(ok);
            Assert.AreEqual((BlockOp.Block, true, ""), (b.Op, b.Ok, b.Text));
            Assert.AreEqual(1, b.List.Count);
            Assert.AreEqual((1001UL, CharName), (b.List[0].Id, b.List[0].Name));
            Same(ok, SocialMessages.ChatBlocks(b), "ChatBlocks");

            byte[] refused = V("s2c ChatBlocks(refused)", Opcodes.S2C.ChatBlocks).Bytes;
            BlockReply no = SocialMessages.ChatBlocks(refused);
            Assert.AreEqual((BlockOp.Block, false, "Không thể chặn chính mình", 0), (no.Op, no.Ok, no.Text, no.List.Count));
            Same(refused, SocialMessages.ChatBlocks(no), "ChatBlocks từ chối");
        }

        [Test]
        public void Report_packets()
        {
            byte[] send = V("c2s Report", Opcodes.C2S.Report).Bytes;
            Assert.AreEqual((1001UL, ReportReason.Insult), SocialMessages.Report(send));
            Same(send, SocialMessages.Report(1001, ReportReason.Insult), "Report");

            byte[] ok = V("s2c ReportResult", Opcodes.S2C.ReportResult).Bytes;
            ReportReply r = SocialMessages.ReportResult(ok);
            Assert.AreEqual((true, ""), (r.Ok, r.Text));
            Same(ok, SocialMessages.ReportResult(r), "ReportResult");
            byte[] refused = V("s2c ReportResult(refused)", Opcodes.S2C.ReportResult).Bytes;
            ReportReply no = SocialMessages.ReportResult(refused);
            Assert.AreEqual((false, "Không tìm thấy nhân vật này"), (no.Ok, no.Text));
            Same(refused, SocialMessages.ReportResult(no), "ReportResult từ chối");
        }
    }
}
