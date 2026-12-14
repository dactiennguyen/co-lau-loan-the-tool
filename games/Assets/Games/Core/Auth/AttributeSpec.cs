using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Auth
{
    // docs/app/hud-windows.md#cộng-điểm-tiềm-năng-comgesqa
    public static class AttributeSpec
    {
        public static readonly IReadOnlyList<string> Names = new TextList(
            "attribute.name.strength", "attribute.name.inner", "attribute.name.agility", "attribute.name.vitality");
        public static readonly IReadOnlyList<int> MainByElementHalf = new int[] { 0, 2, 1, 0 };
        public const int ElementDivisor = 2;
        public const int None = -1;

        public static string PointsLine => L.T("attribute.add.points_line");
        public static string StatLine => L.T("attribute.add.stat_line");
        public static string NowLine => L.T("attribute.add.now_line");
        public static string AddOne => L.T("attribute.add.one");
        public static string AddMany => L.T("attribute.add.many");
        public static string AddAll => L.T("attribute.add.all");
        public static string AddManyAsk => L.T("attribute.add.many_ask");
        public static string NoPoints => L.T("attribute.add.no_points");
        public static string BadAmount => L.T("attribute.error.bad_amount");
        public const int AddOneAmount = 1;

        public static string Strength => L.T("attribute.hint.strength");
        public static string Inner => L.T("attribute.hint.inner");
        public static string Vitality => L.T("attribute.hint.vitality");
        public static string AgilityGuard => L.T("attribute.hint.agility_guard");
        public static string AgilityAttack => L.T("attribute.hint.agility_attack");
        public static string NoStrength => L.T("attribute.hint.no_strength");
        public static string NoInner => L.T("attribute.hint.no_inner");
    }
}
