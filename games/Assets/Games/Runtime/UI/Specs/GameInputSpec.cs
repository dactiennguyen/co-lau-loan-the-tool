using System.Collections.Generic;
using Games.Controls;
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

        public const KeyCode Left = KeyCode.LeftArrow, LeftAlt = KeyCode.A;
        public const KeyCode Right = KeyCode.RightArrow, RightAlt = KeyCode.D;
        public const KeyCode Down = KeyCode.DownArrow, DownAlt = KeyCode.S;
        public const KeyCode Up = KeyCode.UpArrow, UpAlt = KeyCode.W;
    }
}
