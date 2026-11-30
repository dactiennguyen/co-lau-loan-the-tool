using System;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    [Serializable]
    public sealed class GuideData
    {
        public int version;
        public GuideTab[] tabs = new GuideTab[0];

        [Serializable] public sealed class GuideTab { public string name = ""; public GuideTopic[] topics = new GuideTopic[0]; }
        [Serializable] public sealed class GuideTopic { public string name = "", icon = ""; public GuideBlock[] blocks = new GuideBlock[0]; }
        [Serializable] public sealed class GuideIcon { public string icon = "", label = ""; }
        [Serializable] public sealed class GuideSide { public string heading = "", icon = "", text = ""; }

        [Serializable]
        public sealed class GuideBlock
        {
            public string text = "", figure = "", caption = "";
            public GuideIcon[] icons = new GuideIcon[0];
            public GuideSide[] side = new GuideSide[0];
        }

        static GuideData _loaded;

        public static GuideData Load()
        {
            if (_loaded != null) return _loaded;
            try
            {
                TextAsset t = Resources.Load<TextAsset>(HudGuideSpec.Resource);
                _loaded = t != null ? JsonUtility.FromJson<GuideData>(t.text) : null;
            }
            catch (Exception) { _loaded = null; }
            return _loaded ??= new GuideData();
        }

        public bool Empty => tabs == null || tabs.Length == 0;
    }
}
