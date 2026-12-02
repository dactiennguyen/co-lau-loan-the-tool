using Games.Core.Battle;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using S = Games.Core.Specs.BattleResultSpec;

namespace Games.UI.Screens
{
    // docs/app/battle-ui.md#hộp-kết-quả-sau-trận-commhsqdn
    public sealed class ResultDialogView
    {
        readonly RectTransform _root;
        readonly ResultLayout _layout;
        readonly Image _hpFill, _expFill, _pointsFill;
        readonly Text _level, _hpText, _expText, _pointsText, _t, _u, _v;
        readonly Image[][] _sparks = new Image[3][];
        bool _closed;
        static ResultDialogView _shown;

        public readonly ResultDialogModel Model;

        internal static ResultDialogView Shown => _shown;

        public static ResultDialogView Open(Transform parent, BattleReward reward)
        {
            CloseShown();
            (int w, int h) = Bu.StageSize();
            return _shown = new ResultDialogView(parent, reward, w, h, true);
        }

        public static void CloseShown() => _shown?.Close();

        public ResultDialogView(Transform parent, BattleReward reward, int stageW, int stageH, bool ticked)
        {
            _layout = ResultLayout.At(stageW, stageH);
            Model = new ResultDialogModel(reward, _layout, S.LevelSparkLine);
            Model.Sound = Bu.Play;
            Sprite trough = Hu.Art != null ? Hu.Art.Get(S.Art.Trough) : null;
            if (trough != null) Model.Trough = (int)trough.rect.width;
            _root = Bu.Node(parent, "Result Dialog");
            ResultLayout l = _layout;
            (int fx, int fy, int fw, int fh) = l.Frame;
            Bu.Nine(_root, "Frame", S.Art.Frame, S.FrameSlice, fx, fy, fw, fh);
            Stamp(l);
            _level = Line("Level", ResultText.Level(Model.Level), S.Text.TitleSize, S.TitleLine, l.X + S.LevelX, l.Y + S.LevelY, false);
            Hu.Img(_root, "Hp Trough", S.Art.Trough, l.X + S.BarX, l.Y + l.HpY, S.TroughW, S.TroughH);
            _hpFill = Fill("Hp", S.Art.Hp, l.HpY);
            Hu.Img(_root, "Exp Trough", S.Art.Trough, l.X + S.BarX, l.Y + l.ExpY, S.TroughW, S.TroughH);
            Hu.Img(_root, "Points Trough", S.Art.Trough, l.X + S.BarX, l.Y + l.PointsY, S.TroughW, S.TroughH);
            _hpText = BarText("Hp Text", l.HpY);
            _expFill = Fill("Exp", S.Art.Exp, l.ExpY);
            _expText = BarText("Exp Text", l.ExpY);
            Icon("Exp Icon", S.Art.ExpIcon, S.StarW, l.Y + l.ExpY + S.BarH);
            Icon("Hp Icon", S.Art.HpIcon, S.HeartW, l.Y + l.HpY + S.BarH);
            Icon("Points Icon", S.Art.PointsIcon, S.BeanW, l.Y + l.PointsY + S.BarH);
            _pointsFill = Fill("Points", S.Art.Points, l.PointsY);
            _pointsText = BarText("Points Text", l.PointsY);
            Rule(l.X + S.RuleX, l.Y + l.RuleY);
            Line("Collected", S.Text.Collected, S.Text.TitleSize, S.TitleLine, l.X + S.LabelX, l.Y + l.LabelY, false);
            Icon("Exp Row Icon", S.Art.ExpIcon, S.StarW, l.Y + l.ExpRowY);
            _t = Line("Exp Gain", "", S.Text.BodySize, S.BodyLine, l.X + S.TextX, l.TextY(l.ExpRowY), false);
            Icon("Points Row Icon", S.Art.PointsIcon, S.BeanW, l.Y + l.PointsRowY);
            _u = Line("Points Gain", "", S.Text.BodySize, S.BodyLine, l.X + S.TextX, l.TextY(l.PointsRowY), false);
            Line("Title", Model.Title, S.Text.TitleSize, S.TitleLine, l.X + S.LabelX, l.Y + l.TitleY, false);
            Icon("Bonus Row Icon", S.Art.ExpIcon, S.StarW, l.Y + l.BonusRowY);
            _v = Line("Bonus Gain", "", S.Text.BodySize, S.BodyLine, l.X + S.TextX, l.TextY(l.BonusRowY), false);
            for (int k = 0; k < _sparks.Length; k++)
            {
                _sparks[k] = new Image[S.Spark.Count];
                for (int i = 0; i < S.Spark.Count; i++)
                    _sparks[k][i] = Bu.Sprite(_root, "Spark " + k + "." + i, null, 0, 0, S.Spark.Cell, S.Spark.Cell);
            }
            CloseButton(stageW, stageH);
            if (ticked) GameTicker.Main.Add(TickPhase.Fx, OnTick);
            Present();
        }

        public RectTransform Root => _root;

