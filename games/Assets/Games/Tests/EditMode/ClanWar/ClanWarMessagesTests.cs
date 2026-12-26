using System;
using System.Collections.Generic;
using Games.Core.ClanWar;
using Games.Core.Net;
using Games.Core.Ranking;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Gói Tranh Bá, giao thức 18 (docs/remake/clan-war-plan.md mục 14): byte dựng tay theo bố cục của
    /// <c>game-server/crates/server/src/packets/clan_war.rs</c> (<c>state_body</c>, <c>board_body</c>), mỗi trường một giá trị khác nhau để
    /// bắt lệch chỗ; byte của chính server đối chiếu ở <see cref="NetVectorTests"/> (Clan_war_packets).
    /// </summary>
    public class ClanWarMessagesTests
    {
        static byte[] Hex(string s)
        {
            s = s.Replace(" ", "");
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(2 * i, 2), 16);
            return b;
        }

        // Tàn Sát hết lúc 0x1000, mở cửa 0x10, boss 0x20, Tàn Sát 0x30, kết thúc 0x40; ở chiến trường khu 3; 48 điểm, chuỗi 6, sát thương
        // 0x0102030405, 5 thắng 1 thua, bảo vệ tới 0x2000; sứ quân 7: 236 điểm, sát thương 0x0A0B, hạng boss 2, hạng PK 3.
        const string StateHex =
            "03" + "0000000000001000" + "0000000000000010" + "0000000000000020" + "0000000000000030" + "0000000000000040" +
            "01" + "03" + "00000030" + "0006" + "0000000102030405" + "00000005" + "00000001" + "0000000000002000" +
            "00000007" + "000000EC" + "0000000000000A0B" + "0002" + "0003";

        [Test]
        public void State_reads_the_server_layout()
        {
            byte[] bytes = Hex(StateHex);
            Assert.AreEqual(93, bytes.Length, "ClanWarState 93 byte");
            ClanWarStatus s = ClanWarMessages.State(bytes, 42);
            Assert.AreEqual(ClanWarPhase.Slaughter, s.Phase);
            Assert.AreEqual((0x1000ul, 0x10ul, 0x20ul, 0x30ul, 0x40ul), (s.PhaseEndMs, s.OpenAtMs, s.BossAtMs, s.SlaughterAtMs, s.EndAtMs));
            Assert.AreEqual((true, 3), (s.Inside, s.Zone));
            Assert.AreEqual((48u, 6, 0x0102030405ul, 5u, 1u, 0x2000ul), (s.MyPoints, s.Streak, s.MyDamage, s.Wins, s.Losses, s.ProtectedUntilMs));
            Assert.AreEqual((7ul, 236u, 0x0A0Bul, 2, 3), (s.ClanId, s.ClanPoints, s.ClanDamage, s.ClanBossRank, s.ClanPkRank));
            Assert.AreEqual((0ul, 42L), (s.ServerNowMs, s.ReceivedMs), "giờ server không nằm trong gói này (ClanWarClock)");
            Assert.AreEqual(0x35ul, ClanWarMessages.Clock(Hex("0000000000000035")));
            CollectionAssert.AreEqual(Hex("0000000000000035"), ClanWarMessages.Clock(0x35ul));
            Assert.Throws<FormatException>(() => ClanWarMessages.Clock(Hex("000000000000003500")), "ClanWarClock thừa byte");
            s.ServerNowMs = 0x35;
            Assert.AreEqual(0x35 - 42, ClanWarRules.ClockOffset(s), "lệch giờ = giờ server của ClanWarClock − giờ máy lúc nhận");
            Assert.AreEqual(0x30ul, s.PhaseStartMs);
            CollectionAssert.AreEqual(bytes, ClanWarMessages.State(s), "viết lại đúng byte");
            Assert.Throws<FormatException>(() => ClanWarMessages.State(Hex(StateHex + "00"), 0), "thừa byte");
            Assert.Throws<FormatException>(() => ClanWarMessages.State(Hex(StateHex.Substring(0, 2 * 92)), 0), "thiếu byte");
        }

        [Test]
        public void Board_reads_both_tables()
        {
            // Đang diễn ra, chưa chốt; boss: 1 dòng {hạng 1, sứ quân 7 "AB", cờ 4, 0x64}, mình hạng 1 số 0x64; PK: trống, mình 0.
            byte[] bytes = Hex("01" + "0000000000000000" +
                "0001" + "0001" + "00000007" + "0002" + "4142" + "04" + "0000000000000064" + "0001" + "0000000000000064" +
                "0000" + "0000" + "0000000000000000");
            (ClanWarBoard boss, ClanWarBoard pk) = ClanWarMessages.Board(bytes);
            Assert.AreEqual((ClanWarBoardKind.Boss, true, 0ul), (boss.Kind, boss.Live, boss.SettledAtMs));
            Assert.AreEqual(1, boss.Rows.Count);
            ClanWarRow r = boss.Rows[0];
            Assert.AreEqual((1, 7ul, "AB", 4, 100ul), (r.Rank, r.ClanId, r.Name, r.Flag, r.Value));
            Assert.AreEqual((1, 100ul), (boss.MyRank, boss.MyValue));
            Assert.AreEqual((ClanWarBoardKind.Pk, 0, 0), (pk.Kind, pk.Rows.Count, pk.MyRank));
            CollectionAssert.AreEqual(bytes, ClanWarMessages.Board(boss, pk));

            // Chưa có buổi nào: 0, 0, hai bảng trống.
            (ClanWarBoard none, _) = ClanWarMessages.Board(Hex("00" + "0000000000000000" + "0000" + "0000" + "0000000000000000" + "0000" + "0000" + "0000000000000000"));
            Assert.AreEqual((false, 0), (none.Live, none.Rows.Count));
        }

        [Test]
        public void Own_marks_my_clan_row_by_id()
        {
            (ClanWarBoard boss, _) = ClanWarMessages.Board(ClanWarMessages.Board(
                new ClanWarBoard
                {
                    Rows = new List<ClanWarRow>
                    {
                        new ClanWarRow { Rank = 1, ClanId = 9, Name = "BachHoDuong", Value = 500 },
                        new ClanWarRow { Rank = 2, ClanId = 7, Name = "SuQuanA", Value = 300 },
                    },
                    MyRank = 2, MyValue = 300,
                },
                new ClanWarBoard()));
            Assert.AreSame(boss, ClanWarRules.Own(boss, 7, "TenCu"));
            Assert.AreEqual((7ul, "SuQuanA"), (boss.MyClanId, boss.MyClanName), "tên lấy từ dòng của bảng");
            Assert.IsTrue(ClanWarRules.IsMine(boss.Rows[1], boss.MyClanId));
            Assert.IsFalse(ClanWarRules.IsMine(boss.Rows[0], boss.MyClanId));
            ClanWarRules.Own(boss, 8, "SuQuanB");
            Assert.AreEqual("SuQuanB", boss.MyClanName, "không có dòng: tên sứ quân của mình");
            ClanWarRules.Own(boss, 0, null);
            Assert.AreEqual((0ul, ""), (boss.MyClanId, boss.MyClanName));
            Assert.IsNull(ClanWarRules.Own(null, 7, "x"));
        }

        [Test]
        public void Remote_sends_asks_and_keeps_the_last_packets()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] body)>();
            var war = new RemoteClanWar(router, (op, body) =>
            {
                sent.Add((op, body));
                return true;
            }) { Now = () => 77 };
            int changed = 0, boards = 0;
            war.Changed += () => changed++;
            war.BoardChanged += () => boards++;

            Assert.IsNull(war.Status);
            Assert.IsTrue(war.AskState());
            Assert.IsTrue(war.AskBoard());
            Assert.AreEqual(2, sent.Count);
            Assert.AreEqual((310, "00"), (sent[0].op, BitConverter.ToString(sent[0].body)));
            Assert.AreEqual((310, "01"), (sent[1].op, BitConverter.ToString(sent[1].body)));
            Assert.AreEqual((310, 310, 311), (Opcodes.C2S.ClanWar, Opcodes.S2C.ClanWarState, Opcodes.S2C.ClanWarBoard));
            Assert.GreaterOrEqual(Opcodes.ProtocolVersion, 1, "Tranh Bá có từ giao thức 1 (đặt lại số 26/12)");

            // Server chưa có ClanWarClock: trạng thái vẫn đọc được, giờ server 0 (đồng hồ tự ước).
            router.Dispatch(new Frame(Opcodes.S2C.ClanWarState, Hex(StateHex)));
            Assert.AreEqual((1, ClanWarPhase.Slaughter, 77L, 0ul), (changed, war.Status.Phase, war.Status.ReceivedMs, war.Status.ServerNowMs));
            // ClanWarClock rồi ClanWarState: giờ server ghép vào đúng một trạng thái đi ngay sau.
            Assert.AreEqual(312, Opcodes.S2C.ClanWarClock);
            router.Dispatch(new Frame(Opcodes.S2C.ClanWarClock, ClanWarMessages.Clock(0x35ul)));
            Assert.AreEqual(1, changed, "ClanWarClock không báo đổi trạng thái");
            router.Dispatch(new Frame(Opcodes.S2C.ClanWarState, Hex(StateHex)));
            Assert.AreEqual((2, 0x35ul), (changed, war.Status.ServerNowMs));
            router.Dispatch(new Frame(Opcodes.S2C.ClanWarState, Hex(StateHex)));
            Assert.AreEqual((3, 0ul), (changed, war.Status.ServerNowMs), "giờ cũ không dính sang gói sau");
            changed = 1;
            router.Dispatch(new Frame(Opcodes.S2C.ClanWarBoard, ClanWarMessages.Board(new ClanWarBoard { Live = true }, new ClanWarBoard())));
            Assert.AreEqual(1, boards);
            Assert.AreEqual((ClanWarBoardKind.Boss, ClanWarBoardKind.Pk), (war.BossBoard.Kind, war.PkBoard.Kind));

            war.Reset();
            Assert.IsNull(war.Status);
            Assert.IsNull(war.BossBoard);
            Assert.AreEqual((2, 2), (changed, boards));
        }

        [Test]
        public void Ranking_tabs_12_and_13_list_clans()
        {
            Assert.IsFalse(RankingMenu.Opens(12, 7, "SuQuanA", "tiheo1"), "dòng là sứ quân: không mở menu người chơi");
            Assert.IsFalse(RankingMenu.Opens(13, 7, "SuQuanA", "tiheo1"));
            Assert.IsTrue(RankingMenu.Opens(0, 7, "NguoiChoiA", "tiheo1"));
            Assert.AreEqual("SuQuanA", RankingMenu.MineName(12, "tiheo1", "SuQuanA"));
            Assert.AreEqual("tiheo1", RankingMenu.MineName(13, "tiheo1", null), "chưa có sứ quân");
            Assert.AreEqual("tiheo1", RankingMenu.MineName(0, "tiheo1", "SuQuanA"));
        }
    }
}
