using System;
using Games.Controls;
using Games.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Màn trong game: vẽ bản đồ từ gói Map của server (<see cref="Enter"/>). Khi chưa nhận gói nào (client chưa nối
    /// server) màn đọc gói Map dựng sẵn <c>Resources/OfflineMap.bytes</c> (M1, <c>npm run export:maps</c>), nên luôn có
    /// bản đồ; gói của server tới sau thì thay. Joystick hoặc phím trái/phải cho nhân vật chạy, nút nhảy (Space, K, hoặc đẩy
    /// joystick lên) để nhảy; đứng ở thang thì lên/xuống để bám và leo, trên thang sang ngang thì bước ra (<see cref="PlatformBody"/>);
    /// camera bám nhân vật như game.
    /// </summary>
    public sealed partial class WorldScreen : UiScreen
    {
        /// <summary>
        /// Cung joystick của khung trước (sqct.C), −1 là không đẩy. Joystick của game là joystick số (<see cref="StickSectors"/>):
        /// vùng chết 0,2 bán kính núm, 8 cung, giữ cung cũ khi lệch chưa quá 8°.
        /// </summary>
        int stickSector = -1;
        /// <summary>
        /// Vùng chết của game (0,2 bán kính núm) đổi sang thang của GameInput.Move: joystick ảo đã bỏ vùng chết riêng
        /// (Stick.DefaultDeadZone) rồi giãn phần còn lại về 0–1, nên 0,2 bán kính thành (0,2 − 0,15)/(1 − 0,15).
        /// </summary>
        static readonly float StickDead = (StickSectors.DeadZone - Games.Core.Controls.Stick.DefaultDeadZone) / (1 - Games.Core.Controls.Stick.DefaultDeadZone);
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
            // Ẩn Nón đổi trên máy: vẽ lại nhân vật trên bản đồ (mũ hay tóc).
            hud.SwitchTarget += () => view?.SwitchTarget(); // nút đổi mục tiêu (WorldScreen.Attack.cs)
            hud.AppearanceChanged += () =>
            {
                if (view != null && App.Character != null) view.ShowHero(App.Character, App.CharacterOptions);
            };
            waiting = UiKit.Label("Waiting", hudRoot, "Không có bản đồ: server chưa gửi và thiếu Resources/OfflineMap.bytes", 22, Theme.muted,
                TextAnchor.MiddleCenter);
            UiKit.Stretch(waiting.rectTransform);
        }

        /// <summary>
        /// Gói Map (opcode 14) vừa nhận: đọc và vẽ bản đồ. Gọi được trước hoặc sau khi màn hiện. Gói hỏng thì ném
        /// <see cref="FormatException"/> và giữ bản đồ cũ.
        /// </summary>
        public void Enter(byte[] mapPayload)
        {
            pending = MapPacket.Read(mapPayload);
            if (Root.gameObject.activeInHierarchy) Open();
        }

        /// <summary>Đặt góc trên-trái camera (đơn vị client) thay vì theo nhân vật; null là theo nhân vật. Dùng khi so ảnh chụp.</summary>
        public void LookAt(Vector2? camera)
        {
            cameraAt = camera;
            free = camera.HasValue;
            Place();
        }

        /// <summary>Gói Map dựng sẵn trong client, dùng khi server chưa gửi gói nào.</summary>
        public const string OfflineMap = "OfflineMap";

        public override void OnShow()
        {
            if (pending == null && view == null && Resources.Load<TextAsset>(OfflineMap) is TextAsset offline)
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
            view.FightStarted += OnFight; // chém trúng quái: chỗ gửi c2s/15 (WorldScreen.Attack.cs)
            MockWorld.Fill(hud.State, App.Character); // MOCK DATA: đồ, thư, chợ… giả khi chưa có server (Runtime/App/MockWorld.cs)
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
            if (cameraAt.HasValue) view.Look(cameraAt.Value + viewport.rect.size / MapView.Scale / 2);
            else view.Follow();
        }

        protected override void Update()
        {
            if (view == null) return;
            if (free)
            {
                // Camera đặt tay (so ảnh chụp): không cho nhân vật đi.
                view.Layout();
                SyncTarget();
                return;
            }
            // Cửa sổ HUD hoặc hộp thoại NPC đang mở: nhân vật đứng yên.
            bool busy = hud.WindowOpen || (view.Entities?.Dialog?.Open ?? false);
            Vector2 move = busy ? Vector2.zero : GameInput.Move;
            // Joystick (hoặc phím mũi tên) thành bốn phím như sqct.f13: cung theo góc, phím theo bảng sqct.k.
            stickSector = StickSectors.Sector(move.x, move.y, stickSector, StickDead);
            int keys = StickSectors.Keys(stickSector);
            int dir = (keys & StickSectors.Right) != 0 ? 1 : (keys & StickSectors.Left) != 0 ? -1 : 0;
            bool up = (keys & StickSectors.Up) != 0;
            // Giữ lên/xuống (sqcf.e[0], e[1]): leo thang, bay; vừa đẩy lên hoặc bấm nhảy: bám thang nếu đứng ở thang, không thì nhảy.
            int vertical = up ? -1 : (keys & StickSectors.Down) != 0 ? 1 : 0;
            bool jump = !busy && (GameInput.Pressed(GameAction.Jump) || (up && !stickUp));
            stickUp = up;
            bool upHeld = !busy && (up || GameInput.Held(GameAction.Jump));
            if (!busy && GameInput.Pressed(GameAction.Attack)) view.Attack(); // nút chém / phím J (WorldScreen.Attack.cs)
            view.Move(Time.deltaTime, dir, vertical, jump, upHeld);
            view.Follow();
            SyncTarget(); // thẻ mục tiêu góc trên-trái (WorldScreen.Attack.cs)
        }
    }
}
