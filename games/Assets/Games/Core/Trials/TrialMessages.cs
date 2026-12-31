using System;
using System.Collections.Generic;
using Games.Core.Lucky;
using Games.Core.Net;

namespace Games.Core.Trials
{
    /// <summary>Lượt leo Thập Nhị Ải đang ở đâu; số là byte của gói TrialInfo.</summary>
    public enum TrialState
    {
        /// <summary>Hôm nay chưa xuất trận.</summary>
        None = 0,
        /// <summary>Chờ vào ải kế.</summary>
        Ready = 1,
        /// <summary>Vừa qua ải: chọn thẻ.</summary>
        Cards = 2,
        /// <summary>Chọn Nghỉ quân hay Liều.</summary>
        Camp = 3,
        /// <summary>Hết lượt: thua mà không đánh tiếp, hay dừng leo.</summary>
        Lost = 4,
        Won = 5,
        /// <summary>Vừa thua, còn được trả Kim đánh tiếp.</summary>
        Fallen = 6,
    }

    /// <summary>Một thẻ Quân Lệnh và bậc của nó (1–<see cref="TrialCards.LevelMax"/>).</summary>
    public readonly struct TrialCard
    {
        public readonly int Id, Level;

        public TrialCard(int id, int level) => (Id, Level) = (id, level);
    }

    /// <summary>Số của một loại thẻ ở ba bậc và số phụ, không đổi theo bậc (Tử Chiến: dưới mấy % máu; Huyết Thuẫn: khiên nhiều nhất, Phản Kích: khiên
    /// có sẵn mấy % máu).</summary>
    public readonly struct TrialCardRule
    {
        public readonly int Id, Value1, Value2, Value3, Extra;

        public TrialCardRule(int id, int value1, int value2, int value3, int extra) => (Id, Value1, Value2, Value3, Extra) = (id, value1, value2, value3, extra);

        public int Value(int level) => level >= 3 ? Value3 : level == 2 ? Value2 : Value1;
    }

    /// <summary>Lần quay sau ải vừa qua: thẻ được quay (bậc là bậc sau khi quay) và trúng hay trượt.</summary>
    public readonly struct TrialSpin
    {
        public readonly TrialCard Card;
        public readonly bool Hit;

        public TrialSpin(TrialCard card, bool hit) => (Card, Hit) = (card, hit);
    }

    /// <summary>Phần riêng của một chiêu; số là byte trong gói (<c>core::trials::Trick</c>), <see cref="TrialBlow.Value"/> là số của nó.</summary>
    public enum TrialTrick
    {
        None = 0,
        /// <summary>Trúng đòn thì sứ quân hồi % máu.</summary>
        Heal = 1,
        /// <summary>Lúc tụ chiêu chịu ít hơn % sát thương.</summary>
        Ward = 2,
        /// <summary>Mỗi lượt tụ, đánh thường mạnh thêm %.</summary>
        Rally = 3,
        /// <summary>Trúng đòn thì mất % nội lực.</summary>
        Sap = 4,
        /// <summary>Lần tụ sau ngắn hơn một lượt, ngắn nhất còn bấy nhiêu lượt.</summary>
        Hurry = 5,
        /// <summary>Bị Phản thì sứ quân mất % máu.</summary>
        Backfire = 6,
        /// <summary>Mỗi lượt hai thanh tụt bấy nhiêu viên.</summary>
        Ebb = 7,
        /// <summary>Đỡ thiếu một viên cũng trúng trọn đòn.</summary>
        Crush = 8,
        /// <summary>Thanh Phản cần ít đi bấy nhiêu viên.</summary>
        Opening = 9,
        /// <summary>Lượt nào không ăn viên Đỡ thì trúng tên, mất % máu.</summary>
        Volley = 10,
        /// <summary>Ăn một viên kiếm lúc sứ quân tụ thì đòn mạnh thêm %.</summary>
        Decree = 11,
        /// <summary>Mỗi lượt vuốt hổ chụp một chỗ (<see cref="TrialCharge.Zone"/>, 0 khi đã phá trúng trong lượt): phá viên ở đó thì lấy lại % sức đánh, để sót thì bị cướp thêm.</summary>
        Steal = 12,
        /// <summary>Pháo ngắm bấy nhiêu cột: thanh Đỡ đếm mọi viên phá trong <see cref="TrialCharge.Zone"/>.</summary>
        Cannon = 13,
        /// <summary>Nước dâng mỗi lượt bấy nhiêu hàng: viên phá trong <see cref="TrialCharge.Zone"/> không tính gì.</summary>
        Tide = 14,
        /// <summary>Giằng co: viên phá trong <see cref="TrialCharge.Zone"/> (nửa bàn) thêm cho Đỡ và bớt của Phản, ngoài đó thì ngược lại; mỗi lượt hai nửa đổi chỗ.</summary>
        Shift = 15,
        /// <summary>Thành chặn % sát thương; <see cref="TrialCharge.Zone"/> là các ô còn gạch, phá viên ở đó thì gạch vỡ, vỡ hết là Phản.</summary>
        Wall = 16,
    }

