using System.Collections.Generic;
using Games.Core.Specs;
using TreeLine = Games.Core.Specs.SkillTreeSpec.Line;

namespace Games.Core.Skills
{
    public readonly struct DetailLine
    {
        public readonly string Text;
        public readonly int Font, Color, Gap;

        public DetailLine(string text, int font, int color, int gap = 0)
        {
            Text = text; Font = font; Color = color; Gap = gap;
        }

        public int Height => TreeLine.Height[Font];
        public int Size => TreeLine.FontSize[Font];
    }

    // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
    public sealed class SkillTabState
    {
        public int Selected { get; private set; } = SkillTreeSpec.Tab.NoSelection;
        public bool UpgradeShown { get; private set; }

        public void Enter()
        {
            Selected = SkillTreeSpec.Tab.NoSelection;
            UpgradeShown = false;
        }

        public void Pick(int slot, IReadOnlyList<SkillDef> tree, int[] levels)
        {
            Selected = slot;
            UpgradeShown = SkillRules.ShowUpgrade(slot, tree, levels);
        }
    }
}
