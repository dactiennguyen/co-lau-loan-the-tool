using Games.Core.Text;
using Games.Core.Trials;
using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Khung tuyệt chiêu trong trận Thập Nhị Ải (game-server/docs/rules/trials.md) [project đặt]: ngay dưới khung máu của sứ quân (màn dọc: trên đầu
    /// sứ quân), thẻ Quân Lệnh dưới khung máu của mình. Toạ độ tính từ góc khung.
    /// </summary>
    public static class BattleTrialSpec
    {
        public const float W = 207, H = 98, IdleH = 44;
        const float Gap = 6, PadX = 10;

        /// <summary>Góc khung khi khung máu có đáy ở <paramref name="panelBottom"/> (màn ngang).</summary>
        public static float LandscapeY(float panelBottom) => panelBottom + Gap;
        /// <summary>Màn dọc: đáy khung cách chỗ chân sứ quân bấy nhiêu (quái cao nhất khoảng 170), không cao quá <see cref="PortraitMin"/>.</summary>
        public const float PortraitRaise = 280, PortraitMin = 60;

        public static readonly Color Back = UiColor.Of(0x15213f, 0.82f), Trough = UiColor.Of(0x0a1020, 0.9f);
        public static readonly Color GuardInk = UiColor.Of(0x5aa9ff), CounterInk = UiColor.Of(0xffa42e), Danger = UiColor.Of(0xff6a5a), Good = UiColor.Of(0x8ce65a);
        public static readonly Color Quiet = UiColor.Of(0xd5dcea);
        /// <summary>Màu ô bàn dưới viên cần ăn: tối vừa đủ để viên nổi lên, gần kín để phòng phía sau không pha vào.</summary>
        public static readonly Color GuardCell = UiColor.Of(0x1f5596, 0.92f), CounterCell = UiColor.Of(0x9c5514, 0.92f);

        /// <summary>Bàn chia đôi: màu ô của nửa để Đỡ, nửa để Phản, và vạch quanh nửa để Đỡ.</summary>
        public static readonly Color GuardHalf = UiColor.Of(0x1c4a82, 0.92f), CounterHalf = UiColor.Of(0x7d4512, 0.92f), HalfEdge = UiColor.Of(0xffffff, 0.9f);
        /// <summary>Gạch thành phủ lên một ô, vuốt hổ phủ lên 2 × 2 ô; vỡ thì to ra và mờ đi, mỗi khung bấy nhiêu phần.</summary>
        public const string Brick = "ui/tower/brick", Claw = "ui/tower/claw";
        /// <summary>Khung vuốt trùm bấy nhiêu ô mỗi chiều, chìa ra ngoài mỗi bên bấy nhiêu đơn vị để không che viên.</summary>
        public const int ClawSpan = 2, ClawOver = 3;
        public const float CoverFade = 0.06f, CoverGrow = 0.5f;

        /// <summary>Vùng pháo ngắm và mặt nước phủ lên bàn; bề dày mép tính theo điểm của bàn, nước dâng mỗi khung bấy nhiêu hàng.</summary>
        public static readonly Color AimFill = UiColor.Of(0xff3a2a, 0.14f), AimEdge = UiColor.Of(0xff4a38, 0.95f);
        public static readonly Color WaterFill = UiColor.Of(0x1267b8, 0.55f), WaterEdge = UiColor.Of(0xb8ecff, 0.95f);
        public const float AimLine = 3, WaterLine = 3, WaterStep = 0.06f;
        /// <summary>Ô thay cho hình viên khi thanh đếm vùng ngắm hay nửa bàn.</summary>
        public const float BadgePad = 2, BadgeLine = 2, BadgeAim = 9;

        public static readonly Rect Name = new Rect(PadX, 5, 122, 18), Left = new Rect(PadX, 5, W - 2 * PadX, 18), Harm = new Rect(PadX, 23, W - 2 * PadX, 15);
        public const float NameSize = 15, SmallSize = 12, RowSize = 14;
        /// <summary>Dòng nói phần riêng của chiêu, dưới <see cref="Harm"/>; có dòng này thì hai hàng viên và đáy khung xuống bấy nhiêu.</summary>
        public const float TrickH = 15;
        public static readonly Color TrickInk = UiColor.Of(0xffd45a);
        /// <summary>Hai hàng Đỡ, Phản.</summary>
        public const float RowY = 42, RowStep = 26, IconX = 50, IconSize = 24, BarX = 78, BarW = 119, BarH = 16, BarInset = 2;
        /// <summary>Còn bấy nhiêu lượt thì các chấm lượt đỏ.</summary>
        public const int LateTurns = 1;
        /// <summary>Mỗi lượt tụ chiêu một chấm ở góc trên phải khung, lượt đã qua thì mờ; nhiều hơn <see cref="PipMax"/> lượt thì ghi số.</summary>
        public const float PipSize = 11, PipStep = 14, PipEdge = 1.5f;
        public const int PipMax = 5;
        public static readonly Color PipOn = UiColor.Of(0xffd45a), PipOff = UiColor.Of(0x46557a), PipLine = UiColor.Of(0x0a1020);

        /// <summary>Chữ lớn khi đỡ, phản, trúng đòn: ngay dưới khung.</summary>
        public const float PopSize = 22, PopH = 30, PopGap = 4;
        public const int PopSteps = 60, PopFade = 15;

        public const float CardW = 134, CardH = 21, CardStep = 24, CardSize = 13;

        /// <summary>Ô khiên dưới hàng thẻ, dùng hình của thẻ này.</summary>
        public const int ShieldIcon = TrialCards.BloodShield;
        public static string Shield(int n) => L.F("trials.battle.shield", ("n", Games.Core.Shop.ShopRules.Dots((ulong)n)));

        /// <summary>Hỏi khi bấm đầu hàng.</summary>
        public static string Leave => L.T("trials.battle.leave");
        public static string Turns(int n) => L.F("trials.battle.turns", ("n", n));
        public static string HarmText(int turns, int percent) => turns < 1 ? L.F("trials.battle.harm_now", ("percent", percent)) : L.F("trials.battle.harm", ("n", turns), ("percent", percent));
        public static string Stolen(int percent) => L.F("trials.battle.stolen", ("percent", percent));
        public static string Clawed(int percent) => L.F("trials.battle.clawed", ("percent", percent));
        public static string KeepGuard => L.T("trials.trick.shift.keep");
        public static string Resting(int n) => n > 0 ? L.F("trials.battle.resting", ("n", n)) : L.T("trials.battle.soon");
        public static string RestTitle => L.T("trials.battle.rest_title");
        public static string OpenTitle => L.T("trials.battle.open_title");
        public static string OpenText(int percent) => L.F("trials.battle.open_text", ("percent", percent));
        public static string Guard => L.T("trials.guard");
        public static string Counter => L.T("trials.counter");

        /// <summary>Chữ lớn của <paramref name="e"/>; rỗng khi không có chuyện gì.</summary>
        public static string Pop(TrialEvent e) => e switch
        {
            TrialEvent.Guarded => L.T("trials.battle.guarded"),
            TrialEvent.Partial => L.T("trials.battle.partial"),
            TrialEvent.Countered => L.T("trials.battle.countered"),
            TrialEvent.Hit => L.T("trials.battle.hit"),
            TrialEvent.Arrow => L.T("trials.battle.arrow"),
            TrialEvent.Fury => L.T("trials.battle.fury"),
            TrialEvent.Stolen => L.T("trials.battle.robbed"),
            TrialEvent.Reclaimed => L.T("trials.battle.reclaimed"),
            TrialEvent.Riposte => L.T("trials.battle.riposte"),
            TrialEvent.Mended => L.T("trials.battle.mended"),
            TrialEvent.Drained => L.T("trials.battle.drained"),
            _ => "",
        };

        /// <summary>Chuyện có băng chữ ngang màn (<see cref="BattleBossSpec"/>) thì khung nhỏ khỏi ghi lại.</summary>
        public static bool Banner(TrialEvent e) => e == TrialEvent.Countered || e == TrialEvent.Fury;

        /// <summary>Hai chuyện trong một gói: trúng đòn rồi Phản Kích.</summary>
        public static string PopTwo(string first, string second) => L.F("trials.battle.two", ("first", first), ("second", second));

        public static Color PopInk(TrialEvent e) => e switch
        {
            TrialEvent.Guarded => GuardInk,
            TrialEvent.Partial => GuardInk,
            TrialEvent.Countered => CounterInk,
            TrialEvent.Reclaimed => Good,
            TrialEvent.Riposte => Good,
            _ => Danger,
        };
    }

    /// <summary>
    /// Sứ quân lúc tụ chiêu [project đặt]: quầng sáng sau lưng và vòng dưới chân sáng dần theo lượt, đốm sáng bay về; băng chữ ngang màn khi đòn
    /// ra, khi bị Phản, khi nổi giận; sao quay trên đầu khi choáng; câu nói của sứ quân. Cỡ theo đơn vị sân khấu, nhịp theo bước hình.
    /// </summary>
    public static class BattleBossSpec
    {
        /// <summary>Quầng: đường kính, độ đậm ở lượt tụ đầu và lúc sắp ra đòn; phần phập phồng và nhịp, lúc sắp ra đòn nhanh hơn.</summary>
        public const float GlowSize = 210, GlowMin = 0.45f, GlowMax = 0.95f, GlowGrow = 0.3f, Beat = 0.12f, BeatSpeed = 0.09f, LateSpeed = 0.24f;
        /// <summary>Hết tụ thì quầng tắt dần, mỗi bước bấy nhiêu phần.</summary>
        public const float Ease = 0.06f;
        public const float RingW = 128, RingH = 34, RingInk = 0.5f;
        /// <summary>Đốm sáng: số đốm, cỡ, bay từ xa bấy nhiêu, mỗi đốm đi hết đường trong bấy nhiêu bước (sắp ra đòn thì nhanh hơn).</summary>
        public const int Motes = 14, MoteSteps = 70, MoteLate = 38;
        public const float MoteSize = 9, MoteFar = 120, MoteNear = 12, MoteLift = 0.6f;

        /// <summary>Sao choáng trên đầu: số sao, cỡ, nửa bề ngang và nửa bề cao của vòng, góc mỗi bước.</summary>
        public const int Stars = 3;
        public const float StarSize = 20, StarX = 36, StarY = 9, StarSpeed = 0.09f;

        /// <summary>Băng chữ: cao, tâm cao hơn giữa bàn bấy nhiêu ô, bề dày vạch màu, hình sứ quân, chữ.</summary>
        public const float CutH = 92, CutUp = 1.7f, CutLine = 3, CutPic = 132, CutTitle = 40, CutSmall = 18, CutSlide = 90, TitleH = 48, SmallH = 24;
        /// <summary>Tâm hình theo bề ngang: ra ngoài khung chiêu và thanh máu của sứ quân.</summary>
        public const float CutPicAt = 0.93f;
        /// <summary>Tên chiêu dài nhất rộng cỡ này; chữ cách mép.</summary>
        public const float CutWords = 400, CutSide = 8;
        /// <summary>Băng chữ ở lại bấy nhiêu bước; bị Phản thì ngắn hơn vì người chơi được đi tiếp ngay.</summary>
        public const int CutSteps = 48, CutShort = 34, CutOpen = 7, CutFade = 12;
        public static readonly Color CutBack = UiColor.Of(0x0d1428, 0.86f);

        static readonly Color Rage = UiColor.Of(0xff3b2a);

        /// <summary>Màu sức mạnh của chiêu; đã nổi giận hay lượt cuối thì đỏ.</summary>
        public static Color Ink(TrialTrick t, bool red) => red ? Rage : t switch
        {
            TrialTrick.Heal => UiColor.Of(0x5fe06a),
            TrialTrick.Ward => UiColor.Of(0x8fc4ff),
            TrialTrick.Sap => UiColor.Of(0xb26bff),
            TrialTrick.Opening => UiColor.Of(0xc9f0ff),
            TrialTrick.Volley => UiColor.Of(0xb7dd4a),
            TrialTrick.Steal => UiColor.Of(0xe8ecff),
            TrialTrick.Cannon => UiColor.Of(0xff8a2e),
            TrialTrick.Tide => UiColor.Of(0x38d0e8),
            TrialTrick.Shift => UiColor.Of(0xd68bff),
            TrialTrick.Wall => UiColor.Of(0xe0a860),
            _ => UiColor.Of(0xffc83a),
        };

        public static string FuryAbout => L.T("trials.battle.fury_about");

        /// <summary>Câu sứ quân nói khi bắt đầu tụ chiêu.</summary>
        public static string Charging(TrialTrick t) => t switch
        {
            TrialTrick.Heal => L.T("trials.say.heal"),
            TrialTrick.Ward => L.T("trials.say.ward"),
            TrialTrick.Rally => L.T("trials.say.rally"),
            TrialTrick.Sap => L.T("trials.say.sap"),
            TrialTrick.Hurry => L.T("trials.say.hurry"),
            TrialTrick.Backfire => L.T("trials.say.backfire"),
            TrialTrick.Ebb => L.T("trials.say.ebb"),
            TrialTrick.Crush => L.T("trials.say.crush"),
            TrialTrick.Opening => L.T("trials.say.opening"),
            TrialTrick.Volley => L.T("trials.say.volley"),
            TrialTrick.Decree => L.T("trials.say.decree"),
            TrialTrick.Steal => L.T("trials.say.steal"),
            TrialTrick.Cannon => L.T("trials.say.cannon"),
            TrialTrick.Tide => L.T("trials.say.tide"),
            TrialTrick.Shift => L.T("trials.say.shift"),
            TrialTrick.Wall => L.T("trials.say.wall"),
            _ => L.T("trials.say.none"),
        };

        public static string Raging => L.T("trials.say.fury");

        /// <summary>Câu khi bị Phản lần thứ <paramref name="n"/> (từ 0).</summary>
        public static string Broken(int n) => (n % 3) switch
        {
            0 => L.T("trials.say.broken1"),
            1 => L.T("trials.say.broken2"),
            _ => L.T("trials.say.broken3"),
        };
    }

    /// <summary>Lời của phần riêng trong tuyệt chiêu: câu ngắn cho khung trong trận, câu đủ cho cửa sổ tháp; rỗng: chiêu không có phần riêng.</summary>
    public static class TrialTrickText
    {
        /// <param name="swapLeft">còn bấy nhiêu lượt thì đổi loại viên; 0: không đổi.</param>
        /// <param name="left">số lượt còn lại trước khi ra đòn.</param>
        public static string Short(TrialTrick t, int value, int swapLeft, int left) => t switch
        {
            TrialTrick.Heal => L.F("trials.trick.heal.short", ("n", value)),
            TrialTrick.Ward => L.F("trials.trick.ward.short", ("n", value)),
            TrialTrick.Rally => L.F("trials.trick.rally.short", ("n", value)),
            TrialTrick.Sap => L.F("trials.trick.sap.short", ("n", value)),
            TrialTrick.Hurry => L.T("trials.trick.hurry.short"),
            TrialTrick.Backfire => L.F("trials.trick.backfire.short", ("n", value)),
            TrialTrick.Ebb => L.F("trials.trick.ebb.short", ("n", value)),
            TrialTrick.Crush => L.T("trials.trick.crush.short"),
            TrialTrick.Opening => L.F("trials.trick.opening.short", ("n", value)),
            TrialTrick.Volley => L.F("trials.trick.volley.short", ("n", value)),
            TrialTrick.Decree => L.F("trials.trick.decree.short", ("n", value)),
            TrialTrick.Steal => L.T("trials.trick.steal.short"),
            TrialTrick.Cannon => L.T("trials.trick.cannon.short"),
            TrialTrick.Tide => L.T("trials.trick.tide.short"),
            TrialTrick.Shift => left > 1 ? L.T("trials.trick.shift.short") : L.T("trials.trick.shift.last"),
            TrialTrick.Wall => L.T("trials.trick.wall.short"),
            _ => swapLeft > 0 ? L.F("trials.trick.swap.short", ("n", swapLeft)) : "",
        };

        public static string About(TrialBlow b) => b.Trick switch
        {
            TrialTrick.Heal => L.F("trials.trick.heal.about", ("n", b.Value)),
            TrialTrick.Ward => L.F("trials.trick.ward.about", ("n", b.Value)),
            TrialTrick.Rally => L.F("trials.trick.rally.about", ("n", b.Value)),
            TrialTrick.Sap => L.F("trials.trick.sap.about", ("n", b.Value)),
            TrialTrick.Hurry => L.F("trials.trick.hurry.about", ("n", b.Value)),
            TrialTrick.Backfire => L.F("trials.trick.backfire.about", ("n", b.Value)),
            TrialTrick.Ebb => L.F("trials.trick.ebb.about", ("n", b.Value)),
            TrialTrick.Crush => L.T("trials.trick.crush.about"),
            TrialTrick.Opening => L.F("trials.trick.opening.about", ("n", b.Value)),
            TrialTrick.Volley => L.F("trials.trick.volley.about", ("n", b.Value)),
            TrialTrick.Decree => L.F("trials.trick.decree.about", ("n", b.Value)),
            TrialTrick.Steal => L.F("trials.trick.steal.about", ("n", b.Value)),
            TrialTrick.Cannon => L.F("trials.trick.cannon.about", ("n", b.Value)),
            TrialTrick.Tide => L.F("trials.trick.tide.about", ("n", b.Value)),
            TrialTrick.Shift => L.T("trials.trick.shift.about"),
            TrialTrick.Wall => L.F("trials.trick.wall.about", ("n", b.Value)),
            _ => b.SwapLeft > 0 ? L.F("trials.trick.swap.about", ("n", b.SwapLeft)) : "",
        };

        /// <summary>Mẹo đánh chiêu này, cho nút "?" của tầng.</summary>
        public static string Tip(TrialBlow b) => b.Trick switch
        {
            TrialTrick.Opening => L.T("trials.trick.opening.tip"),
            TrialTrick.Heal => L.T("trials.trick.heal.tip"),
            TrialTrick.Volley => L.T("trials.trick.volley.tip"),
            TrialTrick.Ward => L.T("trials.trick.ward.tip"),
            TrialTrick.Rally => L.T("trials.trick.rally.tip"),
            TrialTrick.Sap => L.T("trials.trick.sap.tip"),
            TrialTrick.Hurry => L.T("trials.trick.hurry.tip"),
            TrialTrick.Backfire => L.T("trials.trick.backfire.tip"),
            TrialTrick.Ebb => L.T("trials.trick.ebb.tip"),
            TrialTrick.Crush => L.T("trials.trick.crush.tip"),
            TrialTrick.Decree => L.T("trials.trick.decree.tip"),
            TrialTrick.Steal => L.T("trials.trick.steal.tip"),
            TrialTrick.Cannon => L.T("trials.trick.cannon.tip"),
            TrialTrick.Tide => L.T("trials.trick.tide.tip"),
            TrialTrick.Shift => L.T("trials.trick.shift.tip"),
            TrialTrick.Wall => L.T("trials.trick.wall.tip"),
            _ => b.SwapLeft > 0 ? L.T("trials.trick.swap.tip") : L.T("trials.trick.none.tip"),
        };
    }

    /// <summary>Tên và lời của thẻ Quân Lệnh; số lấy từ gói TrialInfo.</summary>
    public static class TrialCardText
    {
        /// <summary>Tên không kèm bậc: lá bài ghi bậc bằng sao.</summary>
        public static string Plain(int card) => card switch
        {
            TrialCards.FireAttack => L.T("trials.card.fire_attack.name"),
            TrialCards.Chain => L.T("trials.card.chain.name"),
            TrialCards.Nourish => L.T("trials.card.nourish.name"),
            TrialCards.LastStand => L.T("trials.card.last_stand.name"),
            TrialCards.Vigor => L.T("trials.card.vigor.name"),
            TrialCards.Breaker => L.T("trials.card.breaker.name"),
            TrialCards.Blaze => L.T("trials.card.blaze.name"),
            TrialCards.FireBoard => L.T("trials.card.fire_board.name"),
            TrialCards.BloodShield => L.T("trials.card.blood_shield.name"),
            TrialCards.Riposte => L.T("trials.card.riposte.name"),
            TrialCards.Thrift => L.T("trials.card.thrift.name"),
            TrialCards.Seize => L.T("trials.card.seize.name"),
            _ => card.ToString(),
        };

        public static string Name(TrialCard c)
        {
            string name = Plain(c.Id);
            return c.Level >= 3 ? L.F("trials.card.level3", ("name", name)) : c.Level == 2 ? L.F("trials.card.level2", ("name", name)) : name;
        }

        /// <param name="from">thẻ này nâng từ bậc đó lên: ghi số cũ rồi số mới; 0: chỉ số của bậc này.</param>
        public static string About(TrialCard c, TrialCardRule rule, int from = 0)
        {
            string Rise(int old, int now) => from > 0 && old != now ? L.F("trials.card.rise", ("from", old), ("to", "<color=#" + ColorUtility.ToHtmlStringRGB(HudTrialsSpec.DoneInk) + ">" + now + "</color>")) : now.ToString();
            string value = Rise(rule.Value(from), rule.Value(c.Level));
            return c.Id switch
            {
                TrialCards.FireAttack => L.F("trials.card.fire_attack.about", ("value", value)),
                TrialCards.Chain => L.F("trials.card.chain.about", ("value", value)),
                TrialCards.Nourish => L.F("trials.card.nourish.about", ("value", value)),
                TrialCards.LastStand => L.F("trials.card.last_stand.about", ("value", value), ("below", rule.Extra)),
                TrialCards.Vigor => L.F("trials.card.vigor.about", ("value", value)),
                TrialCards.Breaker => L.F("trials.card.breaker.about", ("value", value)),
                TrialCards.Blaze => L.F("trials.card.blaze.about", ("value", value)),
                TrialCards.FireBoard => L.F("trials.card.fire_board.about", ("value", value)),
                TrialCards.BloodShield => L.F("trials.card.blood_shield.about", ("value", value), ("most", rule.Extra)),
                TrialCards.Riposte => L.F("trials.card.riposte.about", ("value", value), ("shield", rule.Extra)),
                TrialCards.Thrift => L.F("trials.card.thrift.about", ("value", value)),
                TrialCards.Seize => L.F("trials.card.seize.about", ("value", value)),
                _ => "",
            };
        }
    }
}