    /// <summary>Loại viên của một thanh khi không phải số của <c>Piece.KindIndex</c>.</summary>
    public static class TrialGem
    {
        /// <summary>Mọi viên trong vùng pháo ngắm (<see cref="TrialCharge.Zone"/>).</summary>
        public const int Zone = 255;
        /// <summary>Mọi viên trong nửa bàn <see cref="TrialCharge.Zone"/>, và trong nửa còn lại.</summary>
        public const int Half = 252, Outside = 254;
        /// <summary>Ô có gạch thành trong <see cref="TrialCharge.Zone"/>.</summary>
        public const int Bricks = 253;
    }

    /// <summary>Một tuyệt chiêu. Loại viên là số của <c>Piece.KindIndex</c>.</summary>
    public sealed class TrialBlow
    {
        public readonly string Name;
        public readonly int Percent, Guard, Counter;
        /// <summary>Còn mấy lượt thì đổi sang <see cref="Guard2"/>, <see cref="Counter2"/>; 0: không đổi.</summary>
        public readonly int SwapLeft;
        public readonly int Guard2, Counter2;
        public readonly TrialTrick Trick;
        public readonly int Value;
        /// <summary>Thanh Đỡ, thanh Phản cần bấy nhiêu viên (thành: bấy nhiêu gạch).</summary>
        public readonly int GuardNeed, CounterNeed;

        public TrialBlow(PacketReader r)
        {
            Name = r.Str();
            Percent = r.U8();
            Guard = r.U8();
            Counter = r.U8();
            SwapLeft = r.U8();
            Guard2 = r.U8();
            Counter2 = r.U8();
            Trick = (TrialTrick)r.U8();
            Value = r.U8();
            GuardNeed = r.U8();
            CounterNeed = r.U8();
        }
    }

    /// <summary>Một ải: sứ quân và các chiêu dùng lần lượt.</summary>
    public sealed class TrialGate
    {
        public readonly string Name;
        public readonly int Sprite, Element;
        /// <summary>Kim mỗi lần đánh tiếp khi thua ở ải này.</summary>
        public readonly int Kim;
        /// <summary>Dưới bấy nhiêu % máu thì sứ quân nổi giận, tụ chiêu nhanh hơn một lượt; 0: không có.</summary>
        public readonly int Fury;
        /// <summary>Số lượt tụ chiêu.</summary>
        public readonly int Turns;
        public readonly IReadOnlyList<TrialBlow> Blows;

        public TrialGate(PacketReader r)
        {
            Name = r.Str();
            Sprite = (int)r.U32();
            Element = r.U8();
            Kim = (int)r.U32();
            Fury = r.U8();
            Turns = r.U8();
            Blows = TrialMessages.List(r, x => new TrialBlow(x));
        }
    }

    /// <summary>Một món có thể ra khi qua ải: số lượng từ <see cref="Min"/> tới <c>Item.Quantity</c>, tỉ lệ <see cref="Share"/> phần vạn.</summary>
    public readonly struct TrialPick
    {
        public readonly LuckyCard Item;
        public readonly int Min, Share;

        public TrialPick(LuckyCard item, int min, int share) => (Item, Min, Share) = (item, min, share);
    }

    /// <summary>Quà của ải <see cref="Gate"/>: qua ải thì được đúng một món trong <see cref="Picks"/>.</summary>
    public readonly struct TrialGift
    {
        public readonly int Gate;
        public readonly IReadOnlyList<TrialPick> Picks;

        public TrialGift(int gate, IReadOnlyList<TrialPick> picks) => (Gate, Picks) = (gate, picks);
    }

    /// <summary>Món đã ra khi qua ải <see cref="Gate"/>.</summary>
    public readonly struct TrialGot
    {
        public readonly int Gate;
        public readonly LuckyCard Item;

        public TrialGot(int gate, LuckyCard item) => (Gate, Item) = (gate, item);
    }

