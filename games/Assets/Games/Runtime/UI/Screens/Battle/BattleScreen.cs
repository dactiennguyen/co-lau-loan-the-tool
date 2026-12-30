using System;
using Games.Core.Ai;
using Games.Core.Auth;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Skills;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class BattleScreen : UiScreen
    {
        RectTransform _host;
        BattleStart _start;
        IBattleSource _source;
        /// <summary>Nguồn đang nghe câu chat của người khác (gỡ ở Close, kể cả khi Begin đã đổi <see cref="_source"/>).</summary>
        IBattleSource _heardFrom;
        BattleStage _stage;
        BattleController _controller;
        long _lastTick = long.MinValue;
        GameObject _dialog, _pick;
        BattleSettingsPanel _settings;
        AutoFarmController _autoFarm;
        readonly AutoPlayConfig _ownAutoPlay = new AutoPlayConfig();
        /// <summary>Những gì tự đánh đã học qua các trận (cả phiên chạy game, màn này giữ).</summary>
        readonly AiMemory _aiMemory = new AiMemory();

        /// <summary>Cài đặt tự chơi: của phiên (<see cref="AutoFarmController.Play"/>), hay một bộ riêng khi không có app (test).</summary>
        AutoPlayConfig AutoConfig => _autoFarm != null ? _autoFarm.Play : _ownAutoPlay;

        public event Action Finished;

        // docs/app/auto-fight-original.md#đánh-hộ
        /// <summary>Màn bản đồ đặt trước <see cref="Begin"/>; trả có bật được không và câu báo (null: không báo). <see cref="AutoAssist"/>: nút
        /// Đánh hộ, máy đánh nốt trận này, không đụng tự động ngoài bản đồ (null: trận không có nút). <see cref="AutoJoin"/>: "Tiếp tục" trên
        /// thanh, nối lại tự động ngoài bản đồ.</summary>
        public Func<(bool on, string text)> AutoAssist, AutoJoin;

        /// <summary>Trận Thập Nhị Ải: người chơi giành lại quyền đánh, "Tự leo" phải tắt theo.</summary>
        public Action ClimbStopped;

        /// <summary>Trận của Thập Nhị Ải: không túi đồ, không hộp phần thưởng, nút máy đánh là "Tự leo", tự động ngoài bản đồ không liên quan.</summary>
        bool Trial => _start != null && _start.Trial != null;

        /// <summary>Trận này cho máy đánh được: đánh quái của mình.</summary>
        bool CanAuto => AutoAssist != null && _start != null && _start.Opponent.IsMob && _start.Kind != BattleFlowSpec.WatchKind;

        /// <summary>Trận vừa xong có kết quả và là thua (đọc trong <see cref="Finished"/>; tự động đếm trận thua); trận bị huỷ
        /// (không có gói kết quả) thì không.</summary>
        public bool Lost => _controller != null && _controller.Flow.Ended && !_controller.Flow.Won;

        /// <summary>Máy đang đánh trận này (Tự động hay Đánh hộ): giữ màn hình sáng như tự động (docs/app/auto-power-saver.md).</summary>
        public bool MachineFights => _controller != null && _controller.Flow.AutoActive;

        internal BattleController Controller => _controller;
        internal int StageWidth;
        internal int BoardScale;
        internal IBattleSource Source => _source;
        internal BattleStage Stage => _stage;

        protected override void Build(RectTransform root)
        {
            _host = UiKit.Stretch(UiKit.Node("Battle", root));
            // Dòng FPS trên trận, dưới thanh tự động và các hộp (sqdo là con thẳng của stage, hiện cả trong trận; màn dọc ở trên vì HUD
            // bản đồ sqlf.p ẩn khi đánh).
            _fps = FpsPingLabel.Corner(root, () => App?.Services?.Network?.Ping ?? -1, StageMode.Portrait);
            _autoBar = AutoBar.Make(root);
            _autoBar.InBattle = true;
            // Màn dọc: hộp cài đặt treo dưới nút, trùng chỗ thanh tự động ở đỉnh màn: thanh nhường chỗ lúc hộp mở.
            // Tạm dừng mà trận này không bật lại được (với người, đang xem): nút Tiếp tục không có việc, ẩn thanh.
            _autoBar.Hidden = () => _settings != null && StageMode.Portrait || _autoBar.Farm != null && _autoBar.Farm.Paused && (!CanAuto || Trial);
            _autoBar.ResumeInBattle = () => TurnAutoOn(AutoJoin);
            _autoBar.BattleAuto = () => _controller != null && _controller.Flow.AutoActive;
            _autoBar.AssistText = () => Trial ? BattleTrialSpec.Climbing : null;
            _autoFarm = App?.AutoFarm;
            _autoBar.Farm = _autoFarm;
        }

        AutoBar _autoBar;
        UnityEngine.UI.Text _fps;

        internal AutoBar AutoBar => _autoBar;

        /// <param name="autoFarm">tự động ngoài bản đồ cho trận này (test); null: của phiên (<see cref="GameApp.AutoFarm"/>).</param>
        public void Begin(BattleStart start, IBattleSource source, AutoFarmController autoFarm = null)
        {
            _start = start;
            _source = source;
            if (autoFarm != null)
            {
                _autoFarm = autoFarm;
                _autoBar.Farm = autoFarm;
            }
            if (Root.gameObject.activeInHierarchy) Open();
        }

        public override void OnShow()
        {
            if (_start != null && _controller == null) Open();
            GameTicker t = GameTicker.Main;
            t.Add(TickPhase.Hero, StepTicks);
            t.Add(TickPhase.Fx, Present);
        }

        public override void OnHide()
        {
            AutoConfig.Clear();
            GameTicker t = GameTicker.Main;
            t.Remove(TickPhase.Hero, StepTicks);
            t.Remove(TickPhase.Fx, Present);
            Close();
        }

        void Open()
        {
            ResultDialogView.CloseShown();
            Close();
            FpsPingLabel.Place(_fps, StageMode.Portrait);
            (int w, int h) = StageSize.Current();
            if (StageWidth > 0) w = StageWidth;
            var rng = new System.Random();
            RectTransform node = UiKit.Stretch(UiKit.Node("Stage", _host));
            // Xem trận: bên trái là người mời, vẽ bằng đồ của người đó (RemoteBattleSource.Watch), không phải nhân vật mình; tuỳ chọn
            // của nhân vật mình (thú cưỡi, thú đi theo...) cũng không áp vào người đó.
            bool watching = _start.Kind == BattleFlowSpec.WatchKind;
            CharacterRecord look = _start.Player.Look ?? (App != null ? App.Character : null);
            var options = App != null && !watching ? App.CharacterOptions : null;
            _stage = new BattleStage(node, _start, look, options, w, h, Scale, rng,
                StageSize.SafeInset());
            _controller = new BattleController(_start, _source, _stage, rng, AutoConfig, _aiMemory);
            _heardFrom = _source;
            if (_heardFrom != null) _heardFrom.Heard += Heard;
            _controller.Left += OnLeft;
            _controller.Ended += ClosePick;
            _controller.DialogsHidden += ClosePick;
            _stage.Buttons.Skill += () => Gate(BattleViewSpec.Buttons.Skill, OpenSkills);
            _stage.Buttons.Bag += () => Gate(BattleViewSpec.Buttons.Bag, OpenBag);
            _stage.Buttons.Chat += OpenChat;
            // Người xem không chat (server chỉ nhận BattleChat của hai người đánh); vẫn thấy câu của hai bên.
            if (_start.Opponent.IsMob || watching) _stage.Buttons.HideChat();
            _stage.Buttons.Settings += ToggleSettings;
            _stage.Buttons.Surrender += () => Gate(BattleViewSpec.Buttons.Surrender, AskSurrender);
            _stage.Buttons.Auto += StopAuto;
            _stage.Buttons.Assist += () => TurnAutoOn(AutoAssist);
            if (Trial) _stage.Buttons.HideBag();
            if (CanAuto) _stage.Buttons.AllowAssist(Trial ? BattleTrialSpec.Climb : null);
            _controller.SetAuto(_start.AutoFight);
            _lastTick = long.MinValue;
            _controller.Begin();
            _controller.Present(0);
            _autoBar.transform.SetAsLastSibling();
        }

        int Scale => BoardScale > 0 ? BoardScale : HudPrefs.BoardScale;

        internal void Relayout()
        {
            if (_stage == null) return;
            (int w, int h) = StageSize.Current();
            if (StageWidth > 0) w = StageWidth;
            float inset = StageSize.SafeInset();
            if (_stage.Stale(w, h, Scale, inset)) _stage.Layout(w, h, Scale, inset);
        }

        void Close()
        {
            if (_dialog != null) UnityEngine.Object.Destroy(_dialog);
            _dialog = null;
            ClosePick();
            if (_settings != null) UnityEngine.Object.Destroy(_settings.gameObject);
            _settings = null;
            if (_heardFrom != null) _heardFrom.Heard -= Heard;
            _heardFrom = null;
            if (_controller != null)
            {
                _controller.Left -= OnLeft;
                _controller.Ended -= ClosePick;
                _controller.DialogsHidden -= ClosePick;
                _controller.Detach();
            }
            _controller = null;
            _stage = null;
            _host.ClearChildren();
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        void Gate(int button, Action open)
        {
            if (_controller == null) return;
            int mode = _stage.Buttons.Mode;
            if (ButtonBar.Enabled(button, mode)) open();
            else if (ButtonBar.Toasts(button, mode)) Toast(BattleViewSpec.Buttons.NotYourTurn);
        }

        void ClosePick()
        {
            if (_pick != null) UnityEngine.Object.Destroy(_pick);
            _pick = null;
        }

        void OpenBag() => _pick = BagDialog.Open(Root, _start.Items, slot => _controller != null && _controller.Use(slot));

        void OpenChat()
        {
            if (_controller == null) return;
            _dialog = ChatDialog.Open(Root, Say);
        }

        // docs/app/battle-ui.md#bong-bóng-chat-commhsqch
        void Say(string text)
        {
            _source?.Say(text);
            _stage?.Chat.Say(text, 0);
            _stage?.Fighter(0)?.PetCue(Games.Core.Art.PetSpec.Cue.Chat);
        }

        /// <summary>Câu của đối thủ (hay của một bên, khi xem trận): bong bóng ở phía người nói, câu mới thay câu cũ như <c>sqch</c>
        /// (game-server/docs/rules/arena.md#chat-trong-trận). Bên −1: câu của mình bị từ chối, hiện lời từ chối thành thông báo.</summary>
        void Heard(string text, int side)
        {
            if (_stage == null) return;
            if (side < 0)
            {
                Toast(text);
                return;
            }
            side = side == 0 ? 0 : 1;
            _stage.Chat.Say(text, side);
            _stage.Fighter(side)?.PetCue(Games.Core.Art.PetSpec.Cue.Chat);
        }

        void ToggleSettings()
        {
            if (_controller == null) return;
            if (_settings != null)
            {
                _settings.Close();
                return;
            }
            (int w, int h) = StageSize.Current();
            if (StageWidth > 0) w = StageWidth;
            _settings = BattleSettingsPanel.Open(_host, w, h, _stage.Buttons.SettingsButton, _stage.Buttons.SettingsTop, () => _settings = null);
        }

        void OpenSkills()
        {
            if (_start.Kind == BattleSkillSpec.Kind.NoSkills)
            {
                Toast(BattleSkillSpec.Kind.NoSkillsText);
                return;
            }
            _pick = SkillDialog.Open(Root, _start.Player, SkillTreeData.Tree, id => _controller != null && _controller.Cast(id));
        }

        // docs/app/battle-screen.md#hộp-đầu-hàng
        void AskSurrender() =>
            _dialog = UiKit.Ask(Root, BattleViewSpec.Buttons.ConfirmBody, () => _controller?.Surrender(), null, BattleViewSpec.Buttons.Yes, BattleViewSpec.Buttons.No);

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        void StopAuto()
        {
            if (_controller == null || !_controller.Flow.AutoActive) return;
            _controller.StopAutoThisBattle();
            if (Trial)
            {
                _start.AutoFight = false;
                ClimbStopped?.Invoke();
                _stage.Buttons.SetAuto(false);
                Toast(BattleTrialSpec.ClimbStopped);
                return;
            }
            // Máy đang đánh hộ riêng trận này: tự động ngoài bản đồ (tắt hay tạm dừng) giữ nguyên.
            if (_start.AutoFight || _autoFarm != null && _autoFarm.Busy)
            {
                _source?.StopAuto(BattleFlowSpec.AutoStop.First, BattleFlowSpec.AutoStop.Second);
                _autoFarm?.BattleStop(GameClock.UtcNowMs);
                // Đã dừng: sau đó bấm Đánh hộ rồi lại Tự chơi thì không gửi gói dừng lần nữa.
                _start.AutoFight = false;
            }
            _stage.Buttons.SetAuto(false);
            Toast(BattleViewSpec.Buttons.AutoStopped);
        }

        // docs/app/auto-fight-original.md#đánh-hộ
        void TurnAutoOn(Func<(bool on, string text)> ask)
        {
            if (!CanAuto || ask == null || _controller == null || _controller.HasLeft || _controller.Flow.Ended || _controller.Flow.AutoActive) return;
            (bool on, string text) = ask();
            if (!string.IsNullOrEmpty(text)) Toast(text);
            if (!on) return;
            // Hộp Kỹ năng, Túi đồ, Đầu hàng đang mở là của lượt đánh tay.
            ClosePick();
            if (_dialog != null) UnityEngine.Object.Destroy(_dialog);
            _dialog = null;
            _controller.StartAutoThisBattle();
            _stage.Buttons.SetAuto(true);
        }

        void OnLeft()
        {
            BattleReward reward = _controller?.Reward;
            int kind = _start != null ? _start.Kind : 0;
            bool trial = Trial;
            _start = null;
            Finished?.Invoke();
            // Ải không có thưởng: cửa sổ Thập Nhị Ải mở lại thay hộp kết quả.
            if (!trial) ShowResult(reward, kind);
        }

        // docs/app/battle-ui.md#khi-nào-hộp-hiện
        void ShowResult(BattleReward reward, int kind)
        {
            if (!ResultRules.Shows(kind, reward) || App == null || App.Screens == null) return;
            UiScreen now = App.Screens.Current;
            if (now == null || now == this) return;
            if (now is WorldScreen world) world.ShowResult(reward);
            else ResultDialogView.Open(now.Root, reward);
        }

        internal void ShowSkills() => Gate(BattleViewSpec.Buttons.Skill, OpenSkills);

        internal void ShowBag() => Gate(BattleViewSpec.Buttons.Bag, OpenBag);

        internal void ShowSurrender() => Gate(BattleViewSpec.Buttons.Surrender, AskSurrender);

        internal GameObject Dialog => _dialog;

        internal void ShowChat() => OpenChat();

        internal void SayChat(string text) => Say(text);

        internal void ShowSettings() => ToggleSettings();

        internal void StepOnce()
        {
            _controller?.Step();
        }

        void StepTicks()
        {
            if (_controller == null) return;
            long now = GameTicker.LogicTick;
            if (_lastTick == long.MinValue) _lastTick = now;
            long steps = Math.Min(now - _lastTick, BattleFlowSpec.MaxStepsPerFrame);
            _lastTick = now;
            if (_controller.CatchUp() > 0) return;
            for (long i = 0; i < steps && _controller != null; i++) _controller.Step();
        }

        void Present()
        {
            if (_controller == null) return;
            Relayout();
            float alpha = GameClock.Frozen ? 0 : GameTicker.Main.Alpha;
            _controller.Present(alpha);
        }
    }
}
