using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using V = Games.Core.Specs.BattleVsSpec;

namespace Games.UI.Screens
{
    sealed class VsDialogView
    {
        readonly RectTransform _root, _player, _opponent;
        readonly int _i3, _i4;
        readonly CharacterRig _rig;
        readonly FxView _mob;
        readonly FxAction _mobIdle;
        readonly Image _spark;

        public readonly VsDialogModel Model = new VsDialogModel();

        public VsDialogView(Transform parent, int width, int height, CharacterRecord player, CharacterOptionSet options, BattleTarget target)
        {
            _i3 = (width - V.PanelW) / 2;
            _i4 = (height - V.DialogH) / 2;
            _root = Bu.Node(parent, "Combat Dialog");
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 1);
            _root.anchoredPosition = new Vector2(-width / 2f * Bu.S, 0);
            _player = Panel("Player", true, player?.name ?? "", player?.level ?? 1, null);
            _opponent = Panel("Opponent", false, target.Name, target.Level, V.Iq + BattleIq.Name(target.Iq));

            RectTransform playerBox = Bu.Node(_player, "Portrait", V.PortraitInset, V.PortraitInset, V.PortraitW, V.PortraitH);
            CharacterSheets sheets = CharacterSheets.Load();
            if (sheets != null && player != null)
            {
                RectTransform feet = Bu.Node(playerBox, "Feet", V.PortraitW / 2f, V.PortraitH);
                _rig = new CharacterRig(feet, sheets, MapViewSpec.PictureScale * Bu.S) { FacingRight = true };
                _rig.SetAnchor(MapViewSpec.Anchor.Left, MapViewSpec.Anchor.Right);
                _rig.Show(player, options ?? CharacterOptionSet.Default());
                _rig.Play(CharacterRigSpec.Stand, MotionSpec.Stand);
            }
            RectTransform mobBox = Bu.Node(_opponent, "Portrait", V.OpponentPortraitX, V.PortraitInset, V.PortraitW, V.PortraitH);
            MapEntityArt art = MapEntityArt.Load();
            FxSheet fx = art != null ? art.Fx(target.Sprite) : null;
            _mobIdle = fx?.Action(0);
            if (_mobIdle != null)
            {
                _mob = new FxView("Mob", mobBox, fx, art.Picture(target.Sprite), Bu.S);
                float w = _mobIdle.Width * FxViewSpec.PixelScale, h = _mobIdle.Height * FxViewSpec.PixelScale;
                _mob.Root.anchoredPosition = new Vector2(V.PortraitW / 2f - w / 2, -(V.PortraitH - V.PortraitFoot - h)) * Bu.S;
            }
            float mid = (width - V.MidSize) / 2f;
            _spark = Bu.Sprite(_root, "Spark", null, mid + V.MidSize / 2f - V.SparkSize / 2f, _i4 + V.MidDrop + V.MidSize / 2f - V.SparkSize / 2f, V.SparkSize, V.SparkSize);
            Present();
        }

        RectTransform Panel(string name, bool mine, string title, int level, string iq)
        {
            RectTransform p = Bu.Node(_root, name, 0, 0, V.PanelW, V.PanelH);
            Bu.Nine(p, "Panel", BattleViewSpec.Vs.Panel, BattleViewSpec.Vs.PanelSlice, 0, 0, V.PanelW, V.PanelH);
            Sprite dragon = Bu.Art != null ? Bu.Art.Region(BattleViewSpec.Vs.Dragon, new Rect(V.DragonX, V.DragonY, V.DragonW, V.DragonH)) : null;
            float dx = mine ? V.PanelW - V.DragonInsetX - V.DragonW : V.DragonInsetX;
            Image d = Bu.Sprite(p, "Dragon", dragon, dx, V.PanelH - V.DragonInsetY - V.DragonH, V.DragonW, V.DragonH);
            if (mine) d.rectTransform.localScale = new Vector3(-1, 1, 1);
            if (mine) d.rectTransform.pivot = new Vector2(1, 1);
            if (mine) Bu.At(d.rectTransform, dx, V.PanelH - V.DragonInsetY - V.DragonH);
            float textX = mine ? V.PortraitInset * 2 + V.PortraitW : V.PortraitInset * 4;
            Text t = Bu.Txt(p, "Name", title, V.NameFont, Color.white, TextAnchor.UpperLeft, textX, BattleViewSpec.Vs.NameTop, V.NameWidth * 2, V.NameFont + 6, Bu.Body, 1);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            Bu.Txt(p, "Level", V.Level + level, V.LevelFont, Color.white, TextAnchor.UpperLeft, textX, BattleViewSpec.Vs.LevelTop, V.NameWidth * 2, V.LevelFont + 6, Bu.Body, 1);
            if (iq != null) Bu.Txt(p, "Iq", iq, V.LevelFont, Color.white, TextAnchor.UpperLeft, textX, BattleViewSpec.Vs.IqTop, V.NameWidth * 2, V.LevelFont + 6, Bu.Body, 1);
            return p;
        }

        public RectTransform Root => _root;

        public void Step() => Model.Step();

        public void Present()
        {
            int off = Model.Offset;
            Bu.At(_player, _i3 - 2 * V.Slide + off, _i4);
            Bu.At(_opponent, _i3 + 2 * V.Slide - off, _i4 + V.OpponentDrop);
            if (_mob != null) _mob.Show(_mobIdle, _mobIdle.StepAt(Model.Ticks), false);
            int frame = Mathf.Min(V.SparkFrames - 1, (Model.Ticks + 1) / 2);
            _spark.sprite = Bu.Art != null ? Bu.Art.Cell(BattleViewSpec.Vs.Spark, V.SparkFrames, 1, frame, 0) : null;
            _spark.enabled = _spark.sprite != null;
            _spark.color = Color.white;
            _root.gameObject.SetActive(!Model.Closed);
        }

        public void Destroy() => Object.Destroy(_root.gameObject);
    }
}