    /// <summary>Mã thẻ Quân Lệnh của server.</summary>
    public static class TrialCards
    {
        public const int FireAttack = 1, Chain = 2, Nourish = 3, LastStand = 4, Vigor = 5, Breaker = 6, Blaze = 7, FireBoard = 8, BloodShield = 9, Riposte = 10, Thrift = 11, Seize = 12;
        public const int LevelMax = 3;
        /// <summary>Phá Trận làm mỗi bức thành thiếu sẵn nhiều nhất bấy nhiêu viên gạch.</summary>
        public const int BricksOff = 2;
    }

    /// <summary>Gói TrialInfo đã đọc: lượt leo và luật đang dùng.</summary>
    public sealed class TrialInfo
    {
        /// <summary>Server bảo mở cửa sổ (dòng của NPC, hay vừa xong một ải).</summary>
        public bool Open;
        public TrialState State;
        /// <summary>Máu của lượt leo, phần nghìn.</summary>
        public int Hp;
        public int Cleared;
        /// <summary>Đã chọn Liều cho ải kế.</summary>
        public bool Risky;
        /// <summary>Trận của ải kế bị rớt giữa chừng, chưa đánh lại: dừng lúc này tính là thua.</summary>
        public bool BrokenOff;
        public IReadOnlyList<TrialCard> Hand = new TrialCard[0], Offer = new TrialCard[0];
        /// <summary>Kết quả quay của ải vừa qua; null: không quay, hay đã sang việc khác.</summary>
        public TrialSpin? Spin;
        /// <summary>Ra thẻ sau ải 1 rồi cứ bấy nhiêu ải; % quay trúng.</summary>
        public int CardEvery = 1, SpinPercent;
        public int HandMax, CampHeal, RiskPercent, OpenPercent;
        /// <summary>Các ải mà qua xong thì được Nghỉ quân / Liều.</summary>
        public IReadOnlyList<int> Camps = new int[0];
        public IReadOnlyList<TrialGate> Gates = new TrialGate[0];
        public IReadOnlyList<TrialCardRule> Cards = new TrialCardRule[0];
        /// <summary>Còn được đánh lại bao nhiêu ải khi rớt mạng giữa trận.</summary>
        public int Replays;
        /// <summary>Máu còn lại của sứ quân ải kế, phần nghìn; dưới 1000 khi đã đánh dở rồi thua.</summary>
        public int MobHp = 1000;
        /// <summary>Còn được trả Kim đánh tiếp mấy lần ở ải kế.</summary>
        public int Continues;
        /// <summary>Quà có thể ra ở từng ải cho cấp này, ải tăng dần.</summary>
        public IReadOnlyList<TrialGift> Gifts = new TrialGift[0];
        /// <summary>Quà đang giữ của lượt này, ải tăng dần; hết lượt thì nhận được tới hết ngày.</summary>
        public IReadOnlyList<TrialGot> Got = new TrialGot[0];
        /// <summary>Đã nhận quà của lượt này.</summary>
        public bool Claimed;
        /// <summary>Giây còn lại tới 0:00 lúc nhận gói, và giờ máy (ms Unix) lúc đó.</summary>
        public int DayLeft;
        public long ReceivedMs;

        /// <summary>Giây còn lại tới 0:00 theo giờ server, lúc giờ máy là <paramref name="nowMs"/>.</summary>
        public long SecondsLeft(long nowMs) => Math.Max(0, DayLeft - Math.Max(0, nowMs - ReceivedMs) / 1000);

        /// <summary>Lượt leo của hôm nay đã hết (thua, dừng hay qua hết ải).</summary>
        public bool Done => State == TrialState.Lost || State == TrialState.Won;

        public bool Claimable => Done && !Claimed && Got.Count > 0;

        /// <summary>Món đang giữ của ải <paramref name="gate"/> (từ 1); null: ải đó không có món nào, hay đã mất vì thua.</summary>
        public LuckyCard? GotAt(int gate)
        {
            foreach (TrialGot g in Got)
                if (g.Gate == gate) return g.Item;
            return null;
        }

        /// <summary>Quà của ải <paramref name="gate"/> đã ra rồi mất vì thua ở ải sau.</summary>
        public bool GiftLost(int gate)
        {
            if (State != TrialState.Lost || gate != Cleared || GotAt(gate) != null) return false;
            foreach (TrialGift g in Gifts)
                if (g.Gate == gate) return g.Picks.Count > 0;
            return false;
        }

