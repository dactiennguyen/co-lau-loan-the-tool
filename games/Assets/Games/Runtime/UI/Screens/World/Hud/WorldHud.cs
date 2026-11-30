using System;
using Games.Core.Auth;
using Games.Core.World;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.WorldHudSpec;

namespace Games.UI.Screens
{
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

        public event Action SwitchTarget;
        public event Action QuestPathFind;
        public event Action<int> ZoneSelected;
        public event Action<string> ChatSent;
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
            chat.Expand += () => windows.Chat(HudState.ChatNear);

            Hu.Img(root, "AgeBanner", Spec.AgeBanner, Spec.AgeBannerRect);
            fps = Hu.Txt(root, "Fps", "", Spec.FpsSize, Color.white, true, TextAnchor.LowerLeft, Spec.Fps, Edge.BL, HudFontSpec.Outline);
            root.gameObject.AddComponent<FpsTicker>().hud = this;
        }

        public HudState State { get; } = new HudState();

        public CharacterRecord Character => character;
        public CharacterOptionSet Options => app != null ? app.CharacterOptions : CharacterOptionSet.Default();
        public string MapName => map != null ? map.name : "";

        public void Show(CharacterRecord character, MapData map)
        {
            this.character = character;
            this.map = map;
            Refresh();
        }

        public void Refresh()
        {
            info.Show(character, Options, State);
            cluster.Show(MapName, State);
            quest.Show(State);
        }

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

        public void SetQuickRowOpen(bool open, bool instant = false) => cluster.SetOpen(open, instant);

        Text targetLabel;

        public void ShowTarget(string text)
        {
            if (targetLabel == null)
            {
                if (string.IsNullOrEmpty(text)) return;
                targetLabel = Hu.Txt(root, "TargetTab", "", Spec.TargetSize, UiColor.Of(Palette.Name.Gold), true, TextAnchor.UpperLeft,
                    Spec.TargetX, Spec.TargetY - CharacterLabelSpec.TextRaise, Spec.TargetW, Spec.TargetH);
                var shadow = targetLabel.gameObject.AddComponent<Shadow>();
                shadow.effectColor = Color.black;
                shadow.effectDistance = new Vector2(CharacterLabelSpec.ShadowOffset, -CharacterLabelSpec.ShadowOffset) * HudStageSpec.Scale;
                targetLabel.raycastTarget = false;
                targetLabel.transform.SetSiblingIndex(0);
            }
            targetLabel.text = text ?? "";
            targetLabel.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void AddChat(string channel, string name, string text, Color? channelColor = null) => chat.Add(channel, name, text, channelColor);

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
                default: return windows.OpenB(name);
            }
        }

        public bool WindowOpen => windows.Current != null || logoutDialog != null;

        internal void LookChanged()
        {
            Refresh();
            AppearanceChanged?.Invoke();
        }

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
            float smoothed = Spec.FpsStart, next;

            void Update()
            {
                float dt = Mathf.Max(Time.unscaledDeltaTime, Spec.FpsMinDelta);
                smoothed = Mathf.Lerp(smoothed, 1f / dt, Spec.FpsSmoothing);
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + Spec.FpsInterval;
                hud?.Tick(smoothed);
            }
        }
    }
}
