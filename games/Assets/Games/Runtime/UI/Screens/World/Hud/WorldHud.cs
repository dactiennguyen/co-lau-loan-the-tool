using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.AutoFarm;
using Games.Core.ClanWar;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Map;
using Games.Core.Snow;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.WorldHudSpec;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        // Các phần (WorldHud.Guide/Craft/Auto/MailMarket.cs) đọc state chung qua host: các trường dưới là internal.
        internal readonly RectTransform _root;
        readonly GameApp _app;
        internal readonly AutoFarmController _autoFarm;
        internal readonly HudInfo _info;
        readonly HudInfo _selected;
        readonly HudEffects _effects;
        internal readonly HudQuest _quest;
        internal readonly HudCluster _cluster;
        readonly HudControls _controls;
        readonly HudChat _chat;
        internal readonly HudWindows _windows;
        readonly WorldHudAuto _auto;
        readonly WorldHudCraft _craft;
        readonly WorldHudGuide _guide;
        readonly WorldHudMailMarket _mailMarket;
        readonly Text _fps;
        MapData _map;
        CharacterRecord _character;

        public event Action SwitchTarget;
        public event Action<Vector2> MapTap;
        public event Action QuestPathFind;
        /// <summary>Tab "Đấu": nút Báo danh / Rời hàng (Online: WorldScreen gửi gói).</summary>
        public event Action ArenaSignup, ArenaLeave;
        public event Action<int> ZoneSelected;
        /// <summary>Offline: vừa nói ở kênh Lân cận (bóng chat của mình). Online không bắn: bóng đi theo tin server gửi lại.</summary>
        public event Action<string> ChatSent;
        public event Action AppearanceChanged;
        internal GameObject _logoutDialog;

        /// <param name="autoFarm">tự động ngoài bản đồ của phiên (màn bản đồ giữ); null: một bộ riêng chưa nối gì (test, mock).</param>
        public WorldHud(RectTransform root, GameApp app, AutoFarmController autoFarm = null)
        {
            _autoFarm = autoFarm ?? new AutoFarmController(new NoAutoTransport());
            _app = app;
            _auto = new WorldHudAuto(this);
            _craft = new WorldHudCraft(this);
            _mailMarket = new WorldHudMailMarket(this);
            State = NewHudState();
            _root = root;
            _info = new HudInfo(root, () => OpenSelf(0));
            _selected = new HudInfo(root, TapSelected, true);
            _selected.Visible = false;
            _effects = new HudEffects(root, AskEffect);
            _quest = new HudQuest(root);
            _quest.PathFind += () => QuestPathFind?.Invoke();
            _quest.ArenaSignup += () => ArenaSignup?.Invoke();
            _quest.ArenaLeave += () => ArenaLeave?.Invoke();
            _windows = new HudWindows(root, this);
            root.gameObject.AddComponent<HudTeardown>().Gone = _windows.Teardown;
            _cluster = new HudCluster(root, new HudCluster.Actions
            {
                Mail = _windows.Mail,
                Donate = _windows.Donate,
                Topup = _windows.TopUp,
                Menu = _windows.Menu,
                Map = _windows.WorldMap,
                Zone = TapZone,
                Events = _windows.Events,
                Welfare = _windows.Welfare,
                Ranking = _windows.Ranking,
                BachHo = _windows.BachHo,
                Auto = () => _windows.Auto(),
            });
            _clanWar = new HudClanWarFrame(root, StageMode.Portrait, OpenClanWarRanking);
            _controls = new HudControls(root);
            _controls.SwitchTarget += () => SwitchTarget?.Invoke();
            _controls.MapTap += p => MapTap?.Invoke(p);
            _chat = new HudChat(root);
            _chat.Send = text => Say(ChatState.ChatNear, text);
            _chat.Expand += () => _windows.Chat(ChatState.ChatNear);
            _auto.Build();

            // Online: Ping đo trên kết nối thật; Offline (ảnh mock, dữ liệu giả): số của HudState.
            _fps = FpsPingLabel.Corner(root, () => _app != null && _app.Services?.Network != null ? _app.Services.Network.Ping : State.Frame.Ping);
            UiKit.Txt(root, "Version", "v" + AppSpec.Version, TextStyle.Heading(Spec.FpsSize, Color.white, TextAnchor.LowerRight).Outlined(HudFontSpec.Outline), Spec.Version, Edge.BR).raycastTarget = false;
            _guide = new WorldHudGuide(this);
        }

        public HudState State { get; private set; }

        /// <summary>Tự động ngoài bản đồ mà thanh, cửa sổ Tự động đọc.</summary>
        public AutoFarmController AutoFarm => _autoFarm;

        /// <summary>Nguồn dữ liệu HUD của phiên (<see cref="Services.WorldData"/>); null khi không có app (test).</summary>
        internal IWorldDataSource WorldSource => _app?.Services?.WorldData;

        /// <summary>Nguồn giả của chế độ Offline (Games.Dev); null khi không có app (test).</summary>
        internal OfflineMocks Mocks => _app?.Services?.Offline;

        /// <summary>Game tự thoát (vd. đổi màn dọc/ngang): qua <see cref="GameApp.Quit"/> để không hỏi Ẩn / Tắt hẳn khi đang tự động.</summary>
        internal void QuitGame()
        {
            if (_app != null) _app.Quit();
            else Application.Quit();
        }

        /// <summary>HUD trống, cài đặt tự chơi của phiên, nguồn dữ liệu đổ dữ liệu ban đầu (<see cref="IWorldDataSource.Seed"/>).</summary>
        HudState NewHudState()
        {
            var s = new HudState { Auto = { Config = _autoFarm.Play } };
            WorldSource?.Seed(s);
            return s;
        }

        /// <summary>Nguồn dữ liệu HUD vừa đổi (Offline ↔ Online): bỏ dữ liệu của nguồn cũ, đóng cửa sổ đang mở.</summary>
        public void NewState()
        {
            _windows.Close();
            bool full = State.Frame.QuickRowFull; // hàng nút có ô Tự động hay không là của bản game, không thuộc nguồn dữ liệu
            State = NewHudState();
            State.Frame.QuickRowFull = full;
            _chat.Reset(); // dòng chat trên màn chơi nằm ngoài HudState
            _effects.Rebuild(State);
            ResetGuide();
        }

        public CharacterRecord Character => _character;
        public CharacterOptionSet Options => _app != null ? _app.CharacterOptions : CharacterOptionSet.Default();
        public string MapName => _map != null ? _map.name : "";

        public void Show(CharacterRecord character, MapData map)
        {
            if (!ReferenceEquals(character, _character)) ResetGuide();
            _character = character;
            _map = map;
            State.Zone.Arrow = HudLogic.ZoneArrow(State.Frame.SpecialScene, State.Zone.NoZoneMaps, map != null ? map.id : -1)
                && !ClanWarRules.OnField(map != null ? map.id : -1);
            // sqeb.h(): tab "Đấu" chỉ có ở Đấu Trường (squd.d == 28, tức M29).
            State.Arena.InArena = map != null && map.id == Games.Core.Arena.ArenaSpec.Map;
            State.ClanWar.OnField = map != null && ClanWarRules.OnField(map.id);
            _effects.Rebuild(State);
            Refresh();
            ClanWarUpdated();
        }

        /// <summary>Hỏi server thông tin chuyển khoản của cửa sổ Donate, false khi không gửi được; null khi không có server (mock, test).</summary>
        public System.Func<bool> DonateAsk;

        /// <summary>Lưu ảnh PNG theo tên, báo được hay không (nút Lưu ảnh QR; test thay bằng hàm giả).</summary>
        public System.Action<byte[], string, System.Action<bool>> SaveImage = PhotoSaver.Save;

        /// <summary>Quản trị vừa lưu cấu hình Donate (<see cref="HudState.DonateButton"/>): hiện hay ẩn nút, cửa sổ đang mở hỏi lại.</summary>
        public void DonateUpdated()
        {
            _cluster.Show(MapName, State);
            _windows.DonateConfigChanged();
        }

        /// <summary>Server vừa trả lời <see cref="DonateAsk"/> (<see cref="HudState.Donate"/>).</summary>
        public void DonateArrived() => _windows.DonateArrived();

        public void Refresh()
        {
            _info.Show(_character, Options, State);
            _effects.Sync(State);
            _cluster.Show(MapName, State);
            _quest.Show(State);
        }

        /// <summary>Chế độ Online: gửi chat lên server (kênh của <see cref="HudState"/>), trả câu lỗi hay "" khi đã gửi; tin hiện
        /// khi server gửi lại (<see cref="Hear"/>). null: Offline, tin lân cận hiện ngay trên máy.</summary>
        public Func<int, string, string> ChatHandler;

        /// <summary>Chế độ Online: gửi đổi khu, trả câu lỗi hay "" khi đã gửi; khu đổi khi server trả gói Zone. null: Offline,
        /// đổi ngay trên máy.</summary>
        public Func<int, string> ZoneHandler;

        /// <summary>Cửa sổ Khu vực vừa mở (Online: xin danh sách khu, server trả bằng gói Zones).</summary>
        public event Action ZonesWanted;

        internal HudEffects Effects => _effects;

        internal static string NotConnected => L.T("common.error.not_connected");

        /// <summary>Chế độ Online: gửi mã quà tặng đã chuẩn hoá, trả câu lỗi hay "" khi đã gửi; kết quả về
        /// <see cref="WelfareState.Gift"/>. null: Offline, báo chưa nối máy chủ.</summary>
        public Func<string, string> GiftHandler;

        /// <summary>Gửi một tin chat; trả câu lỗi để báo người chơi, "" khi đã gửi.</summary>
        internal string Say(int channel, string text)
        {
            if (ChatHandler != null) return ChatHandler(channel, text);
            if (channel != ChatState.ChatNear) return NotConnected;
            ChatSent?.Invoke(text);
            Hear(ChatState.ChatNear, _character != null ? _character.name : "", text);
            return "";
        }

        /// <summary>Thêm một tin vào kênh <paramref name="channel"/> (của <see cref="HudState"/>): vào lịch sử, dòng chat trên màn
        /// chơi (trừ chat thế giới khi đã ẩn) và cửa sổ Trò chuyện đang mở.</summary>
        public void Hear(int channel, string name, string text) =>
            Hear(new ChatState.ChatLine { Channel = channel, Name = name ?? "", Text = text ?? "" });

        /// <summary>Thêm một dòng đã dựng sẵn (tin riêng có người để trả lời: <see cref="ChatState.ChatLine.PeerId"/>).</summary>
        public void Hear(ChatState.ChatLine line)
        {
            // Người bị chặn chat: không dòng chat, không bóng (docs/app/events/09-players-chat.md#chặn-chat-và-báo-cáo, MN2).
            if (State.Social.IsBlocked(line.SenderId)) return;
            State.Chat.Add(line);
            ShowLine(line);
            _windows.ChatChanged();
        }

        void ShowLine(ChatState.ChatLine line)
        {
            int channel = line.Channel;
            if (channel == ChatState.ChatWorld && State.Chat.HideWorld) return;
            _chat.Add(ChatState.ChatChannelName(channel), line.Name ?? "", line.Text ?? "", WorldChatWindow.ChannelColor(channel));
        }

        internal void SelectZone(int zone)
        {
            if (ZoneHandler != null)
            {
                string error = ZoneHandler(zone);
                if (!string.IsNullOrEmpty(error)) UiKit.Toast(_root, error);
                else ZoneSelected?.Invoke(zone);
                return;
            }
            State.Zone.Current = zone;
            Refresh();
            ZoneSelected?.Invoke(zone);
        }

        internal void WantZones() => ZonesWanted?.Invoke();

        /// <summary>Bản đồ thế giới vừa mở bởi người chơi (Online: xin cấp, khoá từng dòng; server trả gói WorldMap).</summary>
        public event Action WorldMapWanted;

        internal void WantWorldMap() => WorldMapWanted?.Invoke();

        /// <summary>Server bảo mở Bản đồ thế giới (biển "Bản đồ", "Trở Về", "Sơn Vi"): dữ liệu đã có trong <see cref="State"/>, không xin lại.</summary>
        public void ShowWorldMap() => _windows.WorldMapShow();

        /// <summary>Cấp, khoá trong <see cref="State"/> vừa đổi: vẽ lại Bản đồ thế giới nếu đang mở.</summary>
        public void WorldMapUpdated() => _windows.WorldMapChanged();

        /// <summary>Danh sách khu trong <see cref="State"/> vừa đổi: vẽ lại cửa sổ Khu vực nếu đang mở.</summary>
        public void ZonesUpdated()
        {
            Refresh();
            _windows.ZonesChanged();
        }

        internal void SetControlMode(bool fourButtons) => _controls.SetMode(fourButtons);

        // docs/app/battle-ui.md#nút-lệnh-của-hud-comgtsqag
        public void SetAction(string label, Action fire) => _controls.ActionButton.Set(label, fire);

        public void ClearAction() => _controls.ActionButton.Clear();

        internal HudActionButton ActionButton => _controls.ActionButton;

        internal Transform Root => _root;

        internal void OpenSelf(int tab) => _windows.Self(tab);

        /// <summary>Bấm ngôi sao dưới khung nhân vật: giờ còn lại; khoá EXP thì có nút Gỡ bỏ (game-server/docs/rules/items.md#khoá-exp).</summary>
        internal void AskEffect(EffectState.TimedEffect e)
        {
            string left = HudLogic.EffectLeft(State.Effects.Left(e, GameClock.UtcNowMs));
            if (e.Kind != HudEffectSpec.ExpLockKind)
            {
                UiKit.Notice(_root, L.F("hud.effect.x2_body", ("left", left)));
                return;
            }
            UiKit.Ask(_root, L.F("hud.effect.lock_body", ("left", left)), () =>
            {
                string error = WorldSource?.EndExpLock(State);
                if (!string.IsNullOrEmpty(error)) UiKit.Toast(_root, error);
                Refresh();
            }, null, L.T("hud.effect.lock_remove"), L.T("hud.effect.close"));
        }

        // docs/app/hud-windows.md#hộp-hỏi-comgesqam
        internal void AskLogout()
        {
            _windows.Close();
            _logoutDialog = UiKit.Ask(_root, L.T("hud.logout.ask"), () => _app?.Logout());
        }

        public void SetQuickRowOpen(bool open, bool instant = false) => _cluster.SetOpen(open, instant);

        /// <summary>Nhóm HUD chơi (<c>sqlf.p</c>) đang hiện; mũi tên nhiệm vụ chỉ vẽ khi nhóm này hiện.</summary>
        public bool PlayVisible => _quest.Root.activeSelf;

        public void SetPlayVisible(bool visible)
        {
            _quest.Root.SetActive(visible);
            _cluster.Root.SetActive(visible);
            ClanWarUpdated();
            _controls.Root.SetActive(visible);
            _chat.Root.SetActive(visible);
            // sqdo.a(): màn dọc mà nhóm sqlf.p ẩn thì dòng FPS lên góc trên trái.
            FpsPingLabel.Place(_fps, !visible && StageMode.Portrait);
        }

        bool _sceneHidden, _selectedWasVisible, _targetWasVisible;

        /// <summary>
        /// Màn đen lúc đổi cảnh (docs/app/map-swap.md): ẩn nhóm chơi (<c>sqir.s()</c> ẩn <c>sqlf.p</c>) và những gì game gốc vẽ trong
        /// cảnh (khung nhân vật, khung người đang chọn, thẻ mục tiêu: <c>sqir.a(sql, II)</c>); dòng FPS vẫn hiện.
        /// </summary>
        public void SetSceneVisible(bool visible)
        {
            if (visible == !_sceneHidden) return;
            _sceneHidden = !visible;
            SetPlayVisible(visible);
            _info.Visible = visible;
            if (!visible)
            {
                _selectedWasVisible = _selected.Visible;
                _targetWasVisible = _targetCard != null && _targetCard.gameObject.activeSelf;
                _selected.Visible = false;
                if (_targetCard != null) _targetCard.gameObject.SetActive(false);
                return;
            }
            _selected.Visible = _selectedWasVisible;
            if (_targetCard != null) _targetCard.gameObject.SetActive(_targetWasVisible);
        }

        /// <summary>Đang ở màn đen đổi cảnh (<see cref="SetSceneVisible"/>).</summary>
        public bool SceneHidden => _sceneHidden;

        public void SetPathFinding(bool finding)
        {
            State.Quest.PathFinding = finding;
            _quest.Show(State);
        }

        static readonly System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> Hits =
            new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();

        // docs/app/quest-pathfind.md#huỷ-khi-người-chơi-chạm
        /// <summary>Vật trên cùng dưới điểm chạm thuộc bảng nhiệm vụ (<c>stage.hit</c> rồi <c>isDescendantOf(sqlf.o)</c> trong
        /// <c>com.mh.b.sqd.touchDown</c> 0x1a66930).</summary>
        public bool PointerOnQuestPanel(Vector2 screen)
        {
            UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return false;
            Hits.Clear();
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = screen }, Hits);
            return Hits.Count > 0 && Hits[0].gameObject != null && Hits[0].gameObject.transform.IsChildOf(_quest.Root.transform);
        }

        RectTransform _targetCard;
        Image _targetBacking;
        Text _targetLabel;

        public void ShowTarget(string text)
        {
            if (_targetCard == null)
            {
                if (string.IsNullOrEmpty(text)) return;
                _targetCard = UiKit.Fill(_root, "TargetCard");
                _targetCard.SetSiblingIndex(0);
                _targetBacking = UiKit.Nine(_targetCard, "Backing", HudClusterSpec.DimOverlay, HudClusterSpec.DimSlice, 0, Spec.Card.Y, 0, Spec.Card.BackingH);
                AttackArt art = AttackArt.Load();
                Image focus = UiKit.Image("Focus", _targetCard, Color.white, art != null ? art.focus : null);
                focus.raycastTarget = false;
                UiKit.Put(focus.rectTransform, Spec.Card.Focus);
                _targetLabel = UiKit.Txt(_targetCard, "TargetTab", "", TextStyle.Heading(Spec.TargetSize, UiColor.Of(Palette.Name.Gold), TextAnchor.UpperLeft),
                    Spec.Card.TextX, Spec.Card.TextY - CharacterLabelSpec.TextRaise, Spec.TargetW, Spec.TargetH);
                Shadow shadow = _targetLabel.gameObject.AddComponent<Shadow>();
                shadow.effectColor = Color.black;
                shadow.effectDistance = new Vector2(CharacterLabelSpec.ShadowOffset, -CharacterLabelSpec.ShadowOffset) * HudStageSpec.Scale;
                _targetLabel.raycastTarget = false;
            }
            _targetLabel.text = text ?? "";
            float w = HudInfo.Width(_targetLabel, _targetLabel.text) + Spec.Card.BackingPad;
            _targetBacking.rectTransform.sizeDelta = new Vector2(w, Spec.Card.BackingH) * HudStageSpec.Scale;
            if (_sceneHidden) _targetWasVisible = !string.IsNullOrEmpty(text);
            _targetCard.gameObject.SetActive(!_sceneHidden && !string.IsNullOrEmpty(text));
        }

        public void ShowSelected(CharacterRecord look, long hp, long maxHp)
        {
            if (_sceneHidden) _selectedWasVisible = look != null;
            else _selected.Visible = look != null;
            if (look != null) _selected.Show(look, CharacterOptionSet.Default(), hp, maxHp, 0, false);
        }

        public void AddChat(string channel, string name, string text, Color? channelColor = null) => _chat.Add(channel, name, text, channelColor);

        public bool Open(string name)
        {
            switch (name)
            {
                case "menu": _windows.Menu(); return true;
                case "self": _windows.Self(0); return true;
                case "self-stats": _windows.Self(1); return true;
                case "self-skills": _windows.Self(2); return true;
                case "mail": _windows.Mail(); return true;
                case "settings": _windows.Settings(); return true;
                case "security": _windows.Security(); return true;
                case "rename": _windows.Rename(); return true;
                case "look": _windows.Look(); return true;
                case "worldmap": _windows.WorldMap(); return true;
                case "zone": _windows.Zone(); return true;
                case "events": _windows.Events(); return true;
                case "welfare": _windows.Welfare(); return true;
                case "baodien": _windows.BaoDien(); return true;
                case "privilege": _windows.Privilege(); return true;
                case "bachho": _windows.BachHo(); return true;
                case "donate": _windows.Donate(); return true;
                case "stash": _windows.Stash(); return true;
                case "trials": _windows.Trials(); return true;
                case "snow-craft": _windows.Snow(SnowTab.Craft); return true;
                case "snow-boxes": _windows.Snow(SnowTab.Boxes); return true;
                case "snow-build": _windows.Snow(SnowTab.Build); return true;
                case "snow-ranking": _windows.Snow(SnowTab.Ranking); return true;
                case "chat": _chat.Open(); return true;
                case "todo": _windows.Todo(L.T("hud.todo.titles")); return true;
                case "nap": _windows.TopUp(); return true;
                case "auto": _windows.Auto(); return true;
                case "auto-skill": _windows.Auto(AutoWindow.ScrollSkill); return true;
                case "auto-mana": case "auto-bottom": _windows.Auto(AutoWindow.ScrollBottom); return true;
                case "titles": _windows.Titles(); return true;
                case "quests": _windows.Quests(0); return true;
                case "quests-side": _windows.Quests(1); return true;
                case "friends": _windows.Friends(); return true;
                case "clan": _windows.Clan(); return true;
                case "clan-activity": _windows.Clan(Games.Core.Clan.ClanTab.Activity); return true;
                case "clan-members": _windows.Clan(Games.Core.Clan.ClanTab.Members); return true;
                case "clan-applications": _windows.Clan(Games.Core.Clan.ClanTab.Applications); return true;
                case "clan-log": _windows.Clan(Games.Core.Clan.ClanTab.Log); return true;
                case "clan-logistics": _windows.Logistics(Games.Core.Clan.LogisticsTab.Tactics); return true;
                case "clan-supplies": _windows.Logistics(Games.Core.Clan.LogisticsTab.Supplies); return true;
                default: return _windows.OpenByName(name);
            }
        }

        public bool WindowOpen => _windows.Current != null || _logoutDialog != null;

        internal void LookChanged()
        {
            Refresh();
            AppearanceChanged?.Invoke();
        }

        /// <summary>Gói nhân vật/túi đồ của server vừa đổi <see cref="State"/> (chế độ Online): vẽ lại HUD, cửa sổ đang mở, hình nhân vật.</summary>
        public void ServerUpdated()
        {
            Refresh();
            _windows.RefreshFromServer();
            _windows.RefreshSmith();
            _windows.RefreshCraft();
            _windows.RefreshTitles();
            _windows.RefreshStash();
            _windows.RefreshSnow();
            _windows.ProfileUpdated();
            AppearanceChanged?.Invoke();
        }

        /// <summary>Mỗi khung hình: vẽ lại cửa sổ đã hoãn ở <see cref="ServerUpdated"/> khi popup vừa đóng.</summary>
        public void RetryWindows()
        {
            _windows.RetrySelf();
            _windows.RetrySnow();
        }

        public void ShowPickup(Games.Core.Items.ItemStack it, Action pick) => _windows.Pickup(it, pick);

        public bool PickupOpen => _windows.PickupOpen;

        public void ClosePickup()
        {
            if (_windows.PickupOpen) _windows.Close();
        }

        public void CloseAll()
        {
            _windows.Close();
            _chat.Close();
            ClosePlayerMenu();
        }

        // Chuyển tiếp tới các phần (API cũ của WorldHud giữ nguyên), xếp theo tên phần.

        // Tự động: WorldHud.Auto.cs
        public AutoBar AutoBar => _auto.Bar;

        /// <summary>Cửa sổ Tự động vừa mở: gửi <c>[0]</c>, đổ danh sách quái của bản đồ và cài đặt đã lưu.</summary>
        public event Action AutoOpened
        {
            add => _auto.Opened += value;
            remove => _auto.Opened -= value;
        }

        /// <summary>Bấm Bắt đầu / Tiếp tục: trả null khi đã bắt đầu (cửa sổ đóng), "" khi xong không báo, còn lại là lời báo.</summary>
        public Func<AutoSettings, string> AutoStartHandler
        {
            get => _auto.StartHandler;
            set => _auto.StartHandler = value;
        }

        public Action AutoStopHandler
        {
            get => _auto.StopHandler;
            set => _auto.StopHandler = value;
        }

        internal void AutoWindowOpened() => _auto.WindowOpened();

        internal string AutoStart(AutoSettings s) => _auto.Start(s);

        internal void AutoStop() => _auto.Stop();

        /// <summary>Chạm hay phím rơi vào thanh tự động (bộ nghe chạm bản đồ không coi là tự điều khiển).</summary>
        public bool OnAutoBar(GameObject hit) => _auto.OnBar(hit);

        // Chế tạo: WorldHud.Craft.cs
        /// <summary>Chế tạo của server (Online); null: nguồn giả <see cref="OfflineMocks.Craft"/> trên túi của HUD.</summary>
        public ICraftService CraftServer
        {
            get => _craft.Server;
            set => _craft.Server = value;
        }

        /// <summary>Nhân vật đang chơi (cấp, giới tính cho nguồn giả Offline).</summary>
        public Func<CharacterRecord> CraftCharacter
        {
            get => _craft.Character;
            set => _craft.Character = value;
        }

        /// <summary>Chế tạo đang dùng: server, hay nguồn giả của <see cref="State"/> hiện tại; null khi không có (bản build Offline).</summary>
        public ICraftService Craft => _craft.Service;

        /// <summary>Mở cửa sổ Chế tạo của một nút menu (công thức của cửa sổ đó).</summary>
        public void OpenCraft(CraftKind kind, IEnumerable<CraftRecipe> recipes) => _craft.Open(kind, recipes);

        /// <summary>Lời báo của menu Chế tạo (toast trên HUD).</summary>
        public void CraftToast(string text) => UiKit.Toast(_root, text);

        /// <summary>Cửa sổ Chế tạo đang mở (mock, test); null khi không mở.</summary>
        internal CraftBench CraftBench => _windows.CraftBench;

        // Hướng dẫn tân thủ: WorldHud.Guide.cs
        /// <summary>Bước đã chọn ở khung hình vừa rồi.</summary>
        public GuideStep GuideStep => _guide?.Step ?? GuideStep.None;

        internal HudGuideOverlay GuideOverlay => _guide?.Overlay;

        /// <summary>Mỗi khung hình của màn chơi. <paramref name="busy"/>: chưa có bản đồ, đang nói chuyện NPC hay đang vào trận
        /// (như <c>LatchInput</c>): ẩn hết.</summary>
        public void TickGuide(bool busy = false) => _guide.Tick(busy);

        /// <summary>Mỗi khung: đồng hồ của tab "Đấu" (docs/app/hud-windows.md#tab-đấu).</summary>
        public void TickArena() => _quest.Tick(State);

        /// <summary>ArenaStatus mới trong <see cref="State"/>: vẽ lại tab "Đấu".</summary>
        public void ArenaUpdated() => _quest.Show(State);

        void ResetGuide() => _guide?.Reset();

        // Hòm thư, Chợ trời: WorldHud.MailMarket.cs
        /// <summary>Hòm thư của server (chế độ Online, bước 6); null: Offline, chạy trên dữ liệu giả (<see cref="OfflineMailMarket"/>).</summary>
        public IHudMail MailHandler
        {
            get => _mailMarket.MailHandler;
            set => _mailMarket.MailHandler = value;
        }

        /// <summary>Mở Chợ trời ở tab <paramref name="tab"/> (0 Mua, 1 Bán, 2 Đang bán).</summary>
        public void ShowMarket(int tab) => _windows.Market(tab);

        /// <summary>Chợ trời của server (chế độ Online, bước 6); null: Offline.</summary>
        public IHudMarket MarketHandler
        {
            get => _mailMarket.MarketHandler;
            set => _mailMarket.MarketHandler = value;
        }

        internal IHudMail Mail => _mailMarket.Mail;
        internal IHudMarket Market => _mailMarket.Market;

        /// <summary>Thư, chợ, túi hay tiền trong <see cref="State"/> vừa đổi vì gói server: vẽ lại chấm Thư và cửa sổ Hòm thư /
        /// Chợ trời đang mở (đang có hộp hỏi, bảng chi tiết hay đang gõ thì để tới khi xong, <see cref="RetryMailMarket"/>).</summary>
        public void MailMarketUpdated()
        {
            Refresh();
            _windows.RefreshMailMarket();
        }

        /// <summary>Mỗi khung hình: vẽ lại cửa sổ Hòm thư / Chợ trời đã hoãn.</summary>
        public void RetryMailMarket() => _windows.RetryMailMarket();
    }
}
