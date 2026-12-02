using Games.Core.Skills;
using Games.Core.Specs;
using UnityEngine;

namespace Games.UI
{
    public static class SkillTreeData
    {
        static SkillTree _tree;

        public static SkillTree Tree
        {
            get
            {
                if (_tree != null) return _tree;
                TextAsset t = Resources.Load<TextAsset>(SkillTreeSpec.Resource);
                _tree = SkillTree.Parse(t != null ? t.text : "");
                return _tree;
            }
        }
    }
}
