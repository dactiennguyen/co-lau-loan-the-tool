using System;
using Games.Controls;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen : UiScreen
    {
        int _stickSector = -1;
        bool _stickUp;

        RectTransform _viewport;
        Text _waiting;
        WorldHud _hud;
        MapView _view;
        MapData _pending;
        Vector2? _cameraAt;
        bool _free;

        protected override void Build(RectTransform root)
        {
            _viewport = UiKit.Stretch(UiKit.Node("Viewport", root));

            RectTransform hudRoot = UiKit.Stretch(UiKit.Node("Hud", root));
            _hud = new WorldHud(hudRoot, App);
            _hud.SwitchTarget += () => _view?.SwitchTarget();
            _hud.AppearanceChanged += () =>
            {
                if (_view != null && App.Character != null) _view.ShowHero(App.Character, App.CharacterOptions);
            };
            _waiting = UiKit.Label("Waiting", hudRoot, "Không có bản đồ: server chưa gửi và thiếu Resources/OfflineMap.bytes", WorldScreenSpec.WaitingFont, Theme.muted,
                TextAnchor.MiddleCenter);
            UiKit.Stretch(_waiting.rectTransform);
        }

        public void Enter(byte[] mapPayload)
        {
            _pending = MapPacket.Read(mapPayload);
            if (Root.gameObject.activeInHierarchy) Open();
        }

        public void LookAt(Vector2? camera)
        {
            _cameraAt = camera;
            _free = camera.HasValue;
            Place();
        }

        public override void OnShow()
        {
            Listen();
            if (_pending == null && _view == null && Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap) is TextAsset offline)
                _pending = MapPacket.Read(offline.bytes);
            if (_pending != null) Open();
            if (_view == null) _waiting.gameObject.SetActive(true);
            Place();
        }

        void Open()
        {
            MapData map = _pending;
            _pending = null;
            foreach (Transform child in _viewport) UnityEngine.Object.Destroy(child.gameObject);
            RectTransform node = UiKit.Stretch(UiKit.Node("Map " + map.id, _viewport));
            _view = new MapView(node, map, MapArt.Load(), CharacterSheets.Load());
            _view.FightStarted += OnFight;
            WorldData.Source?.Fill(_hud.State, App.Character);
            _hud.Show(App.Character, map);
            _waiting.text = "Server không gửi lưới cho bản đồ này.";
            _waiting.gameObject.SetActive(map.layout == null);
            if (App.Character != null) _view.ShowHero(App.Character, App.CharacterOptions);
            Place();
        }

        void Place()
        {
            if (_view == null || !Root.gameObject.activeInHierarchy) return;
            Canvas.ForceUpdateCanvases();
            if (_cameraAt.HasValue) _view.Look(_cameraAt.Value + _viewport.rect.size / HudStageSpec.Scale / 2);
            else _view.Follow();
        }

        public override void OnHide()
        {
            DropTransition();
            GameTicker t = GameTicker.Main;
            t.Remove(TickPhase.Input, LatchInput);
            t.Remove(TickPhase.Hero, StepHero);
            t.Remove(TickPhase.Mobs, StepMobs);
            t.Remove(TickPhase.Fx, Present);
        }

        void Listen()
        {
            GameTicker t = GameTicker.Main;
            t.Add(TickPhase.Input, LatchInput);
            t.Add(TickPhase.Hero, StepHero);
            t.Add(TickPhase.Mobs, StepMobs);
            t.Add(TickPhase.Fx, Present);
        }

        int _moveDir, _moveVertical;
        bool _moveJump, _moveUpHeld;

        void LatchInput()
        {
            if (_view == null || _free) return;
            bool busy = _hud.WindowOpen || (_view.Entities?.Dialog?.Open ?? false) || _transition != null;
            Vector2 move = busy ? Vector2.zero : GameInput.Move;
            _stickSector = StickSectors.Sector(move.x, move.y, _stickSector, WorldScreenSpec.StickDead);
            if (_keysClearedAt >= 0 && _stickSector != _keysClearedAt) _keysClearedAt = -1;
            int keys = _keysClearedAt >= 0 ? 0 : StickSectors.Keys(_stickSector);
            _moveDir = (keys & StickSpec.Right) != 0 ? 1 : (keys & StickSpec.Left) != 0 ? -1 : 0;
            bool up = (keys & StickSpec.Up) != 0;
            _moveVertical = up ? -1 : (keys & StickSpec.Down) != 0 ? 1 : 0;
            _moveJump = !busy && (GameInput.Pressed(GameAction.Jump) || (up && !_stickUp));
            _stickUp = up;
            _moveUpHeld = !busy && (up || GameInput.Held(GameAction.Jump) && _keysClearedAt < 0);
            if (!busy && GameInput.Pressed(GameAction.Attack)) _view.Attack();
            ClearHeldKeys();
        }

        int _keysClearedAt = -1;
        long _keysCleared;

        void ClearHeldKeys()
        {
            if (_view?.Body == null || _view.Body.KeysCleared == _keysCleared) return;
            _keysCleared = _view.Body.KeysCleared;
            _keysClearedAt = _stickSector;
            _moveDir = _moveVertical = 0;
            _moveJump = _moveUpHeld = false;
        }

        void StepHero()
        {
            if (_view == null || _free) return;
            _view.Move(GameTicker.Main.Delta, _moveDir, _moveVertical, _moveJump, _moveUpHeld);
            ClearHeldKeys();
        }

        void StepMobs() => _view?.Entities?.Update(GameTicker.Main.Tick);

        void Present()
        {
            if (_view == null) return;
            if (_free) _view.Layout();
            else _view.Follow();
            SyncTarget();
        }
    }
}
