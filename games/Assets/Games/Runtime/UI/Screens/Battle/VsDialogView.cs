using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using V = Games.Core.Specs.BattleVsSpec;

namespace Games.UI.Screens
{
    sealed class VsDialogView
    {
        readonly RectTransform _root, _top, _bottom, _topContent, _bottomContent;
        readonly int _i3, _i4;
        readonly CharacterRig _rig;
        readonly FxView _mob;
        readonly FxAction _mobIdle;
        readonly bool _mobFlip;
        readonly Image[] _sparks = new Image[BattleSparkSpec.Dx.Length];
        readonly int _sparkX, _sparkY;

        public readonly VsDialogModel Model = new VsDialogModel();

        public VsDialogView(Transform parent, int width, int height, CharacterRecord player, CharacterOptionSet options, BattleTarget target, int mobSheet = -1)
        {
            _i3 = (width - V.PanelW) / 2;
            _i4 = (height - V.DialogH) / 2;
            bool mineTop = target.Button;
            _root = Bu.Node(parent, "Combat Dialog");
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 1);
            _root.anchoredPosition = new Vector2(-width / 2f * Bu.S, 0);
            _top = Panel("Top", true);
            _bottom = Panel("Bottom", false);
            _topContent = Bu.Node(_root, "Top Content");
            _bottomContent = Bu.Node(_root, "Bottom Content");
            RectTransform mine = mineTop ? _topContent : _bottomContent, theirs = mineTop ? _bottomContent : _topContent;
            if (!mineTop) theirs.SetAsLastSibling();

            _rig = Hero(mine, BoxX(mineTop), player, options, mineTop);
            Texts(mine, mineTop, player?.name ?? "", player?.element ?? -1, player?.level ?? 1, null);
            (_mob, _mobIdle) = Mob(theirs, BoxX(!mineTop), target, mobSheet);
            _mobFlip = !mineTop;
            Texts(theirs, !mineTop, target.Name, target.Element, target.Level, V.Iq + BattleIq.Name(target.Iq));

            _sparkX = (width - V.MidSize) / 2 + V.MidSize / 2;
            _sparkY = _i4 + V.MidDrop + V.MidSize / 2;
            for (int i = 0; i < _sparks.Length; i++)
                _sparks[i] = Bu.Sprite(_root, "Spark " + i, null, 0, 0, BattleSparkSpec.Size, BattleSparkSpec.Size);
            Present();
        }

        static int BoxX(bool top) => top ? V.PortraitInset : V.OpponentPortraitX;

        RectTransform Panel(string name, bool top)
        {
            RectTransform p = Bu.Node(_root, name, 0, 0, V.PanelW, V.PanelH);
            Bu.Nine(p, "Panel", BattleViewSpec.Vs.Panel, BattleViewSpec.Vs.PanelSlice, 0, 0, V.PanelW, V.PanelH);
            Sprite dragon = Bu.Art != null ? Bu.Art.Region(BattleViewSpec.Vs.Dragon, new Rect(V.DragonX, V.DragonY, V.DragonW, V.DragonH)) : null;
            Image d = Bu.Sprite(p, "Dragon", dragon, 0, 0, V.DragonW, V.DragonH);
            float bottom = V.PortraitInset + V.PortraitH - V.DragonLift;
            float left = top ? V.PanelW - V.DragonInsetX - V.DragonW : V.DragonInsetX;
            Bu.Center(d.rectTransform, left + V.DragonW / 2f, bottom - V.DragonH / 2f, V.DragonW, V.DragonH);
            if (top) d.rectTransform.localScale = new Vector3(-1, 1, 1);
            return p;
        }

        static CharacterRig Hero(RectTransform content, int boxX, CharacterRecord player, CharacterOptionSet options, bool facingRight)
        {
            CharacterSheets sheets = CharacterSheets.Load();
            if (sheets == null || player == null) return null;
            int frameW = (int)(SpriteSpec.CanvasWidth * MapViewSpec.PictureScale), frameH = (int)(SpriteSpec.CanvasHeight * MapViewSpec.PictureScale);
            int x = boxX + V.PortraitW / 2 + V.PortraitShift - frameW / 2;
            int y = V.PortraitInset + V.PortraitH / 2 - frameH / 2;
            Vector2 foot = facingRight ? MapViewSpec.Anchor.Right : MapViewSpec.Anchor.Left;
            RectTransform at = Bu.Node(content, "Hero", x + foot.x * MapViewSpec.PictureScale, y + foot.y * MapViewSpec.PictureScale);
            var rig = new CharacterRig(at, sheets, MapViewSpec.PictureScale * Bu.S);
            rig.SetAnchor(MapViewSpec.Anchor.Left, MapViewSpec.Anchor.Right);
            rig.FacingRight = facingRight;
            CharacterOptionSet set = options ?? CharacterOptionSet.Default();
            CharacterLook look = CharacterRig.Look(player, set);
            look.Wing = WingSpec.None;
            rig.Show(look, set.Get(CharacterOptionSet.HairColor, player.appearance.hairTint), set.Get(CharacterOptionSet.Skin, player.appearance.skin));
            rig.Play(CharacterRigSpec.Stand, MotionSpec.Stand);
            return rig;
        }

