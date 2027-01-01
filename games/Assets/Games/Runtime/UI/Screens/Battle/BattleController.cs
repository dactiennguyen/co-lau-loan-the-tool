using System;
using System.Collections.Generic;
using System.Diagnostics;
using Games.Core.Ai;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.Core.Trials;
using Games.UI.Specs;

namespace Games.UI.Screens
{
    sealed class BattleController : IBattleStage
    {
        readonly BattleStart _start;
        readonly IBattleSource _source;
        readonly BattleStage _view;
        readonly System.Random _rng;
        int _clockStart = -1;
        bool _left;

        public readonly BattleFlow Flow;
        public event Action Left;
        public event Action Ended, DialogsHidden;
        public bool Finished { get; private set; }
        public BattleReward Reward => Flow.Reward;

        /// <param name="autoPlay">cài đặt tự chơi của phiên (cửa sổ Tự động); null: một bộ mới chỉ cho trận này.</param>
        /// <param name="aiMemory">những gì tự đánh đã học qua các trận trong phiên; null: một bộ nhớ mới chỉ cho trận này.</param>
        public BattleController(BattleStart start, IBattleSource source, BattleStage view, System.Random rng, AutoPlayConfig autoPlay = null, AiMemory aiMemory = null)
        {
            autoPlay ??= new AutoPlayConfig();
            aiMemory ??= new AiMemory();
            _start = start;
            _source = source;
            _view = view;
            _rng = rng;
            // Tự đánh (docs/app/auto-fight-levels.md#chọn-hành-động): bảng kỹ năng để đọc hiệu ứng, các ô bình của cửa sổ Tự động.
            HudPrefs.ApplyPotions(autoPlay);
            var ai = new AutoAi();
            Flow = new BattleFlow(this, start, ai, rng, autoPlay: autoPlay);
            ai.Tree = SkillTreeData.Tree;
            // Tự đánh nhớ những gì đã học qua các trận trong phiên (theo nhân vật, loại quái), như runner_v3.
            ai.Meet(start.Player, start.Opponent, aiMemory);
            Flow.Entered += OnEntered;
            Flow.Desynced += OnDesynced;
            view.Board.Swiped += m => Flow.TryMove(m);
            view.Board.CanTouch = () => Flow.AcceptsTouch;
            if (source != null)
            {
                source.Turn += OnTurn;
                source.Moved += OnMoved;
                source.Rejected += OnRejected;
                source.TurnLost += OnTurnLost;
            }
        }

        void OnTurnLost() => Flow.LoseTurn();

        // Online: server từ chối nước vừa gửi (chỉ có Notice): trả lượt lại thay vì chờ mãi.
        void OnRejected(string text) => Flow.Reject();

        public BattleStart Start => _start;

        bool _desyncReported;

        // docs/app/battle-screen.md#bàn-client-lệch-bàn-server
        void OnDesynced(uint server, uint mine)
        {
            if (_desyncReported) return;
            _desyncReported = true;
            CrashReports.Report(new InvalidOperationException(string.Format(BattleViewSpec.DesyncLog, server, mine)));
        }

        void OnEntered(BattleState state)
        {
            if (state == BattleState.Idle || state == BattleState.End) DialogsHidden?.Invoke();
        }

        void OnTurn(bool mine) => Flow.OnTurn(mine);

        (int x, int y) _swordJitter;
        readonly int[] _flag = new int[2];
        readonly ComboCounter _combos = new ComboCounter();

        void OnMoved(MoveResult r)
        {
            if (r != null && r.Side >= 0 && r.Side < 2)
            {
                _flag[r.Side] = r.ColorFlag;
                _view.MoveFlag = r.ColorFlag;
            }
            Flow.OnResult(r);
        }

        public void Begin()
        {
            _view.Board.Show(Flow.Board);
            Flow.Begin();
            _source?.Join();
        }

        public void Detach()
        {
            if (_source == null) return;
            _source.Turn -= OnTurn;
            _source.Moved -= OnMoved;
            _source.Rejected -= OnRejected;
            // Nguồn Online sống suốt phiên: còn giữ thì trận cũ (flow, màn) không bao giờ được thu dọn.
            _source.TurnLost -= OnTurnLost;
        }

