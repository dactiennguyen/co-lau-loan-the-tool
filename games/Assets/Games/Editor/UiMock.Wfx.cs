using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        static readonly int[] WfxLevels = { 3, 6, 10, 13, 15, 16 };
        static readonly int[] BlazeSheets = { 89800, 89500, 89400, 88900, 89600, 89700 };
        static readonly int[] WfxElements = { 1, 2, 4 };
        const double WfxStarSeconds = 98.7;
        const string WfxLook = "+weapon=83100+hat=97400+cloth=77400+gender=1+face=1+haircolor=1";
        const string WfxWorld = "M24+tag=0";
        const string WfxAttackWorld = "M1+cx=0+cy=604+x=240+y=672";

        public static string[] WfxScreens()
        {
            var list = new List<string>();
            foreach (int level in WfxLevels)
                foreach (int element in WfxElements) list.Add($"wfx:{level}:{element}");
            foreach (int level in new[] { 6, 15, 16 })
                foreach (int element in WfxElements) list.Add($"wfx-attack:4:{level}:{element}");
            return list.ToArray();
        }

        const string BlazeBack = "Assets/GameAssets/battle/scenes/Arena.jpg";
        const int BlazeSwingTick = 25, BlazeColumns = 6;
        static RectTransform _blazeStage;
        static string _blazeLine;
        static readonly List<CharacterRig> _blazeRigs = new List<CharacterRig>();

        /// <summary>Cho các cảnh <c>wfx-line:&lt;tấm | all&gt;:&lt;hệ&gt;:&lt;tick&gt;[:&lt;cánh&gt;]</c> liền nhau: hàng nhân vật +16…+20 (hay sáu
        /// vũ khí 151 ở +20), chém ở tick 25 của vòng 60 tick. Gọi tick tăng dần thì ghép thành phim được.</summary>
        static bool WfxLine(GameApp app, string[] parts)
        {
            if (parts.Length < 4 || !int.TryParse(parts[2], out int element) || !int.TryParse(parts[3], out int tick)) return false;
            int wing = parts.Length > 4 && int.TryParse(parts[4], out int w) ? w : 0;
            bool all = parts[1] == "all";
            if (!all && !int.TryParse(parts[1], out _)) return false;
            string line = parts[1] + ":" + element + ":" + wing;
            GameClock.Freeze((tick + 0.5) * WeaponBlazeSpec.TickSeconds);
            if (line != _blazeLine || _blazeStage == null)
            {
                _blazeLine = line;
                if (_blazeStage != null) UnityEngine.Object.DestroyImmediate(_blazeStage.gameObject);
                _blazeRigs.Clear();
                _blazeStage = UiKit.Node("BlazeLine", (RectTransform)app.GetComponentInChildren<Canvas>().transform);
                UiKit.Stretch(_blazeStage);
                RawImage back = new GameObject("Back", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                back.rectTransform.SetParent(_blazeStage, false);
                UiKit.Stretch(back.rectTransform);
                back.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(BlazeBack);
                int count = all ? BlazeSheets.Length : 5;
                for (int i = 0; i < count; i++)
                {
                    RectTransform at = UiKit.Node("At" + i, _blazeStage);
                    at.anchorMin = at.anchorMax = new Vector2((i + .72f) / BlazeColumns, .24f);
                    at.sizeDelta = Vector2.zero;
                    var rig = new CharacterRig(at, CharacterSheets.Load(), MapViewSpec.PictureScale * HudStageSpec.Scale);
                    rig.Show(new CharacterLook
                    {
                        Hair = 50100, Face = 60300, Hat = 94900, Clothing = 74900, Weapon = all ? BlazeSheets[i] : int.Parse(parts[1]),
                        WeaponLevel = all ? 20 : 16 + i, WeaponElement = element, Wing = wing, Winged = wing != 0,
                    }, null, null);
                    _blazeRigs.Add(rig);
                }
            }
            int loop = tick % WeaponBlazeSpec.LoopTicks, swing = loop - BlazeSwingTick;
            bool slash = swing >= 0 && swing < MotionSpec.AttackSteps.Count;
            foreach (CharacterRig rig in _blazeRigs)
                rig.Hold(slash ? MotionSpec.SlashMotion : MotionSpec.StandMotion,
                    slash ? MotionSpec.AttackSteps[swing] : MotionSpec.Stand[loop % MotionSpec.Stand.Count]);
            return true;
        }

        static async Task<bool> WfxAt(GameApp app, LocalAuthService auth, string name)
        {
            string[] parts = name.Split(':');
            if (parts[0] == "wfx-line") return WfxLine(app, parts);
            bool attack = parts[0] == "wfx-attack";
            if (parts[0] != "wfx" && !attack) return false;
            int at = attack ? 2 : 1, ticks = 0;
            if (parts.Length != at + 2 || (attack && !int.TryParse(parts[1], out ticks))
                || !int.TryParse(parts[at], out int level) || !int.TryParse(parts[at + 1], out int element)) return false;
            GameClock.Freeze(WfxStarSeconds);
            string look = WfxLook + $"+plus={level}+wel={element}";
            await WorldAt(app, auth, (attack ? WfxAttackWorld : WfxWorld) + look);
            await Task.Delay(100);
            if (attack && !WorldPoses.Attack(app.Get<WorldScreen>(), ticks)) throw new InvalidOperationException("Không chém được (nhân vật không đứng trên đất?)");
            return true;
        }
    }
}
