using System;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class BattleScreen : UiScreen
    {
        RectTransform _host;
        BattleStart _start;
        IBattleSource _source;
        BattleStage _stage;
        BattleController _controller;
        long _lastTick = long.MinValue;
        bool _auto;
        GameObject _dialog;
        BattleSettingsPanel _settings;

        public event Action Finished;

        internal BattleController Controller => _controller;
        internal int StageWidth;
        internal int BoardScale;
        internal IBattleSource Source => _source;
        internal BattleStage Stage => _stage;

        protected override void Build(RectTransform root)
        {
            _host = UiKit.Stretch(UiKit.Node("Battle", root));
        }

        public void Begin(BattleStart start, IBattleSource source)
        {
            _start = start;
            _source = source;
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
            GameTicker t = GameTicker.Main;
            t.Remove(TickPhase.Hero, StepTicks);
            t.Remove(TickPhase.Fx, Present);
            Close();
        }

        void Open()
        {
            Close();
            (int w, int h) = Bu.StageSize();
            if (StageWidth > 0) w = StageWidth;
            var rng = new System.Random();
            RectTransform node = UiKit.Stretch(UiKit.Node("Stage", _host));
            _stage = new BattleStage(node, _start, App != null ? App.Character : null, App != null ? App.CharacterOptions : null, w, h, Scale, rng,
                Bu.SafeInset());
            _controller = new BattleController(_start, _source, _stage, rng);
            _controller.Left += OnLeft;
            _stage.Buttons.Skill += () => Gate(BattleViewSpec.Buttons.Skill, OpenSkills);
            _stage.Buttons.Bag += () => Gate(BattleViewSpec.Buttons.Bag, OpenBag);
            _stage.Buttons.Chat += OpenChat;
            _stage.Buttons.Settings += ToggleSettings;
            _stage.Buttons.Surrender += () => Gate(BattleViewSpec.Buttons.Surrender, AskSurrender);
            _stage.Buttons.Auto += ToggleAuto;
            _auto = false;
            _lastTick = long.MinValue;
            _controller.Begin();
            _controller.Present(0);
        }

        int Scale => BoardScale > 0 ? BoardScale : HudPrefs.BoardScale;

        internal void Relayout()
        {
            if (_stage == null) return;
            (int w, int h) = Bu.StageSize();
            if (StageWidth > 0) w = StageWidth;
            float inset = Bu.SafeInset();
            if (_stage.Stale(w, h, Scale, inset)) _stage.Layout(w, h, Scale, inset);
        }

        void Close()
        {
            if (_dialog != null) UnityEngine.Object.Destroy(_dialog);
            _dialog = null;
            if (_settings != null) UnityEngine.Object.Destroy(_settings.gameObject);
            _settings = null;
            if (_controller != null)
            {
                _controller.Left -= OnLeft;
                _controller.Detach();
            }
            _controller = null;
            _stage = null;
            foreach (Transform child in _host) UnityEngine.Object.Destroy(child.gameObject);
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        void Gate(int button, Action open)
        {
            if (_controller == null) return;
            int mode = _stage.Buttons.Mode;
            if (ButtonBar.Enabled(button, mode)) open();
            else if (ButtonBar.Toasts(button, mode)) Toast(BattleViewSpec.Buttons.NotYourTurn);
        }

        void OpenBag() => _dialog = BagDialog.Open(Root, _start.Items, slot => _controller != null && _controller.Use(slot));

        void OpenChat()
        {
            if (_controller == null) return;
            _dialog = ChatDialog.Open(Root, text => _source?.Say(text));
        }

        void ToggleSettings()
        {
            if (_controller == null) return;
            if (_settings != null)
            {
                _settings.Close();
                return;
            }
            (int w, int h) = Bu.StageSize();
            if (StageWidth > 0) w = StageWidth;
            _settings = BattleSettingsPanel.Open(_host, w, h, _stage.Buttons.SettingsButton, () => _settings = null);
        }

        void OpenSkills() => _dialog = SkillDialog.Open(Root, _start.Player, id => _controller != null && _controller.Cast(id));

        // docs/app/battle-screen.md#hộp-đầu-hàng
        void AskSurrender() =>
            _dialog = UiKit.Ask(Root, BattleViewSpec.Buttons.ConfirmBody, () => _controller?.Surrender(), null, BattleViewSpec.Buttons.Yes, BattleViewSpec.Buttons.No);

        void ToggleAuto()
        {
            if (_controller == null) return;
            _auto = !_auto;
            _controller.SetAuto(_auto);
            if (_auto) Toast(BattleViewSpec.Buttons.AutoOn);
        }

        void OnLeft()
        {
            _start = null;
            Finished?.Invoke();
        }

        internal void ShowSkills() => Gate(BattleViewSpec.Buttons.Skill, OpenSkills);

        internal void ShowBag() => Gate(BattleViewSpec.Buttons.Bag, OpenBag);

        internal void ShowSurrender() => Gate(BattleViewSpec.Buttons.Surrender, AskSurrender);

        internal GameObject Dialog => _dialog;

        internal void ShowChat() => OpenChat();

        internal void ShowSettings() => ToggleSettings();

        internal void StepOnce()
        {
            _controller?.Step();
        }

        void StepTicks()
        {
            if (_controller == null) return;
            long now = GameTicker.Main.Tick;
            if (_lastTick == long.MinValue) _lastTick = now;
            long steps = Math.Min(now - _lastTick, BattleFlowSpec.MaxStepsPerFrame);
            _lastTick = now;
            for (long i = 0; i < steps && _controller != null; i++) _controller.Step();
        }

        void Present()
        {
            if (_controller == null) return;
            Relayout();
            float exact = GameTicker.Main.Now / PhysicsSpec.Tick;
            float alpha = GameClock.Frozen ? 0 : Mathf.Clamp01(exact - Mathf.Floor(exact));
            _controller.Present(alpha);
        }
    }
}
