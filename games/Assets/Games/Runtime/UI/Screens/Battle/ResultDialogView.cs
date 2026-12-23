using System;
using Games.Core.Battle.Rules;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    // docs/app/battle-ui.md#hộp-kết-quả-sau-trận-commhsqdn
    public sealed class ResultDialogView
    {
        readonly RectTransform _root;
        readonly ResultLayout _layout;
        readonly Image _hpFill, _expFill, _pointsFill;
        readonly Text _level, _hpText, _expText, _pointsText, _expGainText, _pointsGainText, _bonusGainText;
        readonly Image[][] _sparks = new Image[3][];
        bool _closed;
        int _hpCut, _pointsCut;
        static ResultDialogView _shown;

        public readonly ResultDialogModel Model;
        public event Action Closed;

        internal static ResultDialogView Shown => _shown;

        public static ResultDialogView Open(Transform parent, BattleReward reward)
        {
            CloseShown();
            (int w, int h) = StageSize.Current();
            return _shown = new ResultDialogView(parent, reward, w, h, true);
        }

        public static void CloseShown() => _shown?.Close();

        public ResultDialogView(Transform parent, BattleReward reward, int stageW, int stageH, bool ticked)
        {
            _layout = ResultLayout.At(stageW, stageH);
            Model = new ResultDialogModel(reward, _layout, BattleResultSpec.LevelSparkLine);
            Model.Sound = BattleSound.Play;
            Sprite trough = HudArt.Current != null ? HudArt.Current.Get(BattleResultSpec.Art.Trough) : null;
            if (trough != null) Model.Trough = (int)trough.rect.width;
            _root = UiKit.Node(parent, "Result Dialog");
            ResultLayout l = _layout;
            (int fx, int fy, int fw, int fh) = l.Frame;
            UiKit.Nine(_root, "Frame", UiArt.Battle, BattleResultSpec.Art.Frame, BattleResultSpec.FrameSlice, fx, fy, fw, fh);
            Stamp(l);
            _level = Line("Level", ResultText.Level(Model.Level), BattleResultSpec.Text.TitleSize, BattleResultSpec.TitleLine, l.X + BattleResultSpec.LevelX, l.Y + BattleResultSpec.LevelY, false);
            UiKit.Img(_root, "Hp Trough", BattleResultSpec.Art.Trough, l.X + BattleResultSpec.BarX, l.Y + l.HpY, BattleResultSpec.TroughW, BattleResultSpec.TroughH);
            _hpCut = _root.childCount;
            _hpFill = Fill("Hp", BattleResultSpec.Art.Hp, l.HpY);
            UiKit.Img(_root, "Exp Trough", BattleResultSpec.Art.Trough, l.X + BattleResultSpec.BarX, l.Y + l.ExpY, BattleResultSpec.TroughW, BattleResultSpec.TroughH);
            UiKit.Img(_root, "Points Trough", BattleResultSpec.Art.Trough, l.X + BattleResultSpec.BarX, l.Y + l.PointsY, BattleResultSpec.TroughW, BattleResultSpec.TroughH);
            _hpText = BarText("Hp Text", l.HpY);
            _expFill = Fill("Exp", BattleResultSpec.Art.Exp, l.ExpY);
            _expText = BarText("Exp Text", l.ExpY);
            Icon("Exp Icon", BattleResultSpec.Art.ExpIcon, BattleResultSpec.StarW, l.Y + l.ExpY + BattleResultSpec.BarH);
            Icon("Hp Icon", BattleResultSpec.Art.HpIcon, BattleResultSpec.HeartW, l.Y + l.HpY + BattleResultSpec.BarH);
            Icon("Points Icon", BattleResultSpec.Art.PointsIcon, BattleResultSpec.BeanW, l.Y + l.PointsY + BattleResultSpec.BarH);
            _pointsCut = _root.childCount;
            _pointsFill = Fill("Points", BattleResultSpec.Art.Points, l.PointsY);
            _pointsText = BarText("Points Text", l.PointsY);
            Rule(l.X + BattleResultSpec.RuleX, l.Y + l.RuleY);
            Line("Collected", BattleResultSpec.Text.Collected, BattleResultSpec.Text.TitleSize, BattleResultSpec.TitleLine, l.X + BattleResultSpec.LabelX, l.Y + l.LabelY, false);
            Icon("Exp Row Icon", BattleResultSpec.Art.ExpIcon, BattleResultSpec.StarW, l.Y + l.ExpRowY);
            _expGainText = Line("Exp Gain", "", BattleResultSpec.Text.BodySize, BattleResultSpec.BodyLine, l.X + BattleResultSpec.TextX, l.TextY(l.ExpRowY), false);
            Icon("Points Row Icon", BattleResultSpec.Art.PointsIcon, BattleResultSpec.BeanW, l.Y + l.PointsRowY);
            _pointsGainText = Line("Points Gain", "", BattleResultSpec.Text.BodySize, BattleResultSpec.BodyLine, l.X + BattleResultSpec.TextX, l.TextY(l.PointsRowY), false);
            Line("Title", Model.Title, BattleResultSpec.Text.TitleSize, BattleResultSpec.TitleLine, l.X + BattleResultSpec.LabelX, l.Y + l.TitleY, false);
            Icon("Bonus Row Icon", BattleResultSpec.Art.ExpIcon, BattleResultSpec.StarW, l.Y + l.BonusRowY);
            _bonusGainText = Line("Bonus Gain", "", BattleResultSpec.Text.BodySize, BattleResultSpec.BodyLine, l.X + BattleResultSpec.TextX, l.TextY(l.BonusRowY), false);
            for (int k = 0; k < _sparks.Length; k++)
            {
                _sparks[k] = new Image[BattleResultSpec.Spark.Count];
                for (int i = 0; i < BattleResultSpec.Spark.Count; i++)
                    _sparks[k][i] = UiKit.SpriteImg(_root, "Spark " + k + "." + i, null, 0, 0, BattleResultSpec.Spark.Cell, BattleResultSpec.Spark.Cell);
            }
            Cut();
            if (ticked) GameTicker.Main.Add(TickPhase.Fx, OnTick);
            Present();
        }

        public RectTransform Root => _root;

        void Stamp(ResultLayout l)
        {
            (int sx, int sy) = l.Stamp;
            var sheet = new SheetView(_root, "Stamp", Model.Stamp, BattleResultSpec.StampDivisor);
            if (sheet.Valid && sheet.Action(BattleResultSpec.StampAction) != null)
            {
                sheet.Show(BattleResultSpec.StampAction, BattleResultSpec.StampStep, sx, sy, false, BattleResultSpec.StampAnchor);
                return;
            }
            sheet.Hide();
            string key = Model.Won ? BattleResultSpec.Art.Win : BattleResultSpec.Art.Lose;
            Vector2 size = BattleArt.Load() != null ? BattleArt.Load().Size(key) : Vector2.zero;
            float w = size.x / BattleResultSpec.StampFallbackFrames, h = size.y;
            Sprite cell = BattleArt.Load() != null ? BattleArt.Load().Cell(key, BattleResultSpec.StampFallbackFrames, 1, 0, 0) : null;
            UiKit.SpriteImg(_root, "Stamp Fallback", cell, sx - w, sy - h, w, h);
        }

        Image Fill(string name, string key, int barY)
        {
            Image img = UiKit.Img(_root, name + " Fill", key, _layout.X + BattleResultSpec.BarX, _layout.Y + barY + BattleResultSpec.FillDrop, BattleResultSpec.TroughW, BattleResultSpec.FillH);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            return img;
        }

        Text BarText(string name, int barY)
        {
            float cx = _layout.X + BattleResultSpec.BarX + BattleResultSpec.BarW / 2f;
            return UiKit.Txt(_root, name, "", TextStyle.Heading(BattleResultSpec.Text.BarSize, Color.white, TextAnchor.UpperCenter).Outlined(BattleResultSpec.Text.BarOutline), cx - BattleResultSpec.TroughW / 2f,
                _layout.Y + barY + BattleResultSpec.FillDrop - CharacterLabelSpec.TextRaise, BattleResultSpec.TroughW, BattleResultSpec.BarLine);
        }

        void Icon(string name, string key, int w, int bottom)
        {
            UiKit.Img(_root, name, key, _layout.X + BattleResultSpec.IconX - w / 2f, bottom - BattleResultSpec.IconH, w, BattleResultSpec.IconH);
        }

        Text Line(string name, string text, int size, int lineH, int x, int y, bool center)
        {
            Text t = UiKit.Txt(_root, name, text, TextStyle.Heading(size, Color.black, center ? TextAnchor.UpperCenter : TextAnchor.UpperLeft).WithFont(UiArt.Body), x, y - CharacterLabelSpec.TextRaise,
                BattleResultSpec.PanelW, lineH);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        void Rule(int x, int y)
        {
            RectTransform rule = UiKit.Node(_root, "Rule");
            float pixel = Screen.height > 0 ? StageSize.Current().h / StageSize.AreaPixels() : 1;
            foreach (int[] seg in BattleResultSpec.Rule)
            {
                (float x0, float y0, float w, float h) = ResultRule.Rect(seg, pixel);
                if (w <= 0 || h <= 0) continue;
                Image img = UiKit.SpriteImg(rule, "Line", null, x + x0, y + y0, w, h);
                img.color = new Color32((byte)(seg[0] >> 16), (byte)(seg[0] >> 8), (byte)seg[0], 255);
            }
        }

        // docs/app/battle-ui.md#khi-mức-tối-đa-bằng-0
        void Cut()
        {
            int cut = Model.HpStops ? _hpCut : Model.PointsStops ? _pointsCut : _root.childCount;
            for (int i = cut; i < _root.childCount; i++) _root.GetChild(i).gameObject.SetActive(false);
        }

        void OnTick()
        {
            if (_root == null)
            {
                Close();
                return;
            }
            for (int i = 0; i < GameTicker.Main.Steps; i++) Model.Step();
            Present();
        }

        public void Step(int ticks)
        {
            for (int i = 0; i < ticks; i++) Model.Step();
            Present();
        }

        public void Present()
        {
            if (_root == null) return;
            _level.text = ResultText.Level(Model.Level);
            _hpFill.fillAmount = Mathf.Clamp01(Model.HpWidth / (float)BattleResultSpec.TroughW);
            _expFill.fillAmount = Mathf.Clamp01(Model.ExpWidth / (float)BattleResultSpec.TroughW);
            _pointsFill.fillAmount = Mathf.Clamp01(Model.PointsWidth / (float)BattleResultSpec.TroughW);
            _hpText.text = Model.HpText;
            _expText.text = Model.ExpText;
            _pointsText.text = Model.PointsText;
            _expGainText.text = ResultText.Row(Model.ExpShown);
            _pointsGainText.text = ResultText.Row(Model.MoneyShown);
            _bonusGainText.text = ResultText.Row(Model.BonusShown);
            ShowSpark(_sparks[0], Model.ExpSpark);
            ShowSpark(_sparks[1], Model.PointsSpark);
            ShowSpark(_sparks[2], Model.LevelSpark);
        }

        static void ShowSpark(Image[] dots, ResultSparkle s)
        {
            bool on = s != null && s.Visible && BattleArt.Load() != null;
            Sprite cell = on ? BattleArt.Load().Cell(BattleResultSpec.Art.Spark, BattleResultSpec.Spark.Columns, 1, s.Frame, 0) : null;
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].enabled = on && cell != null;
                if (!dots[i].enabled) continue;
                dots[i].sprite = cell;
                (int x, int y) = s.Dot(i);
                UiKit.CenterAt(dots[i].rectTransform, x, y, BattleResultSpec.Spark.Cell, BattleResultSpec.Spark.Cell);
            }
        }

        public void Close()
        {
            if (_closed) return;
            _closed = true;
            if (_shown == this) _shown = null;
            GameTicker.Main.Remove(TickPhase.Fx, OnTick);
            if (_root != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_root.gameObject);
                else UnityEngine.Object.DestroyImmediate(_root.gameObject);
            }
            Closed?.Invoke();
        }
    }
}
