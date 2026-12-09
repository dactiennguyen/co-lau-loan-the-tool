using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#cẩm-nang
    public static class HudGuideSpec
    {
        public const string Resource = "CamNang";
        public const float PlateW = 240, PlateH = 40, PlateTop = 0;
        public const float TitleSize = 18;
        public const float CloseSize = 36, CloseInset = 54, CloseTop = 18;
        public static Rect CloseRect(float stageW) => new Rect(stageW - CloseInset, CloseTop, CloseSize, CloseSize);

        public const float EmptyTop = 54, EmptyBottom = 14;
        public static Rect Empty(float stageW, float stageH, float inset) =>
            new Rect(inset + Pad, EmptyTop, stageW - inset - 2 * Pad, stageH - EmptyTop - EmptyBottom);
        public const float EmptySize = 16;

        public const float Pad = 12, Gap = 8;
        public const int ListMaxW = 330;
        public const float ListRatio = 0.42f;
        public const float Top = 40 + 32 + 12, BodyBottom = 76 + 24;
        public static float ContentW(float stageW, float inset) => stageW - inset - 2 * Pad;
        public static float ListW(float contentW) => Mathf.Min(ListMaxW, (int)(contentW * ListRatio));
        public static float BodyH(float stageH) => stageH - BodyBottom;
        public const float BodyInset = 54, BodyBottomPad = 10;

        public const float TabStep = 118, TabGap = 5, TabW = 113, TabY = 44.4f, TabH = 29;

        // docs/app/hud-windows.md#cẩm-nang
        public static class Topic
        {
            public const float X = 31, Top = 23, Step = 52, H = 44.4f, Inset = 62;
            public const float IconX = 10.7f, IconY = 7.2f, IconSize = 30;
            public const float NameX = 52.3f, NameInset = 56, NameSize = 16;
            public const float ContentPad = 30;
        }

        // docs/app/hud-windows.md#cẩm-nang
        public static class Body
        {
            public const float X = 27;
            public const float TitleSize = 18 * 1.2222222f, TitleY = 18.2f, TitleH = 29;
            public const float RuleY = 51, RuleH = 10, RuleImageH = 9, GemW = 12, GemH = 10;
            public const string Rule = "unclassified/guide_rule", Gem = "unclassified/guide_rule_gem";
            public const float Start = 72, TextExtra = 8, BlockGap = 4;
            public const int IconsPerRow = 4;
            public const float IconSize = 40, IconCell = 162, IconX0 = 33, IconLabelInset = 4, IconRowStep = 72, IconsTop = 6;
            public const float IconLabelDy = 39, IconLabelW = 154, IconLabelH = 20, IconLabelSize = 14;
            public const float Figure = 160, FigureGap = 4, SideGap = 16;
            public const float SideIcon = 28, SideHeadingDx = 34, SideHeadingSize = 18, SideStep = 34, FigureBottomGap = 6;
            public const float TextSize = 16, LineH = 20, WrapRatio = 0.98f, WrapPad = 2;
            public const string BoldOpen = "<color=#c45c12><b>", BoldClose = "</b></color>";
        }

        // docs/app/hud-windows.md#cẩm-nang
        public static class Icon
        {
            public const string Art = "art", Chess = "chess", Element = "element", Skill = "skill";
            public const string ArtPrefix = "unclassified/";
            public const int ChessCount = 9, ElementCount = 4, ChessAction = 1;
            public const string Skills = "skills/skill1";
            public const int SkillCells = 9;

            public static readonly string[] ArtNames =
            {
                "i-title-badge", "i-pet", "i-forge", "i-transmute", "i-wing", "i-tiger", "i-giftcode", "guide_rule", "guide_rule_gem",
                "guide_fx_firesword",
                "i-char", "i-task", "i-map", "i-mail-2", "i-ctg", "i-friend", "i-rank", "i-book", "i-clan", "i-tutorial", "i-config",
                "i-logout", "i-social", "i-chest-1", "icon06", "icon02", "icon10", "i-setting", "i-loidai", "i-market", "iconmenu",
                "iconchat", "a10", "a11", "battle_skill", "battle_skill_disabled", "battle_bag", "battle_bag_disabled", "battle_surrender",
                "battle_surrender_disabled", "a04", "a09", "a00", "a01", "a02", "a03", "a05", "a06", "a07", "a08", "slot-focus",
                "ic_action_friend", "map-hero", "quest-tab-active", "quest-tab-inactive",
                "i-event", "stamp_claimed", "stamp_expired",
                "m-xu", "m-xu-lock", "m-gold", "m-ken",
            };

            public static readonly System.Collections.Generic.Dictionary<string, string> ArtKeys =
                new System.Collections.Generic.Dictionary<string, string> { { "i-wing", "pets-wings/i-wing" } };

            public static string ArtKey(string name)
            {
                if (System.Array.IndexOf(ArtNames, name) < 0) return null;
                return ArtKeys.TryGetValue(name, out string key) ? key : ArtPrefix + name;
            }
        }

        /// <summary>Khi dọc: hàm dựng Java <c>com.g.e.sqbw</c> nhánh <c>sqo.g</c>: lề trái 0, hàng tab <c>sqat.a(sqfj)</c> rộng W,
        /// danh sách (W − 24) × 240 rồi nội dung (W − 24) × (H − 76 − 272) padTop 8; <c>sqd</c> rộng W − 24 − 58. Nút đóng
        /// <c>sqbw.b()</c> 0x29d17fc giả lập: <c>setPosition(x + W − 40, y + H − 40 − lề trên)</c> → (W − 40, 4).</summary>
        public static class Portrait
        {
            public const float ListH = 240, BodyCut = 272, CloseInset = 40, CloseTop = 4;
            public static float ContentW(float stageW) => stageW - 2 * Pad;
            public static float BodyY => Top + ListH + Gap;
            public static float BodyH(float stageH) => stageH - 76 - BodyCut;
            public static Rect CloseRect(float stageW) => new Rect(stageW - CloseInset, CloseTop, CloseSize, CloseSize);
            public static float TabX(float stageW, float tabsW) => tabsW < stageW ? (stageW - tabsW) / 2 : 0;

            /// <summary>Lưới icon thân bài: 4 cột chia đều phần thân (ngang: (706 − 2·29) / 4 = 162 đúng bước Frida b5), dọc thì thu
            /// theo thân hẹp. Thân bài là nội dung riêng của remake nên đây là khớp gọn, không phải số đo nhị phân.</summary>
            public static float IconCell(float textW) =>
                Mathf.Min(Body.IconCell, (textW + BodyInset - 2 * (Body.IconX0 - Body.IconLabelInset)) / Body.IconsPerRow);
        }
    }
}