        void Stamp(ResultLayout l)
        {
            (int sx, int sy) = l.Stamp;
            var sheet = new SheetView(_root, "Stamp", Model.Stamp, S.StampDivisor);
            if (sheet.Valid && sheet.Action(S.StampAction) != null)
            {
                sheet.Show(S.StampAction, S.StampStep, sx, sy, false, S.StampAnchor);
                return;
            }
            sheet.Hide();
            string key = Model.Won ? S.Art.Win : S.Art.Lose;
            Vector2 size = Bu.Art != null ? Bu.Art.Size(key) : Vector2.zero;
            float w = size.x / S.StampFallbackFrames, h = size.y;
            Sprite cell = Bu.Art != null ? Bu.Art.Cell(key, S.StampFallbackFrames, 1, 0, 0) : null;
            Bu.Sprite(_root, "Stamp Fallback", cell, sx - w, sy - h, w, h);
        }

        Image Fill(string name, string key, int barY)
        {
            Image img = Hu.Img(_root, name + " Fill", key, _layout.X + S.BarX, _layout.Y + barY + S.FillDrop, S.TroughW, S.FillH);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            return img;
        }

        Text BarText(string name, int barY)
        {
            float cx = _layout.X + S.BarX + S.BarW / 2f;
            return Hu.Txt(_root, name, "", S.Text.BarSize, Color.white, true, TextAnchor.UpperCenter, cx - S.TroughW / 2f,
                _layout.Y + barY + S.FillDrop - CharacterLabelSpec.TextRaise, S.TroughW, S.BarLine, Edge.TL, S.Text.BarOutline, Color.black);
        }

        void Icon(string name, string key, int w, int bottom)
        {
            Hu.Img(_root, name, key, _layout.X + S.IconX - w / 2f, bottom - S.IconH, w, S.IconH);
        }

        Text Line(string name, string text, int size, int lineH, int x, int y, bool center)
        {
            Text t = Bu.Txt(_root, name, text, size, Color.black, center ? TextAnchor.UpperCenter : TextAnchor.UpperLeft, x, y - CharacterLabelSpec.TextRaise,
                S.PanelW, lineH, Bu.Body);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        void Rule(int x, int y)
        {
            RectTransform rule = Bu.Node(_root, "Rule");
            float pixel = Screen.height > 0 ? Bu.StageSize().h / (float)Screen.height : 1;
            foreach (int[] seg in S.Rule)
            {
                (float x0, float y0, float w, float h) = ResultRule.Rect(seg, pixel);
                if (w <= 0 || h <= 0) continue;
                Image img = Bu.Sprite(rule, "Line", null, x + x0, y + y0, w, h);
                img.color = new Color32((byte)(seg[0] >> 16), (byte)(seg[0] >> 8), (byte)seg[0], 255);
            }
        }

        void CloseButton(int stageW, int stageH)
        {
            float x = (stageW - S.Close.W) / 2f, y = stageH - S.Close.Bottom - S.Close.H;
            RectTransform node = Bu.Node(_root, "Close", x, y, S.Close.W, S.Close.H);
            Image bg = Hu.Nine(node, "Background", S.Art.Button, S.Close.Slice, S.Close.Slice, S.Close.Slice, S.Close.Slice, 0, 0, S.Close.W, S.Close.H);
            Hu.Txt(node, "Label", S.Close.Label, S.Close.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, S.Close.W, S.Close.H);
            Hu.Click(bg, Close);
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
            _hpFill.fillAmount = Mathf.Clamp01(Model.HpWidth / (float)S.TroughW);
            _expFill.fillAmount = Mathf.Clamp01(Model.ExpWidth / (float)S.TroughW);
            _pointsFill.fillAmount = Mathf.Clamp01(Model.PointsWidth / (float)S.TroughW);
            _hpText.text = Model.HpText;
            _expText.text = Model.ExpText;
            _pointsText.text = Model.PointsMax > 0 ? Model.PointsText : "";
            _t.text = ResultText.Plus(Model.T);
            _u.text = ResultText.Plus(Model.U);
            _v.text = ResultText.Plus(Model.V);
            ShowSpark(_sparks[0], Model.ExpSpark);
            ShowSpark(_sparks[1], Model.PointsSpark);
            ShowSpark(_sparks[2], Model.LevelSpark);
        }

        static void ShowSpark(Image[] dots, ResultSparkle s)
        {
            bool on = s != null && s.Visible && Bu.Art != null;
            Sprite cell = on ? Bu.Art.Cell(S.Art.Spark, S.Spark.Columns, 1, s.Frame, 0) : null;
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].enabled = on && cell != null;
                if (!dots[i].enabled) continue;
                dots[i].sprite = cell;
                (int x, int y) = s.Dot(i);
                Bu.Center(dots[i].rectTransform, x, y, S.Spark.Cell, S.Spark.Cell);
            }
        }

        public void Close()
        {
            if (_closed) return;
            _closed = true;
            if (_shown == this) _shown = null;
            GameTicker.Main.Remove(TickPhase.Fx, OnTick);
            if (_root == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(_root.gameObject);
            else UnityEngine.Object.DestroyImmediate(_root.gameObject);
        }
    }
}
