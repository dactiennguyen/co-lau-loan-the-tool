using System;
using Games.Core.Ai;
using Games.Core.Auth;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Trials;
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
        readonly bool _tinted;
        readonly RectTransform _panelFill;
        readonly System.Collections.Generic.List<Image> _tiles = new System.Collections.Generic.List<Image>();
        Image _stripMid, _stripLeft, _stripRight;
        readonly bool _portrait;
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
        /// <summary>Tuyệt chiêu của sứ quân; null khi không phải trận Thập Nhị Ải.</summary>
        public readonly BattleTrialView Trial;
        /// <summary>Hiệu ứng của sứ quân trong trận tháp; null: trận khác.</summary>
        public readonly BattleBossView Boss;
        readonly BattleStart _start;
        public readonly RectTransform Root;
        public readonly BarHold Hold = new BarHold();
        public readonly HitCount Count = new HitCount();
        public int MoveFlag;
        public readonly SparkPool Sparks, ManaSparks;
        public readonly ScreenShake Shake = new ScreenShake();
        public readonly CritVibration Rumble = new CritVibration();
        /// <summary>Đang tua các lượt dồn (<see cref="BattleController.CatchUp"/>): không rung.</summary>
        public bool Quiet;
        public readonly StepPacer Pacer = new StepPacer();
        public int Steps { get; private set; }
        public int LastSteps { get; private set; }

        // docs/app/battle-fighters.md#chuỗi-xung-rung-máy
        /// <summary>Rung máy cho một xung (ms, cường độ); test thay để ghi lại các xung.</summary>
        public Action<int, int> Vibrate = DeviceVibrate;

        static void DeviceVibrate(int ms, int amplitude)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (AndroidPip.Floating) return;
            AndroidHaptics.Vibrate(ms, amplitude, BattleFighterSpec.Shake.VibrateFallback);
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        public BattleStage(RectTransform root, BattleStart start, CharacterRecord look, CharacterOptionSet options, int width, int height, int scalePercent,
            System.Random rng, float safeInset = 0)
        {
            Root = root;
            Width = width;
            Height = height;
            _scale = scalePercent;
            _inset = safeInset;
            _portrait = StageMode.Portrait;
            _center = Group(root, "Center", 0.5f, -width / 2f);
            RectTransform leftEdge = Group(root, "Left", 0, 0);
            _rightEdge = Group(root, "Right", 1, -width);
            root = _center;
            // docs/app/battle-screen.md#nền-theo-bản-đồ-remake
            string scene = start?.Trial != null ? BattleSceneSpec.ForTower(start.Trial.Floor) : BattleSceneSpec.ForMap(start?.Map ?? 0);
            BattleSceneArt art = BattleSceneArt.Load(scene);
            _background = UiKit.SpriteImg(root, "Background", art != null ? art.For(_portrait) : null, 0, 0, 0, 0);
            if (_background.sprite == null) _background.color = BattleSceneSpec.Missing;
            _tinted = BattleSceneSpec.FollowsDayNight(scene);
            if (_portrait)
            {
                _panelFill = UiKit.Node(root, "Panel Fill");
                RectTransform strip = UiKit.Node(root, "Panel Strip");
                _stripMid = UiKit.Img(strip, "Mid", UiArt.Battle, BattleViewSpec.Portrait.StripMid, 0, 0);
                _stripLeft = UiKit.Img(strip, "Left", UiArt.Battle, BattleViewSpec.Portrait.StripEnd, 0, 0);
                _stripRight = UiKit.Img(strip, "Right", UiArt.Battle, BattleViewSpec.Portrait.StripEnd, 0, 0);
                _stripRight.rectTransform.pivot = new Vector2(0.5f, 1);
                _stripRight.rectTransform.localScale = new Vector3(-1, 1, 1);
            }
            Cell = CellFor(width, height, scalePercent, safeInset);
            (int bx, int by) = OriginFor(width, height, Cell);
            RectTransform aura = start?.Trial != null ? UiKit.Node(root, "Aura") : null;
            Board = new BoardView(root, bx, by, Cell, PadFor(width, height, Cell), _portrait, start?.Trial != null);
            _panels[0] = new SidePanelView(root, 0, 0, false, start.Player, _portrait);
            _panels[1] = new SidePanelView(root, 0, 0, true, start.Opponent, _portrait, start.Trial == null);
            if (start.Kind == BattleFlowSpec.TimedKind) _panels[1].UseTimeBar();
            if (start.Trial != null) Trial = new BattleTrialView(root, Board);
            _start = start;
            RectTransform motes = start.Trial != null ? UiKit.Node(root, "Motes") : null, fighters = UiKit.Node(root, "Fighters");
            (int px, int py) = SpotFor(BattleViewSpec.FighterSlotPlayer, width, height, Cell, by);
            (int ox, int oy) = SpotFor(BattleViewSpec.FighterSlotOpponent, width, height, Cell, by);
            // docs/app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6: trên cả hai nhân vật, dưới số sát thương (Effects.Numbers).
            RectTransform throws = UiKit.Node(root, "Mob Throws");
            _fighters[0] = new FighterView(fighters, start.Player, px, py, false, look, options, rng, throws);
            _fighters[1] = new FighterView(fighters, start.Opponent, ox, oy, true, start.Opponent.IsMob ? null : start.Opponent.Look, options, rng, throws);
            foreach (FighterView f in _fighters) f.Motion.Heavy += OnHeavy;
            Rumble.Pulse += (ms, amplitude) => Vibrate?.Invoke(ms, amplitude);
            Sparks = new SparkPool(root, "Hit Sparks", BattleFighterSpec.Spark.Pool, BattleFighterSpec.Spark.Action, rng);
            ManaSparks = new SparkPool(root, "Mana Sparks", BattleFighterSpec.ManaSpark.Pool, BattleFighterSpec.ManaSpark.Action, rng);
            RectTransform icons = UiKit.Node(root, "Buff Icons");
            Notice = new TurnBannerView(root, "Notice");
            TurnBanner = new TurnBannerView(root, "Turn Banner");
            Effects = new EffectsLayer(root, rng);
            Skills = new SkillCaster(root, this, rng, icons);
            Clock = new ClockView(root, 0, 0);
            RectTransform overhead = start.Trial != null ? UiKit.Node(root, "Overhead") : null;
            Chat = new BattleBubbleView(root);
            if (start.Trial != null) Boss = new BattleBossView(aura, motes, overhead, root, start.Opponent, _fighters[1].Motion, _fighters[0].Motion, Chat);
            Effects.Numbers.SetAsLastSibling();
            End = new EndBannerView(root, 0, 0);
            Buttons = new ButtonBar(leftEdge, _rightEdge, width, height, start.AutoFight, safeInset, _portrait);
            _watching = start.Kind == BattleFlowSpec.WatchKind;
            ManaCue = new ManaCue(TrialCharge.Cost(ManaPlan.Cheapest(AutoActions.Learnt(SkillTreeData.Tree, start.Player), start.Player.ManaMax), start.Trial));
            Buttons.SetKind(start.Kind);
            Layout(width, height, scalePercent, safeInset);
        }

        /// <summary>Báo mana của mình: thanh mana chớp mỗi cọc, nháy khi đủ chưởng (docs/app/battle-screen.md#đủ-mana-thanh-mana-nháy).</summary>
        public readonly ManaCue ManaCue;

        // Xem trận người khác: thanh bên trái không phải của mình, không báo mana.
        readonly bool _watching;

        public RectTransform Center => _center;

        public bool Portrait => _portrait;

        int CellFor(int width, int height, int scalePercent, float safeInset) => _portrait
            ? BattlePortrait.Cell(width, height, scalePercent)
            : BattleGeometry.Cell(width, height, scalePercent, Mathf.RoundToInt(safeInset));

        (int x, int y) OriginFor(int width, int height, int u) => _portrait ? BattlePortrait.Origin(width, height, u) : BattleGeometry.Origin(width, height, u);

        int PadFor(int width, int height, int u) => _portrait ? BattlePortrait.FramePad(width, height, u) : BattleGeometry.FramePad(width, height, u);

        (int x, int y) SpotFor(int slot, int width, int height, int u, int boardY) =>
            _portrait ? BattlePortrait.Spot(slot, width, boardY) : BattleGeometry.Spot(slot, width, height, u);

        // docs/remake/portrait-mode.md#trận-đánh
        void LayoutBackdrop(int width, int height, int boardY)
        {
            if (!_portrait)
            {
                // Chỉ dùng tỉ lệ hai cạnh, nên đưa thẳng cỡ điểm ảnh.
                Vector2 art = _background.sprite != null ? _background.sprite.rect.size : new Vector2(width, height);
                (float gx, float gy, float gw, float gh) = BattleGeometry.Cover(width, height, art.x, art.y);
                UiKit.Box(_background.rectTransform, gx, gy, gw, gh);
                return;
            }
            (float x, float y, float size) = BattlePortrait.Backdrop(width, boardY);
            UiKit.Box(_background.rectTransform, x, y, size, size);
            int top = BattlePortrait.PanelTop(boardY), tile = BattleViewSpec.Portrait.Tile, n = 0;
            for (int ty = top; ty < height; ty += tile)
                for (int tx = 0; tx < width; tx += tile, n++)
                {
                    if (n == _tiles.Count) _tiles.Add(UiKit.Img(_panelFill, "Fill", UiArt.Battle, BattleViewSpec.Portrait.PanelFill, 0, 0));
                    _tiles[n].gameObject.SetActive(true);
                    UiKit.Box(_tiles[n].rectTransform, tx, ty, tile, tile);
                }
            for (int i = n; i < _tiles.Count; i++) _tiles[i].gameObject.SetActive(false);
            float sy = top - BattleViewSpec.Portrait.StripLift;
            int endW = BattleViewSpec.Portrait.StripEndW, stripH = BattleViewSpec.Portrait.StripH;
            UiKit.Box(_stripMid.rectTransform, endW, sy, width - 2 * endW, stripH);
            UiKit.Box(_stripLeft.rectTransform, 0, sy, endW, stripH);
            UiKit.Box(_stripRight.rectTransform, width - endW / 2f, sy, endW, stripH);
        }

        // docs/app/battle-fighters.md#rung-màn-khi-đòn-nặng
        public static Vector2 CenterAt(int width) => new Vector2(-width / 2f * HudStageSpec.Scale, 0);

        public bool Stale(int width, int height, int scalePercent, float safeInset) =>
            width != Width || height != Height || scalePercent != _scale || !Mathf.Approximately(safeInset, _inset) || HudPrefs.NoticeScale != _notice;

        public void Layout(int width, int height, int scalePercent, float safeInset = 0)
        {
            Width = width;
            Height = height;
            _scale = scalePercent;
            _inset = safeInset;
            _center.anchoredPosition = CenterAt(width);
            _rightEdge.anchoredPosition = new Vector2(-width * HudStageSpec.Scale, 0);
            Cell = CellFor(width, height, scalePercent, safeInset);
            (int bx, int by) = OriginFor(width, height, Cell);
            LayoutBackdrop(width, height, by);
            Board.Layout(bx, by, Cell, PadFor(width, height, Cell));
            (int left, int right, int top) = _portrait ? BattlePortrait.Panels(width, by) : BattleGeometry.Panels(bx, by, Cell);
            _panels[0].Move(left, top);
            _panels[1].Move(right, top);
            PlaceTrial(left, right, top, SpotFor(BattleViewSpec.FighterSlotOpponent, width, height, Cell, by).y);
            bool beside = BattlePortrait.BarsBesideBoard(width, Cell);
            for (int side = 0; side < 2 && _portrait; side++)
                _panels[side].PlaceBars(beside, BattlePortrait.Bar(side == 1, false, bx, by, Cell), BattlePortrait.Bar(side == 1, true, bx, by, Cell));
            for (int side = 0; side < 2; side++)
            {
                (int fx, int fy) = SpotFor(side == 0 ? BattleViewSpec.FighterSlotPlayer : BattleViewSpec.FighterSlotOpponent, width, height, Cell, by);
                _fighters[side].Rehome(fx, fy);
            }
            (int ccx, int ccy) = BattleGeometry.BoardCenter(bx, by, Cell);
            _notice = HudPrefs.NoticeScale;
            float notice = BattleGeometry.NoticeScale(_notice);
            Boss?.Move(width, ccy, Cell);
            Notice.Move(ccx, ccy, Cell, notice, BattleBoardSpec.Grid * Cell);
            TurnBanner.Move(ccx, ccy, Cell, notice, BattleBoardSpec.Grid * Cell);
            (int kx, int ky) = _portrait ? BattlePortrait.Clock(width, by) : BattleGeometry.Clock(height, bx, by, Cell);
            Clock.Move(kx, ky);
            (int ex, int ey) = BattleGeometry.BannerCenter(width, height);
            End.Move(ex, ey);
            Buttons.Layout(width, height, safeInset);
            FighterMotion me = _fighters[0].Motion, them = _fighters[1].Motion;
            Chat.Move(me.HomeX, me.HomeY - me.H, them.HomeX, them.W, width);
        }

        /// <summary>Khung tuyệt chiêu dưới khung máu sứ quân, thẻ dưới khung máu mình; màn dọc thì cả hai ở trên đầu hai người.</summary>
        void PlaceTrial(int left, int right, int top, int feet)
        {
            if (Trial == null) return;
            float y = _portrait
                ? Mathf.Max(BattleTrialSpec.PortraitMin, feet - BattleTrialSpec.PortraitRaise)
                : BattleTrialSpec.LandscapeY(top + BattleLayoutSpec.Side.PanelTop + BattleLayoutSpec.Side.PanelHeight);
            Trial.Move(right, y, left, y);
        }

        static RectTransform Group(RectTransform root, string name, float anchorX, float shift)
        {
            RectTransform g = UiKit.Node(name, root);
            g.anchorMin = g.anchorMax = new Vector2(anchorX, 1);
            g.pivot = new Vector2(0, 1);
            g.sizeDelta = Vector2.zero;
            g.anchoredPosition = new Vector2(shift * HudStageSpec.Scale, 0);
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
            _center.anchoredPosition = CenterAt(Width) + new Vector2(Shake.X * HudStageSpec.Scale, -Shake.Y * HudStageSpec.Scale);
            LastSteps = Pacer.Next();
            int pieceSteps = pacedPieces ? LastSteps : 1;
            for (int i = 0; i < pieceSteps; i++) Board.StepPieces();
            Board.StepMarks();
            Effects.StepTick();
            Skills.Icons.Step();
            Trial?.Step();
            Boss?.Step();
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
            ManaCue.Step(_panels[0].Shown.mana);
            Sparks.Step();
            ManaSparks.Step();
            End.Step();
        }

        void OnHeavy()
        {
            Shake.Start();
            if (HudPrefs.CritVibrate && !Quiet) Rumble.Start();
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
            TintBackground(DayNight.BackdropTint(GameClock.UtcNowMs, HudPrefs.TimeOfDay, _tinted));
            Trial?.Present(_start.Trial);
            Boss?.Present(_start.Trial);
            Board.Present(alpha);
            foreach (SidePanelView p in _panels) p.Present();
            _panels[0].FlashMana(_watching ? 0 : ManaCue.BarAlpha);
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
