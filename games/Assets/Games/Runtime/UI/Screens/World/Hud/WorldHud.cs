using System;
using Games.Core.Auth;
using Games.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// HUD của màn bản đồ như game (com.mh.sqlf.create, native 0x1123b38; ghi chép scratchpad hud.md → docs/app): khung thông tin
    /// nhân vật, cụm nút trên-phải, hàng sự kiện, khung nhiệm vụ, nút điều khiển (joystick / 4 nút, nhảy, đánh, đổi mục tiêu),
    /// chat và các cửa sổ. Thứ tự vẽ như game (dưới → trên): khung thông tin (J2ME) → bảng nhiệm vụ → cụm góc phải → điều khiển
    /// → khung chat + nút chat → dải 18+ và dòng FPS → cửa sổ (Dialog trên stage).
    /// Điều khiển ghi vào <see cref="Games.Controls.GameInput"/> (Move, Jump, Attack); WorldScreen đọc từ đó để cho nhân vật đi.
    /// Việc cần server (đổi mục tiêu, chọn khu, tìm đường, gửi chat) báo ra bằng sự kiện để WorldScreen nối.
    /// </summary>
    public sealed class WorldHud
    {
        readonly RectTransform root;
        readonly GameApp app;
        readonly HudInfo info;
        readonly HudQuest quest;
        readonly HudCluster cluster;
        readonly HudControls controls;
        readonly HudChat chat;
        readonly HudWindows windows;
        readonly Text fps;
        MapData map;
        CharacterRecord character;

        /// <summary>Bấm nút đổi mục tiêu (btn-analog-10 → sqan: chọn mục tiêu kế tiếp).</summary>
        public event Action SwitchTarget;
        /// <summary>Chạm dòng nhiệm vụ: tự tìm đường ("Đang tìm đường...").</summary>
        public event Action QuestPathFind;
        /// <summary>Chọn khu trong cửa sổ Khu vực (game gửi c2s/1173). HUD đã đổi số khu trên ô "Khu N".</summary>
        public event Action<int> ZoneSelected;
        /// <summary>Gửi một dòng chat Lân cận (game gửi c2s/1174). HUD đã thêm dòng vào khung chat.</summary>
        public event Action<string> ChatSent;
        /// <summary>Ngoại hình nhân vật vừa đổi trên máy (Ẩn Nón): vẽ lại nhân vật trên bản đồ.</summary>
        public event Action AppearanceChanged;
        GameObject logoutDialog;

        public WorldHud(RectTransform root, GameApp app)
        {
            this.root = root;
            this.app = app;
            info = new HudInfo(root, () => OpenSelf(0));
            quest = new HudQuest(root);
            quest.PathFind += () => QuestPathFind?.Invoke();
            windows = new HudWindows(root, this);
            cluster = new HudCluster(root, new HudCluster.Actions
            {
                mail = windows.Mail,
                topup = windows.TopUp,
                menu = windows.Menu,
                map = windows.WorldMap,
                zone = windows.Zone,
                events = windows.Events,
                welfare = windows.Welfare,
                baoDien = windows.BaoDien,
                bachHo = windows.BachHo,
                auto = () => windows.Auto(),
            });
            controls = new HudControls(root);
            controls.SwitchTarget += () => SwitchTarget?.Invoke();
            chat = new HudChat(root, () => character != null ? character.name : "");
            chat.Send += text => ChatSent?.Invoke(text);
            chat.Expand += () => windows.Chat(HudState.ChatNear); // HUD group B: cửa sổ Trò chuyện com.g.e.sqkb, mở ở kênh Lân cận (CÒN MỞ: kênh mở đầu chưa đọc)

            // Dải 18+ ui/x1/age_banner (492 × 96) vẽ 246 × 48 ở (255, 0) (tải trong com.d.sqk). [Đo-ảnh 00-map: 254…498 × 0…47]
            Hu.Img(root, "AgeBanner", "ui/x1/age_banner", 255, 0, 246, 48);
            // "FPS: n | Ping: nms" (com.mh.x.sqn): chữ trắng đậm viền, mép trái 11, đáy 490. [Đo-bin chuỗi + Đo-ảnh]
            fps = Hu.Txt(root, "Fps", "", 14, Color.white, true, TextAnchor.LowerLeft, 11, 472, 260, 19, Edge.BL, 1);
            root.gameObject.AddComponent<FpsTicker>().hud = this;
        }

        /// <summary>Số liệu tạm của HUD (HP, EXP, khu, nhiệm vụ…) cho tới khi có gói server.</summary>
        public HudState State { get; } = new HudState();

        public CharacterRecord Character => character;
        public CharacterOptionSet Options => app != null ? app.CharacterOptions : CharacterOptionSet.Default();
        public string MapName => map != null ? map.name : "";

        /// <summary>Đổ dữ liệu nhân vật và bản đồ vào HUD (gọi khi vào bản đồ và khi số liệu đổi).</summary>
        public void Show(CharacterRecord character, MapData map)
        {
            this.character = character;
            this.map = map;
            Refresh();
        }

        /// <summary>Vẽ lại theo <see cref="State"/> và nhân vật hiện tại.</summary>
        public void Refresh()
        {
            info.Show(character, Options, State);
            cluster.Show(MapName, State);
            quest.Show(State);
        }

        // Tạm thời: game gửi c2s/1173 rồi chờ s2c đổi khu; ở đây đổi luôn trên máy.
        internal void SelectZone(int zone)
        {
            State.zone = zone;
            Refresh();
            ZoneSelected?.Invoke(zone);
        }

        internal void SetControlMode(bool fourButtons) => controls.SetMode(fourButtons);

        internal void OpenSelf(int tab) => windows.Self(tab);

        internal void AskLogout()
        {
            windows.Close();
            logoutDialog = UiKit.Confirm(root, "Đăng xuất", "Bạn có muốn đăng xuất không?", () => app?.Logout(), null, "Đồng ý", "Hủy");
        }

        /// <summary>Thu/mở hàng sự kiện góc phải (mũi tên ◄), trượt 0,25 s; <paramref name="instant"/> đặt ngay.</summary>
        public void SetQuickRowOpen(bool open, bool instant = false) => cluster.SetOpen(open, instant);

        Text targetLabel;

        /// <summary>
        /// ATTACK: thẻ mục tiêu góc trên-trái (chữ sqlp.L dựng trong sqlp.j() 0x1279d7c: quái "tên lv cấp", NPC tên). Frida 30/11
        /// (captures/atk1-2026-11-30/combo1.out, chọn Heo Mọi): vẽ "Heo Mọi lv7" bằng com.a.sqd a11 (0x6ca8fc), phông chelthmsd14,
        /// màu ffd700, tại (22, 132) đơn vị stage, neo 8 (trái-trên như tên quái). Dấu iconfocus đứng trước chữ: Còn mở. null hay
        /// rỗng thì ẩn.
        /// </summary>
        public void ShowTarget(string text)
        {
            if (targetLabel == null)
            {
                if (string.IsNullOrEmpty(text)) return;
                targetLabel = Hu.Txt(root, "TargetTab", "", 14, new Color32(0xff, 0xd7, 0x00, 0xff), true, TextAnchor.UpperLeft,
                    22, 132 - CharacterLabel.TextRaise, 300, 20);
                var shadow = targetLabel.gameObject.AddComponent<Shadow>();
                shadow.effectColor = Color.black;
                shadow.effectDistance = new Vector2(CharacterLabel.ShadowOffset, -CharacterLabel.ShadowOffset) * Hu.S;
                targetLabel.raycastTarget = false;
                targetLabel.transform.SetSiblingIndex(0);
            }
            targetLabel.text = text ?? "";
            targetLabel.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>Thêm một dòng vào khung chat (tin từ server: s2c/1174, s2c/1205).</summary>
        public void AddChat(string channel, string name, string text, Color? channelColor = null) => chat.Add(channel, name, text, channelColor);

        /// <summary>
        /// Mở một phần của HUD theo tên (cho mock và phím tắt): menu, self, self-stats, self-skills, mail, settings, worldmap,
        /// zone, events, welfare, baodien, bachho, chat, todo. Trả false nếu không biết tên.
        /// </summary>
        public bool Open(string name)
        {
            switch (name)
            {
                case "menu": windows.Menu(); return true;
                case "self": windows.Self(0); return true;
                case "self-stats": windows.Self(1); return true;
                case "self-skills": windows.Self(2); return true;
                case "mail": windows.Mail(); return true;
                case "settings": windows.Settings(); return true;
                case "worldmap": windows.WorldMap(); return true;
                case "zone": windows.Zone(); return true;
                case "events": windows.Events(); return true;
                case "welfare": windows.Welfare(); return true;
                case "baodien": windows.BaoDien(); return true;
                case "bachho": windows.BachHo(); return true;
                case "chat": chat.Open(); return true;
                case "todo": windows.Todo("Danh hiệu"); return true;
                // HUD group A
                case "nap": windows.TopUp(); return true;
                case "auto": windows.Auto(); return true;
                case "auto-bottom": windows.Auto(true); return true;
                case "titles": windows.Titles(); return true;
                case "quests": windows.Quests(0); return true;
                case "quests-side": windows.Quests(1); return true;
                case "friends": windows.Friends(); return true;
                case "clan": windows.Clan(); return true;
                case "clan-member": HudWindows.DemoClan(State); windows.Clan(); return true;
                case "clan-activity": HudWindows.DemoClan(State); windows.Clan(1); return true;
                case "clan-members": HudWindows.DemoClan(State); windows.Clan(2); return true;
                case "clan-log": HudWindows.DemoClan(State); windows.Clan(3); return true;
                default: return windows.OpenB(name); // HUD group B: HudWindowsB.OpenB
            }
        }

        /// <summary>Đang mở cửa sổ (Bản thân, Menu…): nhân vật đứng yên như khi game mở cửa sổ.</summary>
        public bool WindowOpen => windows.Current != null || logoutDialog != null;

        /// <summary>Ngoại hình nhân vật đổi (Ẩn Nón): vẽ lại HUD và báo <see cref="AppearanceChanged"/>.</summary>
        internal void LookChanged()
        {
            Refresh();
            AppearanceChanged?.Invoke();
        }

        /// <summary>Đóng cửa sổ đang mở và khung chat.</summary>
        public void CloseAll()
        {
            windows.Close();
            chat.Close();
        }

        void Tick(float smoothed) =>
            fps.text = $"FPS: {Mathf.RoundToInt(smoothed)} | Ping: {(State.ping >= 0 ? State.ping + "ms" : "--")}";

        sealed class FpsTicker : MonoBehaviour
        {
            public WorldHud hud;
            float smoothed = 60, next;

            void Update()
            {
                float dt = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
                smoothed = Mathf.Lerp(smoothed, 1f / dt, 0.1f);
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.5f;
                hud?.Tick(smoothed);
            }
        }
    }
}