        public void Step()
        {
            // docs/app/battle-screen.md#lỗi-giữa-tick-trận: một lỗi trong nguồn hay máy trạng thái không bỏ dở phần còn lại của tick
            // (hình, đồng hồ), được ghi và báo Crashlytics một lần mỗi trận.
            try { _source?.Tick(); }
            catch (Exception e) when (!Fault(e)) { }
            try { Flow.Tick(); }
            catch (Exception e) when (!Fault(e)) { }
            // docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ
            if (Flow.Timed) _view.Panel(1).SetTime(BlowBar.Width(Flow.BlowElapsedMs, Flow.BlowBarMs));
            _view.Step(Flow.PacedPieces);
            if (_clockStart >= 0) _view.Clock.Run(Flow.TurnRemainingMs);
        }

        /// <summary>
        /// Tua các lượt dồn lại lúc game ở nền (<see cref="IBattleSource.Behind"/>): chạy cùng máy trạng thái, cùng hình, chỉ nhiều tick trong
        /// một khung và không tiếng, không rung, nên bàn và máu đúng như diễn bình thường (docs/app/battle-screen.md#tua-các-lượt-dồn).
        /// Trả số tick đã chạy, 0 khi không phải tua.
        /// </summary>
        public int CatchUp(int maxSteps = BattleViewSpec.CatchUp.MaxSteps, double budgetMs = BattleViewSpec.CatchUp.BudgetMs)
        {
            if (_left || _source == null || !_source.Behind) return 0;
            long end = Stopwatch.GetTimestamp() + (long)(budgetMs * Stopwatch.Frequency / 1000);
            int steps = 0;
            _view.Quiet = BattleSound.Quiet = true;
            try
            {
                do
                {
                    Step();
                    steps++;
                }
                while (steps < maxSteps && !_left && _source.Behind && Stopwatch.GetTimestamp() < end);
            }
            finally
            {
                _view.Quiet = BattleSound.Quiet = false;
            }
            return steps;
        }

