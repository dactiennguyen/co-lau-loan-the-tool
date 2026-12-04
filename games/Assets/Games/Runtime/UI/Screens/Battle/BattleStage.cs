using System;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class BattleStage
    {
        readonly SidePanelView[] _panels = new SidePanelView[2];
        readonly FighterView[] _fighters = new FighterView[2];
        readonly RectTransform _center, _rightEdge;
        readonly Image _background;
        int _scale, _notice;
        float _inset;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int Cell { get; private set; }
        public readonly BoardView Board;
        public readonly ClockView Clock;
        public readonly ButtonBar Buttons;
        public readonly TurnBannerView TurnBanner, Notice;
        public readonly EffectsLayer Effects;
        public readonly SkillCaster Skills;
        public readonly EndBannerView End;
        public readonly BattleBubbleView Chat;
        public readonly RectTransform Root;
        public readonly BarHold Hold = new BarHold();
        public readonly HitCount Count = new HitCount();
        public int MoveFlag;
        public readonly SparkPool Sparks, ManaSparks;
        public readonly ScreenShake Shake = new ScreenShake();
        public readonly CritVibration Rumble = new CritVibration();
        public readonly StepPacer Pacer = new StepPacer();
        public int Steps { get; private set; }
        public int LastSteps { get; private set; }

        // docs/app/battle-fighters.md#chuỗi-xung-rung-máy
        public static Action<int, int> Vibrate = (ms, amplitude) =>
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidHaptics.Vibrate(ms, amplitude, BattleFighterSpec.Shake.VibrateFallback);
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        };

        public BattleStage(RectTransform root, BattleStart start, CharacterRecord look, CharacterOptionSet options, int width, int height, int scalePercent,
            System.Random rng, float safeInset = 0)
        {
            Root = root;
            Width = width;
            Height = height;
            _scale = scalePercent;
            _inset = safeInset;
            _center = Group(root, "Center", 0.5f, -width / 2f);
            RectTransform leftEdge = Group(root, "Left", 0, 0);
            _rightEdge = Group(root, "Right", 1, -width);
            root = _center;
            _background = Bu.Img(root, "Background", BattleViewSpec.Background, 0, 0);
            Cell = BattleGeometry.Cell(width, height, scalePercent, Mathf.RoundToInt(safeInset));
            (int bx, int by) = BattleGeometry.Origin(width, height, Cell);
            Board = new BoardView(root, bx, by, Cell, BattleGeometry.FramePad(width, height, Cell));
            _panels[0] = new SidePanelView(root, 0, 0, false, start.Player);
            _panels[1] = new SidePanelView(root, 0, 0, true, start.Opponent);
            if (start.Kind == RemoteBattleSpec.TimedKind) _panels[1].UseTimeBar();
            RectTransform fighters = Bu.Node(root, "Fighters");
            (int px, int py) = BattleGeometry.Spot(BattleViewSpec.FighterSlotPlayer, width, height, Cell);
            (int ox, int oy) = BattleGeometry.Spot(BattleViewSpec.FighterSlotOpponent, width, height, Cell);
            _fighters[0] = new FighterView(fighters, start.Player, px, py, false, look, options, rng);
            _fighters[1] = new FighterView(fighters, start.Opponent, ox, oy, true, start.Opponent.IsMob ? null : start.Opponent.Look, options, rng);
            foreach (FighterView f in _fighters) f.Motion.Heavy += OnHeavy;
            Rumble.Pulse += (ms, amplitude) => Vibrate?.Invoke(ms, amplitude);
            Sparks = new SparkPool(root, "Hit Sparks", BattleFighterSpec.Spark.Pool, BattleFighterSpec.Spark.Action, rng);
            ManaSparks = new SparkPool(root, "Mana Sparks", BattleFighterSpec.ManaSpark.Pool, BattleFighterSpec.ManaSpark.Action, rng);
            RectTransform icons = Bu.Node(root, "Buff Icons");
            Notice = new TurnBannerView(root, "Notice");
            TurnBanner = new TurnBannerView(root, "Turn Banner");
            Effects = new EffectsLayer(root, rng);
            Skills = new SkillCaster(root, this, rng, icons);
            Clock = new ClockView(root, 0, 0);
            Chat = new BattleBubbleView(root);
            Effects.Numbers.SetAsLastSibling();
            End = new EndBannerView(root, 0, 0);
            Buttons = new ButtonBar(leftEdge, _rightEdge, width, height, start.AutoFight, safeInset);
            Buttons.SetKind(start.Kind);
            Layout(width, height, scalePercent, safeInset);
        }

        public RectTransform Center => _center;

        // docs/app/battle-fighters.md#rung-màn-khi-đòn-nặng
        public static Vector2 CenterAt(int width) => new Vector2(-width / 2f * Bu.S, 0);

        public bool Stale(int width, int height, int scalePercent, float safeInset) =>
            width != Width || height != Height || scalePercent != _scale || !Mathf.Approximately(safeInset, _inset) || HudPrefs.NoticeScale != _notice;

        public void Layout(int width, int height, int scalePercent, float safeInset = 0)
        {
            Width = width;
            Height = height;
            _scale = scalePercent;
            _inset = safeInset;
            _center.anchoredPosition = CenterAt(width);
            _rightEdge.anchoredPosition = new Vector2(-width * Bu.S, 0);
            Vector2 art = Bu.Art != null ? Bu.Art.Size(BattleViewSpec.Background) : new Vector2(width, height);
            (float gx, float gy, float gw, float gh) = BattleGeometry.Cover(width, height, art.x, art.y);
            Bu.Box(_background.rectTransform, gx, gy, gw, gh);
            Cell = BattleGeometry.Cell(width, height, scalePercent, Mathf.RoundToInt(safeInset));
            (int bx, int by) = BattleGeometry.Origin(width, height, Cell);
            Board.Layout(bx, by, Cell, BattleGeometry.FramePad(width, height, Cell));
            (int left, int right, int top) = BattleGeometry.Panels(bx, by, Cell);
            _panels[0].Move(left, top);
            _panels[1].Move(right, top);
            for (int side = 0; side < 2; side++)
            {
                (int fx, int fy) = BattleGeometry.Spot(side == 0 ? BattleViewSpec.FighterSlotPlayer : BattleViewSpec.FighterSlotOpponent, width, height, Cell);
                _fighters[side].Rehome(fx, fy);
            }
            (int ccx, int ccy) = BattleGeometry.BoardCenter(bx, by, Cell);
            _notice = HudPrefs.NoticeScale;
            float notice = BattleGeometry.NoticeScale(_notice);
            Notice.Move(ccx, ccy, Cell, notice, BattleBoardSpec.Grid * Cell);
            TurnBanner.Move(ccx, ccy, Cell, notice, BattleBoardSpec.Grid * Cell);
            (int kx, int ky) = BattleGeometry.Clock(height, bx, by, Cell);
            Clock.Move(kx, ky);
            (int ex, int ey) = BattleGeometry.BannerCenter(width, height);
            End.Move(ex, ey);
            Buttons.Layout(width, height, safeInset);
            FighterMotion me = _fighters[0].Motion, them = _fighters[1].Motion;
            Chat.Move(me.HomeX, me.HomeY - me.H, them.HomeX, them.W, width);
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

        public GemTarget TargetOf(int side, int kind)
        {
            SidePanelView own = _panels[side];
            (float x, float y, float w, float h) box = _fighters[kind == 0 ? 1 - side : side].Box;
            return kind switch
            {
                1 => own.HpTarget,
                2 => own.ManaTarget,
                3 => own.PowerTarget,
                _ => GemTarget.Fighter((int)box.x, (int)box.y, (int)box.w, (int)box.h),
            };
        }

        public void Struck(int side, int hits, int ticks, bool rush = false)
        {
            Count.Struck(hits, rush);
            Sparks.Spawn(_panels[side].HpEdge, hits - BattleFighterSpec.Spark.Trim, BattleFighterSpec.Spark.Count);
            Hold.Struck(side, ticks);
        }

        public int ManaBurst(int side) => ManaSparks.Spawn(_panels[side].ManaEdge, BattleFighterSpec.ManaSpark.Wait, BattleFighterSpec.ManaSpark.Pool);

        // docs/app/battle-screen.md#nhịp-bước-của-hình-sqjv
        public void Step(bool pacedPieces = false)
        {
            Shake.Step();
            Rumble.Step();
            _center.anchoredPosition = CenterAt(Width) + new Vector2(Shake.X * Bu.S, -Shake.Y * Bu.S);
            LastSteps = Pacer.Next();
            int pieceSteps = pacedPieces ? LastSteps : 1;
            for (int i = 0; i < pieceSteps; i++) Board.StepPieces();
            Board.StepMarks();
            Effects.StepTick();
            Skills.Icons.Step();
            for (int i = 0; i < LastSteps; i++) Advance();
            if (_fighters[1].Leading) _fighters[1].ToFront();
            else _fighters[0].ToFront();
            TurnBanner.Step();
            Notice.Step();
            Chat.Step();
        }

        public void Advance()
        {
            Steps++;
            Effects.Step();
            Skills.Step();
            foreach (FighterView f in _fighters) f.Step();
            if (Count.Step()) React(_fighters[Hold.Side].Motion);
            for (int side = 0; side < _panels.Length; side++)
            {
                _panels[side].Blink();
                if (!Hold.Consume(side)) _panels[side].Step();
            }
            Sparks.Step();
            ManaSparks.Step();
            End.Step();
        }

        void OnHeavy()
        {
            Shake.Start();
            if (HudPrefs.CritVibrate) Rumble.Start();
        }

        void React(FighterMotion struck)
        {
            if (struck.State != BattleFighterSpec.Hurt) struck.Hit(MoveFlag == BattleFighterSpec.Flags.Miss, MoveFlag == BattleFighterSpec.Flags.Block);
        }

        // docs/app/battle-screen.md#nền
        public void TintBackground(int rgb)
        {
            if (_background.sprite == null) return;
            _background.color = rgb < 0 ? Color.white : (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        public void Present(float alpha)
        {
            TintBackground(DayNight.BackdropTint(GameClock.UtcNowMs, HudPrefs.TimeOfDay, true));
            Board.Present(alpha);
            foreach (SidePanelView p in _panels) p.Present();
            Sparks.Present();
            ManaSparks.Present();
            Effects.Present();
            Skills.Present();
            TurnBanner.Present(alpha);
            Notice.Present(alpha);
            Clock.Present();
            Chat.Present();
            End.Present();
        }
    }
}