        /// <summary>Ải kế; null khi đã qua hết.</summary>
        public TrialGate? Next => Cleared < Gates.Count ? Gates[Cleared] : null;

        /// <summary>Các ải mà qua xong thì được chọn thẻ.</summary>
        public IEnumerable<int> CardFloors()
        {
            for (int n = 1; n < Gates.Count; n += Math.Max(1, CardEvery)) yield return n;
        }

        public bool HandFull => Hand.Count >= HandMax;

        public bool Holds(int card) => Held(card) > 0;

        /// <summary>Bậc của thẻ này trên tay; 0: không mang.</summary>
        public int Held(int card)
        {
            foreach (TrialCard c in Hand)
                if (c.Id == card) return c.Level;
            return 0;
        }

        public TrialCardRule Rule(int card)
        {
            foreach (TrialCardRule c in Cards)
                if (c.Id == card) return c;
            return new TrialCardRule(card, 0, 0, 0, 0);
        }
    }

    /// <summary>Chuyện vừa xảy ra với tuyệt chiêu; số là byte của gói TrialCharge.</summary>
    public enum TrialEvent
    {
        None = 0,
        /// <summary>Đòn ra, Đỡ đủ viên: không mất máu.</summary>
        Guarded = 1,
        /// <summary>Đòn ra, Đỡ được một phần.</summary>
        Partial = 2,
        Countered = 3,
        /// <summary>Đòn ra, không Đỡ viên nào.</summary>
        Hit = 4,
        /// <summary>Trúng tên giữa lúc sứ quân tụ chiêu.</summary>
        Arrow = 5,
        /// <summary>Sứ quân vừa nổi giận.</summary>
        Fury = 6,
        /// <summary>Để sót vuốt hổ, vừa bị cướp thêm sức đánh.</summary>
        Stolen = 7,
        /// <summary>Phá trúng vuốt hổ.</summary>
        Reclaimed = 8,
        /// <summary>Khiên của người chơi vỡ, thẻ Phản Kích đánh trả.</summary>
        Riposte = 9,
    }

    /// <summary>Gói TrialCharge đã đọc: tuyệt chiêu của sứ quân sau gói trận đi ngay sau nó.</summary>
    public sealed class TrialCharge
    {
        /// <summary>Một viên trong <see cref="CounterHave"/>, <see cref="CounterNeed"/> (thẻ Phá Trận cho <see cref="PieceWorth"/>).</summary>
        public const int Piece = 100;

        /// <summary>Ải đang đánh, từ 1.</summary>
        public int Floor;
        /// <summary>Đang tụ chiêu.</summary>
        public bool Charging;
        /// <summary>Sứ quân sẽ mất lượt kế.</summary>
        public bool Stunned;
        /// <summary>Sứ quân đang choáng: người chơi gây thêm <see cref="OpenPercent"/>%.</summary>
        public bool Double;
        public int OpenPercent;
        public TrialEvent Event;
        public string Blow = "";
        /// <summary>% máu tối đa mất khi không Đỡ viên nào.</summary>
        public int Percent;
        public TrialTrick Trick;
        public int Value;
        /// <summary>Còn bấy nhiêu lượt thì đổi loại viên; 0: không đổi hay đã đổi.</summary>
        public int SwapLeft;
        /// <summary>% sức đánh đang bị sứ quân cướp.</summary>
        public int Stolen;
        /// <summary>Ô bàn của vùng pháo ngắm, vùng ngập, gạch thành hay vuốt hổ, bit thấp là ô đầu; 0: không có.</summary>
        public ulong Zone;

        public bool InZone(int cell) => (Zone >> cell & 1) != 0;

        /// <summary>Số lượt của người chơi trước khi đòn ra, kể cả lượt đang đi.</summary>
        public int Left;
        public int Total;
        /// <summary>Không tụ chiêu: còn mấy lượt nữa thì tụ.</summary>
        public int Rest;
        public int GuardKind, GuardHave, GuardNeed;
        public int CounterKind, CounterHave, CounterNeed;
        /// <summary>Một viên đúng loại thêm cho thanh Phản bấy nhiêu phần trăm viên.</summary>
        public int PieceWorth = Piece;
        /// <summary>% nội lực kỹ năng được bớt (thẻ Tiết Khí).</summary>
        public int Thrift;
        /// <summary>Khiên của người chơi: đỡ thay máu.</summary>
        public int Shield;
        public IReadOnlyList<TrialCard> Hand = new TrialCard[0];

