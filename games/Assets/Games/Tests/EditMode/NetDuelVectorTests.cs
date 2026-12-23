using Games.Core.Arena;
using Games.Core.Battle.Net;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Khiêu chiến (C2S 220–221, S2C 220–222): cùng giá trị mẫu với vectors.rs (<c>duel_sample</c>).</summary>
    public partial class NetVectorTests
    {
        static readonly string[] DuelCovered = { "c2s DuelInvite", "c2s DuelAnswer", "s2c DuelInvited", "s2c DuelRefused", "s2c DuelStart", "c2s BattleChat", "s2c BattleChat",
            "c2s DuelInvite(prize)", "s2c DuelPrizeInvited", "s2c DuelPrizeRules" };

        [Test]
        public void Duel_packets()
        {
            Same(V("c2s DuelInvite", Opcodes.C2S.DuelInvite).Bytes, DuelMessages.Invite(CharName, new DuelFlags(true, false)), "DuelInvite");
            Same(V("c2s DuelAnswer", Opcodes.C2S.DuelAnswer).Bytes, DuelMessages.Answer(42, true), "DuelAnswer");

            byte[] invited = V("s2c DuelInvited", Opcodes.S2C.DuelInvited).Bytes;
            DuelInvitation inv = DuelMessages.Invited(invited);
            Assert.AreEqual((42ul, 1001ul, CharName, 105, 2u, 1u, true, true, 20),
                (inv.Id, inv.From, inv.Name, inv.Level, inv.Wins, inv.Losses, inv.Flags.Watch, inv.Flags.NoSkills, inv.Seconds));
            Same(invited, DuelMessages.Invited(inv), "DuelInvited mã hoá lại");

            byte[] withPrize = V("c2s DuelInvite(prize)", Opcodes.C2S.DuelInvite).Bytes;
            Same(withPrize, DuelMessages.Invite(CharName, new DuelFlags(true, false), new DuelPrize { Currency = 2, Stake = 50 }), "DuelInvite có phần thưởng");
            DuelInvitation rich = DuelMessages.PrizeInvited(V("s2c DuelPrizeInvited", Opcodes.S2C.DuelPrizeInvited).Bytes);
            Assert.AreEqual((42ul, 1001ul, CharName, 105, 20), (rich.Id, rich.From, rich.Name, rich.Level, rich.Seconds));
            DuelPrize prize = rich.Prize.Value;
            Assert.AreEqual((0, 10_000ul, 18_000ul, 10), (prize.Currency, prize.Stake, prize.Payout, prize.FeePercent));
            DuelPrizeRules rules = DuelPrizeRules.Read(V("s2c DuelPrizeRules", Opcodes.S2C.DuelPrizeRules).Bytes);
            Assert.AreEqual((true, true, 10, 10), (rules.Xu, rules.Kim, rules.FeePercent, rules.PerDay));
            Assert.AreEqual((1_000ul, 1_000_000ul), rules.Range(0));
            Assert.AreEqual((10ul, 1_000ul), rules.Range(2));
            Assert.AreEqual(prize.Payout, rules.Of(0, prize.Stake).Payout, "client tính như server");
            Assert.AreEqual(20ul, rules.Of(2, 11).Payout, "phí làm tròn xuống: 10% của 22 là 2");

            byte[] refused = V("s2c DuelRefused", Opcodes.S2C.DuelRefused).Bytes;
            Assert.AreEqual(CharName, DuelMessages.Refused(refused));
            Same(refused, DuelMessages.Refused(CharName), "DuelRefused");

            DuelStartInfo start = DuelMessages.Start(V("s2c DuelStart", Opcodes.S2C.DuelStart).Bytes);
            Assert.AreEqual((7ul, 1001ul, CharName, 12, false, true), (start.Id, start.Foe.Id, start.Foe.Name, start.Foe.Level, start.Flags.Watch, start.Flags.NoSkills));
            Assert.AreEqual(400700, start.Foe.Look.Weapon, "đồ của đối thủ như PlayerEnter");
            var b = start.Battle;
            Assert.AreEqual((0u, 0u, CharName, 12, 2, 0), (b.Spawn, b.MobId, b.Name, b.Level, b.Element, b.Sprite), "BattleStart không có quái");
            Assert.AreEqual((1662u, 1662u, 1003u, 1003u), (b.Player.Hp, b.Player.MaxHp, b.Mob.Hp, b.Mob.MaxHp), "cả hai vào trận đầy máu");
            Assert.AreEqual((30, 1, 0), (b.TurnSeconds, b.First, b.Kind), "cấp 121 đi trước (bên 1 với người mời)");
            Assert.IsNotEmpty(b.Board);

            Same(V("c2s BattleChat", Opcodes.C2S.BattleChat).Bytes, DuelMessages.Chat("Chào cả nhà"), "BattleChat gửi");
            byte[] heard = V("s2c BattleChat", Opcodes.S2C.BattleChat).Bytes;
            BattleChatLine line = DuelMessages.Heard(heard);
            Assert.AreEqual((1001ul, 1, "Chào cả nhà"), (line.From, line.Side, line.Text));
            Same(heard, DuelMessages.Heard(line), "BattleChat mã hoá lại");
        }

        /// <summary>
        /// Luật phần thưởng khiêu chiến: chưa nhận DuelPrizeRules là ẩn; nhận thì giữ bản mới nhất, 0 loại tiền là ẩn lại; phiên mới ẩn tới
        /// khi server gửi lại. Lời mời có phần thưởng tới cùng event với lời mời thường.
        /// </summary>
        [Test]
        public void Duel_prize_rules_follow_the_server()
        {
            var router = new PacketRouter();
            var sent = new System.Collections.Generic.List<byte[]>();
            var duel = new RemoteDuel(router, (op, body) =>
            {
                Assert.AreEqual(Opcodes.C2S.DuelInvite, op);
                sent.Add(body);
                return true;
            });
            Assert.IsFalse(duel.PrizeRules.Shown);
            router.Dispatch(new Frame(Opcodes.S2C.DuelPrizeRules, V("s2c DuelPrizeRules", Opcodes.S2C.DuelPrizeRules).Bytes));
            Assert.IsTrue(duel.PrizeRules.Shown);
            Assert.AreEqual(0, duel.PrizeRules.Preferred, "Xu trước");
            duel.Invite(CharName, new DuelFlags(true, false), duel.PrizeRules.Of(2, 50));
            duel.Invite(CharName, new DuelFlags(true, false));
            Same(V("c2s DuelInvite(prize)", Opcodes.C2S.DuelInvite).Bytes, sent[0], "có phần thưởng");
            Same(V("c2s DuelInvite", Opcodes.C2S.DuelInvite).Bytes, sent[1], "không phần thưởng: gói như cũ");

            DuelInvitation got = null;
            duel.Invited += v => got = v;
            router.Dispatch(new Frame(Opcodes.S2C.DuelPrizeInvited, V("s2c DuelPrizeInvited", Opcodes.S2C.DuelPrizeInvited).Bytes));
            Assert.IsTrue(got.Prize.HasValue);
            router.Dispatch(new Frame(Opcodes.S2C.DuelInvited, V("s2c DuelInvited", Opcodes.S2C.DuelInvited).Bytes));
            Assert.IsFalse(got.Prize.HasValue);

            byte[] off = (byte[])V("s2c DuelPrizeRules", Opcodes.S2C.DuelPrizeRules).Bytes.Clone();
            off[0] = 2;
            router.Dispatch(new Frame(Opcodes.S2C.DuelPrizeRules, off));
            Assert.AreEqual(2, duel.PrizeRules.Preferred, "Xu tắt: chọn sẵn Kim");
            Assert.IsFalse(duel.PrizeRules.Allows(0));
            off[0] = 0;
            router.Dispatch(new Frame(Opcodes.S2C.DuelPrizeRules, off));
            Assert.IsFalse(duel.PrizeRules.Shown);
            off[0] = 3;
            router.Dispatch(new Frame(Opcodes.S2C.DuelPrizeRules, off));
            duel.Reset();
            Assert.IsFalse(duel.PrizeRules.Shown, "phiên mới");
        }

#if UNITY_5_3_OR_NEWER
        // Cần RemoteBattleSource (Runtime/App, kéo theo RemotePlayerFeed…): chỉ chạy trong bộ EditMode của Unity, không trong
        // games/dotnet/NetTests.
        /// <summary>
        /// Chat trong trận khiêu chiến (game-server/docs/rules/arena.md#chat-trong-trận): chỉ gửi BattleChat khi đang đánh; câu của đối thủ tới
        /// <see cref="RemoteBattleSource.Heard"/> ở bên của nó, trừ người đã chặn chat; hết trận thì câu đến muộn bị bỏ.
        /// </summary>
        [Test]
        public void Duel_chat_goes_to_the_server_and_the_foe_line_is_shown_on_its_side()
        {
            var router = new PacketRouter();
            var sent = new System.Collections.Generic.List<int>();
            var battle = new RemoteBattleSession(router, (op, _) =>
            {
                sent.Add(op);
                return true;
            }, null);
            bool muted = false;
            var source = new RemoteBattleSource(battle, null) { Muted = _ => muted };
            var heard = new System.Collections.Generic.List<(string, int)>();
            source.Heard += (text, side) => heard.Add((text, side));
            byte[] line = V("s2c BattleChat", Opcodes.S2C.BattleChat).Bytes;

            source.Say("chưa vào trận");
            Assert.IsEmpty(sent, "ngoài trận không gửi");
            DuelStartInfo offered = null;
            battle.DuelOffered += d => offered = d;
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, V("s2c DuelStart", Opcodes.S2C.DuelStart).Bytes));
            Assert.IsTrue(battle.Challenge(offered.Battle.Spawn));
            battle.Tick();
            Assert.IsTrue(battle.InBattle);

            source.Say("chào");
            source.Say("   ");
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.BattleChat }, sent, "câu trống không gửi");
            router.Dispatch(new Frame(Opcodes.S2C.BattleChat, line));
            CollectionAssert.AreEqual(new[] { ("Chào cả nhà", 1) }, heard);
            muted = true;
            router.Dispatch(new Frame(Opcodes.S2C.BattleChat, line));
            Assert.AreEqual(1, heard.Count, "người đã chặn chat: không hiện");
            muted = false;
            // Câu của mình bị từ chối: BattleChat mã 0, báo bên −1 (màn trận hiện thông báo), không thành lời từ chối nước đi.
            var refused = new BattleChatLine { From = DuelMessages.ChatRefusedFrom, Side = 0, Text = "Bạn chat quá nhanh" };
            var moveRejected = new System.Collections.Generic.List<string>();
            battle.Rejected += t => moveRejected.Add(t ?? "");
            Assert.IsTrue(battle.UseSkill(1000), "đang chờ kết quả một nước");
            muted = true;
            router.Dispatch(new Frame(Opcodes.S2C.BattleChat, DuelMessages.Heard(refused)));
            muted = false;
            for (int i = 0; i < RemoteBattleSpec.RejectWaitTicks + 5; i++) battle.Tick();
            Assert.IsEmpty(moveRejected, "lời từ chối chat không thành lời từ chối nước đang chờ");
            Assert.AreEqual(("Bạn chat quá nhanh", -1), heard[1], "lời từ chối không bị danh sách chặn ẩn");
            heard.RemoveAt(1);

            battle.Surrender();
            router.Dispatch(new Frame(Opcodes.S2C.BattleChat, line));
            Assert.AreEqual(1, heard.Count, "đã rời trận: câu đến muộn bị bỏ");
            source.Say("muộn");
            Assert.AreEqual(1, sent.FindAll(op => op == Opcodes.C2S.BattleChat).Count);
        }
