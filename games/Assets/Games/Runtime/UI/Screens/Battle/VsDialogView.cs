using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class VsDialogView
    {
        readonly RectTransform _root, _top, _bottom, _topContent, _bottomContent;
        readonly int _panelX, _panelY;
        readonly CharacterRig _rig, _rival;
        readonly FxView _mob;
        readonly FxAction _mobIdle;
        readonly bool _mobFlip;
        readonly Image[] _sparks = new Image[BattleSparkSpec.Dx.Count];
        readonly int _sparkX, _sparkY;

        public readonly VsDialogModel Model = new VsDialogModel();

        /// <param name="fullNames">trận xếp hạng: tên đủ như ảnh DT5 <c>p45</c>, thu nhỏ chữ khi tràn tấm thay vì cắt "..."
        /// (<see cref="BattleVsSpec.NameEdge"/>). Dòng 3 dưới tên là tên danh hiệu đang đeo (như "Đại Hiệp" ở <c>p45</c>), không có thì bỏ.</param>
        public VsDialogView(Transform parent, int width, int height, CharacterRecord player, CharacterOptionSet options, BattleTarget target, int mobSheet = -1,
            bool fullNames = false)
        {
            _panelX = (width - BattleVsSpec.PanelW) / 2;
            _panelY = (height - BattleVsSpec.DialogH) / 2;
            bool mineTop = target.Button;
            _root = UiKit.Node(parent, "Combat Dialog");
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 1);
            _root.anchoredPosition = new Vector2(-width / 2f * HudStageSpec.Scale, 0);
            _top = Panel("Top", true);
            _bottom = Panel("Bottom", false);
            _topContent = UiKit.Node(_root, "Top Content");
            _bottomContent = UiKit.Node(_root, "Bottom Content");
            RectTransform mine = mineTop ? _topContent : _bottomContent, theirs = mineTop ? _bottomContent : _topContent;
            if (!mineTop) theirs.SetAsLastSibling();

            _rig = Hero(Clip(mine, mineTop, true), BoxX(mineTop), player, options, mineTop);
            Texts(mine, mineTop, player?.name ?? "", player?.element ?? -1, player?.level ?? 1, TitleLine(player), fullNames);
            // Khiêu chiến: đối thủ là người chơi, vẽ như mình (đứng, quay về phía mình), không có dòng IQ [Chưa đo: hộp VS của game gốc
            // khi khiêu chiến chưa chụp].
            if (target.Rival != null)
            {
                _rival = Hero(Clip(theirs, !mineTop, true), BoxX(!mineTop), target.Rival, options, !mineTop);
                Texts(theirs, !mineTop, target.Name, target.Element, target.Level, TitleLine(target.Rival), fullNames);
            }
            else
            {
                (_mob, _mobIdle) = Mob(Clip(theirs, !mineTop, false), BoxX(!mineTop), target, mobSheet);
                bool tower = target.Floor > 0;
                Texts(theirs, !mineTop, target.Name, target.Element, target.Level, tower ? null : BattleVsSpec.Iq + BattleIq.Name(target.Iq), false,
                    tower ? HudTrialsSpec.Gate(target.Floor) : null);
            }
            _mobFlip = !mineTop;

            _sparkX = (width - BattleVsSpec.MidSize) / 2 + BattleVsSpec.MidSize / 2;
            _sparkY = _panelY + BattleVsSpec.MidDrop + BattleVsSpec.MidSize / 2;
            for (int i = 0; i < _sparks.Length; i++)
                _sparks[i] = UiKit.SpriteImg(_root, "Spark " + i, null, 0, 0, BattleSparkSpec.Size, BattleSparkSpec.Size);
            Present();
        }

        /// <summary>Dòng 3 của tấm người chơi: tên món danh hiệu đang đeo (<see cref="CharacterRecord.title"/>, giao thức 13); null khi không có.</summary>
        internal static string TitleLine(CharacterRecord c) =>
            c != null && c.title > 0 && ItemArt.Catalog.Get(c.title) is Games.Core.Items.ItemDef d && !string.IsNullOrEmpty(d.name) ? d.name : null;

        static int BoxX(bool top) => top ? BattleVsSpec.PortraitInset : BattleVsSpec.OpponentPortraitX;

        /// <summary>Mép chữ của tấm: tấm trên chữ canh trái từ đây, tấm dưới canh phải tới đây (dời vào giữa <see cref="BattleVsSpec.TextShift"/>).</summary>
        internal static int TextEdge(bool left) => left
            ? BattleVsSpec.PortraitInset + BattleVsSpec.PortraitW + BattleVsSpec.TextGap + BattleVsSpec.TextShift
            : BattleVsSpec.OpponentPortraitX - BattleVsSpec.TextGap - BattleVsSpec.TextShift;

        /// <summary>
        /// Phần tấm vẽ hình, theo toạ độ của tấm. Quái chỉ bị chặn ở phía chữ (tới trước chữ <see cref="BattleVsSpec.ClipGap"/>); phía mép
        /// ngoài của tấm, phía trên và dưới chân vẫn tràn được như trước (<see cref="BattleVsSpec.ClipOut"/>, <see cref="BattleVsSpec.ClipTop"/>,
        /// <see cref="BattleVsSpec.ClipFeet"/>): cắt phẳng đuôi, rìu của quái ở viền tấm nhìn như lỗi. Người (<paramref name="wide"/>) được cả bề
        /// ngang, chỉ bị chặn ở mép dưới của tấm: vũ khí dài không thò sang tấm kia.
        /// </summary>
        internal static Rect ClipRect(bool left, bool wide)
        {
            int edge = TextEdge(left);
            float from = wide || left ? -BattleVsSpec.ClipOut : edge + BattleVsSpec.ClipGap;
            float to = wide || !left ? BattleVsSpec.PanelW + BattleVsSpec.ClipOut : edge - BattleVsSpec.ClipGap;
            float bottom = BattleVsSpec.PanelH + (wide ? 0 : BattleVsSpec.ClipFeet);
            return new Rect(from, -BattleVsSpec.ClipTop, to - from, bottom + BattleVsSpec.ClipTop);
        }

        /// <summary>Nút cắt hình theo <see cref="ClipRect"/>; trả nút con cùng gốc toạ độ với tấm, nên hình đặt như cũ.</summary>
        static RectTransform Clip(RectTransform content, bool left, bool wide)
        {
            Rect r = ClipRect(left, wide);
            RectTransform clip = UiKit.Node(content, "Portrait Clip", r.x, r.y, r.width, r.height);
            clip.gameObject.AddComponent<RectMask2D>();
            return UiKit.Node(clip, "Portrait", -r.x, -r.y);
        }

        RectTransform Panel(string name, bool top)
        {
            RectTransform p = UiKit.Node(_root, name, 0, 0, BattleVsSpec.PanelW, BattleVsSpec.PanelH);
            UiKit.Nine(p, "Panel", UiArt.Battle, BattleViewSpec.Vs.Panel, BattleViewSpec.Vs.PanelSlice, 0, 0, BattleVsSpec.PanelW, BattleVsSpec.PanelH);
            Sprite dragon = BattleArt.Load() != null ? BattleArt.Load().Region(BattleViewSpec.Vs.Dragon, new Rect(BattleVsSpec.DragonX, BattleVsSpec.DragonY, BattleVsSpec.DragonW, BattleVsSpec.DragonH)) : null;
            Image d = UiKit.SpriteImg(p, "Dragon", dragon, 0, 0, BattleVsSpec.DragonW, BattleVsSpec.DragonH);
            float bottom = BattleVsSpec.PortraitInset + BattleVsSpec.PortraitH - BattleVsSpec.DragonLift;
            float left = top ? BattleVsSpec.PanelW - BattleVsSpec.DragonInsetX - BattleVsSpec.DragonW : BattleVsSpec.DragonInsetX;
            UiKit.CenterAt(d.rectTransform, left + BattleVsSpec.DragonW / 2f, bottom - BattleVsSpec.DragonH / 2f, BattleVsSpec.DragonW, BattleVsSpec.DragonH);
            if (top) d.rectTransform.localScale = new Vector3(-1, 1, 1);
            return p;
        }

        static CharacterRig Hero(RectTransform content, int boxX, CharacterRecord player, CharacterOptionSet options, bool facingRight)
        {
            CharacterSheets sheets = CharacterSheets.Load();
            if (sheets == null || player == null) return null;
            int frameW = (int)(SpriteSpec.CanvasWidth * MapViewSpec.PictureScale), frameH = (int)(SpriteSpec.CanvasHeight * MapViewSpec.PictureScale);
            int x = VsDialogModel.PortraitX(boxX, frameW);
            int y = VsDialogModel.PortraitY(frameH);
            Vector2 foot = facingRight ? MapViewSpec.Anchor.Right : MapViewSpec.Anchor.Left;
            RectTransform at = UiKit.Node(content, "Hero", x + foot.x * MapViewSpec.PictureScale, y + foot.y * MapViewSpec.PictureScale);
            var rig = new CharacterRig(at, sheets, MapViewSpec.PictureScale * HudStageSpec.Scale);
            rig.SetAnchor(MapViewSpec.Anchor.Left, MapViewSpec.Anchor.Right);
            rig.FacingRight = facingRight;
            CharacterOptionSet set = options ?? CharacterOptionSet.Default();
            CharacterLook look = CharacterRig.Look(player, set);
            look.Wing = WingSpec.None;
            rig.Show(look, set.Get(CharacterOptionSet.HairColor, player.appearance.hairTint), set.Get(CharacterOptionSet.Skin, player.appearance.skin));
            // Bản sao sqci.g() chép G và bảng m của hình đứng, không chép hàng: có cánh thì chạy {0,0,0} rồi giữ bước 1
            // (docs/app/character-sprites.md#hình-khi-có-cánh).
            if (look.Winged) rig.Play(WingSpec.StandMotion, WingSpec.CopySteps, false);
            else rig.Play(CharacterRigSpec.Stand, MotionSpec.Stand);
            return rig;
        }

        static (FxView, FxAction) Mob(RectTransform content, int boxX, BattleTarget target, int mobSheet)
        {
            MapEntityArt art = MapEntityArt.Load();
            if (art == null) return (null, null);
            int sheet = (mobSheet > 0 ? mobSheet : target.Sprite) + MapEntityViewSpec.Mob.WalkSheetOffset;
            FxSheet fx = art.Fx(sheet);
            if (fx == null) fx = art.Fx(sheet = MobLabel.BlobSheet(target.Element));
            FxAction idle = fx?.Action(0);
            if (idle == null) return (null, null);
            int w = idle.Width / 2, h = idle.Height / 2;
            float fit = MobFit(w, h);
            var view = new FxView("Mob", content, fx, art.Picture(sheet), HudStageSpec.Scale);
            view.Root.localScale = new Vector3(fit, fit, 1);
            int sw = Mathf.RoundToInt(w * fit), sh = Mathf.RoundToInt(h * fit);
            view.Place(VsDialogModel.PortraitX(boxX, sw), VsDialogModel.PortraitY(sh, Mathf.RoundToInt(MobSpec.Label.SpriteDrop * fit)));
            return (view, idle);
        }

        /// <summary>Hệ số thu quái khung <paramref name="w"/> × <paramref name="h"/> cho vừa <see cref="BattleVsSpec.MobMaxW"/> ×
        /// <see cref="BattleVsSpec.MobMaxH"/>; quái nhỏ giữ 1.</summary>
        internal static float MobFit(int w, int h) =>
            w <= 0 || h <= 0 ? 1 : Mathf.Min(1f, BattleVsSpec.MobMaxW / (float)w, BattleVsSpec.MobMaxH / (float)h);

        /// <param name="second">thay cho dòng cấp.</param>
        static void Texts(RectTransform content, bool left, string name, int element, int level, string third, bool fullName, string second = null)
        {
            int top = BattleVsSpec.PortraitInset + BattleVsSpec.TextTop;
            int edge = TextEdge(left);
            int iconX = left ? edge : edge - BattleVsSpec.IconSize;
            int nameX = left ? edge + BattleVsSpec.IconSize + BattleVsSpec.IconGap : edge - BattleVsSpec.IconSize - BattleVsSpec.IconGap;
            int icon = element >= 0 ? element >> 1 : -1;
            if (icon >= 0 && icon < HudCommonSpec.ElementCells && HudArt.Current != null && HudArt.Current.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, icon) is Sprite cell)
                UiKit.SpriteImg(content, "Element", cell, iconX, top + (BattleVsSpec.NameLine - BattleVsSpec.IconSize) / 2, BattleVsSpec.IconSize, BattleVsSpec.IconSize);
            if (fullName)
            {
                int room = left ? BattleVsSpec.PanelW - BattleVsSpec.NameEdge - nameX : nameX - BattleVsSpec.NameEdge;
                Line(content, "Name", name ?? "", NameFontFor(name, room), left, nameX, top);
            }
            else
                Line(content, "Name", TextMeasure.Shorten(name, UiArt.Body, BattleVsSpec.NameFont, BattleVsSpec.NameWidth), BattleVsSpec.NameFont, left, nameX, top);
            Line(content, "Level", second ?? BattleVsSpec.Level + level, BattleVsSpec.LevelFont, left, edge, top + BattleVsSpec.NameLine);
            if (third != null) Line(content, "Iq", third, BattleVsSpec.LevelFont, left, edge, top + BattleVsSpec.NameLine + BattleVsSpec.LevelLine);
        }

        /// <summary>Cỡ chữ tên đủ: <see cref="BattleVsSpec.NameFont"/>, nhỏ dần khi bề rộng vượt <paramref name="room"/> (đơn vị stage).</summary>
        internal static int NameFontFor(string name, int room)
        {
            int size = BattleVsSpec.NameFont;
            while (size > BattleVsSpec.NameFontMin && TextMeasure.Width(name, UiArt.Body, size) > room) size--;
            return size;
        }

        static void Line(RectTransform content, string name, string text, int size, bool left, int x, int y)
        {
            float w = BattleVsSpec.NameWidth * 2, h = size + BattleVsSpec.TextTop;
            Text t = UiKit.Txt(content, name, text, TextStyle.Heading(size, BattleViewSpec.Vs.Ink, left ? TextAnchor.UpperLeft : TextAnchor.UpperRight).WithFont(UiArt.Body),
                left ? x : x - w, y - CharacterLabelSpec.TextRaise, w, h);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        public RectTransform Root => _root;

        public void Step() => Model.Step();

        public void Present()
        {
            int off = Model.Offset;
            float topX = _panelX - 2 * BattleVsSpec.Slide + off, bottomX = _panelX + 2 * BattleVsSpec.Slide - off, bottomY = _panelY + BattleVsSpec.OpponentDrop;
            UiKit.At(_top, topX, _panelY);
            UiKit.At(_topContent, topX, _panelY);
            UiKit.At(_bottom, bottomX, bottomY);
            UiKit.At(_bottomContent, bottomX, bottomY);
            if (_mob != null) _mob.Show(_mobIdle, _mobIdle.StepAt(Model.Ticks), _mobFlip);
            VsSpark s = Model.Spark;
            Sprite cell = BattleArt.Load() != null ? BattleArt.Load().Cell(BattleViewSpec.Vs.Spark, BattleSparkSpec.Frames, 1, s.Frame, 0) : null;
            for (int i = 0; i < _sparks.Length; i++)
            {
                bool on = i < s.Count && cell != null;
                _sparks[i].enabled = on;
                if (!on) continue;
                (int dx, int dy) = s.Offset(i);
                _sparks[i].sprite = cell;
                UiKit.CenterAt(_sparks[i].rectTransform, _sparkX + dx, _sparkY + dy, BattleSparkSpec.Size, BattleSparkSpec.Size);
            }
            _root.gameObject.SetActive(!Model.Closed);
        }

        public void Destroy() => Object.Destroy(_root.gameObject);
    }
}