        /// <summary>Giá thật của kỹ năng giá <paramref name="mana"/> trong trận này; <paramref name="t"/> null: trận thường.</summary>
        public static int Cost(int mana, TrialCharge? t) => t == null ? mana : (mana * (100 - t.Thrift) + 99) / 100;

        /// <summary>Đòn của sứ quân vừa ra.</summary>
        public bool Struck => Event == TrialEvent.Guarded || Event == TrialEvent.Partial || Event == TrialEvent.Hit;

        public int HandLevel(int card)
        {
            foreach (TrialCard c in Hand)
                if (c.Id == card) return c.Level;
            return 0;
        }
    }

    /// <summary>Gói Thập Nhị Ải (game-server/docs/rules/trials.md). Vector byte: game-server/tests/vectors/protocol.txt.</summary>
    public static class TrialMessages
    {
        const int DoStatus = 1, DoStart = 2, DoEnter = 3, DoPick = 4, DoCamp = 5, DoGiveUp = 6, DoContinue = 7, DoClaim = 8;
        const int Nothing = 255, FlagCharging = 1, FlagStunned = 2, FlagDouble = 4, FlagRisky = 1, FlagBrokenOff = 2;

        static byte[] Ask(int what, int a = 0, int b = 0) => new PacketWriter().U8(what).U8(a).U8(b).ToArray();

        public static byte[] Status() => Ask(DoStatus);
        public static byte[] Start() => Ask(DoStart);
        public static byte[] Enter() => Ask(DoEnter);

        /// <summary>Chọn thẻ thứ <paramref name="offer"/> (−1: không lấy thẻ nào), bỏ thẻ thứ <paramref name="drop"/> trên tay (−1: không bỏ).</summary>
        public static byte[] Pick(int offer, int drop) => Ask(DoPick, offer < 0 ? Nothing : offer, drop < 0 ? Nothing : drop);

        public static byte[] Camp(bool risk) => Ask(DoCamp, risk ? 1 : 0);
        /// <summary>Dừng leo, giữ quà đang có; đang ở <see cref="TrialState.Fallen"/> thì là không đánh tiếp.</summary>
        public static byte[] GiveUp() => Ask(DoGiveUp);

        /// <summary>Trả Kim vào lại ải vừa thua: đầy máu, sứ quân giữ máu còn lại. Server trả bằng BattleStart.</summary>
        /// <param name="kim">giá người chơi vừa đồng ý: khác giá của server lúc này thì server từ chối và gửi lại TrialInfo.</param>
        public static byte[] Continue(int kim) => new PacketWriter().Raw(Ask(DoContinue)).U32((uint)kim).ToArray();

        /// <summary>Hết lượt: nhận mọi món trong <see cref="TrialInfo.Got"/>.</summary>
        public static byte[] Claim() => Ask(DoClaim);

        internal static T[] List<T>(PacketReader r, System.Func<PacketReader, T> one)
        {
            var list = new T[r.U8()];
            for (int i = 0; i < list.Length; i++) list[i] = one(r);
            return list;
        }

        static TrialCard Card(PacketReader r) => new TrialCard(r.U8(), r.U8());

        static TrialSpin? SpinOf(PacketReader r)
        {
            var card = Card(r);
            bool hit = r.U8() != 0;
            return card.Id == 0 ? (TrialSpin?)null : new TrialSpin(card, hit);
        }

        static LuckyCard Item(PacketReader r) => new LuckyCard(r.U32(), r.Str(), r.U32(), r.U8() != 0);

        static TrialPick PickOf(PacketReader r)
        {
            uint item = r.U32();
            string name = r.Str();
            int min = (int)r.U32();
            uint max = r.U32();
            return new TrialPick(new LuckyCard(item, name, max, r.U8() != 0), min, r.U16());
        }

