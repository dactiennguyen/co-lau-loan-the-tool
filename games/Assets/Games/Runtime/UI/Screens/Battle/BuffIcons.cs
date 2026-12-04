using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using UnityEngine;
using IconsFx = Games.Core.Battle.Presentation.SkillFxSpec.Icons;

namespace Games.UI.Screens
{
    sealed class BuffIcons
    {
        readonly RectTransform _root;
        readonly BattleStage _stage;
        readonly BuffRow[] _rows = { new BuffRow(), new BuffRow() };
        readonly List<SheetView>[] _views = { new List<SheetView>(), new List<SheetView>() };

        public BuffIcons(RectTransform root, BattleStage stage)
        {
            _root = root;
            _stage = stage;
        }

        public BuffRow Row(int side) => _rows[side];

        // docs/app/battle-skills.md#biểu-tượng-tănggiảm-chỉ-số-sqop
        public void Add(int side, int type, bool up)
        {
            _rows[side].Add(type, up);
            BattleSound.Play(up ? IconsFx.UpSound : IconsFx.DownSound);
        }

        public void Remove(int side, int type, bool up) => _rows[side].Remove(type, up);

        public void Step()
        {
            foreach (BuffRow r in _rows) r.Step();
        }

        public void Present()
        {
            for (int side = 0; side < 2; side++)
            {
                List<BuffRow.Icon> icons = _rows[side].Icons;
                List<SheetView> views = _views[side];
                while (views.Count < icons.Count) views.Add(new SheetView(_root, "Icon " + side, IconsFx.Sheet, SkillFxSpec.SheetDivisor));
                (float bx, float by, float bw, float _) = _stage.Fighter(side).Box;
                for (int k = 0; k < views.Count; k++)
                {
                    if (k >= icons.Count || !icons[k].Visible)
                    {
                        views[k].Hide();
                        continue;
                    }
                    (int x, int y) = BuffRow.Place(side, k, icons.Count, (int)bx, (int)by, (int)bw, icons[k].Bob);
                    views[k].Show(icons[k].Action, 0, x, y, false, SkillFxSpec.AnchorTopLeft);
                }
            }
        }
    }
}
