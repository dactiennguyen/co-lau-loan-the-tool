using Games.Core.Specs;
using System;
using Games.Controls;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen : UiScreen
    {
        int stickSector = -1;
        bool stickUp;

        RectTransform viewport;
        Text waiting;
        WorldHud hud;
        MapView view;
        MapData pending;
        Vector2? cameraAt;
        bool free;

        protected override void Build(RectTransform root)
        {
            viewport = UiKit.Stretch(UiKit.Node("Viewport", root));

            RectTransform hudRoot = UiKit.Stretch(UiKit.Node("Hud", root));
            hud = new WorldHud(hudRoot, App);
            hud.SwitchTarget += () => view?.SwitchTarget();
            hud.AppearanceChanged += () =>
            {
                if (view != null && App.Character != null) view.ShowHero(App.Character, App.CharacterOptions);
            };
            waiting = UiKit.Label("Waiting", hudRoot, "Không có bản đồ: server chưa gửi và thiếu Resources/OfflineMap.bytes", WorldScreenSpec.WaitingFont, Theme.muted,
                TextAnchor.MiddleCenter);
            UiKit.Stretch(waiting.rectTransform);
        }

        public void Enter(byte[] mapPayload)
        {
            pending = MapPacket.Read(mapPayload);
            if (Root.gameObject.activeInHierarchy) Open();
        }

        public void LookAt(Vector2? camera)
        {
            cameraAt = camera;
            free = camera.HasValue;
            Place();
        }

        public override void OnShow()
        {
            Listen();
            if (pending == null && view == null && Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap) is TextAsset offline)
                pending = MapPacket.Read(offline.bytes);
            if (pending != null) Open();
            if (view == null) waiting.gameObject.SetActive(true);
            Place();
        }

        void Open()
        {
            MapData map = pending;
            pending = null;
            foreach (Transform child in viewport) UnityEngine.Object.Destroy(child.gameObject);
            RectTransform node = UiKit.Stretch(UiKit.Node("Map " + map.id, viewport));
            view = new MapView(node, map, MapArt.Load(), CharacterSheets.Load());
            view.FightStarted += OnFight;
            WorldData.Source?.Fill(hud.State, App.Character);
            hud.Show(App.Character, map);
            waiting.text = "Server không gửi lưới cho bản đồ này.";
            waiting.gameObject.SetActive(map.layout == null);
            if (App.Character != null) view.ShowHero(App.Character, App.CharacterOptions);
            Place();
        }

        void Place()
        {
            if (view == null || !Root.gameObject.activeInHierarchy) return;
            Canvas.ForceUpdateCanvases();
            if (cameraAt.HasValue) view.Look(cameraAt.Value + viewport.rect.size / HudStageSpec.Scale / 2);
            else view.Follow();
        }

        public override void OnHide()
        {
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

        int moveDir, moveVertical;
        bool moveJump, moveUpHeld;

        void LatchInput()
        {
            if (view == null || free) return;
            bool busy = hud.WindowOpen || (view.Entities?.Dialog?.Open ?? false);
            Vector2 move = busy ? Vector2.zero : GameInput.Move;
            stickSector = StickSectors.Sector(move.x, move.y, stickSector, WorldScreenSpec.StickDead);
            int keys = StickSectors.Keys(stickSector);
            moveDir = (keys & StickSpec.Right) != 0 ? 1 : (keys & StickSpec.Left) != 0 ? -1 : 0;
            bool up = (keys & StickSpec.Up) != 0;
            moveVertical = up ? -1 : (keys & StickSpec.Down) != 0 ? 1 : 0;
            moveJump = !busy && (GameInput.Pressed(GameAction.Jump) || (up && !stickUp));
            stickUp = up;
            moveUpHeld = !busy && (up || GameInput.Held(GameAction.Jump));
            if (!busy && GameInput.Pressed(GameAction.Attack)) view.Attack();
        }

        void StepHero()
        {
            if (view == null || free) return;
            view.Move(GameTicker.Main.Delta, moveDir, moveVertical, moveJump, moveUpHeld);
        }

        void StepMobs() => view?.Entities?.Update(GameTicker.Main.Tick);

        void Present()
        {
            if (view == null) return;
            if (free) view.Layout();
            else view.Follow();
            SyncTarget();
        }
    }
}
