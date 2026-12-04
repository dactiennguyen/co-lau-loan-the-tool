using System;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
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
        readonly BachHoWindow _bachHo;
        readonly BaoDienWindow _baoDien;
        readonly CommunityWindow _community;
        readonly FirstChargeWindow _firstCharge;
        readonly FriendsWindow _friends;
        readonly MenuWindow _menu;
        readonly PrivilegeWindow _privilege;
        readonly QuestsWindow _quests;
        readonly RankingWindow _ranking;
        readonly TodoWindow _todo;
        readonly TopUpWindow _topUp;
        readonly WhisperBox _whisperBox;
        readonly ZoneWindow _zone;

        public HudWindows(RectTransform hudRoot, WorldHud hud)
        {
            _hudRoot = hudRoot;
            _hud = hud;
            _bachHo = new BachHoWindow(this);
            _baoDien = new BaoDienWindow(this);
            _community = new CommunityWindow(this);
            _firstCharge = new FirstChargeWindow(this);
            _friends = new FriendsWindow(this);
            _menu = new MenuWindow(this);
            _privilege = new PrivilegeWindow(this);
            _quests = new QuestsWindow(this);
            _ranking = new RankingWindow(this);
            _todo = new TodoWindow(this);
            _topUp = new TopUpWindow(this);
            _whisperBox = new WhisperBox(this);
            _zone = new ZoneWindow(this);
        }

        public void BachHo() => _bachHo.Open();
        public void BaoDien() => _baoDien.Open();
        public void Community() => _community.Open();
        public void FirstCharge() => _firstCharge.Open();
        public void Friends() => _friends.Open();
        /// <summary>Danh sách bạn vừa đổi (gói Friends, hay thêm trên máy): vẽ lại cửa sổ Bạn bè đang mở.</summary>
        public void FriendsChanged() => _friends.Changed();
        public void Menu() => _menu.Open();
        public void Privilege() => _privilege.Open();
        public void Quests(int tab = 0) => _quests.Open(tab);
        public void Ranking() => _ranking.Open();
        public void Todo(string title) => _todo.Open(title);
        public void TopUp() => _topUp.Open();
        internal GameObject WhisperBox(Transform parent, long id, string name) => _whisperBox.Open(parent, id, name);
        public void Zone() => _zone.Open();
        /// <summary>Danh sách khu vừa đổi (<see cref="WorldHud.ZonesUpdated"/>): vẽ lại cửa sổ Khu vực đang mở.</summary>
        public void ZonesChanged() => _zone.Changed();

        internal WorldHud Hud => _hud;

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

        /// <summary>Thẻ đang chọn của Bản thân, −1 khi Bản thân đóng.</summary>
        internal int SelfTab => Current == "Self" ? _selfTab : -1;

        /// <summary>Bảng "Cộng điểm tiềm năng" (ô <c>AddPoint</c> trong Bản thân) đang mở.</summary>
        internal bool AddPointOpen => Current == "Self" && _current.transform.Find("AddPoint") != null;

        /// <summary>Chỉ số của bảng cộng điểm đang mở, −1 khi đóng.</summary>
        internal int AddPointStat => AddPointOpen ? _addPointStat : -1;

        /// <summary>Mã kỹ năng đang chọn ở thẻ Kỹ năng, −1 khi chưa chọn hay thẻ khác.</summary>
        internal int SkillPickId => Current == "Self" && _selfTab == SkillsTab ? _skillPick : -1;

        int _selfTab, _addPointStat = -1;
        // Kỹ năng đang chọn ở tab Kỹ năng: giữ qua lần dựng lại khi gói Skills/CharacterInfo về sau khi bấm Nâng cấp.
        int _skillPick = -1;
        /// <summary>Self() đang dựng lại vì dữ liệu server đổi, không phải người chơi mở: không gửi OpenPanel.</summary>
        bool _selfRebuild;
        Action<int> _repickSkill;
        bool _selfStale;

        /// <summary>
        /// Dữ liệu server vừa đổi (chế độ Online): vẽ lại cửa sổ Bản thân đang mở ở đúng thẻ, kể cả ô cộng điểm nếu còn mở.
        /// Đang xem một món hay đang có hộp hỏi thì để tới khi đóng (<see cref="RetrySelf"/> mỗi khung hình), khỏi mất popup.
        /// </summary>
        public void RefreshFromServer()
        {
            _selfStale = Current == "Self";
            RetrySelf();
        }

        public void RetrySelf()
        {
            if (!_selfStale) return;
            if (Current != "Self")
            {
                _selfStale = false;
                return;
            }
            Transform t = _current.transform;
            if (t.Find("ItemInfo") != null || UiKit.ModalOpen(t)) return;
            _selfStale = false;
            int stat = t.Find("AddPoint") != null ? _addPointStat : -1;
            int pick = _skillPick;
            _selfRebuild = true;
            try { Self(_selfTab); }
            finally { _selfRebuild = false; }
            if (stat >= 0) AddPoint(stat);
            if (pick >= 0 && _selfTab == SkillsTab) _repickSkill?.Invoke(pick);
        }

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

        internal void HudToast(string text)
        {
            if (!string.IsNullOrEmpty(text)) UiKit.Toast(_hudRoot, text);
        }
    }
}