        /// <summary>
        /// TrialInfo (S2C 370): <c>u8 mở, u8 trạng thái, u16 máu phần nghìn, u8 số ải đã qua, u8 cờ (1 đang Liều, 2 trận ải kế rớt giữa chừng), u16 máu sứ quân phần nghìn, u8 còn đánh tiếp mấy lần, u8 n × thẻ trên tay {u8 mã, u8 bậc},
        /// u8 n × thẻ đang chọn, u8 thẻ vừa quay (0: không quay), u8 bậc sau khi quay, u8 trúng, u8 cứ mấy ải ra thẻ, u8 % quay trúng, u8 tay tối đa, u8 % Nghỉ quân, u8 % Liều, u8 % gấp thêm, u8 n × u8 ải nghỉ,
        /// u8 n × ải (<see cref="TrialGate"/>), u8 n × {u8 mã thẻ, u16 bậc 1, u16 bậc 2, u16 bậc 3, u16 số phụ}, u8 còn được đánh lại mấy ải,
        /// u8 n × quà {u8 ải, u8 m × {u32 món, str tên, u32 ít nhất, u32 nhiều nhất, u8 khoá, u16 tỉ lệ phần vạn}}, u8 đã nhận,
        /// u8 n × quà đang giữ {u8 ải, u32 món, str tên, u32 số, u8 khoá}, u32 giây còn lại tới 0:00</c>.
        /// </summary>
        public static TrialInfo Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            int flags = 0;
            var i = new TrialInfo
            {
                Open = r.U8() == 1,
                State = (TrialState)r.U8(),
                Hp = r.U16(),
                Cleared = r.U8(),
                Risky = ((flags = r.U8()) & FlagRisky) != 0,
                BrokenOff = (flags & FlagBrokenOff) != 0,
                MobHp = r.U16(),
                Continues = r.U8(),
                Hand = List(r, Card),
                Offer = List(r, Card),
                Spin = SpinOf(r),
                CardEvery = r.U8(),
                SpinPercent = r.U8(),
                HandMax = r.U8(),
                CampHeal = r.U8(),
                RiskPercent = r.U8(),
                OpenPercent = r.U8(),
                Camps = List(r, x => x.U8()),
                Gates = List(r, x => new TrialGate(x)),
                Cards = List(r, x => new TrialCardRule(x.U8(), x.U16(), x.U16(), x.U16(), x.U16())),
                Replays = r.U8(),
                Gifts = List(r, x => new TrialGift(x.U8(), List(x, PickOf))),
                Claimed = r.U8() == 1,
                Got = List(r, x => new TrialGot(x.U8(), Item(x))),
                DayLeft = (int)r.U32(),
            };
            r.End();
            return i;
        }

        /// <summary>
        /// TrialCharge (S2C 371): <c>u8 ải, u8 cờ (1 đang tụ, 2 sứ quân mất lượt kế, 4 đang gấp đôi), u8 chuyện vừa xảy ra, str tên chiêu, u8 %, u8 phần riêng, u8 số của nó, u8 còn mấy lượt thì đổi viên, u8 lượt còn,
        /// u8 tổng lượt, u8 lượt nghỉ, u8 % gây thêm lúc choáng, u8 % sức đánh bị cướp, u32 u32 ô của vùng ngắm hay vùng ngập, u8 loại viên Đỡ, u8 đã ăn, u8 cần, u8 loại viên Phản, u16 đã ăn, u16 cần (phần trăm viên), u16 một viên Phản tính bấy nhiêu, u8 % nội lực được bớt, u32 khiên, u8 n × thẻ</c>.
        /// Tới ngay trước BattleStart, BattleTurn, BattleCast, BattleSkip mà nó mô tả.
        /// </summary>
        public static TrialCharge Charge(byte[] payload)
        {
            var r = new PacketReader(payload);
            int floor = r.U8(), flags = r.U8();
            var c = new TrialCharge
            {
                Floor = floor,
                Charging = (flags & FlagCharging) != 0,
                Stunned = (flags & FlagStunned) != 0,
                Double = (flags & FlagDouble) != 0,
                Event = (TrialEvent)r.U8(),
                Blow = r.Str(),
                Percent = r.U8(),
                Trick = (TrialTrick)r.U8(),
                Value = r.U8(),
                SwapLeft = r.U8(),
                Left = r.U8(),
                Total = r.U8(),
                Rest = r.U8(),
                OpenPercent = r.U8(),
                Stolen = r.U8(),
                Zone = r.U32() | (ulong)r.U32() << 32,
                GuardKind = r.U8(),
                GuardHave = r.U8(),
                GuardNeed = r.U8(),
                CounterKind = r.U8(),
                CounterHave = r.U16(),
                CounterNeed = r.U16(),
                PieceWorth = r.U16(),
                Thrift = r.U8(),
                Shield = (int)r.U32(),
                Hand = List(r, Card),
            };
            r.End();
            return c;
        }
    }
}
