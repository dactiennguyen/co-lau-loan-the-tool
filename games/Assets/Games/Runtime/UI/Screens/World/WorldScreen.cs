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
    /// bản đồ; gói của server tới sau thì thay. Chưa có va chạm: joystick hoặc phím mũi tên dời camera để xem bản đồ;
    /// phím C về lại nhân vật.
    /// </summary>
    public sealed class WorldScreen : UiScreen
    {
        /// <summary>Tốc độ dời camera, đơn vị client mỗi giây.</summary>
        const float PanSpeed = 700;

        RectTransform viewport;
        Text who, place, waiting;
        MapView view;
        MapData pending;
        Vector2? cameraAt;
        bool free;

        protected override void Build(RectTransform root)
        {
            viewport = UiKit.Stretch(UiKit.Node("Viewport", root));

            RectTransform hud = UiKit.Stretch(UiKit.Node("Hud", root));
            who = UiKit.Label("Who", hud, "", 20, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            Corner(who.rectTransform, new Vector2(0, 1), new Vector2(16, -12));
            place = UiKit.Label("Place", hud, "", 20, Color.white, TextAnchor.UpperRight, FontStyle.Bold);
            Corner(place.rectTransform, new Vector2(1, 1), new Vector2(-16, -12));
            foreach (Text t in new[] { who, place }) t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            waiting = UiKit.Label("Waiting", hud, "Không có bản đồ: server chưa gửi và thiếu Resources/OfflineMap.bytes", 22, Theme.muted,
                TextAnchor.MiddleCenter);
            UiKit.Stretch(waiting.rectTransform);

            Button back = UiKit.Button("Lobby", hud, "Sảnh", () => App.Show<LobbyScreen>(), false);
            RectTransform b = (RectTransform)back.transform;
            b.anchorMin = b.anchorMax = b.pivot = new Vector2(0, 0);
            b.sizeDelta = new Vector2(120, 48);
            b.anchoredPosition = new Vector2(16, 16);

            if (GameInput.TouchScreen)
            {
                VirtualJoystick stick = UiKit.Joystick(hud, 200);
                RectTransform s = (RectTransform)stick.transform;
                s.anchorMin = s.anchorMax = s.pivot = new Vector2(0, 0);
                s.anchoredPosition = new Vector2(150, 80);
            }
        }

        static void Corner(RectTransform rt, Vector2 corner, Vector2 offset)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.sizeDelta = new Vector2(520, 30);
            rt.anchoredPosition = offset;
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
            var c = App.Character;
            who.text = c != null ? $"{c.name}   Cấp {c.level}" : "";
            if (view == null) waiting.gameObject.SetActive(true);
            Place();
        }

        void Open()
        {
            MapData map = pending;
            pending = null;
            foreach (Transform child in viewport) UnityEngine.Object.Destroy(child.gameObject);
            RectTransform node = UiKit.Stretch(UiKit.Node("Map " + map.id, viewport));
            view = new MapView(node, map, MapArt.Load(), Resources.Load<CharacterCreateArt>("CharacterCreateArt"));
            place.text = map.name;
            waiting.text = "Server không gửi lưới cho bản đồ này.";
            waiting.gameObject.SetActive(map.layout == null);
            if (App.Character != null) view.ShowHero(App.Character.appearance, App.CharacterOptions);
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
            Vector2 move = GameInput.Move;
            if (Input.GetKeyDown(KeyCode.C))
            {
                free = false;
                cameraAt = null;
            }
            if (move.sqrMagnitude > 0.01f)
            {
                free = true;
                Vector2 half = viewport.rect.size / MapView.Scale / 2;
                view.Look(view.Camera + half + new Vector2(move.x, -move.y) * PanSpeed * Time.unscaledDeltaTime);
            }
            else if (!free) view.Follow();
            else view.Layout();
        }
    }
}
