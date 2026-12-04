using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Items;
using Games.Core.Smith;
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

        // Cửa sổ đã tách (giai đoạn H), xếp theo tên.
        readonly AddPointWindow _addPoint;
        readonly AutoWindow _auto;
        readonly BachHoWindow _bachHo;
        readonly BaoDienWindow _baoDien;
        readonly CommunityWindow _community;
        readonly CraftWindow _craft;
        readonly EventsWindow _events;
        readonly FirstChargeWindow _firstCharge;
        readonly FriendsWindow _friends;
        readonly GuideWindow _guide;
        readonly ItemInfoWindow _itemInfo;
        readonly MenuWindow _menu;
        readonly PrivilegeWindow _privilege;
        readonly QuestsWindow _quests;
        readonly RankingWindow _ranking;
        readonly SelfWindow _self;
        readonly SettingsWindow _settings;
        readonly SmithWindow _smith;
        readonly TodoWindow _todo;
        readonly TopUpWindow _topUp;
        readonly WelfareWindow _welfare;
        readonly WhisperBox _whisperBox;
        readonly ZoneWindow _zone;

        public HudWindows(RectTransform hudRoot, WorldHud hud)
        {
            _hudRoot = hudRoot;
            _hud = hud;
            _addPoint = new AddPointWindow(this);
            _auto = new AutoWindow(this);
            _bachHo = new BachHoWindow(this);
            _baoDien = new BaoDienWindow(this);
            _community = new CommunityWindow(this);
            _craft = new CraftWindow(this);
            _events = new EventsWindow(this);
            _firstCharge = new FirstChargeWindow(this);
            _friends = new FriendsWindow(this);
            _guide = new GuideWindow(this);
            _itemInfo = new ItemInfoWindow(this);
            _menu = new MenuWindow(this);
            _privilege = new PrivilegeWindow(this);
            _quests = new QuestsWindow(this);
            _ranking = new RankingWindow(this);
            _self = new SelfWindow(this);
            _settings = new SettingsWindow(this);
            _smith = new SmithWindow(this);
            _todo = new TodoWindow(this);
            _topUp = new TopUpWindow(this);
            _welfare = new WelfareWindow(this);
            _whisperBox = new WhisperBox(this);
            _zone = new ZoneWindow(this);
        }

        public void AddPoint(int stat) => _addPoint.Open(stat);
        /// <summary>Bảng "Cộng điểm tiềm năng" (ô <c>AddPoint</c> trong Bản thân) đang mở.</summary>
        internal bool AddPointOpen => _addPoint.IsOpen;
        /// <summary>Chỉ số của bảng cộng điểm đang mở, −1 khi đóng.</summary>
        internal int AddPointStat => _addPoint.Stat;
        /// <param name="scrollTo"><see cref="AutoWindow.ScrollLevel"/>, <see cref="AutoWindow.ScrollBottom"/> hay null (đầu cửa sổ).</param>
        public void Auto(string scrollTo = null) => _auto.Open(scrollTo);
        public void BachHo() => _bachHo.Open();
        public void BaoDien() => _baoDien.Open();
        public void Community() => _community.Open();
        public void Craft(CraftBench bench, ICraftService service) => _craft.Open(bench, service);
        /// <summary>Cửa sổ Chế tạo đang mở (mock, test).</summary>
        internal CraftBench CraftBench => _craft.Bench;
        /// <summary>Túi / tiền vừa đổi (server): bỏ chồng đã hết khỏi lưới, vẽ lại nếu đang mở.</summary>
        public void RefreshCraft() => _craft.Refresh();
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
        public void ItemInfo(ItemStack it, int wornKind, int bagSlot, List<(string label, Action act)> custom = null, GearBonusRow bonus = null) =>
            _itemInfo.Open(it, wornKind, bagSlot, custom, bonus);
        public void Menu() => _menu.Open();
        public void Privilege() => _privilege.Open();
        public void Quests(int tab = 0) => _quests.Open(tab);
        public void Ranking() => _ranking.Open();
        public void Self(int tab) => _self.Open(tab);
        /// <summary>Thẻ đang chọn của Bản thân, −1 khi Bản thân đóng.</summary>
        internal int SelfTab => _self.Tab;
        /// <summary>Mã kỹ năng đang chọn ở thẻ Kỹ năng, −1 khi chưa chọn hay thẻ khác.</summary>
        internal int SkillPickId => _self.SkillPickId;
        /// <summary>Dữ liệu server vừa đổi (Online): vẽ lại Bản thân đang mở ở đúng thẻ (<see cref="SelfWindow.RefreshFromServer"/>).</summary>
        public void RefreshFromServer() => _self.RefreshFromServer();
        public void RetrySelf() => _self.Retry();
        public void Settings() => _settings.Open();
        public void Smith(SmithMode mode, ISmithService service) => _smith.Open(mode, service);
        /// <summary>Cửa sổ Pháp sư đang mở (mock, test).</summary>
        internal SmithBench SmithBench => _smith.Bench;
        /// <summary>Dữ liệu túi / tiền vừa đổi (server): vẽ lại cửa sổ Pháp sư nếu đang mở.</summary>
        public void RefreshSmith() => _smith.Refresh();
        public void Todo(string title) => _todo.Open(title);
        public void TopUp() => _topUp.Open();
        public void Welfare() => _welfare.Open();
        /// <summary>Bảng hay chấm đỏ Phúc lợi vừa đổi (gói của server): vẽ lại cửa sổ Phúc lợi đang mở ở đúng tab.</summary>
        public void WelfareChanged() => _welfare.Changed();
        internal GameObject WhisperBox(Transform parent, long id, string name) => _whisperBox.Open(parent, id, name);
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
            if (_current != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_current);
                else UnityEngine.Object.DestroyImmediate(_current); // test EditMode, UiMock: dựng lại cửa sổ (nút Mặc định của Cài đặt)
            }
            _current = null;
            _currentName = null;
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
            Corners(f, fw, fh);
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
        internal (GameObject popup, RectTransform frame, RectTransform inner, float w) DetailShell(string name, float ih)
        {
            Transform old = _current.transform.Find(name);
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            Image block = UiKit.Image(name, _current.transform, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject popup = block.gameObject;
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
            Image close = UiKit.Img(f, "Close", HudFrameSpec.Dialog.Close, w - InfoSpec.CloseInset, InfoSpec.CloseY, InfoSpec.CloseSize, InfoSpec.CloseSize);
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
            Transform t = _current != null ? _current.transform.Find(name) : null;
            if (t != null) UnityEngine.Object.Destroy(t.gameObject);
        }

        internal void HudToast(string text)
        {
            if (!string.IsNullOrEmpty(text)) UiKit.Toast(_hudRoot, text);
        }
    }
}