#endif

        /// <summary>Trận quái: chat chỉ là bong bóng trên máy mình, không gửi gì.</summary>
        [Test]
        public void Mob_battle_chat_stays_local()
        {
            var router = new PacketRouter();
            var sent = new System.Collections.Generic.List<int>();
            var battle = new RemoteBattleSession(router, (op, _) =>
            {
                sent.Add(op);
                return true;
            }, null);
            Assert.IsTrue(battle.Challenge(5));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Bytes("s2c BattleStart")));
            battle.Tick();
            Assert.IsTrue(battle.InBattle);
            Assert.IsFalse(battle.Say("xin chào"));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Challenge }, sent);
        }

        /// <summary>
        /// DuelStart tới khi không có trận: <see cref="RemoteBattleSession.DuelOffered"/> (như trận NPC tự mở); nhận bằng Challenge(0) không
        /// gửi gì; trận khiêu chiến ghi ở <see cref="RemoteBattleSession.Duel"/>; lượt của đối thủ tới trước khi nhận được giữ lại; bỏ chạy gửi
        /// Flee. Trận quái sau đó không còn là khiêu chiến.
        /// </summary>
        [Test]
        public void Duel_start_is_offered_like_a_server_opened_battle()
        {
            var router = new PacketRouter();
            var sent = new System.Collections.Generic.List<int>();
            var battle = new RemoteBattleSession(router, (op, _) =>
            {
                sent.Add(op);
                return true;
            }, null);
            DuelStartInfo offered = null;
            battle.DuelOffered += d => offered = d;
            int started = 0;
            battle.Started += (_, info) =>
            {
                started++;
                Assert.AreSame(battle.Duel.Battle, info);
            };
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, V("s2c DuelStart", Opcodes.S2C.DuelStart).Bytes));
            Assert.IsNotNull(offered);
            Assert.AreSame(offered, battle.Duel);
            Assert.IsTrue(battle.Challenge(offered.Battle.Spawn));
            Assert.IsEmpty(sent, "nhận trận đã mở: không gửi Challenge");
            battle.Tick();
            Assert.AreEqual(1, started);
            Assert.IsTrue(battle.InBattle);
            Assert.AreSame(offered, battle.Duel, "vẫn là khiêu chiến khi đang đánh");
            battle.Surrender();
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Flee }, sent);

            // Trận NPC tự mở sau đó: không còn là khiêu chiến.
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Bytes("s2c BattleEnd(fled)")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Bytes("s2c BattleStart")));
            Assert.IsNull(battle.Duel);
        }

        /// <summary>
        /// DuelStart của trận xếp hạng (có ArenaMatchFound đúng đối thủ) không bao giờ làm client tự Flee [Suy luận]: chưa có màn nhận
        /// thì giữ (<see cref="RemoteBattleSession.PendingDuel"/>); đang đánh trận khác thì bỏ qua (server huỷ); vừa bỏ trận trước
        /// (chờ BattleEnd) thì giữ và nhận khi về rảnh. Khiêu chiến tự do vẫn Flee như cũ.
        /// </summary>
        [Test]
        public void Ranked_duel_start_never_flees()
        {
            byte[] duel = V("s2c DuelStart", Opcodes.S2C.DuelStart).Bytes;
            var router = new PacketRouter();
            var sent = new System.Collections.Generic.List<int>();
            var battle = new RemoteBattleSession(router, (op, _) =>
            {
                sent.Add(op);
                return true;
            }, null);
            bool ranked = true;
            battle.IsRanked = _ => ranked;

            // Màn thế giới đang ẩn (không ai nghe DuelOffered): giữ, không Flee; nhận sau bằng Challenge.
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            Assert.IsEmpty(sent);
            Assert.IsNotNull(battle.PendingDuel);
            Assert.IsTrue(battle.Challenge(battle.PendingDuel.Battle.Spawn));
            battle.Tick();
            Assert.IsTrue(battle.InBattle);

            // Đang đánh: trận xếp hạng khác tới thì bỏ qua, không Flee (Flee sẽ bỏ trận đang đánh).
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            Assert.IsEmpty(sent);

            // Vừa bỏ trận (chờ BattleEnd): giữ; BattleEnd tới rồi nhịp kế thì mời nhận.
            battle.Surrender();
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Flee }, sent);
            DuelStartInfo offered = null;
            battle.DuelOffered += d => offered = d;
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Flee }, sent, "không Flee lần hai");
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Bytes("s2c BattleEnd(fled)")));
            battle.Tick();
            Assert.IsNotNull(offered, "về rảnh: nhận trận xếp hạng đã giữ");
            Assert.AreSame(offered, battle.PendingDuel);

            // Khiêu chiến tự do không ai nhận: Flee như cũ.
            var router2 = new PacketRouter();
            var sent2 = new System.Collections.Generic.List<int>();
            var free = new RemoteBattleSession(router2, (op, _) =>
            {
                sent2.Add(op);
                return true;
            }, null);
            free.IsRanked = _ => false;
            router2.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Flee }, sent2);
            Assert.IsNull(free.PendingDuel);
        }

        /// <summary>
        /// Ở chiến trường Tranh Bá (<see cref="RemoteBattleSession.IsForced"/>) bị khiêu chiến là bị kéo vào trận như trận xếp hạng: không
        /// bao giờ tự Flee; màn thế giới đang ẩn thì giữ trận chờ; vừa bỏ trận trước thì giữ tới khi rảnh rồi mời lại, vẫn là trận bị kéo vào.
        /// Bị kéo vào lúc client còn giữ trận trước (đối thủ trước bỏ chạy ngay, BattleEnd còn chờ hộp VS): giữ trận mới, trận trước hết là
        /// mời ngay, không mất trận.
        /// </summary>
        [Test]
        public void Forced_duel_start_never_flees()
        {
            byte[] duel = V("s2c DuelStart", Opcodes.S2C.DuelStart).Bytes;
            var router = new PacketRouter();
            var sent = new System.Collections.Generic.List<int>();
            var battle = new RemoteBattleSession(router, (op, _) =>
            {
                sent.Add(op);
                return true;
            }, null);
            battle.IsRanked = _ => false;
            battle.IsForced = _ => true;

            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            Assert.IsEmpty(sent, "không ai nhận: giữ, không Flee");
            Assert.IsNotNull(battle.PendingDuel);
            Assert.IsTrue(battle.IsKeptDuel(battle.PendingDuel));
            Assert.IsFalse(battle.IsRankedDuel(battle.PendingDuel), "bị kéo vào không phải xếp hạng");
            Assert.IsTrue(battle.Challenge(battle.PendingDuel.Battle.Spawn));
            battle.Tick();
            Assert.IsTrue(battle.InBattle);

            // Hộp VS của trận này còn hiện mà đối thủ đã bỏ chạy và người khác kéo mình vào trận mới: giữ trận mới, không Flee.
            DuelStartInfo offered = null;
            battle.DuelOffered += d => offered = d;
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Bytes("s2c BattleEnd(fled)")));
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            Assert.IsEmpty(sent, "còn giữ trận trước: giữ trận mới, không Flee");
            Assert.IsNull(offered, "trận trước chưa hết ở client");
            battle.Join();
            Assert.IsNotNull(offered, "trận trước hết: mời ngay trận đã giữ");
            Assert.IsTrue(battle.IsKeptDuel(offered));
            Assert.AreSame(offered, battle.PendingDuel);
            Assert.IsTrue(battle.Challenge(battle.PendingDuel.Battle.Spawn));
            battle.Tick();
            Assert.IsTrue(battle.InBattle);

            offered = null;
            battle.Surrender();
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Flee }, sent);
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Flee }, sent, "vừa bỏ trận: giữ, không Flee lần hai");
            Assert.IsNull(offered);
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Bytes("s2c BattleEnd(fled)")));
            Assert.IsNotNull(offered, "về rảnh: mời lại trận đã giữ");
            Assert.IsTrue(battle.IsKeptDuel(offered));
            Assert.IsFalse(battle.IsRankedDuel(offered));

            // Ngoài chiến trường: khiêu chiến tự do không ai nhận vẫn Flee.
            var router2 = new PacketRouter();
            var sent2 = new System.Collections.Generic.List<int>();
            var free = new RemoteBattleSession(router2, (op, _) =>
            {
                sent2.Add(op);
                return true;
            }, null);
            free.IsForced = _ => false;
            router2.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Flee }, sent2);
            Assert.IsFalse(free.IsKeptDuel(free.PendingDuel));
        }

        /// <summary>
        /// Xếp hạng hay không là của phiên trận, xét một lần lúc DuelStart tới (<see cref="RemoteBattleSession.IsRankedDuel"/>): phiên trận
        /// lấy luôn ArenaMatchFound lúc đó (<see cref="RemoteBattleSession.UseArena"/>, nối như Services), nên không phụ thuộc màn nào gắn
        /// trước; màn hiện lại mời lại trận đang giữ thì vẫn là xếp hạng (không Surrender, không hiện nút bỏ chạy) [Suy luận]. Trận giữ lúc
        /// đang chờ BattleEnd vẫn là xếp hạng dù ArenaMatchFound đã bị quên.
        /// </summary>
        [Test]
        public void Ranked_flag_survives_taking_the_match()
        {
            byte[] duel = V("s2c DuelStart", Opcodes.S2C.DuelStart).Bytes;
            var router = new PacketRouter();
            var battle = new RemoteBattleSession(router, (_, _) => true, null);
            var arena = new RemoteArenaRanked(router, (_, _) => true);
            battle.UseArena(arena);
            var found = new ArenaMatchFound { Bracket = ArenaBracket.Lv101, Foe = { Id = 1001, Name = CharName, Level = 12 }, FoePoints = 1000, MyPoints = 1000 };
            byte[] match = ArenaRankedMessages.MatchFound(found);

            router.Dispatch(new Frame(Opcodes.S2C.ArenaMatchFound, match));
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            DuelStartInfo pending = battle.PendingDuel;
            Assert.IsNotNull(pending);
            // DuelStart tới là phiên trận lấy ArenaMatchFound ngay, chưa màn nào mời; lần mời lại sau khi màn hiện lại vẫn thấy xếp hạng.
            Assert.IsFalse(arena.HasMatch(1001), "DuelStart xếp hạng lấy ArenaMatchFound");
            Assert.IsTrue(battle.IsRankedDuel(battle.PendingDuel));
            Assert.IsFalse(battle.IsRankedDuel(null));

            // Đang chờ BattleEnd của trận vừa bỏ: DuelStart xếp hạng được giữ; ArenaMatchFound bị quên giữa chừng mà nhịp sau vẫn mời
            // như xếp hạng.
            Assert.IsTrue(battle.Challenge(pending.Battle.Spawn));
            battle.Tick();
            battle.Surrender();
            router.Dispatch(new Frame(Opcodes.S2C.ArenaMatchFound, match));
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            arena.ForgetMatch();
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Bytes("s2c BattleEnd(fled)")));
            battle.Tick();
            Assert.IsNotNull(battle.PendingDuel);
            Assert.IsTrue(battle.IsRankedDuel(battle.PendingDuel));

            // Khiêu chiến tự do (không ArenaMatchFound): không phải xếp hạng.
            var router2 = new PacketRouter();
            var free = new RemoteBattleSession(router2, (_, _) => true, null);
            var arena2 = new RemoteArenaRanked(router2, (_, _) => true);
            free.UseArena(arena2);
            free.DuelOffered += _ => { };
            router2.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            Assert.IsFalse(free.IsRankedDuel(free.PendingDuel));
        }

        /// <summary>
        /// ArenaMatchFound không còn dùng được thì quên ngay (<see cref="RemoteBattleSession.RankedDropped"/> → <see cref="RemoteArenaRanked.ForgetMatch"/>,
        /// nối như Services): DuelStart xếp hạng bị bỏ qua lúc đang đánh, hay trận quái mở. Nhờ vậy khiêu chiến tự do sau đó với cùng
        /// đối thủ không bị coi là xếp hạng [Suy luận].
        /// </summary>
        [Test]
        public void Dropped_ranked_match_is_forgotten()
        {
            byte[] duel = V("s2c DuelStart", Opcodes.S2C.DuelStart).Bytes;
            var router = new PacketRouter();
            var battle = new RemoteBattleSession(router, (_, _) => true, null);
            var arena = new RemoteArenaRanked(router, (_, _) => true);
            battle.UseArena(arena);
            var found = new ArenaMatchFound { Bracket = ArenaBracket.Lv101, Foe = { Id = 1001, Name = CharName, Level = 12 }, FoePoints = 1000, MyPoints = 1000 };
            byte[] match = ArenaRankedMessages.MatchFound(found);

            // Trận quái (vừa thách đấu) mở sau ArenaMatchFound: server đã huỷ trận xếp hạng.
            router.Dispatch(new Frame(Opcodes.S2C.ArenaMatchFound, match));
            Assert.IsTrue(arena.HasMatch(1001));
            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Bytes("s2c BattleStart")));
            battle.Tick();
            Assert.IsTrue(battle.InBattle);
            Assert.IsFalse(arena.HasMatch(1001), "trận quái mở: quên trận xếp hạng");

            // Đang đánh: DuelStart xếp hạng tới thì bỏ qua và quên.
            router.Dispatch(new Frame(Opcodes.S2C.ArenaMatchFound, match));
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            Assert.IsFalse(arena.HasMatch(1001), "bỏ qua lúc đang đánh: quên trận xếp hạng");
        }

        /// <summary>
        /// Khiêu chiến tự do sau trận xếp hạng với cùng đối thủ không bị coi là xếp hạng: ArenaMatchFound đã bị lấy lúc DuelStart xếp hạng
        /// tới, dù màn thế giới chưa mời (màn gắn phiên trận trước, mời lại DuelStart đang giữ) [Suy luận].
        /// </summary>
        [Test]
        public void A_later_free_duel_by_the_same_foe_is_not_ranked()
        {
            byte[] duel = V("s2c DuelStart", Opcodes.S2C.DuelStart).Bytes;
            var router = new PacketRouter();
            var sent = new System.Collections.Generic.List<int>();
            var battle = new RemoteBattleSession(router, (op, _) =>
            {
                sent.Add(op);
                return true;
            }, null);
            var arena = new RemoteArenaRanked(router, (_, _) => true);
            battle.UseArena(arena);
            var found = new ArenaMatchFound { Bracket = ArenaBracket.Lv30, Foe = { Id = 1001, Name = CharName, Level = 12 }, FoePoints = 1000, MyPoints = 1000 };

            // Chưa có ai nghe DuelOffered (màn thế giới chưa gắn): trận xếp hạng vẫn được nhận ra và ArenaMatchFound bị lấy ngay.
            router.Dispatch(new Frame(Opcodes.S2C.ArenaMatchFound, ArenaRankedMessages.MatchFound(found)));
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            DuelStartInfo ranked = battle.PendingDuel;
            Assert.IsTrue(battle.IsRankedDuel(ranked));
            Assert.IsFalse(arena.HasMatch(1001));

            // Đánh xong (ở đây: bỏ trận), cùng đối thủ khiêu chiến tự do lúc vẫn chưa ai nhận: không ArenaMatchFound mới nên là tự do,
            // Flee như khiêu chiến tự do không ai nhận (xếp hạng thì bị giữ, không Flee).
            Assert.IsTrue(battle.Challenge(ranked.Battle.Spawn));
            battle.Tick();
            battle.Surrender();
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Bytes("s2c BattleEnd(fled)")));
            battle.Tick();
            sent.Clear();
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, duel));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Flee }, sent, "cùng đối thủ, không ArenaMatchFound: tự do");
            Assert.IsNull(battle.PendingDuel);
        }
    }
}
