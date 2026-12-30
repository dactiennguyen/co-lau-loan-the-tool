using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Trials
{
    /// <summary>Lượt leo Thập Nhị Ải đang ở đâu; số là byte của gói TrialInfo.</summary>
    public enum TrialState
    {
        /// <summary>Chưa xuất trận.</summary>
        None = 0,
        /// <summary>Chờ vào ải kế.</summary>
        Ready = 1,
        /// <summary>Vừa qua ải: chọn thẻ.</summary>
        Cards = 2,
        /// <summary>Chọn Nghỉ quân hay Liều.</summary>
        Camp = 3,
        Lost = 4,
        Won = 5,
    }

    /// <summary>Một thẻ Quân Lệnh và bậc của nó (1, 2).</summary>
    public readonly struct TrialCard
    {
        public readonly int Id, Level;

        public TrialCard(int id, int level) => (Id, Level) = (id, level);
    }

    /// <summary>Số của một loại thẻ: bậc 1, bậc 2, số phụ (Tử Chiến: dưới mấy % máu).</summary>
    public readonly struct TrialCardRule
    {
        public readonly int Id, Value1, Value2, Extra;

        public TrialCardRule(int id, int value1, int value2, int extra) => (Id, Value1, Value2, Extra) = (id, value1, value2, extra);

        public int Value(int level) => level >= 2 ? Value2 : Value1;
    }

    /// <summary>Một ải: sứ quân và tuyệt chiêu. Loại viên là số của <c>Piece.KindIndex</c>.</summary>
    public sealed class TrialGate
    {
        public readonly string Name, Blow;
        public readonly int Sprite, Element, Percent, Guard, Counter;
        /// <summary>Còn mấy lượt thì đổi sang <see cref="Guard2"/>, <see cref="Counter2"/>; 0: không đổi.</summary>
        public readonly int SwapLeft;
        public readonly int Guard2, Counter2;

        public TrialGate(PacketReader r)
        {
            Name = r.Str();
            Sprite = (int)r.U32();
            Element = r.U8();
            Blow = r.Str();
            Percent = r.U8();
            Guard = r.U8();
            Counter = r.U8();
            SwapLeft = r.U8();
            Guard2 = r.U8();
            Counter2 = r.U8();
        }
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
        public IReadOnlyList<TrialCard> Hand = new TrialCard[0], Offer = new TrialCard[0];
        public int HandMax, CampHeal, RiskPercent, ChargeTurns, GuardNeed, CounterNeed, OpenPercent;
        /// <summary>Các ải mà qua xong thì được Nghỉ quân / Liều.</summary>
        public IReadOnlyList<int> Camps = new int[0];
        public IReadOnlyList<TrialGate> Gates = new TrialGate[0];
        public IReadOnlyList<TrialCardRule> Cards = new TrialCardRule[0];

        /// <summary>Ải kế; null khi đã qua hết.</summary>
        public TrialGate? Next => Cleared < Gates.Count ? Gates[Cleared] : null;

        public bool HandFull => Hand.Count >= HandMax;

        public bool Holds(int card)
        {
            foreach (TrialCard c in Hand)
                if (c.Id == card) return true;
            return false;
        }

        public TrialCardRule Rule(int card)
        {
            foreach (TrialCardRule c in Cards)
                if (c.Id == card) return c;
            return new TrialCardRule(card, 0, 0, 0);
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
    }

    /// <summary>Gói TrialCharge đã đọc: tuyệt chiêu của sứ quân sau gói trận đi ngay sau nó.</summary>
    public sealed class TrialCharge
    {
        /// <summary>Một viên trong <see cref="CounterHave"/>, <see cref="CounterNeed"/> (thẻ Phá Trận cho 1,5 viên).</summary>
        public const int Piece = 100;

        /// <summary>Đang tụ chiêu.</summary>
        public bool Charging;
        /// <summary>Sứ quân sẽ mất lượt kế.</summary>
        public bool Stunned;
        /// <summary>Người chơi đang gây gấp đôi.</summary>
        public bool Double;
        public TrialEvent Event;
        public string Blow = "";
        /// <summary>% máu tối đa mất khi không Đỡ viên nào.</summary>
        public int Percent;
        /// <summary>Số lượt của người chơi trước khi đòn ra, kể cả lượt đang đi.</summary>
        public int Left;
        public int Total;
        /// <summary>Không tụ chiêu: còn mấy lượt nữa thì tụ.</summary>
        public int Rest;
        public int GuardKind, GuardHave, GuardNeed;
        public int CounterKind, CounterHave, CounterNeed;
        public IReadOnlyList<TrialCard> Hand = new TrialCard[0];

        /// <summary>Đòn của sứ quân vừa ra.</summary>
        public bool Struck => Event == TrialEvent.Guarded || Event == TrialEvent.Partial || Event == TrialEvent.Hit;

        public int HandLevel(int card)
        {
            foreach (TrialCard c in Hand)
                if (c.Id == card) return c.Level;
            return 0;
        }
    }

    /// <summary>Gói Thập Nhị Ải (docs/remake/thap-nhi-ai-plan.md). Vector byte: game-server/tests/vectors/protocol.txt.</summary>
    public static class TrialMessages
    {
        const int DoStatus = 1, DoStart = 2, DoEnter = 3, DoPick = 4, DoCamp = 5, DoGiveUp = 6;
        const int Nothing = 255, FlagCharging = 1, FlagStunned = 2, FlagDouble = 4;

        static byte[] Ask(int what, int a = 0, int b = 0) => new PacketWriter().U8(what).U8(a).U8(b).ToArray();

        public static byte[] Status() => Ask(DoStatus);
        public static byte[] Start() => Ask(DoStart);
        public static byte[] Enter() => Ask(DoEnter);

        /// <summary>Chọn thẻ thứ <paramref name="offer"/> (−1: không lấy thẻ nào), bỏ thẻ thứ <paramref name="drop"/> trên tay (−1: không bỏ).</summary>
        public static byte[] Pick(int offer, int drop) => Ask(DoPick, offer < 0 ? Nothing : offer, drop < 0 ? Nothing : drop);

        public static byte[] Camp(bool risk) => Ask(DoCamp, risk ? 1 : 0);
        public static byte[] GiveUp() => Ask(DoGiveUp);

        static T[] List<T>(PacketReader r, System.Func<PacketReader, T> one)
        {
            var list = new T[r.U8()];
            for (int i = 0; i < list.Length; i++) list[i] = one(r);
            return list;
        }

        static TrialCard Card(PacketReader r) => new TrialCard(r.U8(), r.U8());

        /// <summary>
        /// TrialInfo (S2C 370): <c>u8 mở, u8 trạng thái, u16 máu phần nghìn, u8 số ải đã qua, u8 liều, u8 n × thẻ trên tay {u8 mã, u8 bậc},
        /// u8 n × thẻ đang chọn, u8 tay tối đa, u8 % Nghỉ quân, u8 % Liều, u8 lượt tụ, u8 viên Đỡ, u8 viên Phản, u8 % gấp thêm, u8 n × u8 ải nghỉ,
        /// u8 n × ải (<see cref="TrialGate"/>), u8 n × {u8 mã thẻ, u16 bậc 1, u16 bậc 2, u16 số phụ}</c>.
        /// </summary>
        public static TrialInfo Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            var i = new TrialInfo
            {
                Open = r.U8() == 1,
                State = (TrialState)r.U8(),
                Hp = r.U16(),
                Cleared = r.U8(),
                Risky = r.U8() == 1,
                Hand = List(r, Card),
                Offer = List(r, Card),
                HandMax = r.U8(),
                CampHeal = r.U8(),
                RiskPercent = r.U8(),
                ChargeTurns = r.U8(),
                GuardNeed = r.U8(),
                CounterNeed = r.U8(),
                OpenPercent = r.U8(),
                Camps = List(r, x => x.U8()),
                Gates = List(r, x => new TrialGate(x)),
                Cards = List(r, x => new TrialCardRule(x.U8(), x.U16(), x.U16(), x.U16())),
            };
            r.End();
            return i;
        }

        /// <summary>
        /// TrialCharge (S2C 371): <c>u8 cờ (1 đang tụ, 2 sứ quân mất lượt kế, 4 đang gấp đôi), u8 chuyện vừa xảy ra, str tên chiêu, u8 %, u8 lượt còn,
        /// u8 tổng lượt, u8 lượt nghỉ, u8 loại viên Đỡ, u8 đã ăn, u8 cần, u8 loại viên Phản, u16 đã ăn, u16 cần (phần trăm viên), u8 n × thẻ</c>.
        /// Tới ngay trước BattleStart, BattleTurn, BattleCast, BattleSkip mà nó mô tả.
        /// </summary>
        public static TrialCharge Charge(byte[] payload)
        {
            var r = new PacketReader(payload);
            int flags = r.U8();
            var c = new TrialCharge
            {
                Charging = (flags & FlagCharging) != 0,
                Stunned = (flags & FlagStunned) != 0,
                Double = (flags & FlagDouble) != 0,
                Event = (TrialEvent)r.U8(),
                Blow = r.Str(),
                Percent = r.U8(),
                Left = r.U8(),
                Total = r.U8(),
                Rest = r.U8(),
                GuardKind = r.U8(),
                GuardHave = r.U8(),
                GuardNeed = r.U8(),
                CounterKind = r.U8(),
                CounterHave = r.U16(),
                CounterNeed = r.U16(),
                Hand = List(r, Card),
            };
            r.End();
            return c;
        }
    }
}
