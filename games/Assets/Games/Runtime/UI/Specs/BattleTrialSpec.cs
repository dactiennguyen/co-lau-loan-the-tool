using Games.Core.Text;
using Games.Core.Trials;
using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Khung tuyệt chiêu trong trận Thập Nhị Ải (docs/remake/thap-nhi-ai-plan.md) [project đặt]: ngay dưới khung máu của sứ quân (màn dọc: trên đầu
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
        /// <summary>Màu ô bàn dưới viên cần ăn.</summary>
        public static readonly Color GuardCell = UiColor.Of(0x2f7fe0, 0.75f), CounterCell = UiColor.Of(0xe8811a, 0.75f);

        public static readonly Rect Name = new Rect(PadX, 5, 122, 18), Left = new Rect(PadX, 5, W - 2 * PadX, 18), Harm = new Rect(PadX, 23, W - 2 * PadX, 15);
        public const float NameSize = 15, SmallSize = 12, RowSize = 14;
        /// <summary>Hai hàng Đỡ, Phản.</summary>
        public const float RowY = 42, RowStep = 26, IconX = 50, IconSize = 24, BarX = 78, BarW = 119, BarH = 16, BarInset = 2;
        /// <summary>Còn bấy nhiêu lượt thì số lượt đỏ.</summary>
        public const int LateTurns = 2;

        /// <summary>Chữ lớn khi đỡ, phản, trúng đòn: ngay dưới khung.</summary>
        public const float PopSize = 24, PopH = 30, PopGap = 4;
        public const int PopSteps = 60, PopFade = 15;

        public const float CardW = 116, CardH = 21, CardStep = 24, CardSize = 13;

        public static string Turns(int n) => L.F("trials.battle.turns", ("n", n));
        public static string HarmText(int percent) => L.F("trials.battle.harm", ("percent", percent));
        public static string Resting(int n) => n > 0 ? L.F("trials.battle.resting", ("n", n)) : L.T("trials.battle.soon");
        public static string RestTitle => L.T("trials.battle.rest_title");
        public static string OpenTitle => L.T("trials.battle.open_title");
        public static string OpenText => L.T("trials.battle.open_text");
        public static string Guard => L.T("trials.guard");
        public static string Counter => L.T("trials.counter");
        public static string Climb => L.T("trials.battle.climb");
        public static string Climbing => L.T("trials.battle.climbing");
        public static string ClimbStopped => L.T("trials.battle.climb_stopped");

        /// <summary>Chữ lớn của <paramref name="e"/>; rỗng khi không có chuyện gì.</summary>
        public static string Pop(TrialEvent e, string blow) => e switch
        {
            TrialEvent.Guarded => L.T("trials.battle.guarded"),
            TrialEvent.Partial => L.T("trials.battle.partial"),
            TrialEvent.Countered => L.T("trials.battle.countered"),
            TrialEvent.Hit => L.F("trials.battle.hit", ("blow", blow)),
            _ => "",
        };

        public static Color PopInk(TrialEvent e) => e switch
        {
            TrialEvent.Guarded => GuardInk,
            TrialEvent.Partial => GuardInk,
            TrialEvent.Countered => CounterInk,
            _ => Danger,
        };
    }

    /// <summary>Tên và lời của thẻ Quân Lệnh; số lấy từ gói TrialInfo.</summary>
    public static class TrialCardText
    {
        public static string Name(TrialCard c)
        {
            string name = c.Id switch
            {
                TrialCards.FireAttack => L.T("trials.card.fire_attack.name"),
                TrialCards.Chain => L.T("trials.card.chain.name"),
                TrialCards.Nourish => L.T("trials.card.nourish.name"),
                TrialCards.LastStand => L.T("trials.card.last_stand.name"),
                TrialCards.Vigor => L.T("trials.card.vigor.name"),
                TrialCards.Breaker => L.T("trials.card.breaker.name"),
                _ => c.Id.ToString(),
            };
            return c.Level >= 2 ? L.F("trials.card.level2", ("name", name)) : name;
        }

        public static string About(TrialCard c, TrialCardRule rule)
        {
            int value = rule.Value(c.Level);
            return c.Id switch
            {
                TrialCards.FireAttack => L.F("trials.card.fire_attack.about", ("value", value)),
                TrialCards.Chain => L.F("trials.card.chain.about", ("value", value)),
                TrialCards.Nourish => L.F("trials.card.nourish.about", ("value", value)),
                TrialCards.LastStand => L.F("trials.card.last_stand.about", ("value", value), ("below", rule.Extra)),
                TrialCards.Vigor => L.F("trials.card.vigor.about", ("value", value)),
                TrialCards.Breaker => L.F("trials.card.breaker.about", ("value", value)),
                _ => "",
            };
        }
    }
}