        public void Present(float alpha)
        {
            _view.Buttons.SetMode(ButtonMode);
            _view.Present(alpha);
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        public int ButtonMode => _left ? BattleViewSpec.ButtonMode.Off : Flow.AcceptsAction ? BattleViewSpec.ButtonMode.Mine : BattleViewSpec.ButtonMode.Theirs;

        public bool HasLeft => _left;

        public void SetAuto(bool on) => Flow.SetAuto(on);

        public void StopAutoThisBattle() => Flow.StopAutoThisBattle();

        public void StartAutoThisBattle()
        {
            // Ô đang chọn là của lượt đánh tay: máy đánh thì tay không tráo được nữa (BattleFlow.AcceptsTouch). Không chọn ô nào thì
            // để yên, con trỏ đỏ của quái có thể đang lướt.
            if (_view.Board.Selected >= 0) _view.Board.Deselect();
            Flow.StartAutoThisBattle();
        }

        public bool Cast(int skill) => Flow.TryCast(skill);

        public bool Use(int slot) => Flow.TryItem(slot);

        // docs/app/battle-screen.md#hết-trận
        public void Surrender()
        {
            if (_left) return;
            Detach();
            Leave();
            _source?.Surrender();
        }

        public void FillBoard(Board board) => _view.Board.Fill(board);

        public void ClearBoard(Board board) => _view.Board.ClearAll();

        public void SwapPieces(Move move) => _view.Board.Swap(move);

        public void SwapBack(Move move) => _view.Board.Swap(move);

        public void ClearWave(Wave wave, int index, int side)
        {
            List<(int cell, int code)> cleared = _view.Board.Clear(wave);
            if (cleared.Exists(c => Piece.Kind((short)c.code) == Piece.Sword))
            {
                _view.Fighter(side).Attack(_view.Fighter(1 - side), BattleFighterSpec.Flags.SwordHits, _flag[side], _start.Side(side).PowerFull);
                _view.Struck(1 - side, BattleFighterSpec.Flags.SwordHits, BattleFighterSpec.Flags.SwordHold, true);
            }
            _swordJitter = (_rng.Next(int.MinValue, int.MaxValue) % BattleParticleSpec.SwordJitter, _rng.Next(int.MinValue, int.MaxValue) % BattleParticleSpec.SwordJitter);
            foreach ((int cell, int code) in cleared)
            {
                (float x, float y) = _view.Board.CellCenter(cell);
                int kind = Piece.KindIndex((short)code);
                GemTarget t = _view.TargetOf(side, kind);
                if (kind == 0) _view.Effects.Fly(x, y, t.X + _swordJitter.x, t.Y + _swordJitter.y, _view.Width);
                else _view.Effects.Spray(x, y, t, kind);
            }
            ShowCombos(cleared, wave);
        }

        // docs/app/battle-screen.md#combo-xn
        void ShowCombos(List<(int cell, int code)> cleared, Wave wave)
        {
            var kinds = new List<(int cell, int kind)>();
            foreach ((int cell, int code) in cleared)
                if (!wave.Blasted.Contains(cell)) kinds.Add((cell, Piece.KindIndex((short)code)));
            foreach ((ComboRun run, int n) in _combos.Wave(ComboCounter.Runs(kinds, BattleBoardSpec.Grid)))
            {
                (int x, int y) = ComboCounter.Place(run);
                (float bx, float by) = _view.Board.BoardPoint(x, y);
                _view.Effects.Combo(n, bx, by);
            }
        }

        public void DropWave(Wave wave) => _view.Board.Drop(wave);

        public void ShowTurn(int side, bool changed)
        {
            _combos.Reset();
            if (BattlePacing.TurnBanner(changed, Flow.Kind))
            {
                _view.TurnBanner.Show(side == 0 ? BattleBannerSpec.Mine : BattleBannerSpec.Theirs);
                if (_view.Notice.Kind == BattleBannerSpec.Waiting) _view.Notice.Hide();
            }
            _view.Board.Flash(side);
            if (side == 1) _view.Board.MobTurn();
            else _view.Board.MyTurn();
        }

        // docs/app/battle-screen.md#còn-n-lượt
        public void ShowCount(int side, int count) => _view.Notice.Show(BattleBannerSpec.Count, count, side);

        public void ClockStarted(int startTick, int turnMs)
        {
            _clockStart = startTick;
            _view.Clock.Run(Flow.TurnRemainingMs);
        }

        public void ClockStopped()
        {
            _clockStart = -1;
            _view.Clock.Stop();
        }

        public void ShowHint(Move move) => _view.Board.ShowHint(move);

        public void HideHint() => _view.Board.HideHint();

        public void ApplyUnits(MoveResult r)
        {
            // Hết trận: đòn còn chờ chém không diễn nữa, thanh máu hiện đúng số cuối.
            if (r.End || r.Aborted) _blows.Clear();
            if (r.Trial != null) _start.Trial = r.Trial;
            if (r.Item >= 0) SpendItem(r.Item);
            // Trận tính giờ: đòn theo đồng hồ chỉ áp số ở đây; quái chém, số sát thương, thanh máu diễn ở ShowBlow khi hai người rảnh.
            if (r.Blow)
            {
                int hpBefore = _start.Player.Hp;
                bool mobFull = _start.Opponent.PowerFull;
                SetUnits(r);
                _blows[r] = (_start.Player.Hp - hpBefore, mobFull);
                return;
            }
            Fighter actor = _start.Side(r.Side);
            bool full = actor.PowerFull;
            int[] before = { _start.Player.Hp, _start.Opponent.Hp }, dealt = new int[2];
            foreach (UnitChange u in r.Units)
            {
                Fighter f = u.Id == _start.Player.Id ? _start.Player : u.Id == _start.Opponent.Id ? _start.Opponent : null;
                if (f == null) continue;
                if (u.Hp != UnitChange.Same) f.Hp = u.Hp;
                if (u.Mana != UnitChange.Same) f.Mana = u.Mana;
                if (u.Power != UnitChange.Same) f.Power = u.Power;
                dealt[f == _start.Player ? 0 : 1] = u.Damage;
                if (u.Revive)
                {
                    _view.Fighter(f == _start.Player ? 0 : 1).Say(BattleFighterSpec.Fx.Revive);
                    BattleSound.Play(BattleFighterSpec.Fx.ReviveSound);
                }
            }
            SetPanels();
            for (int side = 0; side < 2; side++)
            {
                int dam = dealt[1 - side];
                // Chiêu hồi máu của sứ quân bù vào ngay trong gói này: máu không tụt mà đòn vẫn trúng.
                bool mends = side == 1 && r.Trial?.Trick == TrialTrick.Heal;
                if (!BattleNumbers.Shows(mends ? -dam : _start.Side(side).Hp - before[side], dam)) continue;
                FighterMotion hit = _view.Fighter(side).Motion;
                _view.Effects.Damage(side, BattleNumbers.Damage(dam), BattleNumbers.ColorRow(r.ColorFlag, full, -dam), () => (hit.X, hit.Y - hit.H, hit.W));
            }
            if (r.ItemUsed) SprayPotion(r.Side, r.ItemBar);
        }

        /// <summary>Đòn theo giờ đã áp số, chờ diễn: máu mình đổi bao nhiêu và quái đầy nộ chưa lúc đòn tới (số sát thương như ApplyUnits).</summary>
        readonly Dictionary<MoveResult, (int HpChange, bool MobFull)> _blows = new Dictionary<MoveResult, (int, bool)>();

        /// <summary>Vẽ hai bảng. Máu mình chưa tính các đòn quái chưa chém (chỉ tụt khi quái chém, ShowBlow).</summary>
        void SetPanels()
        {
            int unseen = 0;
            foreach ((int hpChange, bool _) in _blows.Values) unseen += hpChange;
            _view.Panel(0).Set(_start.Player, unseenHp: unseen);
            _view.Panel(1).Set(_start.Opponent);
        }

        /// <summary>Ghi máu, nội lực, nộ của kết quả vào hai bên, không vẽ.</summary>
        void SetUnits(MoveResult r)
        {
            foreach (UnitChange u in r.Units)
            {
                Fighter f = u.Id == _start.Player.Id ? _start.Player : u.Id == _start.Opponent.Id ? _start.Opponent : null;
                if (f == null) continue;
                if (u.Hp != UnitChange.Same) f.Hp = u.Hp;
                if (u.Mana != UnitChange.Same) f.Mana = u.Mana;
                if (u.Power != UnitChange.Same) f.Power = u.Power;
            }
        }

        // Trận tính giờ: đòn theo đồng hồ của quái không có viên kiếm bay, diễn như một nước 3 kiếm (game-server/docs/rules/battle.md#trận-tính-giờ).
        public void ShowBlow(MoveResult r)
        {
            _view.Fighter(1).Attack(_view.Fighter(0), BattleFighterSpec.Flags.SwordHits, r.ColorFlag, false);
            _view.Struck(0, BattleFighterSpec.Flags.SwordHits, BattleFighterSpec.Flags.SwordHold, true);
            if (!_blows.TryGetValue(r, out (int HpChange, bool MobFull) at)) at = (-1, _start.Opponent.PowerFull);
            _blows.Remove(r);
            SetPanels();
            foreach (UnitChange u in r.Units)
            {
                if (u.Id == _start.Player.Id && u.Revive)
                {
                    _view.Fighter(0).Say(BattleFighterSpec.Fx.Revive);
                    BattleSound.Play(BattleFighterSpec.Fx.ReviveSound);
                }
                // Damage của một bên là sát thương bên đó gây ra (như ApplyUnits): số trên đầu mình lấy từ dòng của quái.
                if (u.Id != _start.Opponent.Id || !BattleNumbers.Shows(at.HpChange, u.Damage)) continue;
                FighterMotion hit = _view.Fighter(0).Motion;
                _view.Effects.Damage(0, BattleNumbers.Damage(u.Damage), BattleNumbers.ColorRow(r.ColorFlag, at.MobFull, -u.Damage), () => (hit.X, hit.Y - hit.H, hit.W));
            }
        }

        // docs/app/battle-screen.md#dùng-bình-trong-trận
        void SprayPotion(int side, PotionBar bar)
        {
            if (bar == PotionBar.None) return;
            SidePanelView panel = _view.Panel(side);
            (int x, int y, int w, int h) rect = bar == PotionBar.Hp ? panel.HpRect : bar == PotionBar.Mana ? panel.ManaRect : panel.PowerRect;
            GemTarget target = GemTarget.Bar(rect.x, rect.y, rect.w, rect.h);
            foreach ((int x, int y) in PotionSpray.Sources(rect.x, rect.y, rect.w))
                _view.Effects.Spray(x, y, target, (int)bar, BattleParticleSpec.Potion.Delay);
            BattleSound.Play(BattleParticleSpec.Potion.Sound);
        }

        void SpendItem(int slot)
        {
            BattleItem it = _start.Items.Find(x => x.Slot == slot);
            if (it == null) return;
            it.Quantity--;
            if (it.Quantity <= 0) _start.Items.Remove(it);
        }

        // docs/app/battle-screen.md#hết-trận-dòng-thời-gian
        public bool FightersSettled => _view.Fighter(0).Motion.Settled && _view.Fighter(1).Motion.Settled;

        bool _stuckReported;
#if !UNITY_EDITOR
        bool _faultReported;
        int _faultRepeats;
#endif

        /// <summary>Lỗi giữa tick trận: true thì ném tiếp (trong Editor và test, để lỗi không bị nuốt), false thì đã ghi, báo rồi bỏ qua.</summary>
        bool Fault(Exception e)
        {
#if UNITY_EDITOR
            return true;
#else
            // Lỗi lặp mỗi tick: chỉ ghi và báo lần đầu (Crashlytics cũng nhận log ngoại lệ), sau đó một dòng cảnh báo mỗi 250 lần
            // (10 s), không 25 dòng mỗi giây vào bộ nhớ log của Crashlytics.
            if (_faultReported)
            {
                if (++_faultRepeats % 250 == 0) UnityEngine.Debug.LogWarning($"{e.Message} (x{_faultRepeats})");
                return false;
            }
            _faultReported = true;
            UnityEngine.Debug.LogException(e);
            CrashReports.Report(e);
            return false;
#endif
        }

        // docs/app/battle-screen.md#lưới-an-toàn-chờ-hai-người-rảnh
        public void SettleFighters()
        {
            FighterMotion me = _view.Fighter(0).Motion, them = _view.Fighter(1).Motion;
            if (!_stuckReported)
            {
                _stuckReported = true;
                CrashReports.Report(new InvalidOperationException(string.Format(BattleViewSpec.StuckLog, me.State, me.X, me.HomeX, them.State, them.X, them.HomeX)));
            }
            me.Settle();
            them.Settle();
        }

        public void TakeEnd(bool won)
        {
            Finished = true;
            _view.Effects.ClearEnd();
            _view.Skills.ClearEnd();
            _view.Boss?.End();
            _view.Board.Deselect();
            Ended?.Invoke();
        }

        public void ShowEnd(bool won)
        {
            _view.End.Show(won);
            _view.Fighter(won ? 1 : 0).Die();
            // Bản làm lại (chủ game chọn 07/12): thú của bên thắng múa vui. docs/app/character-sprites.md#thú-cưng-làm-lại-thêm
            _view.Fighter(won ? 0 : 1).PetCue(Games.Core.Art.PetSpec.Cue.Win);
        }

        public void ShowNoMoves() => _view.Notice.Show(BattleBannerSpec.NoMove);

        public void Leave()
        {
            if (_left) return;
            _left = true;
            Finished = true;
            Left?.Invoke();
        }

        public void MobGlide(Move move) => _view.Board.Glide(1, move.From(BattleBoardSpec.Grid));

        public void MobCursor(Move move) => _view.Board.Point(1, move);

        public void AutoGlide(Move move) => _view.Board.Glide(0, move.From(BattleBoardSpec.Grid));

        public void Waiting(bool on)
        {
            if (on) _view.Notice.Show(BattleBannerSpec.Waiting);
            else if (_view.Notice.Kind == BattleBannerSpec.Waiting) _view.Notice.Hide();
        }

        public void Sound(string key) => BattleSound.Play(key);

        // docs/app/battle-screen.md#gửi-không-được-hay-không-có-trả-lời
        public bool SendSwap(Move move) => _source == null || _source.Swap(move);

        public bool SendSkill(int skill) => _source == null || _source.UseSkill(skill);

        public bool SendItem(int slot) => _source == null || _source.UseItem(slot);

        public int CastSkill(MoveResult result)
        {
            string sound = SkillScript.CastSound(result.Skill);
            if (sound != null) BattleSound.Play(sound);
            string second = SkillScript.SkillSound(result.Skill);
            if (second != null) BattleSound.Play(second);
            _view.Fighter(result.Side).Cast();
            if (result.Trial != null && result.Trial.Struck && _start.Trial != null) _view.Boss?.Strike(_start.Trial);
            SkillPlan plan = _view.Skills.Cast(result, _start.Side(result.Side).Element);
            if (result.Fire) _view.Board.Morph(result.Cells, Piece.FireSword);
            return plan.Wait;
        }

        public void RequestMobMove() => _source?.RequestMobMove();
    }
}
