using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Skills;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SelfSpec = Games.UI.Specs.HudSelfSpec;
using SkillTab = Games.UI.Specs.HudSkillTabSpec;
using SelfPortrait = Games.UI.Specs.HudSelfSpec.Portrait;
using PortraitStats = Games.UI.Specs.HudSelfSpec.Portrait.Stats;
using TreePortrait = Games.UI.Specs.HudSkillTabSpec.Portrait;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class SelfWindow : HudWindowBase
    {
        const string Name = "Self";

        int _tab;
        // Kỹ năng đang chọn ở tab Kỹ năng: giữ qua lần dựng lại khi gói Skills/CharacterInfo về sau khi bấm Nâng cấp.
        int _skillPick = -1;
        /// <summary>Open() đang dựng lại vì dữ liệu server đổi, không phải người chơi mở: không gửi OpenPanel.</summary>
        bool _rebuild;
        Action<int> _repickSkill;
        /// <summary>Khung đã đổi (xem <see cref="SelfShape"/>): chờ dựng lại ở <see cref="Retry"/>.</summary>
        bool _stale;
        /// <summary>Node của lần dựng gần nhất (cập nhật tại chỗ, đích hướng dẫn tân thủ); chỉ có nghĩa khi Bản thân đang mở.</summary>
        SelfView _view;

        public SelfWindow(HudWindows host) : base(host) { }

        /// <summary>Thẻ đang chọn, −1 khi Bản thân đóng.</summary>
        internal int Tab => Current == Name ? _tab : -1;

        /// <summary>Mã kỹ năng đang chọn ở thẻ Kỹ năng, −1 khi chưa chọn hay thẻ khác.</summary>
        internal int SkillPickId => Current == Name && _tab == SkillsTab ? _skillPick : -1;

        /// <summary>
        /// Những gì quyết định khung của cửa sổ: cùng khung thì <see cref="Bind"/> cập nhật tại chỗ, khác thì dựng lại. Nhân vật (so tham
        /// chiếu) và hệ quyết định ảnh hệ, màu chỉ số chính, cây kỹ năng; số ô túi mở quyết định lưới; nút nạp quyết định dấu "+" của ô tiền;
        /// số dòng chỉ số quyết định trang Chỉ số.
        /// </summary>
        (bool portrait, CharacterRecord character, int element, bool topUp, int bagOpen, int statRows) SelfShape()
        {
            HudState s = Hud.State;
            CharacterRecord c = Hud.Character;
            return (StageMode.Portrait, c, c != null ? c.element : 0, s.TopUp.Enabled, s.Items.BagOpen, StatRows(s).Count);
        }

        /// <summary>
        /// Dữ liệu server vừa đổi (chế độ Online): cập nhật cửa sổ Bản thân đang mở tại chỗ (<see cref="Bind"/>), giữ thẻ, chỗ cuộn túi,
        /// kỹ năng đang chọn, bảng Cộng điểm và bảng Chi tiết món. Khung đổi (<see cref="SelfShape"/>) thì dựng lại ở đúng thẻ như trước;
        /// đang xem một món hay đang có hộp hỏi thì để tới khi đóng (<see cref="Retry"/> mỗi khung hình), khỏi mất popup.
        /// </summary>
        public void RefreshFromServer()
        {
            if (Current != Name || _view == null)
            {
                _stale = false;
                return;
            }
            if (!_stale && _view.Shape.Equals(SelfShape()))
            {
                Bind();
                return;
            }
            _stale = true;
            Retry();
        }

        public void Retry()
        {
            if (!_stale) return;
            if (Current != Name)
            {
                _stale = false;
                return;
            }
            if (Host.PopupOpen(ItemInfoWindow.PopupName) || UiKit.ModalOpen(CurrentRoot)) return;
            _stale = false;
            int stat = Host.AddPointStat;
            int pick = _skillPick;
            _rebuild = true;
            try { Open(_tab); }
            finally { _rebuild = false; }
            if (stat >= 0) Host.AddPoint(stat);
            if (pick >= 0 && _tab == SkillsTab) _repickSkill?.Invoke(pick);
        }

        /// <summary>
        /// Cập nhật cửa sổ đang mở theo <see cref="HudState"/> (cùng khung): chữ, thanh, tiền, ô hệ thống dùng lại node; ô đồ mặc và ô túi
        /// chỉ dựng lại (đúng chỗ) ô có món đổi; trang Kỹ năng vẽ lại cấp và chi tiết kỹ năng đang chọn; bảng Cộng điểm cập nhật chữ.
        /// </summary>
        protected internal override void Bind()
        {
            SelfView v = _view;
            if (Current != Name || v == null) return;
            HudState s = Hud.State;
            CharacterRecord c = Hud.Character;
            v.Name.text = Ellipsize(v.Name, c != null ? c.name : "", v.NameWidth);
            v.Id.text = IdLine(v.Id, s, v.Portrait);
            v.Rig?.Show(c, Hud.Options);
            for (int i = 0; i < v.Bars.Length; i++)
            {
                (float ratio, string text) = BarValue(s, i);
                v.Bars[i].fill.fillAmount = Mathf.Clamp01(ratio);
                v.Bars[i].text.text = text;
            }
            if (c != null) UiKit.SetSprite(v.HideHat, HideHatKey(c));
            if (c != null) UiKit.SetSprite(v.HideCostume, HideCostumeKey(c));
            v.ShowCostumeToggle(s.Items.CostumeToggle);
            v.ShowStatsToggle(s);
            for (int i = 0; i < v.Money.Length; i++) v.Money[i].text = Dots(MoneyValue(s, i));
            foreach ((int kind, HudRun run) in v.Worn)
                if (run.Refresh() && v.EquipFocusKind == kind) _equipFocus?.Hide();
            foreach ((int slot, HudRun run) in v.Bag)
                if (run.Refresh() && v.BagFocusSlot == slot) _bagFocus?.Hide();
            v.Potential.text = s.Character.Potential.ToString();
            for (int i = 0; i < v.AttrValues.Length; i++) v.AttrValues[i].text = AttrValue(s, i);
            List<KeyValuePair<string, string>> stats = StatRows(s);
            for (int i = 0; i < v.StatKeys.Length && i < stats.Count; i++)
            {
                v.StatKeys[i].text = stats[i].Key;
                v.StatKeys[i].name = stats[i].Key;
                v.StatValues[i].text = stats[i].Value;
                v.StatValues[i].name = stats[i].Key + " Value";
            }
            v.RefreshSkills?.Invoke();
            Host.AddPointBind();
        }

        /// <summary>Nút thẻ <paramref name="tab"/> (Trang bị, Chỉ số, Kỹ năng) của cửa sổ đang mở.</summary>
        internal RectTransform TabButton(int tab) =>
            Current == Name && _view != null && tab >= 0 && tab < _view.Tabs.Length ? Shown(_view.Tabs[tab]) : null;

        /// <summary>Nút "+" của chỉ số <paramref name="stat"/> khi thẻ Chỉ số đang hiện.</summary>
        internal RectTransform StatPlus(int stat) =>
            Current == Name && _view != null && stat >= 0 && stat < _view.StatPlus.Length ? Shown(_view.StatPlus[stat]) : null;

        /// <summary>Ô kỹ năng mã <paramref name="id"/> của cây khi thẻ Kỹ năng đang hiện.</summary>
        internal RectTransform SkillCell(int id) => Current == Name && _view?.SkillCell != null ? Shown(_view.SkillCell(id)) : null;

        /// <summary>Nút "Nâng cấp" khi thẻ Kỹ năng đang hiện và nút không ẩn.</summary>
        internal RectTransform UpgradeButton => Current == Name && _view?.Upgrade != null ? Shown(_view.Upgrade) : null;

        static RectTransform Shown(Component c) => c != null && c.gameObject.activeInHierarchy ? (RectTransform)c.transform : null;

        /// <summary>Node của một lần dựng Bản thân mà <see cref="Bind"/> cập nhật.</summary>
        sealed class SelfView
        {
            public (bool, CharacterRecord, int, bool, int, int) Shape;
            public bool Portrait;
            public Text Name, Id;
            public float NameWidth;
            public CharacterRig Rig;
            public readonly (Image fill, Text text)[] Bars = new (Image, Text)[3];
            public Image HideHat, HideCostume;
            public Text HideCostumeLabel;

            public void ShowCostumeToggle(bool show)
            {
                HideCostume.gameObject.SetActive(show);
                HideCostumeLabel.gameObject.SetActive(show);
            }

            /// <summary>Ô Ẩn Chỉ Số của thẻ Chỉ số: chỉ hiện khi server có tính năng này, dấu tích theo cờ đang lưu.</summary>
            public Image HideStats;
            public Text HideStatsLabel;

            public void ShowStatsToggle(HudState s)
            {
                HideStats.gameObject.SetActive(s.Character.StatsToggle);
                HideStatsLabel.gameObject.SetActive(s.Character.StatsToggle);
                UiKit.SetSprite(HideStats, s.Character.StatsHidden ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off);
            }

            public readonly Text[] Money = new Text[2];
            public readonly List<(int kind, HudRun run)> Worn = new List<(int, HudRun)>();
            public readonly List<(int slot, HudRun run)> Bag = new List<(int, HudRun)>();
            /// <summary>Nội dung cuộn của lưới túi (giữ chỗ cuộn khi dựng lại).</summary>
            public RectTransform BagContent;
            /// <summary>Ô đang có dấu chọn (bấm gần nhất), −1 khi chưa bấm.</summary>
            public int EquipFocusKind = -1, BagFocusSlot = -1;
            public Image[] Tabs = Array.Empty<Image>();
            public Text Potential;
            public Text[] AttrValues = Array.Empty<Text>();
            public Image[] StatPlus = Array.Empty<Image>();
            public Text[] StatKeys = Array.Empty<Text>(), StatValues = Array.Empty<Text>();
            public Action RefreshSkills;
            public Func<int, Image> SkillCell;
            public Button Upgrade;
        }

        static string IdLine(Text idText, HudState s, bool portrait)
        {
            string line = "ID: " + ShownId(s);
            return portrait ? Ellipsize(idText, line, SelfPortrait.Id.width) : line;
        }

        /// <summary>ID nhân vật để hiện và sao chép; trống khi server chưa gửi (gói SelfId, server cũ) thay vì "0".</summary>
        internal static string ShownId(HudState s) => s.Character.Id > 0 ? s.Character.Id.ToString() : "";

        internal static void CopyId(Transform toastParent, HudState s)
        {
            string id = ShownId(s);
            if (id.Length == 0) return;
            GUIUtility.systemCopyBuffer = id;
            UiKit.Toast(toastParent, L.T("self.toast.id_copied"));
        }

        static string HideCostumeKey(CharacterRecord c) => c != null && c.hideCostume ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off;

        static string HideHatKey(CharacterRecord c) => c != null && c.hideHat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off;

        /// <summary>Thanh HP (0), EXP (1), thanh vàng (2): phần đầy (kẹp 0…1 lúc vẽ; thanh vàng có thể vượt mức đầy) và chữ.</summary>
        static (float ratio, string text) BarValue(HudState s, int row) => row switch
        {
            0 => (s.Character.MaxHp > 0 ? (float)s.Character.Hp / s.Character.MaxHp : 0, $"{s.Character.Hp}/{s.Character.MaxHp}"),
            1 => (s.Character.ExpPercent / 100f, HudInfo.Percent(s.Character.ExpPercent)),
            _ => (s.Character.GoldBarCap > 0 ? Mathf.Clamp01((float)s.Character.GoldBar / s.Character.GoldBarCap) : 0, $"{s.Character.GoldBar}/{s.Character.GoldBarCap}"),
        };

        /// <summary>Ô tiền Xu (0), Kim (1).</summary>
        static long MoneyValue(HudState s, int slot) => slot == 0 ? s.Money.Xu : s.Money.Kim;

        static string AttrValue(HudState s, int i) => s.Character.Attributes.Length > i ? s.Character.Attributes[i].ToString() : "0";

        static List<KeyValuePair<string, string>> StatRows(HudState s) => s.Character.Stats.Count > 0 ? s.Character.Stats : HudSelfSpec.Stats.Defaults;

        static ItemStack WornAt(HudState s, int kind) => kind < s.Items.Equipped.Length ? s.Items.Equipped[kind] : null;

        static ItemStack BagAt(HudState s, int slot) => slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;

        public void Open(int tab)
        {
            CharacterRecord c = Hud.Character;
            HudState s = Hud.State;
            bool portrait = StageMode.Portrait;
            // Dựng lại ngay trên thẻ Trang bị (vứt, dùng, mặc, mở, sửa một món; Sắp xếp; dữ liệu server đổi khung): giữ chỗ cuộn túi,
            // khỏi phải kéo lại tới món đang làm. Mở mới từ menu thì túi từ đầu.
            float? bagScroll = Tab == 0 && tab == 0 && _view?.BagContent != null ? _view.BagContent.anchoredPosition.y : (float?)null;
            RectTransform f;
            if (portrait)
            {
                (int sw, int sh) = StageSize.Current();
                f = Dialog(Name, L.T("self.window.title"), FromStage(HudPortraitDialogSpec.Box(SelfPortrait.W, SelfPortrait.H, sw, sh)));
            }
            else f = Dialog(Name, L.T("self.window.title"), SelfSpec.Box, SelfSpec.Grow);
            _tab = tab;
            if (!_rebuild)
            {
                Hud.WorldSource?.OpenedPanel(Games.Core.Quest.Panels.Character);
                OpenedTab(tab);
            }
            _skillPick = -1;
            _repickSkill = null;
            var v = new SelfView { Shape = SelfShape(), Portrait = portrait };
            _view = v;

            SelfGeo g = SelfLayout();
            Panel(f, "Left", g.Panel);
            IReadOnlyList<int> codes = CharacterOptionSpec.ElementIds;
            int element = c == null ? 0 : c.element == codes[0] ? 0 : c.element == codes[1] ? 1 : c.element == codes[2] ? 2 : 3;
            Image icon = UiKit.Img(f, "Element", HudCommonSpec.Elements, g.Element);
            if (HudArt.Current != null && HudArt.Current.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, element) is Sprite cell) icon.sprite = cell;
            Rect nameRect = g.Name;
            Text nameText = UiKit.Txt(f, "Name", c != null ? c.name : "", TextStyle.Heading(g.NameSize, Ink, TextAnchor.MiddleLeft), nameRect);
            nameText.text = Ellipsize(nameText, nameText.text, nameRect.width);
            (v.Name, v.NameWidth) = (nameText, nameRect.width);
            Text idText = UiKit.Txt(f, "Id", "ID: " + ShownId(s), TextStyle.Heading(g.IdSize, Ink, TextAnchor.MiddleLeft), g.Id);
            idText.text = IdLine(idText, s, portrait);
            v.Id = idText;
            Image copy = UiKit.Img(f, "Copy", HudCommonSpec.Copy, g.Copy);
            UiKit.Click(copy, () => CopyId(f, s));
            _equipFocus = SkillFocus.Make(f);
            WornItems(f, v);
            RectTransform stand = UiKit.Node(f, "Character", g.CharacterFoot);
            stand.localScale = new Vector3(g.CharacterBoxScale, g.CharacterBoxScale, 1);
            CharacterRig rig = null;
            if (c != null && CharacterSheets.Load() != null)
            {
                rig = new CharacterRig(stand, CharacterSheets.Load(), SelfSpec.CharacterScale * HudStageSpec.Scale) { FacingRight = true, WingPoseEnabled = false };
                rig.AddFootShadow();
                rig.Show(c, Hud.Options);
            }
            v.Rig = rig;
            v.Bars[0] = StatBar(f, "Hp", SelfSpec.Bar.HpIcon, g.HpIconSize, SelfSpec.Bar.HpFill, 0, BarValue(s, 0));
            v.Bars[1] = StatBar(f, "Exp", SelfSpec.Bar.ExpIcon, g.ExpIconSize, HudCommonSpec.BarExp, 1, BarValue(s, 1));
            v.Bars[2] = StatBar(f, "GoldBar", SelfSpec.Bar.GoldBarIcon, g.GoldBarIconSize, SelfSpec.Bar.GoldBarFill, 2, BarValue(s, 2));
            Image hide = UiKit.Img(f, "HideHat", HideHatKey(c), g.HideHatBox);
            v.HideHat = hide;
            UiKit.Txt(f, "HideHatLabel", L.T("self.hide_hat"), TextStyle.Heading(g.HideHatLabelSize, Ink, TextAnchor.MiddleLeft), g.HideHatLabel);
            UiKit.Click(hide, () =>
            {
                if (c == null) return;
                c.hideHat = !c.hideHat;
                Hud.WorldSource?.HideHat(c);
                UiKit.SetSprite(hide, HideHatKey(c));
                rig?.Show(c, Hud.Options);
                Hud.LookChanged();
            });

            Image hideCostume = UiKit.Img(f, "HideCostume", HideCostumeKey(c), g.HideCostumeBox);
            v.HideCostume = hideCostume;
            v.HideCostumeLabel = UiKit.Txt(f, "HideCostumeLabel", L.T("self.hide_costume"), TextStyle.Heading(g.HideHatLabelSize, Ink, TextAnchor.MiddleLeft), g.HideCostumeLabel);
            v.ShowCostumeToggle(s.Items.CostumeToggle);
            UiKit.Click(hideCostume, () =>
            {
                if (c == null) return;
                c.hideCostume = !c.hideCostume;
                Hud.WorldSource?.HideCostume(s, c);
                UiKit.SetSprite(hideCostume, HideCostumeKey(c));
                rig?.Show(c, Hud.Options);
                Hud.LookChanged();
            });

            v.Money[0] = Money(f, "Xu", HudCommonSpec.Xu, SelfSpec.Money.XuIcon, 0, MoneyValue(s, 0), s.TopUp.Enabled);
            v.Money[1] = Money(f, "Kim", HudCommonSpec.Gold, SelfSpec.Money.GoldIcon, 1, MoneyValue(s, 1), false, SelfSpec.Money.KimIcon);

            string[] names = { L.T("self.tab.gear"), L.T("self.tab.stats"), L.T("self.tab.skills") };
            TabStrip tabs = null;
            var pages = new RectTransform[names.Length];
            int shown = tab;
            Action enterSkills = null;
            tabs = new TabStrip(names.Length, (i, click) =>
            {
                pages[i] = UiKit.Node(f, names[i] + " Page", g.Page);
                return Tab(f, names[i], i == tab, g.Tab(i), click);
            }, SetTab, k =>
            {
                if (k == shown) return;
                shown = k;
                _tab = k;
                OpenedTab(k);
                tabs.Select(k);
                for (int j = 0; j < names.Length; j++) pages[j].gameObject.SetActive(j == k);
                if (k == SkillsTab) enterSkills?.Invoke();
            }, selectOnClick: false);
            v.Tabs = new Image[names.Length];
            for (int i = 0; i < names.Length; i++) v.Tabs[i] = tabs[i];
            BagItems(BagPage(pages[0], s, v), s);
            StatsPage(pages[1], s, v);
            enterSkills = SkillsPage(pages[SkillsTab], s, v);
            for (int j = 0; j < names.Length; j++) pages[j].gameObject.SetActive(j == tab);
            if (bagScroll is float y) KeepBagScroll(v.BagContent, y);
        }

        /// <summary>Đặt lại chỗ cuộn túi <paramref name="y"/> (điểm ảnh, 0 = đầu), kẹp trong khoảng cuộn được của lưới mới.</summary>
        static void KeepBagScroll(RectTransform content, float y)
        {
            if (content == null || !(content.parent is RectTransform view)) return;
            float max = Mathf.Max(0, content.sizeDelta.y - view.rect.height);
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(y, 0, max));
        }

        SkillFocus _bagFocus, _equipFocus;

        /// <summary>Bố cục Nhân vật theo hướng màn hình (<see cref="SelfLayout"/>): khung trái, thanh chỉ số, tab, trang Kỹ năng.</summary>
        internal struct SelfGeo
        {
            public bool Portrait;
            public Rect Panel, Element, Name, Id, Copy, CharacterFoot, HideHatBox, HideHatLabel, HideCostumeBox, HideCostumeLabel, Page;
            public float NameSize, IdSize, HideHatLabelSize, CharacterBoxScale;
            public Vector2 HpIconSize, ExpIconSize, GoldBarIconSize;
            public float TabX, TabStep, TabY, TabW, TabH;
            public float SkillScale;
            public Rect SkillText, SkillTree, SkillDetail, SkillPoints, SkillView, SkillHint, SkillUpgrade;

            public Rect Tab(int i) => new Rect(TabX + TabStep * i, TabY, TabW, TabH);
        }

        internal static SelfGeo SelfLayout()
        {
            if (!StageMode.Portrait)
                return new SelfGeo
                {
                    Panel = SelfSpec.LeftPanel, Element = SelfSpec.ElementRect, Name = SelfSpec.Name, Id = SelfSpec.Id, Copy = SelfSpec.CopyRect,
                    CharacterFoot = SelfSpec.CharacterFoot, CharacterBoxScale = SelfSpec.CharacterBoxScale, HideHatBox = SelfSpec.HideHat.Box, HideHatLabel = SelfSpec.HideHat.Label,
                    HideCostumeBox = SelfSpec.HideCostume.Box, HideCostumeLabel = SelfSpec.HideCostume.Label, Page = SelfSpec.Page,
                    NameSize = SelfSpec.NameSize, IdSize = SelfSpec.IdSize, HideHatLabelSize = SelfSpec.HideHat.LabelSize,
                    HpIconSize = SelfSpec.Bar.HpIconSize, ExpIconSize = SelfSpec.Bar.ExpIconSize, GoldBarIconSize = SelfSpec.Bar.GoldBarIconSize,
                    TabX = SelfSpec.TabX, TabStep = SelfSpec.TabStep, TabY = SelfSpec.TabY, TabW = SelfSpec.TabW, TabH = SelfSpec.TabH,
                    SkillScale = SkillTab.BatchScale, SkillText = SkillTab.Text, SkillTree = SelfSpec.Skills.Tree, SkillDetail = SelfSpec.Skills.Detail,
                    SkillPoints = SelfSpec.Skills.Points, SkillView = SkillTab.View, SkillHint = SelfSpec.Skills.Hint, SkillUpgrade = SkillTab.Upgrade,
                };
            return new SelfGeo
            {
                Portrait = true,
                Panel = SelfPortrait.Panel, Element = SelfPortrait.ElementRect, Name = SelfPortrait.Name, Id = SelfPortrait.Id, Copy = SelfPortrait.CopyRect,
                CharacterFoot = SelfPortrait.CharacterFoot, CharacterBoxScale = 1, HideHatBox = SelfPortrait.HideHat.Box, HideHatLabel = SelfPortrait.HideHat.Label,
                HideCostumeBox = SelfPortrait.HideCostume.Box, HideCostumeLabel = SelfPortrait.HideCostume.Label,
                Page = new Rect(0, 0, SelfPortrait.W, SelfPortrait.H),
                NameSize = SelfPortrait.NameSize, IdSize = SelfPortrait.IdSize, HideHatLabelSize = SelfPortrait.HideHat.LabelSize,
                HpIconSize = SelfPortrait.Bar.HpIconSize, ExpIconSize = SelfPortrait.Bar.ExpIconSize, GoldBarIconSize = SelfPortrait.Bar.GoldBarIconSize,
                TabX = SelfPortrait.TabX, TabStep = SelfPortrait.TabStep, TabY = SelfPortrait.TabY, TabW = SelfPortrait.TabW, TabH = SelfPortrait.TabH,
                SkillScale = 1, SkillText = SelfPortrait.Skills.Text, SkillTree = SelfPortrait.Skills.Tree, SkillDetail = SelfPortrait.Skills.Detail,
                SkillPoints = SelfPortrait.Skills.Points, SkillView = SelfPortrait.Skills.View, SkillHint = SelfPortrait.Skills.Hint, SkillUpgrade = SelfPortrait.Skills.Upgrade,
            };
        }

        /// <summary>Thẻ Chỉ số, Kỹ năng (bước tân thủ chỉ vào hai thẻ này).</summary>
        internal const int StatsTab = 1, SkillsTab = 2;

        /// <summary>Tab Chỉ số, Kỹ năng: bước 3, 4 của Nhiệm vụ tân thủ (OpenPanel).</summary>
        void OpenedTab(int tab)
        {
            if (tab == StatsTab) Hud.WorldSource?.OpenedPanel(Games.Core.Quest.Panels.Stats);
            else if (tab == SkillsTab) Hud.WorldSource?.OpenedPanel(Games.Core.Quest.Panels.Skills);
        }

        static float EquipSize => StageMode.Portrait ? SelfPortrait.Equip.Size : SelfSpec.Equip.Size;

        static void EquipSlot(RectTransform f, int kind, float x, float y)
        {
            Image slot = UiKit.Img(f, "Equip " + kind, SelfSpec.Equip.Placeholders, x, y, EquipSize, EquipSize);
            if (HudArt.Current != null && HudArt.Current.Cell(SelfSpec.Equip.Placeholders, SelfSpec.Equip.PlaceholderCells, kind) is Sprite cell) slot.sprite = cell;
        }

        // docs/app/hud-windows.md#bản-thân-bố-cục-theo-dump-và-giả-lập
        /// <returns>phần đầy và chữ của thanh.</returns>
        static (Image fill, Text text) StatBar(RectTransform f, string name, string iconKey, Vector2 iconSize, string fillKey, int row, (float ratio, string text) value)
        {
            (float ratio, string text) = value;
            bool p = StageMode.Portrait;
            float x = p ? SelfPortrait.Bar.X : SelfSpec.Bar.X, w = p ? SelfPortrait.Bar.W : SelfSpec.Bar.W, h = p ? SelfPortrait.Bar.H : SelfSpec.Bar.H;
            float troughH = p ? SelfPortrait.Bar.TroughH : SelfSpec.Bar.TroughH;
            float trough = p ? SelfPortrait.Bar.HpTroughY + SelfPortrait.Bar.Step * row : SelfSpec.Bar.HpTroughY + SelfSpec.Bar.Step * row;
            float y = trough + (p ? SelfPortrait.Bar.FillDy : SelfSpec.Bar.FillDy);
            UiKit.Img(f, name + " Icon", iconKey, p ? SelfPortrait.Bar.IconX : SelfSpec.Bar.IconX, trough + troughH - iconSize.y, iconSize.x, iconSize.y);
            UiKit.Img(f, name + " Trough", HudCommonSpec.Trough, x, trough, w, troughH);
            Image fill = UiKit.Img(f, name + " Fill", fillKey, x, y, w, h);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = Mathf.Clamp01(ratio);
            Text label = UiKit.Txt(f, name + " Text", text, TextStyle.Heading(p ? SelfPortrait.Bar.TextSize : SelfSpec.Bar.TextSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), x, y, w,
                p ? SelfPortrait.Bar.TextH : SelfSpec.Bar.TextH);
            return (fill, label);
        }

        // docs/app/hud-windows.md#bản-thân-bố-cục-theo-dump-và-giả-lập
        /// <returns>chữ số tiền.</returns>
        Text Money(RectTransform f, string name, string iconKey, Vector2 icon, int slot, long value, bool plus, Vector2? drawn = null)
        {
            bool p = StageMode.Portrait;
            float k = p ? 1 : SelfSpec.BatchScale, y = p ? SelfPortrait.Money.Y : SelfSpec.Money.Y, h = p ? SelfPortrait.Money.BoxH : SelfSpec.Money.H;
            float w = p ? SelfPortrait.Money.W : SelfSpec.Money.W;
            float x = p ? SelfPortrait.Money.X + SelfPortrait.Money.Step * slot : SelfSpec.Money.X + SelfSpec.Money.Step * slot;
            UiKit.Nine(f, name, HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, x, y, w, h);
            // drawn: cỡ vẽ khác ô icon của game gốc (đồng Kim trong ô m-gold): vẽ giữa ô theo chiều ngang, chữ vẫn theo ô gốc.
            Vector2 d = drawn ?? icon;
            float iconTop = y + (SelfSpec.Money.BoxBatchH - (int)(SelfSpec.Money.BoxBatchH - d.y) / 2 - d.y) * k;
            UiKit.Img(f, name + " Icon", iconKey, x + (SelfSpec.Money.IconDx + (icon.x - d.x) / 2) * k, iconTop, d.x * k, d.y * k);
            float vx = (SelfSpec.Money.IconDx + icon.x + SelfSpec.Money.ValueGap) * k;
            Text valueText = UiKit.Txt(f, name + " Value", Dots(value), TextStyle.Body(p ? SelfPortrait.Money.ValueSize : SelfSpec.Money.ValueSize, Color.black, TextAnchor.MiddleLeft), x + vx, y + SelfSpec.Money.ValueDy * k, w - vx, SelfSpec.Money.ValueBox * k);
            if (!plus) return valueText;
            // Gốc ngang vẽ ảnh + cao hơn tâm ô 6 (đỉnh ô − 2) và thò ra mép phải 6; người dùng 04/12 muốn nằm gọn giữa ô.
            float hitY = p ? y + SelfPortrait.Money.HitDy : y + SelfSpec.Money.HitDy * k;
            Image hit = UiKit.Img(f, name + " Plus Hit", "", x + w - SelfSpec.Money.HitRight * k, hitY,
                SelfSpec.Money.HitSize * k, SelfSpec.Money.HitSize * k);
            hit.color = new Color(0, 0, 0, 0);
            float plusY = p ? hitY + SelfPortrait.Money.PlusInHit : hitY + SelfSpec.Money.PlusInHit * k;
            Image img = UiKit.Img(f, name + " Plus", SelfSpec.Money.Plus, x + w - SelfSpec.Money.PlusRight * k, plusY,
                SelfSpec.Money.PlusSize * k, SelfSpec.Money.PlusSize * k);
            img.raycastTarget = false;
            UiKit.Click(hit, Host.TopUp);
            return valueText;
        }

        static string Ellipsize(Text t, string s, float width)
        {
            if (string.IsNullOrEmpty(s) || Fits(t, s, width)) return s;
            for (int n = s.Length - 1; n > 0; n--)
                if (Fits(t, s.Substring(0, n) + SelfSpec.Ellipsis, width)) return s.Substring(0, n) + SelfSpec.Ellipsis;
            return SelfSpec.Ellipsis;
        }

        static bool Fits(Text t, string s, float width)
        {
            TextGenerationSettings settings = t.GetGenerationSettings(new Vector2(float.MaxValue, 0));
            return t.cachedTextGeneratorForLayout.GetPreferredWidth(s, settings) / t.pixelsPerUnit <= width * HudStageSpec.Scale;
        }

        void WornItems(RectTransform f, SelfView v)
        {
            bool p = StageMode.Portrait;
            for (int i = 0; i < SelfSpec.Equip.Left.Length; i++)
            {
                float y = p ? SelfPortrait.Equip.Top + SelfPortrait.Equip.Step * i : SelfSpec.Equip.Top + SelfSpec.Equip.Step * i;
                WornItem(f, v, SelfSpec.Equip.Left[i], p ? SelfPortrait.Equip.LeftX : SelfSpec.Equip.LeftX, y);
                WornItem(f, v, SelfSpec.Equip.Right[i], p ? SelfPortrait.Equip.RightX : SelfSpec.Equip.RightX, y);
            }
        }

        /// <summary>Ô đồ mặc loại <paramref name="kind"/>: một nhóm node (<see cref="HudRun"/>) dựng lại tại chỗ khi món đổi.</summary>
        void WornItem(RectTransform f, SelfView v, int kind, float x, float y)
        {
            bool title = kind == ItemCatalog.EquipKind(ItemActionSpec.TitleType);
            var box = new Rect(x, y, EquipSize, EquipSize);
            void Build()
            {
                ItemStack it = WornAt(Hud.State, kind);
                if (it == null)
                {
                    EquipSlot(f, kind, x, y);
                    return;
                }
                EmptySlot(f, "Equip " + kind, x, y, EquipSize);
                ItemSlot(f, "Worn " + kind, it, x, y, EquipSize, () =>
                {
                    ItemStack now = WornAt(Hud.State, kind) ?? it;
                    _bagFocus?.Hide();
                    _equipFocus?.At(box);
                    v.EquipFocusKind = kind;
                    if (title) Host.Titles();
                    else Host.ItemInfo(now, kind, -1);
                });
            }
            v.Worn.Add((kind, new HudRun(f, () => ItemSlotKey(WornAt(Hud.State, kind)), Build)));
        }

        /// <returns>nút Sắp xếp.</returns>
        Button BagPage(RectTransform page, HudState s, SelfView v)
        {
            bool p = StageMode.Portrait;
            Panel(page, "Bag", p ? SelfPortrait.PagePanel : SelfSpec.PagePanel);
            float viewX = p ? SelfPortrait.Bag.ViewX : SelfSpec.Bag.ViewX, viewY = p ? SelfPortrait.Bag.ViewY : SelfSpec.Bag.ViewY;
            float viewW = p ? SelfPortrait.Bag.ViewW : SelfSpec.Bag.ViewW, viewH = p ? SelfPortrait.Bag.ViewH : SelfSpec.Bag.ViewH;
            float cell = p ? SelfPortrait.Equip.Size : SelfSpec.Bag.Cell, step = p ? SelfPortrait.Equip.Step : SelfSpec.Bag.Step;
            int cols = p ? SelfPortrait.Bag.Cols : SelfSpec.Bag.Cols;
            RectTransform grid = SlotScroll(page, "BagGrid", viewX, viewY, viewW, viewH);
            v.BagContent = grid;
            float x0 = (p ? SelfPortrait.Bag.X : SelfSpec.Bag.X) - viewX, y0 = (p ? SelfPortrait.Bag.Y : SelfSpec.Bag.Y) - viewY;
            int rows = ItemSlotRules.Rows(s.Items.BagOpen, cols);
            float contentH = Mathf.Max(viewH, y0 + step * rows);
            ContentHeight(grid, contentH);
            var clip = new Rect(0, 0, viewW, contentH);
            for (int i = 0; i < rows * cols; i++)
            {
                float x = x0 + step * (i % cols), y = y0 + step * (i / cols);
                if (ItemSlotRules.Locked(i, s.Items.BagOpen))
                {
                    UiKit.Img(grid, "Locked " + i, HudListSpec.SlotLocked, x, y, cell, cell);
                    continue;
                }
                int slot = i;
                var box = new Rect(x, y, cell, cell);
                // Ô túi: một nhóm node dựng lại tại chỗ khi món trong ô đổi.
                void Build()
                {
                    EmptySlot(grid, "Cell " + slot, x, y, cell);
                    ItemStack it = BagAt(Hud.State, slot);
                    if (it == null) return;
                    ItemSlot(grid, "Item " + slot, it, x, y, cell, () =>
                    {
                        ItemStack now = BagAt(Hud.State, slot) ?? it;
                        _equipFocus?.Hide();
                        _bagFocus?.At(box, clip);
                        v.BagFocusSlot = slot;
                        Host.ItemInfo(now, -1, slot);
                    });
                }
                v.Bag.Add((slot, new HudRun(grid, () => ItemSlotKey(BagAt(Hud.State, slot)), Build)));
            }
            _bagFocus = SkillFocus.Make(grid);
            Rect sortBox = p ? SelfPortrait.Bag.SortButton : SelfSpec.Bag.SortButton;
            Button sort = Btn(page, L.T("self.bag.sort"), true, sortBox, null);
            Pressed(sort);
            PinLockRow.Build(page, Hud, HudPinLockSpec.Row.Button(sortBox));
            return sort;
        }

        void BagItems(Button sort, HudState s)
        {
            if (sort != null) sort.onClick.AddListener(() => { Hud.WorldSource?.Sort(s); Hud.OpenSelf(0); });
        }

        void StatsPage(RectTransform page, HudState s, SelfView v)
        {
            if (StageMode.Portrait)
            {
                StatsPagePortrait(page, s, v);
                return;
            }
            Panel(page, "Stats", SelfSpec.PagePanel);
            UiKit.Txt(page, "PotentialTitle", L.T("self.stats.potential_title"), TextStyle.Body(SelfSpec.Stats.TitleSize, Ink, TextAnchor.MiddleLeft), SelfSpec.Stats.PotentialTitle);
            v.Potential = UiKit.Txt(page, "Potential", s.Character.Potential.ToString(), TextStyle.Body(SelfSpec.Stats.TitleSize, Ink, TextAnchor.MiddleRight), SelfSpec.Stats.Potential);
            IReadOnlyList<string> attrs = AttributeSpec.Names;
            v.AttrValues = new Text[attrs.Count];
            v.StatPlus = new Image[attrs.Count];
            int element = Hud.Character != null ? Hud.Character.element : AttributeSpec.None;
            const float cardH = SelfSpec.Stats.CardH, size = SelfSpec.Stats.TextSize;
            for (int i = 0; i < attrs.Count; i++)
            {
                float x = i % 2 == 0 ? SelfSpec.Stats.LeftX : SelfSpec.Stats.RightX, y = i < 2 ? SelfSpec.Stats.TopY : SelfSpec.Stats.BottomY,
                    w = i % 2 == 0 ? SelfSpec.Stats.LeftW : SelfSpec.Stats.RightW;
                Card(page, attrs[i], HudCommonSpec.RowCard, x, y, w, cardH);
                UiKit.Txt(page, attrs[i] + " Name", attrs[i], TextStyle.Body(size, AttributeRules.IsMain(element, i) ? GdxRed : Color.black, TextAnchor.MiddleLeft), x + SelfSpec.Stats.NameDx, y, SelfSpec.Stats.NameW, cardH);
                v.AttrValues[i] = UiKit.Txt(page, attrs[i] + " Value", AttrValue(s, i), TextStyle.Body(size, Color.black, TextAnchor.MiddleRight),
                    x + w - SelfSpec.Stats.ValueInset, y, SelfSpec.Stats.ValueW, cardH);
                int stat = i;
                v.StatPlus[i] = UiKit.Img(page, attrs[i] + " Plus", HudCommonSpec.IconPlus, x + w - SelfSpec.Stats.PlusInset, y + SelfSpec.Stats.PlusDy,
                    SelfSpec.Stats.PlusSize, SelfSpec.Stats.PlusSize);
                UiKit.Click(v.StatPlus[i], () => Host.AddPoint(stat));
            }
            UiKit.Img(page, "Line1", SelfSpec.Stats.Line, SelfSpec.Stats.LineRect);
            UiKit.Txt(page, "StatsTitle", L.T("self.stats.title"), TextStyle.Body(SelfSpec.Stats.TitleSize, Ink, TextAnchor.MiddleLeft), SelfSpec.Stats.StatsTitle);
            List<KeyValuePair<string, string>> stats = StatRows(s);
            int half = (stats.Count + 1) / 2;
            v.StatKeys = new Text[stats.Count];
            v.StatValues = new Text[stats.Count];
            for (int i = 0; i < stats.Count; i++)
            {
                bool right = i >= half;
                int row = right ? i - half : i;
                float y = SelfSpec.Stats.RowTop + SelfSpec.Stats.RowStep * row, x = right ? SelfSpec.Stats.RowRightX : SelfSpec.Stats.RowLeftX,
                    vx = right ? SelfSpec.Stats.ValueRightX : SelfSpec.Stats.ValueLeftX;
                v.StatKeys[i] = UiKit.Txt(page, stats[i].Key, stats[i].Key, TextStyle.Body(size, Color.black, TextAnchor.MiddleLeft), x, y, SelfSpec.Stats.RowNameW, SelfSpec.Stats.RowH);
                v.StatValues[i] = UiKit.Txt(page, stats[i].Key + " Value", stats[i].Value, TextStyle.Heading(size, Color.black, TextAnchor.MiddleRight), vx, y,
                    SelfSpec.Stats.RowValueW, SelfSpec.Stats.RowH);
            }
            StatsToggle(page, s, v, SelfSpec.HideStats.Box, SelfSpec.HideStats.Label, SelfSpec.HideHat.LabelSize);
        }

        void StatsToggle(RectTransform page, HudState s, SelfView v, Rect box, Rect label, float labelSize)
        {
            v.HideStats = UiKit.Img(page, "HideStats", HudCommonSpec.Check.Off, box);
            v.HideStatsLabel = UiKit.Txt(page, "HideStatsLabel", L.T("self.hide_stats"), TextStyle.Heading(labelSize, Ink, TextAnchor.MiddleLeft), label);
            v.ShowStatsToggle(s);
            UiKit.Click(v.HideStats, () =>
            {
                Hud.WorldSource?.HideStats(s, !s.Character.StatsHidden);
                v.ShowStatsToggle(s);
            });
        }

        // docs/remake/portrait-mode.md#cửa-sổ: sqax.draw 0x36dc9f0 giả lập ở rộng 432 (HudSelfSpec.Portrait.Stats); chữ vẽ từ đỉnh, cao sqd.b() = 20.
        void StatsPagePortrait(RectTransform page, HudState s, SelfView v)
        {
            Panel(page, "Stats", SelfPortrait.PagePanel);
            UiKit.Txt(page, "PotentialTitle", L.T("self.stats.potential_title"), TextStyle.Body(PortraitStats.TitleSize, Ink, TextAnchor.MiddleLeft), PortraitStats.PotentialTitle);
            v.Potential = UiKit.Txt(page, "Potential", s.Character.Potential.ToString(), TextStyle.Body(PortraitStats.TitleSize, Ink, TextAnchor.MiddleRight), PortraitStats.Potential);
            IReadOnlyList<string> attrs = AttributeSpec.Names;
            v.AttrValues = new Text[attrs.Count];
            v.StatPlus = new Image[attrs.Count];
            int element = Hud.Character != null ? Hud.Character.element : AttributeSpec.None;
            for (int i = 0; i < attrs.Count; i++)
            {
                float x = i % 2 == 0 ? PortraitStats.X : PortraitStats.CardRightX, y = PortraitStats.CardTopY + (i < 2 ? 0 : PortraitStats.CardStep);
                Card(page, attrs[i], HudCommonSpec.RowCard, x, y, PortraitStats.CardW, PortraitStats.CardH);
                UiKit.Txt(page, attrs[i] + " Name", attrs[i], TextStyle.Body(PortraitStats.TextSize, AttributeRules.IsMain(element, i) ? GdxRed : Color.black, TextAnchor.MiddleLeft), x + PortraitStats.NameDx, y + PortraitStats.TextDy, PortraitStats.RowNameW, PortraitStats.LineH);
                v.AttrValues[i] = UiKit.Txt(page, attrs[i] + " Value", AttrValue(s, i), TextStyle.Body(PortraitStats.TextSize, Color.black, TextAnchor.MiddleRight), x + PortraitStats.ValueRight - PortraitStats.RowValueW, y + PortraitStats.TextDy, PortraitStats.RowValueW, PortraitStats.LineH);
                int stat = i;
                v.StatPlus[i] = UiKit.Img(page, attrs[i] + " Plus", HudCommonSpec.IconPlus, x + PortraitStats.PlusDx, y + PortraitStats.PlusDy, PortraitStats.PlusSize, PortraitStats.PlusSize);
                UiKit.Click(v.StatPlus[i], () => Host.AddPoint(stat));
            }
            UiKit.Img(page, "Line1", SelfSpec.Stats.Line, PortraitStats.LineRect);
            UiKit.Txt(page, "StatsTitle", L.T("self.stats.title"), TextStyle.Body(PortraitStats.TitleSize, Ink, TextAnchor.MiddleLeft), PortraitStats.StatsTitle);
            List<KeyValuePair<string, string>> stats = StatRows(s);
            int half = (stats.Count + 1) / 2;
            v.StatKeys = new Text[stats.Count];
            v.StatValues = new Text[stats.Count];
            for (int i = 0; i < stats.Count; i++)
            {
                bool right = i >= half;
                int row = right ? i - half : i;
                float y = PortraitStats.RowTop + PortraitStats.RowStep * row, x = right ? PortraitStats.RowRightX : PortraitStats.RowLeftX, vr = right ? PortraitStats.ValueRightRight : PortraitStats.ValueLeftRight;
                v.StatKeys[i] = UiKit.Txt(page, stats[i].Key, stats[i].Key, TextStyle.Body(PortraitStats.TextSize, Color.black, TextAnchor.MiddleLeft), x, y, PortraitStats.RowNameW, PortraitStats.LineH);
                v.StatValues[i] = UiKit.Txt(page, stats[i].Key + " Value", stats[i].Value, TextStyle.Heading(PortraitStats.TextSize, Color.black, TextAnchor.MiddleRight), vr - PortraitStats.RowValueW, y,
                    PortraitStats.RowValueW, PortraitStats.LineH);
            }
            StatsToggle(page, s, v, SelfPortrait.HideStats.Box, SelfPortrait.HideStats.Label, SelfPortrait.HideHat.LabelSize);
        }

        static void Pressed(Button b)
        {
            Sprite down = UiKit.Sliced(SkillTab.ButtonPressed, HudFrameSpec.Button.Slice);
            if (b == null || down == null) return;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { pressedSprite = down };
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        Action SkillsPage(RectTransform page, HudState s, SelfView v)
        {
            SelfGeo g = SelfLayout();
            bool portrait = g.Portrait;
            float ks = g.SkillScale;
            Rect textRect = g.SkillText;
            Panel(page, "Tree", g.SkillTree);
            Panel(page, "Detail", g.SkillDetail);
            Text points = UiKit.Txt(page, "Points", "", TextStyle.Body(SelfSpec.Skills.TextSize, Color.black, TextAnchor.MiddleLeft), g.SkillPoints);
            CharacterRecord c = Hud.Character;
            int element = c != null && BattleSkillSpec.Elements.IndexOf((Element)c.element) >= 0 ? c.element : (int)BattleSkillSpec.Elements[0];
            List<SkillDef> tree = SkillTreeData.Tree.Tree(element);
            var state = new SkillTabState();
            int[] levels = SkillRules.Levels(tree, s.Skills);

            RectTransform view = Scroll(page, "TreeView", g.SkillView, out ScrollRect treeScroll);
            SkillTreeView treeView = null;

            RectTransform text = Scroll(page, "DetailText", textRect, out _);
            Text hint = UiKit.Txt(page, "Hint", SkillTreeSpec.Detail.Hint, TextStyle.Body(SelfSpec.Skills.TextSize, Color.black, TextAnchor.MiddleCenter), g.SkillHint);
            Button upgrade = Btn(page, SkillTreeSpec.Detail.Upgrade, true, g.SkillUpgrade, Upgrade);
            Pressed(upgrade);
            treeView = new SkillTreeView(view, tree, element, treeScroll, Pick, portrait);

            void DrawTree()
            {
                levels = SkillRules.Levels(tree, s.Skills);
                points.text = SkillTreeSpec.Detail.Points + Dots(s.Character.SkillPoints);
                var upgradable = new bool[tree.Count];
                for (int k = 0; k < tree.Count; k++)
                    upgradable[k] = SkillRules.CanUpgrade(tree, levels, k, c != null ? c.level : 0, s.Character.SkillPoints);
                treeView.Draw(levels, upgradable);
            }

            void DrawDetail()
            {
                int sel = state.Selected;
                hint.gameObject.SetActive(sel < 0);
                text.ClearChildren(detach: true);
                if (sel < 0)
                {
                    ContentHeight(text, textRect.height);
                    return;
                }
                List<DetailLine> lines = SkillRules.DetailLines(tree[sel], levels[sel], tree);
                var rows = new Text[lines.Count];
                var wrapped = new int[lines.Count];
                for (int n = 0; n < lines.Count; n++)
                {
                    DetailLine l = lines[n];
                    rows[n] = UiKit.Txt(text, "Line " + n, l.Text, TextStyle.Body(l.Size, UiColor.Of((uint)l.Color), TextAnchor.UpperLeft).Wrapped(), 0, 0, textRect.width, l.Height * ks);
                    rows[n].verticalOverflow = VerticalWrapMode.Overflow;
                    rows[n].lineSpacing = l.Height * ks / (l.Size * SkillTab.LineFactor);
                    wrapped[n] = WrappedLines(rows[n], textRect.width);
                }
                int[] tops = SkillRules.DetailTops(lines, wrapped, out int bottom);
                for (int n = 0; n < lines.Count; n++)
                    UiKit.Put(rows[n].rectTransform, 0, tops[n] * ks, textRect.width, lines[n].Height * wrapped[n] * ks);
                ContentHeight(text, Mathf.Max(textRect.height, bottom * ks));
            }

            void Pick(int k)
            {
                state.Pick(k, tree, levels);
                _skillPick = tree[k].Id;
                upgrade.gameObject.SetActive(state.UpgradeShown);
                DrawDetail();
            }

            void Enter()
            {
                state.Enter();
                _skillPick = -1;
                treeView.Unselect();
                upgrade.gameObject.SetActive(state.UpgradeShown);
                DrawTree();
                DrawDetail();
            }

            void Upgrade()
            {
                int sel = state.Selected;
                if (sel < 0) return;
                int code = SkillRules.Check(tree, levels, sel, c != null ? c.level : 0, s.Character.SkillPoints);
                if (code != SkillTreeSpec.Check.Ok)
                {
                    HudToast(SkillRules.Message(code, tree, levels, sel));
                    return;
                }
                int id = tree[sel].Id;
                SkillWait.Open(Host.HudRoot, () => Hud.WorldSource?.UpgradeSkill(s, id, SkillTreeSpec.Check.UpgradeCount), reply =>
                {
                    HudToast(reply);
                    if (view == null) return;
                    DrawTree();
                    DrawDetail();
                });
            }

            Enter();
            _repickSkill = id =>
            {
                int k = tree.FindIndex(d => d.Id == id);
                if (k < 0) return;
                treeView.Select(k);
                Pick(k);
            };
            // Cập nhật tại chỗ (Bind): cấp, điểm, ảnh ô theo Skills mới; kỹ năng đang chọn giữ, chi tiết và nút Nâng cấp tính lại.
            v.RefreshSkills = () =>
            {
                DrawTree();
                if (state.Selected >= 0) Pick(state.Selected);
            };
            v.SkillCell = id => treeView.Icon(tree.FindIndex(d => d.Id == id));
            v.Upgrade = upgrade;
            return Enter;
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        internal sealed class SkillTreeView
        {
            readonly List<SkillDef> _tree;
            readonly int _element;
            readonly Image[] _icons;
            readonly Text[] _marks;
            readonly Image[] _pluses;
            bool[] _upgradable;
            int _selected = -1;
            readonly int[] _slots;
            readonly bool _compact;
            internal readonly SkillFocus Focus;

            Rect SlotRect(int i) => _compact ? TreePortrait.SlotRect(i) : SkillTab.SlotRect(i);

            /// <param name="compact">Cây thu 0,72 khi dọc (sqfb z &lt; 1): không ảnh nền, đường vẽ bằng ba lớp màu, x các cột thu lại.</param>
            public SkillTreeView(Transform view, List<SkillDef> tree, int element, ScrollRect scroll, Action<int> picked, bool compact = false)
            {
                _tree = tree;
                _element = element;
                _compact = compact;
                _icons = new Image[tree.Count];
                _marks = new Text[tree.Count];
                _pluses = new Image[tree.Count];
                _slots = new int[tree.Count];
                if (compact) Connectors(view);
                else UiKit.Img(view, "TreeBg", SkillTab.TreeBg, SkillTab.Background);
                for (int i = 0; i < SkillTab.SlotTable.Length; i++)
                {
                    int k = SkillRules.IndexOf(tree, element * BattleSkillSpec.Stride + i);
                    if (k < 0) continue;
                    _slots[k] = i;
                    _icons[k] = UiKit.Img(view, "Icon " + tree[k].Id, "", SlotRect(i));
                    _marks[k] = UiKit.Txt(_icons[k].transform, "Level", "", TextStyle.Heading(compact ? SkillTab.LevelSize : SkillTab.LevelSize * SkillTab.BatchScale, Color.white, TextAnchor.LowerRight).Outlined(HudFontSpec.Outline), compact ? TreePortrait.Level : SkillTab.Level);
                    SkillTap.On(_icons[k], scroll, () =>
                    {
                        Select(k);
                        picked?.Invoke(k);
                    });
                }
                // Huy hiệu "+" tạo trước dấu chọn; ô đang chọn thì ẩn (ShowPluses).
                for (int k = 0; k < tree.Count; k++)
                {
                    if (_icons[k] == null) continue;
                    Rect slot = SlotRect(_slots[k]), box = compact ? TreePortrait.PlusBox : SkillTab.PlusBox;
                    _pluses[k] = UiKit.Img(view, "Plus " + tree[k].Id, SkillTab.PlusIcon, slot.x + box.x, slot.y + box.y, box.width, box.height);
                    _pluses[k].raycastTarget = false;
                    _pluses[k].gameObject.SetActive(false);
                }
                Focus = SkillFocus.Make(view);
            }

            internal Image Plus(int k) => k >= 0 && k < _pluses.Length ? _pluses[k] : null;

            internal Image Icon(int k) => k >= 0 && k < _icons.Length ? _icons[k] : null;

            // docs/remake/portrait-mode.md#cửa-sổ: sqfb.a(Batch, W/2, H, alpha) 0x38dfd4c (giả lập z 0,72, W 190, H 282).
            static void Connectors(Transform view)
            {
                Color[] inks = { UiColor.Of(TreePortrait.ColorOuter), UiColor.Of(TreePortrait.ColorMid), UiColor.Of(TreePortrait.ColorInner) };
                int n = 0;
                void Fill(Rect[] rects)
                {
                    for (int i = 0; i < rects.Length; i++)
                    {
                        Image line = UiKit.Image("Line " + n++, view, inks[i]);
                        line.raycastTarget = false;
                        UiKit.Put(line.rectTransform, rects[i]);
                    }
                }
                foreach (Vector3Int v in TreePortrait.Vertical) Fill(TreePortrait.VerticalRects(v.x, v.y, v.z));
                foreach (Vector3Int h in TreePortrait.Horizontal) Fill(TreePortrait.HorizontalRects(h.x, h.y, h.z));
                foreach (Vector3Int a in TreePortrait.Arrows)
                {
                    Fill(TreePortrait.VerticalRects(a.x, a.z + (int)TreePortrait.ShaftGap, a.y));
                    Image head = UiKit.Img(view, "Arrow " + n++, "", TreePortrait.ArrowRect(a.x, a.z));
                    head.sprite = HudArt.Current != null ? HudArt.Current.Region(SkillTab.TreeBg, TreePortrait.ArrowSrc) : null;
                    head.color = head.sprite != null ? Color.white : HudColorSpec.MissingSprite;
                    head.raycastTarget = false;
                }
            }

            // Ô đang chọn không hiện huy hiệu "+": bốn góc chọn đã báo ô đó.
            public void Select(int k)
            {
                Focus.At(SlotRect(_slots[k]));
                _selected = k;
                ShowPluses();
            }

            public void Unselect()
            {
                Focus.Hide();
                _selected = -1;
                ShowPluses();
            }

            void ShowPluses()
            {
                for (int k = 0; k < _pluses.Length; k++)
                    if (_pluses[k] != null)
                        _pluses[k].gameObject.SetActive(k != _selected && _upgradable != null && k < _upgradable.Length && _upgradable[k]);
            }

            /// <param name="upgradable">Ô k nâng được ngay (<see cref="SkillRules.CanUpgrade"/>): huy hiệu "+" xanh; null là không ô nào.</param>
            public void Draw(int[] levels, bool[] upgradable = null)
            {
                for (int k = 0; k < _tree.Count; k++)
                {
                    if (_icons[k] == null) continue;
                    string key = SkillTab.IconPrefix + _element + (levels[k] >= 1 ? "" : SkillTab.GreySuffix);
                    _icons[k].sprite = BattleArt.Load() != null ? BattleArt.Load().Cell(key, SkillTab.IconStrip, 1, _slots[k], 0) : null;
                    _icons[k].color = _icons[k].sprite != null ? Color.white : HudColorSpec.MissingSprite;
                    _marks[k].text = levels[k] >= 1 ? levels[k].ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
                }
                _upgradable = upgradable;
                ShowPluses();
            }
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        internal sealed class SkillTap : MonoBehaviour, IPointerClickHandler
        {
            public ScrollRect Scroll;
            public Action Tap;

            public static SkillTap On(Image image, ScrollRect scroll, Action tap)
            {
                image.raycastTarget = true;
                SkillTap t = image.gameObject.AddComponent<SkillTap>();
                t.Scroll = scroll;
                t.Tap = tap;
                return t;
            }

            public void OnPointerClick(PointerEventData e)
            {
                bool flinging = Scroll != null && Scroll.velocity.sqrMagnitude > 0;
                if (SkillRules.AcceptTap(e != null && e.dragging, flinging)) Tap?.Invoke();
            }
        }

        // docs/app/hud-windows.md#dấu-chọn-ô-comgtsqbv-đọc-tĩnh-một-phần
        internal sealed class SkillFocus : MonoBehaviour
        {
            readonly Image[] _corners = new Image[4];
            Rect _box;

            public static SkillFocus Make(Transform parent)
            {
                RectTransform root = UiKit.Node(parent, "Focus", 0, 0, SkillTab.Slot, SkillTab.Slot);
                SkillFocus f = root.gameObject.AddComponent<SkillFocus>();
                Vector2 size = BattleArt.Load() != null ? BattleArt.Load().Size(SkillTab.Focus) : Vector2.zero;
                float src = SkillTab.FocusSrc * size.x / SkillTab.FocusImage;
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? 0 : size.x - src, sy = i < 2 ? 0 : size.y - src;
                    f._corners[i] = UiKit.Img(root, "Corner " + i, "", 0, 0, SkillTab.FocusSize, SkillTab.FocusSize);
                    f._corners[i].sprite = BattleArt.Load() != null ? BattleArt.Load().Region(SkillTab.Focus, new Rect(sx, sy, src, src)) : null;
                    f._corners[i].color = f._corners[i].sprite != null ? Color.white : HudColorSpec.MissingSprite;
                    f._corners[i].raycastTarget = false;
                }
                root.gameObject.SetActive(false);
                return f;
            }

            public static float Offset(long tick) => (Math.Max(0, tick) / SkillTab.FocusTicks) % 2 == 1 ? -SkillTab.FocusBounce : 0;

            Rect _clip = Unclipped;
            static readonly Rect Unclipped = Rect.MinMaxRect(float.MinValue, float.MinValue, float.MaxValue, float.MaxValue);

            public static Rect Corners(Rect box, Rect clip, float off, float size) => Rect.MinMaxRect(
                Mathf.Max(box.xMin + off, clip.xMin), Mathf.Max(box.yMin + off, clip.yMin),
                Mathf.Min(box.xMax - (size + off), clip.xMax - size), Mathf.Min(box.yMax - (size + off), clip.yMax - size));

            public void At(Rect box) => At(box, Unclipped);

            public void At(Rect box, Rect clip)
            {
                _box = box;
                _clip = clip;
                gameObject.SetActive(true);
                transform.SetAsLastSibling();
                Place();
            }

            internal Rect Box => _box;

            public void Hide() => gameObject.SetActive(false);

            void Update() => Place();

            void Place()
            {
                Rect c = Corners(_box, _clip, Offset(GameTicker.LogicTick), SkillTab.FocusSize);
                UiKit.Put((RectTransform)transform, _box.x, _box.y, _box.width, _box.height);
                for (int i = 0; i < 4; i++)
                    UiKit.Put(_corners[i].rectTransform, (i % 2 == 0 ? c.xMin : c.xMax) - _box.x, (i < 2 ? c.yMin : c.yMax) - _box.y,
                        SkillTab.FocusSize, SkillTab.FocusSize);
            }
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        internal sealed class SkillWait : MonoBehaviour
        {
            Func<string> _send;
            Action<string> _reply;
            bool _done;
            readonly WaitSpinner _spinner = new WaitSpinner();
            readonly List<FxView> _stars = new List<FxView>();
            FxAction _action;
            float _centre;

            internal WaitSpinner Spinner => _spinner;

            public static SkillWait Open(Transform parent, Func<string> send, Action<string> reply)
            {
                Image block = UiKit.Image("Waiting", UiKit.Overlay(parent), new Color(0, 0, 0, 0));
                UiKit.Stretch(block.rectTransform);
                block.raycastTarget = true;
                block.gameObject.AddComponent<UiModal>();
                Text label = UiKit.Txt(block.transform, "Label", SkillTreeSpec.Detail.Waiting, TextStyle.Heading(SkillTab.Wait.LabelSize, UiColor.Of(SkillTab.Wait.LabelColor), TextAnchor.MiddleCenter), 0, 0, SkillTab.Wait.LabelW, SkillTab.Wait.LabelSize);
                const float labelH = SkillTab.Wait.LabelH;
                const float pad = SkillTab.Wait.Pad + SkillTab.Wait.TablePad;
                float w = Mathf.Max(SkillTab.Wait.Spinner, SkillTab.Wait.LabelW) + 2 * pad;
                float h = SkillTab.Wait.Spinner + SkillTab.Wait.LabelGap + labelH + 2 * pad;
                float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
                Image frame = UiKit.Nine(block.transform, "Box", SkillTab.Wait.Frame, SkillTab.Wait.Slice, x, y, w, h, Edge.C);
                frame.transform.SetAsFirstSibling();
                RectTransform spinner = UiKit.Node(block.transform, "Spinner", x + (w - SkillTab.Wait.Spinner) / 2, y + pad, SkillTab.Wait.Spinner, SkillTab.Wait.Spinner, Edge.C);
                UiKit.Put(label.rectTransform, Edge.C, x + (w - SkillTab.Wait.LabelW) / 2, y + pad + SkillTab.Wait.Spinner + SkillTab.Wait.LabelGap, SkillTab.Wait.LabelW, labelH);
                SkillWait wait = block.gameObject.AddComponent<SkillWait>();
                wait._send = send;
                wait._reply = reply;
                wait.BuildSpinner(spinner);
                return wait;
            }

            void BuildSpinner(RectTransform node)
            {
                FxSheet sheet = BattleArt.Load() != null ? BattleArt.Load().Fx(WaitSpinnerSpec.Sheet) : null;
                Texture2D tex = BattleArt.Load() != null ? BattleArt.Load().Picture(WaitSpinnerSpec.Sheet) : null;
                _action = sheet?.Action(WaitSpinnerSpec.Action);
                _centre = Mathf.Floor(SkillTab.Wait.Spinner / 2);
                if (_action == null || tex == null) return;
                for (int i = 0; i < _spinner.Count; i++) _stars.Add(new FxView("Star " + i, node, sheet, tex, HudStageSpec.Scale));
                ShowSpinner();
            }

            public void ShowSpinner()
            {
                for (int i = 0; i < _stars.Count; i++)
                {
                    (int dx, int dy, int step) = _spinner.Piece(i);
                    (int ox, int oy) = _action.Origin((int)_centre + dx, (int)_centre + dy, MapEntitySpec.Npc.SheetDivisor);
                    _stars[i].Show(_action, step, false);
                    _stars[i].Place(ox, oy);
                }
            }

            internal bool Done => _done;

            void Update()
            {
                _spinner.Advance(GameClock.UnscaledDeltaTime);
                ShowSpinner();
                Step();
            }

            public void Step()
            {
                if (_done) return;
                _done = true;
                string answer;
                try { answer = _send?.Invoke(); }
                finally
                {
                    if (Application.isPlaying) Destroy(gameObject);
                    else DestroyImmediate(gameObject);
                }
                _reply?.Invoke(answer);
            }
        }
    }
}
