using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Items;
using Games.Core.Shop;
using Games.Core.Smith;
using Games.Core.Snow;
using Games.Core.Social;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using InfoSpec = Games.UI.Specs.HudItemInfoSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Mở/đóng cửa sổ HUD: giữ cửa sổ đang mở (<see cref="Current"/>), khung chung (<see cref="Begin"/>, <see cref="Dialog(string, string, float, float, float, float, float, float, float, float)"/>)
    /// và một đối tượng cho mỗi cửa sổ đã tách thành class (<see cref="HudWindowBase"/>). API cũ (<c>Zone()</c>, <c>Friends()</c>…) giữ dạng
    /// hàm một dòng chuyển tới cửa sổ, để WorldHud, Dev, UiMock và test không phải đổi. Cửa sổ chưa tách vẫn là file <c>partial</c>.
    /// </summary>
    sealed partial class HudWindows
    {
        readonly RectTransform _hudRoot;
        readonly WorldHud _hud;
        RectTransform _layer;
        GameObject _current;
        string _currentName;
        /// <summary>Cửa sổ (class) dựng <see cref="_current"/>; null khi cửa sổ đang mở còn là phần <c>partial</c>.</summary>
        HudWindowBase _owner;
        /// <summary>Bảng chi tiết nổi của <see cref="DetailShell"/> theo tên (ItemInfo, MarketInfo, AddPoint).</summary>
        readonly Dictionary<string, HudPopup> _popups = new Dictionary<string, HudPopup>();
        FrameCorners _dialogCorners;

        // Cửa sổ đã tách (giai đoạn H), xếp theo tên.
        readonly AddPointWindow _addPoint;
        readonly ArenaMatches _arenaMatches;
        readonly AutoWindow _auto;
        readonly BachHoWindow _bachHo;
        readonly BaoDienWindow _baoDien;
        readonly ChooseGearWindow _chooseGear;
        readonly PickItemWindow _pickItem;
        readonly ClanWindow _clan;
        readonly ClanWarRankingWindow _clanWarRanking;
        readonly CommunityWindow _community;
        readonly CraftWindow _craft;
        readonly DonateWindow _donate;
        readonly DuelInvite _duelInvite;
        readonly EventsWindow _events;
        readonly FirstChargeWindow _firstCharge;
        readonly FriendsWindow _friends;
        readonly GuideWindow _guide;
        readonly ItemInfoWindow _itemInfo;
        readonly LogisticsWindow _logistics;
        readonly MailWindow _mail;
        readonly MailSendWindow _mailSend;
        readonly MarketWindow _market;
        readonly MenuWindow _menu;
        readonly OpenQuantityWindow _openQuantity;
        readonly PickupWindow _pickup;
        readonly PlayerInfoWindow _playerInfo;
        readonly PrivilegeWindow _privilege;
        readonly QuestsWindow _quests;
        readonly RankingWindow _ranking;
        readonly ReportWindow _report;
        readonly RingQuickWindow _ringQuick;
        readonly SecurityWindow _security;
        readonly RenameWindow _rename;
        readonly LookWindow _look;
        readonly SelfWindow _self;
        readonly SettingsWindow _settings;
        readonly ShopWindow _shop;
        readonly SmithWindow _smith;
        readonly SnowWindow _snow;
        readonly StashWindow _stash;
        readonly TitlesWindow _titles;
        readonly TrialsWindow _trials;
        readonly TodoWindow _todo;
        readonly TopUpWindow _topUp;
        readonly WelfareWindow _welfare;
        readonly WhisperBox _whisperBox;
        readonly WorldChatWindow _worldChat;
        readonly WorldMapWindow _worldMap;
        readonly ZoneWindow _zone;

        public HudWindows(RectTransform hudRoot, WorldHud hud)
        {
            _hudRoot = hudRoot;
            _hud = hud;
            _addPoint = new AddPointWindow(this);
            _auto = new AutoWindow(this);
            _bachHo = new BachHoWindow(this);
            _baoDien = new BaoDienWindow(this);
            _chooseGear = new ChooseGearWindow(this);
            _pickItem = new PickItemWindow(this);
            _clan = new ClanWindow(this);
            _clanWarRanking = new ClanWarRankingWindow(this);
            _community = new CommunityWindow(this);
            _craft = new CraftWindow(this);
            _donate = new DonateWindow(this);
            _duelInvite = new DuelInvite(this);
            _arenaMatches = new ArenaMatches(this);
            _events = new EventsWindow(this);
            _firstCharge = new FirstChargeWindow(this);
            _friends = new FriendsWindow(this);
            _guide = new GuideWindow(this);
            _itemInfo = new ItemInfoWindow(this);
            _logistics = new LogisticsWindow(this);
            _mail = new MailWindow(this);
            _mailSend = new MailSendWindow(this);
            _market = new MarketWindow(this);
            _menu = new MenuWindow(this);
            _openQuantity = new OpenQuantityWindow(this);
            _pickup = new PickupWindow(this);
            _playerInfo = new PlayerInfoWindow(this);
            _privilege = new PrivilegeWindow(this);
            _quests = new QuestsWindow(this);
            _ranking = new RankingWindow(this);
            _report = new ReportWindow(this);
            _ringQuick = new RingQuickWindow(this);
            _security = new SecurityWindow(this);
            _rename = new RenameWindow(this);
            _look = new LookWindow(this);
            _self = new SelfWindow(this);
            _settings = new SettingsWindow(this);
            _shop = new ShopWindow(this);
            _smith = new SmithWindow(this);
            _snow = new SnowWindow(this);
            _stash = new StashWindow(this);
            _titles = new TitlesWindow(this);
            _trials = new TrialsWindow(this);
            _todo = new TodoWindow(this);
            _topUp = new TopUpWindow(this);
            _welfare = new WelfareWindow(this);
            _whisperBox = new WhisperBox(this);
            _worldChat = new WorldChatWindow(this);
            _worldMap = new WorldMapWindow(this);
            _zone = new ZoneWindow(this);
        }

        public void AddPoint(int stat) => _addPoint.Open(stat);
        /// <summary>Bảng "Cộng điểm tiềm năng" (ô <c>AddPoint</c> trong Bản thân) đang mở.</summary>
        internal bool AddPointOpen => _addPoint.IsOpen;

        /// <summary>Nút "Cộng +1" của bảng Cộng điểm đang mở, null khi đóng (khung hướng dẫn tân thủ).</summary>
        internal RectTransform AddPointAddOne => _addPoint.AddOne;

        /// <summary>Nút đóng của bảng Cộng điểm đang mở, null khi đóng (khung hướng dẫn tân thủ).</summary>
        internal RectTransform AddPointClose => _addPoint.CloseButton;
        /// <summary>Chỉ số của bảng cộng điểm đang mở, −1 khi đóng.</summary>
        internal int AddPointStat => _addPoint.Stat;
        /// <summary>Bảng Cộng điểm đang mở: cập nhật chữ tại chỗ theo <see cref="HudState"/> (Bản thân cập nhật tại chỗ).</summary>
        internal void AddPointBind() => _addPoint.Bind();
        /// <param name="scrollTo"><see cref="AutoWindow.ScrollSkill"/>, <see cref="AutoWindow.ScrollBottom"/> hay null (đầu cửa sổ).</param>
        public void Auto(string scrollTo = null) => _auto.Open(scrollTo);
        public void BachHo() => _bachHo.Open();
        public void BachHoChanged() => _bachHo.Changed();
        public void BachHoHistoryChanged() => _bachHo.HistoryChanged();
        public void BaoDien() => _baoDien.Open();
        public void Clan(Games.Core.Clan.ClanTab tab = Games.Core.Clan.ClanTab.Overview) => _clan.Open(tab);
        /// <summary>Bảng Sứ quân (test, mock).</summary>
        internal ClanWindow ClanWindow => _clan;
        /// <summary>Cửa sổ xếp hạng Tranh Bá ở tab <paramref name="tab"/> (nút Xếp hạng của khung Tranh Bá).</summary>
        public void ClanWarRanking(Games.Core.ClanWar.ClanWarBoardKind tab) => _clanWarRanking.Open(tab);
        /// <summary>Bảng xếp hạng Tranh Bá vừa tới: vẽ lại cửa sổ đang mở.</summary>
        public void ClanWarRankingChanged() => _clanWarRanking.Changed();
        public void Community() => _community.Open();
        public void Craft(CraftBench bench, ICraftService service) => _craft.Open(bench, service);
        /// <summary>Cửa sổ Chế tạo đang mở (mock, test).</summary>
        internal CraftBench CraftBench => _craft.Bench;
        /// <summary>Túi / tiền vừa đổi (server): bỏ chồng đã hết khỏi lưới, vẽ lại nếu đang mở.</summary>
        public void RefreshCraft() => _craft.Refresh();
        public void Donate() => _donate.Open();
        public void DonateConfigChanged() => _donate.ConfigChanged();
        public void DonateArrived() => _donate.Arrived();
        /// <summary>Hai hộp Khiêu chiến (gửi lời mời, lời mời tới).</summary>
        internal DuelInvite DuelInvite => _duelInvite;
        /// <summary>Cửa sổ "Trận đang diễn ra" (xem trận ở Đấu Trường).</summary>
        internal ArenaMatches ArenaMatches => _arenaMatches;
        /// <summary>Nút Sự kiện: cửa sổ "Lật hình may mắn", mở thì đặt lại bảng.</summary>
        public void Events() => _events.Open();
        /// <summary>Vẽ lại cửa sổ Sự kiện đang mở theo <see cref="HudState.Lucky"/> (không đặt lại).</summary>
        internal void EventsRefresh() => _events.Refresh();
        public void FirstCharge() => _firstCharge.Open();
        public void Friends() => _friends.Open();
        /// <summary>Danh sách bạn vừa đổi (gói Friends, hay thêm trên máy): vẽ lại cửa sổ Bạn bè đang mở.</summary>
        public void FriendsChanged() => _friends.Changed();
        public void Guide() => _guide.Open();
        /// <param name="bonus">GearBonus của server (Online); null thì Online hỏi server rồi dựng lại popup khi có trả lời.</param>
        public void ItemInfo(ItemStack it, int wornKind, int bagSlot, List<(string label, Action act)> custom = null, GearBonusRow bonus = null,
            SocialState.PlayerSheet owner = null, int stashSlot = -1) =>
            _itemInfo.Open(it, wornKind, bagSlot, custom, bonus, owner, stashSlot);
        /// <summary>Bảng Hậu cần của Doanh Trại ở thẻ <paramref name="tab"/>.</summary>
        public void Logistics(Games.Core.Clan.LogisticsTab tab) => _logistics.Open(tab);
        /// <summary>Bảng Hậu cần (test, mock).</summary>
        internal LogisticsWindow LogisticsWindow => _logistics;
        public void Mail() => _mail.Open();
        /// <summary>Ô chi tiết thư bên phải của Hòm thư (tab Thư đã gửi dùng chung).</summary>
        internal void MailDetail(RectTransform f, MailWindow.DetailHints hints, string title, string from, string body, List<ItemStack> items, bool claimed,
            bool loaded) =>
            _mail.Detail(f, hints, title, from, body, items, claimed, loaded);
        /// <summary>Dựng lại Hòm thư theo tab và thư đang chọn.</summary>
        internal void MailView() => _mail.View();
        internal void MailSendTab(RectTransform f, HudState s) => _mailSend.SendTab(f, s);
        internal void MailSentTab(RectTransform f, HudState s) => _mailSend.SentTab(f, s);
        public void Market() => _market.Open(0);
        public void Market(int tab) => _market.Open(tab);
        public void Menu() => _menu.Open();
        /// <summary>Ô nhãn <paramref name="label"/> của bảng Menu đang mở (ảnh, nhãn dưới ảnh).</summary>
        internal bool MenuTile(string label, out RectTransform icon, out RectTransform text) => _menu.Tile(label, out icon, out text);
        public void Pickup(ItemStack it, Action pick) => _pickup.Open(it, pick);
        public bool PickupOpen => _pickup.IsOpen;
        /// <summary>Bảng "Thông tin" của người chơi khác (menu người chơi, Xem thông tin).</summary>
        /// <param name="back">mở từ BXH: nút đóng của bảng mở lại BXH.</param>
        public void PlayerInfo(long id, string name, InfoFrom from = InfoFrom.Map, Action back = null) => _playerInfo.Open(id, name, from, back);
        /// <summary>Gói PlayerInfo: vẽ bảng Thông tin đang chờ người <paramref name="id"/>.</summary>
        public void PlayerInfoArrived(long id, SocialState.PlayerSheet sheet) => _playerInfo.Arrived(id, sheet);
        internal PlayerInfoWindow PlayerInfoView => _playerInfo;
        public void Privilege() => _privilege.Open();
        public void Quests(int tab = 0) => _quests.Open(tab);
        public void Ranking() => _ranking.Open();

        /// <summary>BXH Đấu Trường ở tab mã <paramref name="tab"/> (server đã gửi bảng).</summary>
        public void ArenaRanking(int tab) => _ranking.OpenArena(tab);
        public void RankingChanged() => _ranking.Changed();
        internal RankingWindow RankingView => _ranking;
        /// <summary>Hộp Báo cáo người chơi (menu người chơi).</summary>
        public void Report(long id, string name) => _report.Open(id, name);
        /// <summary>Gói ReportResult: tắt hộp chờ, đóng hộp Báo cáo khi được.</summary>
        public void ReportAnswered(bool ok, string text) => _report.Answered(ok, text);
        internal ReportWindow ReportView => _report;
        public void Self(int tab) => _self.Open(tab);
        /// <summary>Thẻ đang chọn của Bản thân, −1 khi Bản thân đóng.</summary>
        internal int SelfTab => _self.Tab;
        /// <summary>Nút thẻ <paramref name="tab"/> của Bản thân đang mở, null khi đóng (khung hướng dẫn tân thủ).</summary>
        internal RectTransform SelfTabButton(int tab) => _self.TabButton(tab);
        /// <summary>Nút "+" của chỉ số <paramref name="stat"/> ở thẻ Chỉ số đang hiện, null khi không thấy.</summary>
        internal RectTransform SelfStatPlus(int stat) => _self.StatPlus(stat);
        /// <summary>Ô kỹ năng mã <paramref name="id"/> ở thẻ Kỹ năng đang hiện, null khi không thấy.</summary>
        internal RectTransform SelfSkillCell(int id) => _self.SkillCell(id);
        /// <summary>Nút "Nâng cấp" ở thẻ Kỹ năng đang hiện, null khi ẩn.</summary>
        internal RectTransform SelfUpgrade => _self.UpgradeButton;
        /// <summary>Mã kỹ năng đang chọn ở thẻ Kỹ năng, −1 khi chưa chọn hay thẻ khác.</summary>
        internal int SkillPickId => _self.SkillPickId;
        /// <summary>Dữ liệu server vừa đổi (Online): cập nhật Bản thân đang mở tại chỗ (<see cref="SelfWindow.RefreshFromServer"/>).</summary>
        public void RefreshFromServer() => _self.RefreshFromServer();
        public void RetrySelf() => _self.Retry();
        public void Settings() => _settings.Open();
        public void Security() => _security.Open();
        internal SecurityWindow SecurityView => _security;
        /// <summary>Đổi tên (Menu › Nhân vật).</summary>
        public void Rename() => _rename.Open();
        /// <summary>Ngoại hình (Menu › Nhân vật).</summary>
        public void Look() => _look.Open();
        internal RenameWindow RenameView => _rename;
        internal LookWindow LookView => _look;
        /// <summary>Có giá mới: cửa sổ Đổi tên / Ngoại hình đang mở vẽ lại.</summary>
        internal void ProfileUpdated()
        {
            _rename.Bind();
            _look.Bind();
        }
        /// <summary>Server đã đổi xong <paramref name="action"/>: đóng cửa sổ của việc đó nếu đang mở.</summary>
        internal void ProfileDone(Games.Core.Profile.ProfileAction action)
        {
            if (action == Games.Core.Profile.ProfileAction.Rename) _rename.Done();
            else if (action == Games.Core.Profile.ProfileAction.Look) _look.Done();
        }
        /// <summary>Mở (hay vẽ lại với gói mới) cửa hàng <paramref name="tabId"/> của <paramref name="list"/>; <paramref name="pick"/>: dòng chọn sẵn.</summary>
        public void Shop(ShopList list, int tabId, ShopBuy buy, int pick = -1) => _shop.Open(list, tabId, buy, pick);
        /// <summary>Mã cửa hàng đang mở, −1 khi cửa sổ cửa hàng đóng.</summary>
        internal int ShopOpen => _shop.ShopOpen;
        /// <summary>Mã NPC của cửa hàng đang mở, 0 khi đóng.</summary>
        internal uint ShopNpc => _shop.ShopNpc;

        /// <summary>Dòng đang chọn của cửa hàng đang mở, −1 khi chưa chọn.</summary>
        internal int ShopPicked => _shop.Picked;
        public void Smith(SmithMode mode, ISmithService service, bool bothUpgrades = false) => _smith.Open(mode, service, bothUpgrades);
        /// <summary>Hộp chọn số món: mở nhiều trứng, rương (<see cref="OpenQuantityWindow.Open"/>) và Sử dụng nhiều (<see cref="OpenQuantityWindow.Use"/>).</summary>
        internal OpenQuantityWindow Quantity => _openQuantity;
        /// <summary>Menu chọn loại đồ của hộp ở ô túi <paramref name="slot"/> (<see cref="ChooseGearWindow.Open"/>).</summary>
        internal void ChooseGear(int slot) => _chooseGear.Open(slot);

        /// <summary>Cửa sổ chọn món của hộp ở ô túi <paramref name="slot"/> (<see cref="PickItemWindow.Open"/>).</summary>
        internal void PickItem(int slot) => _pickItem.Open(slot);
        /// <summary>Hộp chọn số món đang mở, null khi đóng (test, mock).</summary>
        internal GameObject OpenQuantityDialog => _openQuantity.QuantityDialog;
        /// <summary>Cửa sổ Pháp sư đang mở (mock, test).</summary>
        internal SmithBench SmithBench => _smith.Bench;
        /// <summary>Dữ liệu túi / tiền vừa đổi (server): vẽ lại cửa sổ Pháp sư và Ghép nhanh nếu đang mở.</summary>
        public void RefreshSmith()
        {
            _smith.ServerUpdated();
            _ringQuick.ServerUpdated();
        }
        /// <summary>Mở Ghép nhanh trên cửa sổ Ghép Nhẫn Luyện Ngục đang mở (<see cref="RingQuickWindow.Open"/>).</summary>
        internal void RingQuick(ISmithService service) => _ringQuick.Open(service);
        /// <summary>Ghép nhanh đang mở: cửa sổ Pháp sư bên dưới để nó nhận trả lời của dịch vụ.</summary>
        internal bool RingQuickOpen => _ringQuick.IsOpen;
        /// <summary>Cửa sổ Ghép nhanh (mock, test).</summary>
        internal RingQuickWindow RingQuickWindow => _ringQuick;
        /// <summary>Bảng chi tiết món (Chế tạo đặt hiệu ứng cho món vừa chế: <see cref="ItemInfoWindow.Fx"/>).</summary>
        internal ItemInfoWindow ItemInfoWindow => _itemInfo;
        /// <summary>Cửa sổ Sự kiện Noel ở thẻ <paramref name="tab"/> (<see cref="HudState.Snow"/>).</summary>
        public void Snow(SnowTab tab) => _snow.Open(tab);
        /// <summary>SnowInfo, túi hay tiền vừa đổi: vẽ lại cửa sổ đang mở (sự kiện đóng thì đóng cửa sổ).</summary>
        public void RefreshSnow() => _snow.ServerUpdated();
        /// <summary>Vẽ lại cửa sổ đã hoãn vì đang mở hộp số lượng hay Chi tiết món.</summary>
        public void RetrySnow() => _snow.Retry();
        /// <summary>Kho đồ của NPC (<see cref="HudState.Stash"/>).</summary>
        public void Stash() => _stash.Open();
        /// <summary>Kho đồ hay túi vừa đổi (gói của server): cập nhật cửa sổ Kho đồ đang mở tại chỗ.</summary>
        public void RefreshStash() => _stash.ServerUpdated();
        /// <summary>Thập Nhị Ải (<see cref="HudState.Trials"/>).</summary>
        public void Trials() => _trials.Open();
        /// <summary>Lượt leo vừa đổi: vẽ lại cửa sổ Thập Nhị Ải đang mở.</summary>
        public void RefreshTrials() => _trials.ServerUpdated();
        internal bool TrialsOpen => _trials.IsOpen;
        public void Titles() => _titles.Open();
        /// <summary>Sổ danh hiệu vừa đổi (gói của server): vẽ lại cửa sổ Danh hiệu nếu đang mở.</summary>
        public void RefreshTitles() => _titles.ServerUpdated();
        public void Todo(string title) => _todo.Open(title);
        public void TopUp() => _topUp.Open();
        public void Welfare() => _welfare.Open();
        /// <summary>Bảng hay chấm đỏ Phúc lợi vừa đổi (gói của server): cập nhật cửa sổ Phúc lợi đang mở tại chỗ.</summary>
        public void WelfareChanged() => _welfare.Changed();
        internal GameObject WhisperBox(Transform parent, long id, string name) => _whisperBox.Open(parent, id, name);
        public void Chat(int channel) => _worldChat.Open(channel);
        /// <summary>Có tin mới (<see cref="WorldHud.Hear"/>): vẽ lại danh sách của cửa sổ Trò chuyện đang mở, giữ chữ đang gõ.</summary>
        public void ChatChanged() => _worldChat.Changed();
        public void World() => _worldChat.Open(ChatState.ChatWorld);
        public void WorldMap() => _worldMap.Open(true);
        /// <summary>Cấp, khoá vừa tới (gói WorldMap): vẽ lại Bản đồ thế giới đang mở.</summary>
        public void WorldMapChanged() => _worldMap.Changed();
        /// <summary>Server bảo mở (biển "Bản đồ"): dữ liệu vừa tới, không xin lại.</summary>
        public void WorldMapShow() => _worldMap.Open(false);
        public void Zone() => _zone.Open();
        /// <summary>Danh sách khu vừa đổi (<see cref="WorldHud.ZonesUpdated"/>): vẽ lại cửa sổ Khu vực đang mở.</summary>
        public void ZonesChanged() => _zone.Changed();

        internal WorldHud Hud => _hud;

        /// <summary>Gốc HUD (dưới lớp cửa sổ): hộp chờ phủ cả HUD (<c>SkillWait</c>, <c>UiTimedWait</c>, màn chờ của Sự kiện).</summary>
        internal RectTransform HudRoot => _hudRoot;

        RectTransform Layer
        {
            get
            {
                if (_layer == null) _layer = UiKit.Fill(_hudRoot, "Windows");
                _layer.SetAsLastSibling();
                return _layer;
            }
        }

        public string Current => _current != null ? _currentName : null;

        internal Transform CurrentRoot => _current != null ? _current.transform : null;

        public void Close()
        {
            HudWindowBase owner = _owner;
            _owner = null;
            owner?.OnHide();
            _itemInfo.DropBonus(); // bảng Chi tiết món nằm trong gốc sắp huỷ
            if (_current != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_current);
                else UnityEngine.Object.DestroyImmediate(_current); // test EditMode, UiMock: dựng lại cửa sổ (nút Mặc định của Cài đặt)
            }
            _current = null;
            _currentName = null;
        }

        /// <summary>
        /// HUD bị huỷ (gốc HUD huỷ cùng màn, test huỷ canvas) mà không qua <see cref="Close"/>: gỡ đăng ký của cửa sổ đang mở
        /// (<see cref="HudWindowBase.OnHide"/>) và của bảng Chi tiết món, không huỷ node (đang huỷ cùng gốc).
        /// </summary>
        internal void Teardown()
        {
            HudWindowBase owner = _owner;
            _owner = null;
            owner?.OnHide();
            _itemInfo.DropBonus();
            _current = null;
            _currentName = null;
        }

        /// <summary>
        /// Đóng bảng chi tiết <paramref name="popup"/> (nút đóng, bấm ra ngoài); bảng mở từ hộp nhặt (<see cref="PickupWindow"/>) thì đóng
        /// cả hộp. Bảng chi tiết món (ItemInfo, Chợ trời, Cộng điểm) dùng chung.
        /// </summary>
        internal void ClosePopup(GameObject popup)
        {
            if (popup != null) UnityEngine.Object.Destroy(popup);
            if (_currentName == PickupWindow.Name) Close();
        }

        /// <summary>Ghi cửa sổ (class) vừa dựng gốc đang mở, để <see cref="Close"/> gọi <see cref="HudWindowBase.OnHide"/> của nó.</summary>
        internal void Own(HudWindowBase window) => _owner = window;

        internal RectTransform Begin(string name, bool outsideCloses)
        {
            Close();
            Image block = UiKit.Image(name, Layer, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            if (outsideCloses) UiKit.Click(block, Close).transition = Selectable.Transition.None;
            _current = block.gameObject;
            _currentName = name;
            return block.rectTransform;
        }

        internal RectTransform Dialog(string name, string title, float x, float y, float w, float h,
            float growL = 0, float growT = 0, float growR = 0, float growB = 0)
        {
            RectTransform root = Begin(name, false);
            float fw = w + growL + growR, fh = h + growT + growB;
            Image frame = UiKit.Nine(root, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x - growL, y - growT, fw, fh, Edge.C);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            _dialogCorners = Corners(f, fw, fh);
            const float plateW = HudFrameSpec.Dialog.PlateW, plateH = HudFrameSpec.Dialog.PlateH;
            Image plate = UiKit.Nine(f, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (fw - plateW) / 2,
                HudFrameSpec.Dialog.PlateTop, plateW, plateH);
            UiKit.Txt(plate.transform, "Title", title, TextStyle.Heading(HudFrameSpec.Dialog.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, plateW, plateH);
            RectTransform content = UiKit.Node(f, "Content", growL, growT, w, h);
            const float closeSize = HudFrameSpec.Dialog.CloseSize;
            Image close = UiKit.Img(f, "Close", HudFrameSpec.Dialog.Close, fw - closeSize, 0, closeSize, closeSize);
            UiKit.Click(close, Close);
            return content;
        }

        /// <summary>Góc khung của <see cref="Dialog(string, string, float, float, float, float, float, float, float, float)"/> dựng gần nhất.</summary>
        internal FrameCorners DialogCorners => _dialogCorners;

        internal RectTransform Dialog(string name, string title, Rect box, Vector4 grow = default) =>
            Dialog(name, title, box.x, box.y, box.width, box.height, grow.x, grow.y, grow.z, grow.w);

        internal RectTransform Win(string name, string title, float left, float top, float w, float h, float scale = 1)
        {
            RectTransform c = Dialog(name, title, left, top, w, h);
            if (scale != 1) c.parent.localScale = new Vector3(scale, scale, 1);
            return c;
        }

        internal RectTransform Win(string name, string title, Rect box, float scale = 1) => Win(name, title, box.x, box.y, box.width, box.height, scale);

        internal static float DetailWidth(bool phone, int stageWidth) =>
            phone ? Mathf.Min(InfoSpec.IW, (int)(stageWidth * InfoSpec.PhoneWidthShare)) : InfoSpec.IW;

        /// <summary>
        /// Bảng chi tiết nổi trong cửa sổ đang mở (Chi tiết món, Cộng điểm, Chi tiết Chợ trời): lớp chặn chạm tên <paramref name="name"/>
        /// (thay bảng cùng tên đang có), khung, ô trong cao <paramref name="ih"/>, nút đóng. Chạm ra ngoài hay nút đóng: <see cref="ClosePopup"/>.
        /// </summary>
        internal (GameObject popup, RectTransform frame, RectTransform inner, float w) DetailShell(string name, float ih) => DetailShell(name, ih, out _);

        /// <param name="close">nút đóng của bảng.</param>
        internal (GameObject popup, RectTransform frame, RectTransform inner, float w) DetailShell(string name, float ih, out Image close)
        {
            HudPopup slot = Popup(name);
            slot.CloseIn(_current.transform);
            Image block = UiKit.Image(name, _current.transform, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject popup = block.gameObject;
            slot.Track(popup);
            UiKit.Click(block, () => ClosePopup(popup)).transition = Selectable.Transition.None;
            float iw = DetailWidth(Application.isMobilePlatform, StageSize.Current().w);
            float w = iw + InfoSpec.FrameW, h = ih + InfoSpec.FrameH;
            float x = (HudStageSpec.Width - w) / 2, y = (InfoSpec.AreaH - h) / 2;
            Image frame = UiKit.Nine(block.transform, "Frame", HudFrameSpec.Panel.Plain, InfoSpec.FrameSlice, x, y, w, h);
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                UiKit.PutPortrait(frame.rectTransform, Edge.TL, DetailPortraitBox(w, h, sw, sh));
            }
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, w, h);
            Image inner = UiKit.Nine(f, "Detail", HudFrameSpec.Panel.Key, InfoSpec.InnerSlice, InfoSpec.IX, InfoSpec.IY, iw, ih);
            close = UiKit.Img(f, "Close", HudFrameSpec.Dialog.Close, w - InfoSpec.CloseInset, InfoSpec.CloseY, InfoSpec.CloseSize, InfoSpec.CloseSize);
            UiKit.Click(close, () => ClosePopup(popup));
            return (popup, f, inner.rectTransform, w);
        }

        /// <summary>
        /// Bảng chi tiết khi dọc (<c>sqcl</c> 1.1.2, cũng là bảng chi tiết Chợ trời <c>com.g.a.sqb</c> và Cộng điểm <c>com.g.e.sqa</c>):
        /// <c>sqcl.a(FF)</c> 0x2a3a3ec / <c>sqa.a(FF)</c> 0x283571c gọi <c>sqat.a(Window, Stage, bảng)</c> 0x28f6634 → Dialog lấp stage,
        /// thu min(1, W/w, H/h) (= 1 với 400 ở 500), khung giữa phần trên hàng nút rỗng 6 (<see cref="HudPortraitDialogSpec"/>). Cỡ bảng không
        /// đổi theo hướng (<c>sqcl</c>, <c>com.g.a.sqe</c>, <c>sqb</c> không đọc <c>sqo.g</c>).
        /// </summary>
        internal static Rect DetailPortraitBox(float w, float h, int stageW, int stageH)
        {
            Rect box = HudPortraitDialogSpec.Box(w, h, stageW, stageH);
            return new Rect(box.x, box.y, w, h);
        }

        /// <summary>Huỷ bảng nổi tên <paramref name="name"/> trong cửa sổ đang mở (Pháp sư, Chế tạo: đóng Chi tiết món trước khi đổi tab, đặt món).</summary>
        internal void ClosePopupNamed(string name)
        {
            if (_current != null && _popups.TryGetValue(name, out HudPopup slot)) slot.CloseIn(_current.transform);
        }

        /// <summary>Bảng chi tiết tên <paramref name="name"/> (<see cref="DetailShell"/>) đang mở trong cửa sổ đang mở.</summary>
        internal bool PopupOpen(string name) => _current != null && _popups.TryGetValue(name, out HudPopup slot) && slot.OpenIn(_current.transform);

        HudPopup Popup(string name)
        {
            if (!_popups.TryGetValue(name, out HudPopup slot)) _popups[name] = slot = new HudPopup();
            return slot;
        }

        internal void HudToast(string text)
        {
            if (!string.IsNullOrEmpty(text) && _hudRoot != null) UiKit.Toast(_hudRoot, text, low: PopupOpen(ItemInfoWindow.PopupName));
        }
    }
}