        static (FxView, FxAction) Mob(RectTransform content, int boxX, BattleTarget target, int mobSheet)
        {
            MapEntityArt art = MapEntityArt.Load();
            if (art == null) return (null, null);
            int sheet = (mobSheet > 0 ? mobSheet : target.Sprite) + MapEntityViewSpec.Mob.WalkSheetOffset;
            FxSheet fx = art.Fx(sheet);
            if (fx == null) fx = art.Fx(sheet = MobLabel.BlobSheet(target.Element));
            FxAction idle = fx?.Action(0);
            if (idle == null) return (null, null);
            int w = idle.Width / 2, h = idle.Height / 2;
            var view = new FxView("Mob", content, fx, art.Picture(sheet), Bu.S);
            view.Place(boxX + V.PortraitW / 2 + V.PortraitShift - w / 2, V.PortraitInset + V.PortraitH / 2 - h / 2 + MobSpec.Label.SpriteDrop);
            return (view, idle);
        }

        static void Texts(RectTransform content, bool left, string name, int element, int level, string third)
        {
            int top = V.PortraitInset + V.TextTop;
            int edge = left ? V.PortraitInset + V.PortraitW + V.TextGap : V.OpponentPortraitX - V.TextGap;
            int iconX = left ? edge : edge - V.IconSize;
            int nameX = left ? edge + V.IconSize + V.IconGap : edge - V.IconSize - V.IconGap;
            int icon = element >= 0 ? element >> 1 : -1;
            if (icon >= 0 && icon < HudCommonSpec.ElementCells && Hu.Art != null && Hu.Art.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, icon) is Sprite cell)
                Bu.Sprite(content, "Element", cell, iconX, top + (V.NameLine - V.IconSize) / 2, V.IconSize, V.IconSize);
            Line(content, "Name", TextMeasure.Shorten(name, Bu.Body, V.NameFont, V.NameWidth), V.NameFont, left, nameX, top);
            Line(content, "Level", V.Level + level, V.LevelFont, left, edge, top + V.NameLine);
            if (third != null) Line(content, "Iq", third, V.LevelFont, left, edge, top + V.NameLine + V.LevelLine);
        }

        static void Line(RectTransform content, string name, string text, int size, bool left, int x, int y)
        {
            float w = V.NameWidth * 2, h = size + V.TextTop;
            Text t = Bu.Txt(content, name, text, size, BattleViewSpec.Vs.Ink, left ? TextAnchor.UpperLeft : TextAnchor.UpperRight,
                left ? x : x - w, y - CharacterLabelSpec.TextRaise, w, h, Bu.Body);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        public RectTransform Root => _root;

        public void Step() => Model.Step();

        public void Present()
        {
            int off = Model.Offset;
            float topX = _i3 - 2 * V.Slide + off, bottomX = _i3 + 2 * V.Slide - off, bottomY = _i4 + V.OpponentDrop;
            Bu.At(_top, topX, _i4);
            Bu.At(_topContent, topX, _i4);
            Bu.At(_bottom, bottomX, bottomY);
            Bu.At(_bottomContent, bottomX, bottomY);
            if (_mob != null) _mob.Show(_mobIdle, _mobIdle.StepAt(Model.Ticks), _mobFlip);
            VsSpark s = Model.Spark;
            Sprite cell = Bu.Art != null ? Bu.Art.Cell(BattleViewSpec.Vs.Spark, BattleSparkSpec.Frames, 1, s.Frame, 0) : null;
            for (int i = 0; i < _sparks.Length; i++)
            {
                bool on = i < s.Count && cell != null;
                _sparks[i].enabled = on;
                if (!on) continue;
                (int dx, int dy) = s.Offset(i);
                _sparks[i].sprite = cell;
                Bu.Center(_sparks[i].rectTransform, _sparkX + dx, _sparkY + dy, BattleSparkSpec.Size, BattleSparkSpec.Size);
            }
            _root.gameObject.SetActive(!Model.Closed);
        }

        public void Destroy() => Object.Destroy(_root.gameObject);
    }
}
