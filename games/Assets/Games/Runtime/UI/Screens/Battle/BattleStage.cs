using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed class BattleStage
    {
        readonly SidePanelView[] _panels = new SidePanelView[2];
        readonly FighterView[] _fighters = new FighterView[2];

        public readonly int Width, Height, Cell;
        public readonly BoardView Board;
        public readonly ClockView Clock;
        public readonly ButtonBar Buttons;
        public readonly TurnBannerView TurnBanner, Notice;
        public readonly EffectsLayer Effects;
        public readonly SkillCaster Skills;
        public readonly EndBannerView End;
        public readonly RectTransform Root;

        public BattleStage(RectTransform root, BattleStart start, CharacterRecord look, CharacterOptionSet options, int width, int height, int scalePercent, System.Random rng)
        {
            Root = root;
            Width = width;
            Height = height;
            RectTransform center = Group(root, "Center", 0.5f, -width / 2f);
            RectTransform leftEdge = Group(root, "Left", 0, 0);
            RectTransform rightEdge = Group(root, "Right", 1, -width);
            root = center;
            Vector2 bg = Bu.Art != null ? Bu.Art.Size(BattleViewSpec.Background) : new Vector2(width, height);
            Bu.Img(root, "Background", BattleViewSpec.Background, (width - bg.x) / 2, height - bg.y, bg.x, bg.y);
            Cell = BattleGeometry.Cell(width, height, scalePercent);
            (int bx, int by) = BattleGeometry.Origin(width, height, Cell);
            Board = new BoardView(root, bx, by, Cell);
            (int left, int right, int top) = BattleGeometry.Panels(bx, by, Cell);
            _panels[0] = new SidePanelView(root, left, top, false, start.Player);
            _panels[1] = new SidePanelView(root, right, top, true, start.Opponent);
            (int cx, int cy) = BattleGeometry.BannerCenter(width, height);
            Notice = new TurnBannerView(root, "Notice", cx, cy);
            TurnBanner = new TurnBannerView(root, "Turn Banner", cx, cy);
            RectTransform fighters = Bu.Node(root, "Fighters");
            (int px, int py) = BattleGeometry.Spot(BattleViewSpec.FighterSlotPlayer, width, height, Cell);
            (int ox, int oy) = BattleGeometry.Spot(BattleViewSpec.FighterSlotOpponent, width, height, Cell);
            _fighters[0] = new FighterView(fighters, start.Player, px, py, false, look, options);
            _fighters[1] = new FighterView(fighters, start.Opponent, ox, oy, true, null, options);
            Effects = new EffectsLayer(root, rng);
            Skills = new SkillCaster(root, this, rng);
            Clock = new ClockView(root, width / 2f, by - BattleViewSpec.Open.ClockRaise);
            End = new EndBannerView(root, cx, cy);
            Buttons = new ButtonBar(leftEdge, rightEdge, width);
            Buttons.SetLeave(false);
        }

        static RectTransform Group(RectTransform root, string name, float anchorX, float shift)
        {
            RectTransform g = UiKit.Node(name, root);
            g.anchorMin = g.anchorMax = new Vector2(anchorX, 1);
            g.pivot = new Vector2(0, 1);
            g.sizeDelta = Vector2.zero;
            g.anchoredPosition = new Vector2(shift * Bu.S, 0);
            return g;
        }

        public SidePanelView Panel(int side) => _panels[side];
        public FighterView Fighter(int side) => _fighters[side];

        public (float x, float y) CrystalTarget(int side, int kind)
        {
            SidePanelView own = _panels[side], other = _panels[1 - side];
            return kind switch
            {
                0 => other.HpBar,
                1 => own.HpBar,
                2 => own.ManaBar,
                3 => own.PowerBar,
                _ => own.Badge,
            };
        }

        public void Step()
        {
            Board.Step();
            foreach (SidePanelView p in _panels) p.Step();
            foreach (FighterView f in _fighters) f.Step();
            if (_fighters[1].Leading) _fighters[1].ToFront();
            else _fighters[0].ToFront();
            Effects.Step();
            Skills.Step();
            TurnBanner.Step();
            Notice.Step();
            End.Step();
        }

        public void Present(float alpha)
        {
            Board.Present(alpha);
            foreach (SidePanelView p in _panels) p.Present();
            Effects.Present();
            Skills.Present();
            TurnBanner.Present(alpha);
            Notice.Present(alpha);
            Clock.Present();
            End.Present();
        }
    }
}
