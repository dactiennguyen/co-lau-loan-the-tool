using System.Collections.Generic;
using Games.Controls;
using Games.Core.Skills;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimecontrolsgameinputcs
    public static class GameInputSpec
    {
        public static Dictionary<GameAction, KeyCode[]> DefaultKeys() => new Dictionary<GameAction, KeyCode[]>
        {
            [GameAction.Confirm] = new[] { KeyCode.Return, KeyCode.KeypadEnter },
            [GameAction.Cancel] = new[] { KeyCode.Escape },
            [GameAction.Jump] = new[] { KeyCode.Space, KeyCode.K },
            [GameAction.Attack] = new[] { KeyCode.J },
            [GameAction.Interact] = new[] { KeyCode.F },
            [GameAction.Skill1] = new[] { KeyCode.Alpha1, KeyCode.U },
            [GameAction.Skill2] = new[] { KeyCode.Alpha2, KeyCode.I },
            [GameAction.Skill3] = new[] { KeyCode.Alpha3, KeyCode.O },
            [GameAction.Skill4] = new[] { KeyCode.Alpha4, KeyCode.L },
        };

        // Enter là nút chém như game gốc: com.tlgdx.twelvelord.sqaa.a(IZZ)I 0x2611b70 đổi mã 66 (ENTER) thành −5, cùng phím ảo của
        // nút chém (docs/app/events/06-map-mobs.md#phím-enter). Không nằm trong Attack vì ô chữ và hộp thoại cũng dùng Enter.
        public static readonly KeyCode[] AttackEnter = { KeyCode.Return, KeyCode.KeypadEnter };

        // docs/app/hud-windows.md#phím-enter-ở-form-và-hộp-thoại-npc
        /// <summary>Hộp thoại NPC: mũi tên trái/phải đổi nút đang chọn (quy ước bản làm lại 06/12, game gốc chưa đọc).</summary>
        public const KeyCode NpcPrev = KeyCode.LeftArrow, NpcNext = KeyCode.RightArrow;

        // docs/app/battle-skills.md#phím-trong-hộp-kỹ-năng
        /// <summary>Hộp kỹ năng trong trận (<c>com.g.e.sqz.keyDown</c> 0x287d510): ENTER (66) hay SPACE (62) dùng kỹ năng đang chọn
        /// như chạm lại ô đó; Enter bàn phím số (160) không.</summary>
        public static readonly KeyCode[] SkillUse = { KeyCode.Return, KeyCode.Space };

        // docs/app/battle-ui.md#phím-trong-túi-đồ-trận
        /// <summary>Túi đồ trong trận (<c>com.g.e.sqq.keyDown</c> 0x284df20): ENTER (66) gọi <c>sqm.c(sqm)</c> → <c>sqm.d()</c> 0x285d538, dùng món
        /// đang chọn như chạm lại ô đó. Enter bàn phím số (160) và SPACE không được nhận.</summary>
        public static readonly KeyCode[] BagUse = { KeyCode.Return };

        // docs/app/hud-windows.md#phím-enter-ở-pháp-sư
        /// <summary>Cửa sổ Pháp sư (<c>com.g.e.sqjj.keyDown</c> 0x2d74c34): ENTER (66) gọi <c>sqjf.b(sqjf)</c> → <c>sqjf.g()</c> 0x2d9be18, việc của nút
        /// Bắt đầu ở tab đang mở. Enter bàn phím số (160) không được nhận.</summary>
        public static readonly KeyCode[] SmithStart = { KeyCode.Return };

        /// <summary>Phím đổi ô chọn trong hộp kỹ năng (<c>com.g.t.sqex.b(int)</c> 0x38c6b14, giả lập): mũi tên, và bàn phím số
        /// 3 phải, 1 trái, 2 xuống, 5 lên.</summary>
        public static readonly (KeyCode key, SkillGridMove move)[] SkillMoves =
        {
            (KeyCode.RightArrow, SkillGridMove.Right), (KeyCode.Keypad3, SkillGridMove.Right),
            (KeyCode.LeftArrow, SkillGridMove.Left), (KeyCode.Keypad1, SkillGridMove.Left),
            (KeyCode.DownArrow, SkillGridMove.Down), (KeyCode.Keypad2, SkillGridMove.Down),
            (KeyCode.UpArrow, SkillGridMove.Up), (KeyCode.Keypad5, SkillGridMove.Up),
        };

        public const KeyCode Left = KeyCode.LeftArrow, LeftAlt = KeyCode.A;
        public const KeyCode Right = KeyCode.RightArrow, RightAlt = KeyCode.D;
        public const KeyCode Down = KeyCode.DownArrow, DownAlt = KeyCode.S;
        public const KeyCode Up = KeyCode.UpArrow, UpAlt = KeyCode.W;
    }
}
