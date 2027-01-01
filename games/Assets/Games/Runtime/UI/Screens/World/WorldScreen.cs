using System;
using System.Collections.Generic;
using Games.Controls;
using Games.Core.Arena;
using Games.Core.AutoFarm;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Controls;
using Games.Core.Daily;
using Games.Core.Friends;
using Games.Core.GiftCode;
using Games.Core.Lucky;
using Games.Core.Map;
using Games.Core.Players;
using Games.Core.Ranking;
using Games.Core.Shop;
using Games.Core.Text;
using Games.Core.Welfare;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Màn bản đồ. Mỗi phần có trạng thái riêng là một class giữ trạng thái đó (<see cref="WorldAttack"/>, <see cref="WorldAuto"/>,
    /// <see cref="WorldCraft"/>, <see cref="WorldElder"/>, <see cref="WorldFriends"/>, <see cref="WorldGate"/>, <see cref="WorldGround"/>,
    /// <see cref="WorldLucky"/>, <see cref="WorldMailMarket"/>, <see cref="WorldMapEvents"/>, <see cref="WorldPickup"/>, <see cref="WorldRanking"/>, <see cref="WorldResult"/>, <see cref="WorldRing"/>,
    /// <see cref="WorldShop"/>), nhận màn qua constructor và đọc trạng thái chung (<see cref="_view"/>, <see cref="_hud"/>…) qua nó;
    /// màn giữ một đối tượng mỗi phần và hàm một dòng chuyển tới. Gọi sang phần khác luôn qua màn.
    /// </summary>
    public sealed partial class WorldScreen : UiScreen, INoticeHost
    {
        int _stickSector = -1;
        internal readonly KeyFeed _keys = new KeyFeed();

        RectTransform _viewport;
        RectTransform _hudRoot;

        // Trên nút HUD (sqlf.create thêm nhóm HUD p vào h trước thanh, 0x112d4c8), dưới cửa sổ mở sau đó (hộp thoại nằm trên thanh).
        void INoticeHost.HostNotice(RectTransform ticker)
        {
            ticker.SetParent(_hudRoot, false);
            ticker.SetAsLastSibling();
        }
        Text _waiting;
        internal WorldHud _hud;
        internal MapView _view;
        MapData _pending;
        Vector2? _cameraAt;
        internal bool _free;
        internal RemoteWorld _remote;
        byte[] _shownMap;

        readonly WorldAttack _attack;
        readonly WorldAuto _auto;
        readonly WorldCraft _craft;
        readonly WorldElder _elder;
        readonly WorldFriends _friends;
        readonly WorldGate _gate;
        readonly WorldGround _ground;
        readonly WorldLucky _lucky;
        readonly WorldMailMarket _mailMarket;
        readonly WorldPickup _pickup;
        readonly WorldRanking _ranking;
        readonly WorldRing _ring;
        readonly WorldBachHo _bachHo;
        readonly WorldMapEvents _mapEvents;
        readonly WorldResult _result;
        readonly WorldShop _shop;
        readonly WorldSwap _swap;

        static string NoMap => L.T("world.map.none");

        /// <summary>Phần bản đồ của server (chế độ Online); null ở Offline.</summary>
        RemoteWorld Remote => App != null ? App.Services.World : null;

        /// <summary>Nguồn dữ liệu HUD của phiên (<see cref="Services.WorldData"/>).</summary>
        IWorldDataSource WorldSource => App?.Services.WorldData;

        /// <summary>Nguồn trận của phiên (<see cref="Services.BattleSource"/>), hay <see cref="TestBattleSource"/>.</summary>
        internal IBattleSource BattleSource => TestBattleSource ?? App?.Services.BattleSource;

        /// <summary>Nguồn trận thay phiên khi chưa có <see cref="GameApp"/> (test EditMode).</summary>
        internal IBattleSource TestBattleSource { get; set; }

        /// <summary>Nguồn giả của chế độ Offline (Games.Dev).</summary>
        internal OfflineMocks Mocks => App?.Services.Offline;

        /// <summary>Qua cổng, rơi đồ, nhặt, chat giả của chế độ Offline.</summary>
        internal IMapEventSource MapEventSource => Mocks?.MapEvents;

        /// <summary><see cref="UiScreen.App"/> cho các phần của màn.</summary>
        internal GameApp Game => App;

        /// <summary>Lời báo trên màn này (<see cref="UiScreen.Toast"/>) cho các phần của màn.</summary>
        internal void ToastText(string text) => Toast(text);

        /// <summary>Giờ của tự động và của trận (ms).</summary>
        internal long AutoNow => GameClock.UtcNowMs;

        /// <summary>Dáng, hướng lúc vào trận: về bản đồ dựng lại đúng như thế (cả phiên, như <c>sqir</c> c, d).</summary>
        readonly ReturnPose _pose = new ReturnPose();

        internal ReturnPose Pose => _pose;

        /// <summary>Tự động ngoài bản đồ của cả phiên (<see cref="GameApp.AutoFarm"/>; màn trận, thanh HUD dùng chung). Không có app
        /// (test): một bộ riêng của màn này.</summary>
        internal AutoFarmController AutoFarm { get; private set; }

        public WorldScreen()
        {
            _attack = new WorldAttack(this);
            _auto = new WorldAuto(this);
            _craft = new WorldCraft(this);
            _elder = new WorldElder(this);
            _friends = new WorldFriends(this);
            _gate = new WorldGate(this);
            _ground = new WorldGround(this);
            _lucky = new WorldLucky(this);
            _mailMarket = new WorldMailMarket(this);
            _pickup = new WorldPickup(this);
            _ranking = new WorldRanking(this);
            _ring = new WorldRing(this);
            _bachHo = new WorldBachHo(this);
            _mapEvents = new WorldMapEvents(this);
            _result = new WorldResult(this);
            _shop = new WorldShop(this);
            _swap = new WorldSwap(this);
        }

        // Một dòng chuyển tới từng phần (theo tên phần), giữ API cũ của màn.
        internal MapView View => _view;
        internal void Unfollow() => _free = true;
        internal BattleTransition Transition => _attack.Transition;
        internal WorldAttack Attack => _attack;
        void SyncTarget() => _attack.SyncTarget();
        void OnFight(int mob) => _attack.OnFight(mob);
        void OnBattleOffered(BattleStartInfo s) => _attack.OnBattleOffered(s);
        void OnDuelOffered(DuelStartInfo d)
        {
            _hud.ClanWarChallengeSettled(); // Khiêu chiến Tàn Sát có kết quả: trận mở
            _attack.OnDuelOffered(d);
        }
        void OnWatchOffered(WatchStartInfo w) => _attack.OnWatchOffered(w);
        void DropTransition() => _attack.DropTransition();

        internal void AttachAuto(RemoteAuto auto) => _auto.Attach(auto);
        internal void UnlinkAutoSend() => _auto.UnlinkSend();
        bool AutoFrame() => _auto.Frame();
        internal void TickAuto() => _auto.Tick();
        internal void OwnBattleLeft()
        {
            _auto.BattleLeft();
            _pickup.BattleLeft(AutoNow);
        }

        internal bool TickPickup(long now) => _pickup.Tick(now);
        internal void PickupRejoined(long now) => _pickup.Rejoined(now);
        internal void SwapRingBeforeAuto(long now) => _ring.BeforeStart(now);
        internal bool TickRing(long now) => _ring.Tick(now);
        internal void RingRejoined() => _ring.Rejoined();

        /// <summary>Server gửi bản đồ trước, rồi mới tới khu, túi, đồ đang mặc và độ bền; mạng chậm thì chúng về sau vài khung hình. Đủ rồi mới
        /// chạy lại tự động: chưa biết khu thì tự động tưởng vừa rời chỗ, chưa biết độ bền thì không kịp đổi nhẫn hỏng trước gói bắt đầu.</summary>
        internal bool EntryArrived =>
            _view?.Map != null && (_players == null || _players.Map == _view.Map.id) && (_character == null || _character.Arrived);
        internal void AutoChallengeFailed() => _auto.ChallengeFailed();
        internal void AutoChallengeReplaced() => AutoFarm.ChallengeReplaced();

        internal (bool on, string text) AutoAssistBattle() => _auto.AssistBattle();
        internal (bool on, string text) AutoJoinBattle() => _auto.JoinBattle();

        void HookCraft() => _craft.Hook();
        void DropCraftWait() => _craft.DropWait();

        void HookElder() => _elder.Hook();
        void AttachDaily(RemoteDaily daily) => _elder.AttachDaily(daily);
        void OnGiftCodeOpen() => _elder.OnGiftCodeOpen();

        void AttachFriends(RemoteFriends friends) => _friends.Attach(friends);
        public string AddNearestPlayerAsFriend() => _friends.AddNearestPlayerAsFriend();

        internal void EnterServerGate(MapPlace gate) => _gate.EnterServerGate(gate);
        void OnRegionRequested() => _gate.OnRegionRequested();
        void RequestWorldMap() => _gate.RequestWorldMap();
        void OnWorldMap(WorldMapInfo info) => _gate.OnWorldMap(info);
        void TrackGate() => _gate.TrackGate();

        internal void SyncGround() => _ground.Sync();
        internal bool PickOnline(GroundDrop drop) => _ground.PickOnline(drop);
        internal bool MayAutoPick(GroundDrop drop) => _ground.MayAutoPick(drop);
        internal bool IsMyDrop(GroundDrop drop) => _ground.IsMine(drop);
        internal Games.Core.Common.Quality DropQuality(GroundDrop drop) => _ground.QualityOf(drop);

        void AttachLucky(RemoteLuckyFlip lucky) => _lucky.Attach(lucky);

        void AttachMailMarket(RemoteMailMarket mm) => _mailMarket.Attach(mm);
        void ApplyMailMarket(bool force = false) => _mailMarket.Apply(force);

        void AttachRanking(RemoteRanking ranking) => _ranking.Attach(ranking);
        void ApplyRanking(bool force = false) => _ranking.Apply(force);

        void HookMapEvents() => _mapEvents.Hook();
        internal List<GroundDropRecord> PendingDrops => _mapEvents.PendingDrops;
        internal bool Pick(GroundDrop drop) => _mapEvents.Pick(drop);
        void PollChat() => _mapEvents.PollChat();

        internal ResultDialogView Result => _result.Dialog;
        internal WorldHud Hud => _hud;
        public ResultDialogView ShowResult(BattleReward reward) => _result.Attach(ResultDialogView.Open(Root, reward));
        internal ResultDialogView AttachResult(ResultDialogView view) => _result.Attach(view);
        internal void CloseResult() => _result.Close();

        void AttachShop(RemoteShop shop) => _shop.Attach(shop);
        void HookShop() => _shop.Hook();

        protected override void Build(RectTransform root)
        {
            _viewport = UiKit.Stretch(UiKit.Node("Viewport", root));
            _viewport.gameObject.AddComponent<SafeAreaBleed>(); // bản đồ phủ cả màn dọc, kể cả dưới tai thỏ; HUD ở vùng an toàn
            _swap.Build(root);

            _keys.Down = PressKey;
            _keys.Up = code => _view?.KeyUp(code);
            if (App != null)
            {
                App.PlugAuto(_auto.Transport);
                AutoFarm = App.AutoFarm;
            }
            else AutoFarm = new AutoFarmController(_auto.Transport);
            RectTransform hudRoot = UiKit.Stretch(UiKit.Node("Hud", root));
            _hudRoot = hudRoot;
            _hud = new WorldHud(hudRoot, App, AutoFarm);
            _hud.SwitchTarget += () => _view?.SwitchTarget();
            _hud.MapTap += p => _view?.Tap(p);
            HookPlayerMenu();
            _hud.QuestPathFind += OnQuestPathFind;
            _hud.ArenaSignup += ArenaSignup;
            _hud.ArenaLeave += ArenaLeave;
            _hud.ChatSent += text => _view?.Say(MapView.HeroSpeaker, text);
            _hud.AppearanceChanged += () =>
            {
                if (_view != null && App.Character != null) _view.ShowHero(App.Character, App.CharacterOptions);
                CueHeroPet();
            };
            _waiting = UiKit.Label("Waiting", hudRoot, NoMap, TextStyle.Body(WorldScreenSpec.WaitingFont, Theme.muted, TextAnchor.MiddleCenter));
            UiKit.Stretch(_waiting.rectTransform);
        }

        public void Enter(byte[] mapPayload)
        {
            _pending = MapPacket.Read(mapPayload);
            if (Root.gameObject.activeInHierarchy) Open();
        }

        /// <summary>Về bản đồ đang đứng sau trận (<see cref="WorldAttack.KeepView"/>): mở lại đúng <paramref name="map"/> của cảnh đang giữ,
        /// không qua gói. <see cref="Open"/> dùng lại cảnh đó nếu tới lúc mở bản đồ chờ vẫn là nó.</summary>
        internal void Reopen(MapData map)
        {
            _pending = map;
            if (Root.gameObject.activeInHierarchy) Open();
        }

        /// <summary>Đi sang bản đồ khác ngay trên màn này (cổng Offline): đổi cảnh như game gốc (<see cref="WorldSwap"/>).</summary>
        internal void TravelTo(byte[] mapPayload)
        {
            _pending = MapPacket.Read(mapPayload);
            if (!Root.gameObject.activeInHierarchy) return;
            SwapTo();
        }

        // docs/app/map-swap.md: cảnh cũ đứng tới tick sau, rồi màn đen, rồi cảnh mới (WorldSwap).
        void SwapTo()
        {
            _view = null;
            _swap.MapArrived();
        }

        /// <summary>Màn đen của <see cref="WorldSwap"/>: bỏ cảnh cũ khi có bản đồ mới (đổi khu thì giữ, lớp đen che), ẩn HUD.</summary>
        internal void BlankScene()
        {
            if (_pending != null)
            {
                _viewport.ClearChildren();
                _view = null;
            }
            _waiting.gameObject.SetActive(false);
            _hud.SetSceneVisible(false);
        }

        /// <summary>Hết màn đen: dựng bản đồ mới (nếu có) rồi hiện HUD (<c>sqir.r()</c>).</summary>
        internal void ShowScene()
        {
            if (_pending != null) Open();
            _hud.SetSceneVisible(true);
            if (_view == null) _waiting.gameObject.SetActive(true);
        }

        protected override void Update()
        {
            _swap.Frame();
            _attack.RetryHeldDuel();
        }

        public void LookAt(Vector2? camera)
        {
            _cameraAt = camera;
            _free = camera.HasValue;
            Place();
        }

        public override void OnShow()
        {
            if (App != null && App.Services.Network != null) App.Services.Network.InWorld = true;
            Listen();
            _attack.Shown();
            OwnHud();
            Attach(Remote);
            AttachDaily(App != null ? App.Services.Daily : null);
            AttachCharacter(App != null ? App.Services.RemoteCharacter : null);
            AttachPlayers(App != null ? App.Services.Players : null);
            AttachWelfare(App != null ? App.Services.Welfare : null);
            AttachMailMarket(App != null ? App.Services.MailMarket : null);
            AttachRanking(App != null ? App.Services.Ranking : null);
            _bachHo.Attach(App != null ? App.Services.Boss : null);
            AttachDonate(App != null ? App.Services.Donate : null);
            AttachSpend(App != null ? App.Services.Spend : null, App != null ? App.Services.Topup : null);
            AttachReferral(App != null ? App.Services.Referral : null);
            AttachClanWar(App != null ? App.Services.ClanWar : null);
            AttachStash(App != null ? App.Services.Stash : null);
            AttachTrials(App != null ? App.Services.Trials : null);
            AttachPinLock(App != null ? App.Services.PinLock : null);
            AttachSecurity(App != null ? App.Services.Security : null);
            AttachProfile(App != null ? App.Services.Profile : null);
            AttachSnow(App != null ? App.Services.Snow : null);
            AttachShop(App != null ? App.Services.Shop : null);
            AttachFriends(App != null ? App.Services.Friends : null);
            AttachSocial(App != null ? App.Services.Social : null);
            AttachLucky(App != null ? App.Services.LuckyFlip : null);
            // Đấu Trường xếp hạng gắn trước phiên trận: AttachBattle có thể mời lại ngay trận xếp hạng đang giữ.
            AttachArenaRanked(App != null ? App.Services.ArenaRanked : null);
            AttachBattle(App != null ? App.Services.Battle : null);
            AttachDuel(App != null ? App.Services.Duel : null);
            AttachClan(App != null ? App.Services.Clan : null);
            AttachArenaWatch(App != null ? App.Services.ArenaWatch : null);
            AttachAuto(App != null ? App.Services.Auto : null);
            if (_remote != null)
            {
                // Online: bản đồ server gửi lúc vào game hay qua cổng (có thể tới trước khi màn này hiện). Chưa có thì bỏ bản
                // đồ cũ (phiên trước, chế độ Offline) và chờ.
                if (_remote.MapPayload == null && _pending == null) DropView(L.T("world.map.waiting"));
                else if (_remote.MapPayload != null && !ReferenceEquals(_remote.MapPayload, _shownMap)) ShowServerMap(_remote.MapPayload, false);
                foreach (string text in _remote.TakeBacklog()) Toast(text);
            }
            else
            {
                if (_shownMap != null) DropView(NoMap); // bản đồ của server còn từ lần chơi Online trước
                if (_pending == null && _view == null && Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap) is TextAsset offline)
                    _pending = MapPacket.Read(offline.bytes);
            }
            if (_pending != null) Open();
            if (_view == null) _waiting.gameObject.SetActive(true);
            Place();
        }

        /// <summary>HUD của đúng nguồn dữ liệu và nhân vật đang chơi. <see cref="OnShow"/> gọi trước khi gắn các phần: HUD mới dựng sau đó thì xoá
        /// mất thứ chúng vừa đặt lên (nút Tự động, nút Donate, chat tới trước bản đồ).</summary>
        void OwnHud()
        {
            string who = App != null && App.Character != null ? App.Character.name ?? "" : "";
            if (ReferenceEquals(_filledBy, WorldSource) && who == _filledFor) return;
            // Đổi Offline ↔ Online: HUD cũ còn túi, chỉ số của nguồn trước (nguồn giả chỉ đổ một lần cho mỗi HudState).
            // Đổi nhân vật (đăng xuất rồi vào nick khác): không để tin riêng, thư đang soạn của nhân vật trước sót lại.
            if (_filledBy != null)
            {
                _hud.NewState();
                ForgetClanHistory();
            }
            _filledBy = WorldSource;
            _filledFor = who;
        }

        void Open()
        {
            MapData map = _pending;
            _pending = null;
            CrashReports.Step("build map " + map.id);
            BattleSceneArt.Prepare(map.id);
            // Về từ trận trên cùng bản đồ: dùng lại cảnh đang có (hình giữ nguyên, trạng thái về như cảnh mới); mọi bước dưới đây vẫn chạy
            // như với cảnh mới. Bản đồ khác, hay cảnh không còn dùng được, thì dựng lại từ đầu.
            _view = _attack.TakeKept(map, _viewport, WorldSource, _remote?.Mobs);
            if (_view == null)
            {
                _viewport.ClearChildren();
                RectTransform node = UiKit.Stretch(UiKit.Node("Map " + map.id, _viewport));
                _view = new MapView(node, map, MapArt.Load(), CharacterSheets.Load(), _remote?.Mobs, WorldSource, _pose);
                _view.FightStarted += OnFight;
                _view.Tapped += OnMapTapped;
            }
            if (_view.Body != null) _view.Body.KeyTableCleared = _keys.Clear;
            _mapOpens++; // cảnh mới (sqa.v): tìm đường đang qua cổng so với cảnh lúc nhận bản đồ
            HookMapEvents();
            HookShop();
            _mailMarket.Hook();
            if (_remote != null)
            {
                RemoteWorld remote = _remote;
                _view.Entities.TalkOverride = npc =>
                {
                    remote.TalkNpc(npc.Place.id); // không gửi được (mất kết nối) thì không mở lời có sẵn của Offline
                    return true;
                };
                _view.Entities.ChooseOverride = (npc, row) => remote.ChooseNpc(npc, row); // đã gửi thì hộp thoại hiện hộp chờ
                _view.Entities.BackOverride = npc => remote.ChooseNpc(npc, WorldMessages.NpcBack);
            }
            HookSmith();
            HookCraft();
            HookElder();
            Games.Core.Common.CharacterRecord me = App != null ? App.Character : null;
            OwnHud();
            WorldSource?.Fill(_hud.State, me);
            if (_remote != null) WorldGate.ApplyWorldMap(_hud.State, _remote.WorldMap, map.id); // không để khoá mẫu của nguồn giả
            ApplyMailMarket(true); // Online: thư, chợ của server thay dữ liệu mẫu nguồn giả vừa đổ
            ApplyRanking(true); // Online: BXH của server (hay "Đang tải...") thay bảng mẫu
            if (_remote != null)
            {
                ApplyQuests(_remote.Quests);
                WorldElder.ApplyDaily(_hud.State, _elder.Daily?.Quest);
            }
            if (_players != null) ApplyZone();
            else ApplyZoneLabel(); // chơi thử: hộp khu "Tranh Bá" ở chiến trường, rời chiến trường thì về "Khu N"
            ApplyClanHistory(); // sau NewState: lịch sử kênh Sứ quân nhận trước khi dựng bản đồ không bị xoá
            _hud.Show(me, map);
            RequestArenaStatus();
            ClanWarMapShown(map.id);
            // docs/app/battle-transition.md#hết-trận-và-về-bản-đồ: mỗi cảnh bản đồ mới hiện lại nhóm HUD chơi (sqir.r() 0xee3530:
            // sqlf.p.setVisible(true)). Trận bị bỏ dở vì mất kết nối không qua LeaveBattle: vào game lại vẫn thấy cần điều khiển, nút.
            _hud.SetPlayVisible(true);
            _waiting.text = L.T("world.map.no_grid");
            _waiting.gameObject.SetActive(map.layout == null);
            if (me != null) _view.ShowHero(me, App.CharacterOptions);
            CueHeroPet();
            Place();
            CrashReports.Step("map " + map.id + " built");
        }

        void Place()
        {
            if (_view == null || !Root.gameObject.activeInHierarchy) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(Root); // Chỉ dựng lại bố cục, không Canvas.ForceUpdateCanvases: ép vẽ cả canvas giữa khung hình nghi gây văng UI::UIGeometryJob trên iOS.
            if (_cameraAt.HasValue) _view.Look(_cameraAt.Value + _viewport.rect.size / HudStageSpec.Scale / 2);
            else _view.Follow();
        }

        public override void OnHide()
        {
            if (App != null && App.Services.Network != null) App.Services.Network.InWorld = false;
            Attach(null);
            AttachDaily(null);
            AttachCharacter(null);
            AttachPlayers(null);
            AttachWelfare(null);
            AttachMailMarket(null);
            AttachRanking(null);
            _bachHo.Attach(null);
            AttachDonate(null);
            AttachSpend(null, null);
            AttachReferral(null);
            AttachClanWar(null);
            AttachStash(null);
            AttachTrials(null);
            AttachPinLock(null);
            AttachSecurity(null);
            AttachProfile(null);
            AttachSnow(null);
            AttachShop(null);
            AttachFriends(null);
            AttachSocial(null);
            AttachLucky(null);
            AttachBattle(null);
            _attack.DropHeldDuel();
            AttachDuel(null);
            AttachClan(null);
            AttachArenaWatch(null);
            AttachArenaRanked(null);
            DropCraftWait();
            _gate.Drop();
            _swap.Drop();
            ResultDialogView.CloseShown();
            DropTransition();
            GameTicker t = GameTicker.Main;
            t.Remove(TickPhase.Input, LatchInput);
            t.Remove(TickPhase.Step, _swap.Tick);
            t.Remove(TickPhase.Step, StepHero);
            t.Remove(TickPhase.Mobs, PollChat);
            t.Remove(TickPhase.Fx, Present);
        }

        void Listen()
        {
            _auto.ForgetTouches();
            GameTicker t = GameTicker.Main;
            t.Add(TickPhase.Input, LatchInput);
            t.Add(TickPhase.Step, _swap.Tick);
            t.Add(TickPhase.Step, StepHero);
            t.Add(TickPhase.Mobs, PollChat);
            t.Add(TickPhase.Fx, Present);
        }

        // docs/app/events/06-map-mobs.md#phím-ảo
        void LatchInput()
        {
            // docs/app/quest-pathfind.md#mũi-tên-nhiệm-vụ: mũi tên chỉ vẽ khi HUD chơi (sqlf.p) hiện.
            if (_view != null) _view.QuestArrowHud = _hud == null || _hud.PlayVisible;
            if (_view == null || _free || Rejoining) return;
            if (AutoFrame()) return;
            // docs/app/quest-pathfind.md#huỷ-khi-người-chơi-chạm
            if (PathDriver.Frame()) return;
            bool busy = _hud.WindowOpen || (_view.Entities?.Dialog?.Open ?? false) || Transition != null || _swap.State.Blanking;
            Vector2 move = busy ? Vector2.zero : GameInput.Move;
            _stickSector = StickSectors.Sector(move.x, move.y, _stickSector, WorldScreenSpec.StickDead);
            if (_keys.Stick(StickSectors.Keys(_stickSector))) return;
            bool held = !busy && GameInput.Held(GameAction.Jump);
            if (!busy && GameInput.Pressed(GameAction.Jump) && !held && _keys.Jump(true)) return;
            if (_keys.Jump(held)) return;
            // Enter = nút chém (docs/app/events/06-map-mobs.md#phím-enter); hộp thoại đang mở (hay vừa đóng bằng chính lần Enter này,
            // Destroy chạy cuối khung) thì Enter là của hộp.
            bool enter = GameInput.EnterPressed && !UiKit.ModalOpen(Root);
            if (!busy && (GameInput.Pressed(GameAction.Attack) || enter)) _view.Attack();
        }

        bool PressKey(int code)
        {
            if (_view == null) return false;
            _view.KeyPressed(code);
            if (_view.GateKey(code)) return true;
            _view.KeyDown(code);
            return false;
        }

        /// <summary>
        /// Online mà chưa có bản đồ của server: đang tự nối lại, màn cũ đứng yên dưới hộp chờ. Gửi gói trong game lúc này (chỗ đứng, qua
        /// cổng, nhặt đồ) là tới trước gói đăng nhập, server đóng kết nối và người chơi về màn Đăng nhập (games/README.md#kết-nối-lại).
        /// </summary>
        bool Rejoining => _remote != null && _remote.MapPayload == null;

        void StepHero()
        {
            if (_view == null || _free || _swap.State.Blanking || Rejoining) return;
            // Tìm đường hay tự động có thể qua cổng ngay trong tick này: Offline EnterGate → TravelTo → SwapTo đặt _view = null (hay
            // đã thay màn khác), thì thôi bước tiếp trên màn cũ.
            MapView view = _view;
            PathDriver.Tick();
            if (_view != view) return;
            TickAuto();
            if (_view != view) return;
            _view.StepHero();
            TrackGate();
            if (_remote != null && _view != null && _view.Body != null)
                _remote.ReportMove(_view.Feet.x, _view.Feet.y, (int)_view.Body.State, _view.Body.FacingRight, (long)(GameClock.UnscaledTimeAsDouble * 1000));
        }

        // Chế độ Online (bước 2 của docs/remake/client-server-plan.md): nghe gói bản đồ khi màn đang hiện.
        void Attach(RemoteWorld remote)
        {
            if (_remote == remote) return;
            if (_remote != null)
            {
                _remote.MapEntered -= OnServerMap;
                _remote.PositionCorrected -= OnPositionCorrected;
                _remote.PositionCorrected -= OnPathMoved;
                _remote.MobsChanged -= OnMobs;
                _remote.NpcSaid -= OnNpcSay;
                _remote.NpcClosed -= NpcDialog.Replied;
                _remote.Noticed -= OnNotice;
                _remote.QuestsChanged -= OnQuests;
                _remote.Announced -= OnAnnounce;
                _remote.WorldMapReceived -= OnWorldMap;
                _remote.RegionRequested -= OnRegionRequested;
                _hud.WorldMapWanted -= RequestWorldMap;
            }
            _remote = remote;
            if (_remote == null) return;
            _remote.WorldMapReceived += OnWorldMap;
            _remote.RegionRequested += OnRegionRequested;
            _hud.WorldMapWanted += RequestWorldMap;
            _remote.MapEntered += OnServerMap;
            _remote.PositionCorrected += OnPositionCorrected;
            _remote.PositionCorrected += OnPathMoved;
            _remote.MobsChanged += OnMobs;
            _remote.NpcSaid += OnNpcSay;
            _remote.NpcClosed += NpcDialog.Replied;
            _remote.Noticed += OnNotice;
            _remote.QuestsChanged += OnQuests;
            _remote.Announced += OnAnnounce;
        }

        /// <summary>
        /// Chế độ Online: gửi UsePortal cho cổng gần nhân vật nhất (server kiểm khoảng cách và cấp; được thì gửi Map mới,
        /// không thì Notice). Trả tên cổng, null khi không gửi được. Lối tắt của menu Editor Games › Mạng; đi tới cổng trong game
        /// thì gửi qua <see cref="EnterServerGate"/> (hộp chờ như game gốc).
        /// </summary>
        public string UseNearestPortal()
        {
            if (_remote == null || _view == null) return null;
            MapPlace best = null;
            float bestD = float.MaxValue;
            foreach (MapPlace p in _view.Map.places)
            {
                if (p.type == MapPlace.Npc) continue;
                float d = (new Vector2(p.x, p.y) * MapSpec.ClientPerServer - _view.Feet).sqrMagnitude;
                if (d < bestD) (best, bestD) = (p, d);
            }
            return best != null && _remote.UsePortal(best.id) ? best.name : null;
        }

        internal RemoteCharacter _character;
        bool _characterDirty;
        IWorldDataSource _filledBy;
        string _filledFor = "";

        // Chế độ Online (bước 3): gói nhân vật/túi đồ tới thì đánh dấu, mỗi khung hình đổ vào HUD một lần (lúc vào game server
        // gửi liền nhiều gói).
        void AttachCharacter(RemoteCharacter character)
        {
            if (_character == character) return;
            if (_character != null) _character.Changed -= MarkCharacter;
            _character = character;
            if (_character == null) return;
            _character.Changed += MarkCharacter;
            _characterDirty = true;
        }

        void MarkCharacter() => _characterDirty = true;

        void ApplyCharacter()
        {
            if (!_characterDirty)
            {
                _hud.RetryWindows();
                return;
            }
            _characterDirty = false;
            if (WorldSource?.ApplyCharacter(_hud.State, App.Character) != true) return;
            _hud.ServerUpdated();
            CueHeroPet();
        }

        void OnServerMap(byte[] payload) => ShowServerMap(payload, true);

        void ShowServerMap(byte[] payload, bool open)
        {
            // docs/app/quest-pathfind.md#vào-trận-và-đổi-bản-đồ: sqa.h() lúc nhận bản đồ, trước khi tắt hộp chờ cổng (aa).
            PathDriver.MapLoaded(_gate.Waiting, _mapOpens);
            _gate.Arrived();
            _shownMap = payload;
            bool shown = _view != null || _swap.State.Busy;
            _view = null;
            MapData map = MapPacket.Read(payload);
            (map.x, map.y) = MapSpawn.FromServerFeet(map.x, map.y);
            _pending = map;
            if (!open || !Root.gameObject.activeInHierarchy) return;
            if (shown) SwapTo();
            else Open();
        }

        void OnPositionCorrected(int x, int y) => _view?.Teleport(new Vector2(x, y) * MapSpec.ClientPerServer);

        void OnMobs(IReadOnlyList<MobInfo> mobs) => _view?.SetServerMobs(mobs);

        uint _sayNpc;
        int _sayFrame = -1;
        string _sayText;

        // Một lần nói chuyện có thể ra nhiều gói NpcSay liền nhau (báo cáo rồi giao bước mới): gộp các câu cùng NPC trong
        // cùng khung hình thay vì chỉ hiện câu cuối.
        // Các nút là của gói cuối.
        void OnNpcSay(uint npc, string name, string text, NpcRow[] rows)
        {
            NpcDialog.Replied(); // tắt hộp chờ cả khi chưa có bản đồ để hiện hộp thoại
            int frame = Time.frameCount;
            _sayText = _sayNpc == npc && _sayFrame == frame && !string.IsNullOrEmpty(_sayText) ? _sayText + "\n" + text : text;
            _sayNpc = npc;
            _sayFrame = frame;
            _view?.Entities?.ShowSay(npc, name, _sayText, rows);
        }

        // Notice tắt hộp chờ của nút NPC như s2c/1256 của game gốc; lời vẫn hiện qua Announced.
        void OnNotice(string text)
        {
            _gate.Noticed();
            _swap.Noticed();
            NpcDialog.Replied();
            _hud.State.Welfare.Box.Answered(); // server từ chối Phúc lợi (đang trong trận…) chỉ gửi Notice, không có WelfareInfo
            _hud.ClanWarChallengeSettled(); // server từ chối Khiêu chiến Tàn Sát (đang bảo hộ, đang trong trận…) bằng Notice
        }

        void OnQuests(IReadOnlyList<QuestInfo> quests)
        {
            ApplyQuests(quests);
            _hud.Refresh();
        }

        void OnAnnounce(string text) => Toast(text);

        void DropView(string waiting)
        {
            _gate.Drop();
            _swap.Drop();
            _viewport.ClearChildren();
            _view = null;
            _shownMap = null;
            _pending = null;
            if (waiting != null) _waiting.text = waiting;
        }

        /// <summary>Nhiệm vụ đầu trong gói Quests là nhiệm vụ chính của bảng nhiệm vụ trên HUD.</summary>
        void ApplyQuests(IReadOnlyList<QuestInfo> quests) => ApplyQuests(_hud.State, quests);

        internal static void ApplyQuests(HudState s, IReadOnlyList<QuestInfo> quests)
        {
            QuestInfo q = quests.Count > 0 ? quests[0] : null;
            s.Quest.Steps = new List<QuestState.QuestStep>();
            if (q == null)
            {
                s.Quest.Id = s.Quest.StepIndex = s.Quest.Progress = 0;
                s.Quest.Name = s.Quest.Description = s.Quest.Title = s.Quest.Goal = "";
                return;
            }
            foreach (QuestStepInfo st in q.Steps)
                s.Quest.Steps.Add(new QuestState.QuestStep
                {
                    Text = st.Text, Required = (int)Math.Max(1, st.Need), Place = st.Place, Kind = st.Kind,
                    Target = st.Target == QuestStepInfo.NoPlace ? -1 : st.Target, Maps = st.Maps,
                });
            s.Quest.Id = (int)q.Id;
            s.Quest.StepIndex = q.Step;
            s.Quest.Progress = (int)q.Progress;
            s.Quest.Name = s.Quest.Title = q.Name;
            s.Quest.Description = q.Description;
            if (q.Step >= q.Steps.Count) s.Quest.Goal = L.T("quest.hud.await_reward");
            else
            {
                QuestStepInfo st = q.Steps[q.Step];
                s.Quest.Goal = st.Need > 1 ? $"{st.Text} ({q.Progress}/{st.Need})" : st.Text;
            }
        }

        internal RemotePlayers _players;

        // Chế độ Online (bước 5): chat, khu của server khi màn đang hiện. Người chơi khác đi qua RemotePlayerFeed của MapView.
        void AttachPlayers(RemotePlayers players)
        {
            if (_players == players) return;
            if (_players != null)
            {
                _players.ChatReceived -= OnChat;
                _players.ZonesReceived -= OnZones;
                _players.ZoneChanged -= OnZoneChanged;
                _players.GroundChanged -= SyncGround;
                _hud.ZonesWanted -= RequestZones;
            }
            _players = players;
            _hud.ChatHandler = null;
            _hud.ZoneHandler = null;
            if (_players == null) return;
            _players.ChatReceived += OnChat;
            _players.ZonesReceived += OnZones;
            _players.ZoneChanged += OnZoneChanged;
            _players.GroundChanged += SyncGround;
            _hud.ZonesWanted += RequestZones;
            RemotePlayers p = _players;
            _hud.ChatHandler = (channel, text) => channel switch
            {
                ChatState.ChatNear => p.SendChat(ChatMessage.Map, text) ? "" : RemoteWorldSource.Lost,
                ChatState.ChatWorld => p.SendChat(ChatMessage.World, text) ? "" : RemoteWorldSource.Lost,
                ChatState.ChatClan => SendClanChat(p, text),
                _ => RemoteWorldSource.NotConnected,
            };
            _hud.ZoneHandler = zone =>
            {
                if (!p.SwitchZone(zone)) return RemoteWorldSource.Lost;
                _swap.ZoneSent();
                return "";
            };
            foreach (ChatMessage m in _players.TakeBacklog()) ShowChat(m, false); // tin tới lúc chưa ở bản đồ: không bóng (sqaf.run cần f_() == 1)
            SyncGround();
            ApplyZone();
            if (_view != null) _hud.Refresh(); // chưa có bản đồ thì Open vẽ HUD sau
        }

        void RequestZones() => _players?.RequestZones();

        RemoteWelfare _welfare;
        int _welfareGeneration = -1;

        // Chế độ Online (bước 6): mã quà tặng của tab Giftcode. Kết quả tới lúc màn ẩn (trong trận) thì lấy lại khi hiện.
        RemoteBattleSession _battle;

        // Chế độ Online (bước 4): trận server tự mở khi màn này đang hiện (tỷ thí với NPC).
        void AttachBattle(RemoteBattleSession battle)
        {
            if (_battle == battle) return;
            if (_battle != null)
            {
                _battle.Offered -= OnBattleOffered;
                _battle.DuelOffered -= OnDuelOffered;
                _battle.WatchOffered -= OnWatchOffered;
            }
            _battle = battle;
            if (_battle != null)
            {
                _battle.Offered += OnBattleOffered;
                _battle.DuelOffered += OnDuelOffered;
                _battle.WatchOffered += OnWatchOffered;
                // Trận xếp hạng server mở lúc màn này ẩn (đang ở màn kết quả trận trước): nhận ngay khi màn hiện lại [Suy luận].
                if (_battle.PendingDuel is DuelStartInfo pending) OnDuelOffered(pending);
            }
        }

        void AttachWelfare(RemoteWelfare welfare)
        {
            if (_welfare == welfare) return;
            if (_welfare != null)
            {
                _welfare.GiftCodeResult -= OnGiftResult;
                _welfare.GiftCodeOpened -= OnGiftCodeOpen;
                _welfare.Changed -= MarkWelfare;
                _welfare.Result -= OnWelfareResult;
            }
            _welfare = welfare;
            _hud.GiftHandler = null;
            _hud.WelfareHandler = null;
            if (_welfare == null) return;
            GiftCodeBox box = _hud.State.Welfare.Gift;
            if (_welfareGeneration != _welfare.Generation)
            {
                box.Reset(); // phiên mới: bỏ lần chờ của phiên cũ
                _hud.State.Welfare.Box.Answered();
            }
            _welfareGeneration = _welfare.Generation;
            _welfare.GiftCodeResult += OnGiftResult;
            _welfare.GiftCodeOpened += OnGiftCodeOpen;
            _welfare.Changed += MarkWelfare;
            _welfare.Result += OnWelfareResult;
            RemoteWelfare w = _welfare;
            _hud.GiftHandler = code => w.SendGiftCode(code) ? "" : RemoteWorldSource.Lost;
            _hud.WelfareHandler = new WelfareHandler(w);
            (bool ok, string text)? missed = _welfare.TakeGiftResult();
            if (missed.HasValue) OnGiftResult(missed.Value.ok, missed.Value.text);
            foreach (WelfareResult r in _welfare.TakeResults()) OnWelfareResult(r);
            _welfareDirty = true;
        }

        void OnGiftResult(bool ok, string text) => _hud.State.Welfare.Gift.Result(ok, text);

        bool _welfareDirty;

        void MarkWelfare() => _welfareDirty = true;

        // docs/app/hud-windows.md#phúc-lợi-nối-máy-chủ
        /// <summary>Kết quả điểm danh hay nhận: hết chờ. Điểm danh được (sql.a(Z,String,sqbf) 0x2f2d3c8): quà ngày nằm trong các ô thì
        /// chạy hiệu ứng xoay ô, lời báo khi xoay xong (<see cref="CheckinSpin"/>, docs/app/hud-windows.md#điểm-danh-xoay-ô-quà); không thì báo
        /// lời ngay, và chỉ số ngoài bảng quà thì hỏi lại bảng (sqa.c). Không được, hay nhận mốc, thì server đã gửi Notice cùng lời nên
        /// không báo lại.</summary>
        void OnWelfareResult(WelfareResult r)
        {
            _hud.State.Welfare.Box.Answered();
            if (r.What == WelfareMessages.CheckIn && r.Ok)
            {
                int rewards = _hud.State.Welfare.CheckinRewards.Count, pick = r.Pick == WelfareMessages.NoPick ? -1 : r.Pick;
                string now = _hud.State.Welfare.Spin.Start(pick, rewards, r.Text);
                if (!string.IsNullOrEmpty(now)) Toast(now);
                if (CheckinSpin.NeedsTable(pick, rewards)) _welfare?.Open();
            }
            _welfareDirty = true;
        }

        /// <summary>Mỗi khung hình: bảng hay chấm đỏ Phúc lợi mới thì đổ vào HUD một lần rồi vẽ lại.</summary>
        void ApplyWelfare()
        {
            if (!_welfareDirty || _welfare == null) return;
            _welfareDirty = false;
            if (_welfare.Info != null) _hud.State.Welfare.Box.Answered(); // tiến độ mới cũng hết chờ (sqy.a(sqbe) đặt g = 0)
            WorldSource?.ApplyWelfare(_hud.State, _welfare.Info, _welfare.Dots);
            if (_view != null) _hud.WelfareUpdated();
        }

        sealed class WelfareHandler : IWelfareHandler
        {
            readonly RemoteWelfare _remote;
            public WelfareHandler(RemoteWelfare w) => _remote = w;
            public void Opened() => _remote.Open();
            public string CheckIn() => _remote.CheckIn() ? "" : RemoteWorldSource.Lost;
            public string Claim(int part, uint id) => _remote.Claim(part, id) ? "" : RemoteWorldSource.Lost;
        }

        void OnChat(ChatMessage m) => ShowChat(m, true);

        // docs/app/map-players.md#bóng-chat-trên-bản-đồ
        void ShowChat(ChatMessage m, bool bubble)
        {
            // Người bị chặn chat: không dòng, không bóng (docs/app/events/09-players-chat.md#chặn-chat-và-báo-cáo, MN2).
            if (_hud.State.Social.IsBlocked((long)m.From)) return;
            int channel = m.Channel switch
            {
                ChatMessage.Map => ChatState.ChatNear,
                ChatMessage.World => ChatState.ChatWorld,
                ChatMessage.Clan => ChatState.ChatClan,
                _ => ChatState.ChatSystem,
            };
            _hud.Hear(new ChatState.ChatLine { Channel = channel, Name = m.From == 0 ? "" : m.Name, Text = m.Text, SenderId = (long)m.From });
            if (bubble) MapView.SayFromServer(_view, _players, App != null && App.Character != null ? App.Character.name : null, m);
        }

        /// <summary>Khu đang đứng và số khu từ gói Zone; số người từng khu từ gói Zones gần nhất.</summary>
        void ApplyZone()
        {
            HudState s = _hud.State;
            if (_players.ZoneCount > 0) s.Zone.Count = _players.ZoneCount;
            s.Zone.Current = _players.Zone;
            ApplyZoneLabel();
            IReadOnlyList<ZoneRow> rows = _players.Zones;
            int n = s.Zone.Count;
            foreach (ZoneRow z in rows) n = Math.Max(n, z.Zone + 1);
            s.Zone.Count = n;
            s.Zone.Population = new int[n];
            s.Zone.Status = new int[n];
            foreach (ZoneRow z in rows)
            {
                s.Zone.Population[z.Zone] = z.Count;
                s.Zone.Status[z.Zone] = z.Crowd;
                s.Zone.Capacity = z.Max;
            }
        }

        void OnZones(IReadOnlyList<ZoneRow> rows)
        {
            ApplyZone();
            _hud.ZonesUpdated();
        }

        void OnZoneChanged(int zone)
        {
            _swap.ZoneArrived();
            ApplyZone();
            if (_view != null) _hud.Refresh();
        }

        void Present()
        {
            ApplyCharacter();
            ApplyMailMarket();
            ApplyRanking();
            _bachHo.Apply();
            ApplyWelfare();
            ApplyDonate();
            ApplySpend();
            ApplyReferral();
            ApplyClanWar();
            ApplyStash();
            ApplyTrials();
            ApplySnow();
            _hud.TickArena();
            _hud.TickClanWar();
            _hud.TickGuide(_view == null || (_view.Entities?.Dialog?.Open ?? false) || Transition != null);
            if (_view == null) return;
            if (_free) _view.Layout();
            else _view.Follow();
            SyncTarget();
        }
    }
}
