using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using ButtonMode = Games.UI.Specs.BattleViewSpec.ButtonMode;
using ButtonsView = Games.UI.Specs.BattleViewSpec.Buttons;

namespace Games.Tests
{
    public class SurrenderDialogTests
    {
        [Test]
        public void BodyHeightFollowsTheGameFont()
        {
            Assert.AreEqual(17f, AskLayout.BodyHeight(1));
            Assert.AreEqual(34f, AskLayout.BodyHeight(2));
            Assert.AreEqual(51f, AskLayout.BodyHeight(3));
        }

        [Test]
        public void BodyWidthIsClampedByTheStage()
        {
            Assert.AreEqual(600f, AskLayout.BodyWidth(1068));
            Assert.AreEqual(600f, AskLayout.BodyWidth(660));
            Assert.AreEqual(240f, AskLayout.BodyWidth(300));
            Assert.AreEqual(100f, AskLayout.BodyWidth(120));
        }

        [Test]
        public void ButtonsTakeTheArtWidthPlus24()
        {
            Assert.AreEqual(148f, AskLayout.ButtonWidth(20, DialogSpec.Ask.YesUp, DialogSpec.Ask.YesDown));
            Assert.AreEqual(134f, AskLayout.ButtonWidth(30, DialogSpec.Ask.NoUp, DialogSpec.Ask.NoDown));
            Assert.AreEqual(172f, AskLayout.ButtonWidth(119.2f, DialogSpec.Ask.YesUp, DialogSpec.Ask.YesDown));
            Assert.AreEqual(100f, AskLayout.ButtonWidth(0, 0, 0));
        }

        [Test]
        public void OneLineDialogIs636By100At216()
        {
            AskBox box = AskLayout.Layout(1068, 500, 17, 148, 134);
            Assert.AreEqual(new Rect(216, 200, 636, 100), box.Frame);
            Assert.AreEqual(new Rect(237, 222, 600, 17), box.Body);
            Assert.AreEqual(new Rect(386, 249, 148, 36), box.Yes);
            Assert.AreEqual(new Rect(554, 249, 134, 36), box.No);
        }

        [Test]
        public void TallerBodyGrowsTheDialog()
        {
            AskBox box = AskLayout.Layout(1068, 500, 34, 148, 134);
            Assert.AreEqual(new Rect(216, 192, 636, 116), box.Frame);
            Assert.AreEqual(new Rect(237, 213, 600, 34), box.Body);
            Assert.AreEqual(257f, box.Yes.y);
            box = AskLayout.Layout(1068, 500, 51, 148, 134);
            Assert.AreEqual(new Rect(216, 183, 636, 133), box.Frame);
            Assert.AreEqual(204f, box.Body.y);
        }

        // docs/app/hud-windows.md#hộp-thông-báo-comgesqg
        [Test]
        public void NoticeOneLineIs636By125UnderTheTitle()
        {
            NoticeBox box = AskLayout.Notice(1068, 500, 17);
            Assert.AreEqual(new Rect(216, 187, 636, 125), box.Frame);
            Assert.AreEqual(new Rect(237, 208, 600, 20), box.Title);
            Assert.AreEqual(new Rect(237, 234, 600, 17), box.Body);
            Assert.AreEqual(new Rect(487, 261, 100, 36), box.Button);
        }

        [Test]
        public void NoticeGrowsWithTheBodyAndNarrowsOnAPortraitStage()
        {
            NoticeBox box = AskLayout.Notice(1068, 500, 34);
            Assert.AreEqual(new Rect(216, 179, 636, 142), box.Frame);
            Assert.AreEqual(270f, box.Button.y);
            box = AskLayout.Notice(500, 889, 17);
            Assert.AreEqual(new Rect(12, 382, 476, 125), box.Frame);
            Assert.AreEqual(new Rect(33, 429, 440, 17), box.Body);
            Assert.AreEqual(new Rect(203, 456, 100, 36), box.Button);
        }

        [Test]
        public void PositionIsRoundedLikeMathRound()
        {
            Assert.AreEqual(216f, AskLayout.Layout(1067, 500, 17, 148, 134).Frame.x);
            Assert.AreEqual(215f, AskLayout.Layout(1066, 500, 17, 148, 134).Frame.x);
            Assert.AreEqual(200f, AskLayout.Layout(1068, 501, 17, 148, 134).Frame.y);
        }

        [Test]
        public void EnableModesMatchSqdk()
        {
            int[] buttons = { ButtonsView.Skill, ButtonsView.Bag, ButtonsView.Surrender };
            bool[,] enabled = { { false, false, false }, { false, false, true }, { true, true, true } };
            bool[,] toast = { { false, false, false }, { true, true, false }, { false, false, false } };
            for (int mode = ButtonMode.Off; mode <= ButtonMode.Mine; mode++)
                for (int i = 0; i < buttons.Length; i++)
                {
                    Assert.AreEqual(enabled[mode, i], ButtonBar.Enabled(buttons[i], mode), $"enabled {i} in {mode}");
                    Assert.AreEqual(toast[mode, i], ButtonBar.Toasts(buttons[i], mode), $"toast {i} in {mode}");
                }
        }

        [Test]
        public void DialogBuildsTheGameGeometry()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var host = new GameObject("Host", typeof(RectTransform));
            ((RectTransform)host.transform).sizeDelta = new Vector2(HudStageSpec.Width, HudStageSpec.Height) * HudStageSpec.Scale;
            try
            {
                bool yes = false, no = false;
                GameObject go = UiKit.Ask(host.transform, ButtonsView.ConfirmBody, () => yes = true, () => no = true, ButtonsView.Yes, ButtonsView.No);
                RectTransform frame = (RectTransform)go.transform.Find("Box");
                Assert.AreEqual(new Vector2(636, 100), frame.sizeDelta / HudStageSpec.Scale);
                Vector2 at = frame.anchoredPosition / HudStageSpec.Scale;
                Assert.AreEqual(216f - HudStageSpec.Width / 2, at.x, 0.01f);
                Assert.AreEqual(HudStageSpec.Height / 2 - 200f, at.y, 0.01f);
                Assert.IsNull(go.GetComponent<Image>().sprite);
                Assert.AreEqual(0f, go.GetComponent<Image>().color.a);
                Assert.IsNotNull(go.GetComponent<UiModal>());
                Text body = go.transform.Find("Body").GetComponent<Text>();
                Assert.AreEqual(Color.black, body.color);
                Assert.AreEqual(TextAnchor.MiddleCenter, body.alignment);
                Assert.AreEqual(new Vector2(600, 17), body.rectTransform.sizeDelta / HudStageSpec.Scale);
                RectTransform ok = (RectTransform)go.transform.Find(ButtonsView.Yes), cancel = (RectTransform)go.transform.Find(ButtonsView.No);
                Assert.AreEqual(new Vector2(148, 36), ok.sizeDelta / HudStageSpec.Scale);
                Assert.AreEqual(new Vector2(134, 36), cancel.sizeDelta / HudStageSpec.Scale);
                Assert.AreEqual(386f - HudStageSpec.Width / 2, ok.anchoredPosition.x / HudStageSpec.Scale, 0.01f);
                Assert.AreEqual(554f - HudStageSpec.Width / 2, cancel.anchoredPosition.x / HudStageSpec.Scale, 0.01f);
                Assert.AreEqual(HudStageSpec.Height / 2 - 249f, ok.anchoredPosition.y / HudStageSpec.Scale, 0.01f);
                Assert.AreEqual(new Vector2(0.5f, 0.5f), frame.anchorMin);
                Assert.AreEqual(ButtonsView.Yes, ok.GetComponentInChildren<Text>().text);
                Assert.AreEqual(ButtonsView.No, cancel.GetComponentInChildren<Text>().text);
                Assert.IsNull(go.transform.Find("Title"));
                TestContext.WriteLine($"Unity preferredHeight of the body: {body.preferredHeight / HudStageSpec.Scale}");

                UiAskKeys keys = go.GetComponent<UiAskKeys>();
                Assert.IsFalse(keys.Focused);
                Assert.IsTrue(keys.OnYes);
                keys.Focus(false);
                Assert.AreEqual(keys.NoDown, cancel.GetComponent<Image>().sprite);
                keys.Focus(true);
                Assert.AreEqual(keys.YesDown, ok.GetComponent<Image>().sprite);
                Assert.AreEqual(keys.NoUp, cancel.GetComponent<Image>().sprite);
                keys.Focus(false);
                keys.Confirm();
                Assert.IsTrue(no);
                Assert.IsFalse(yes);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void EnterConfirmsOkByDefault()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var host = new GameObject("Host", typeof(RectTransform));
            ((RectTransform)host.transform).sizeDelta = new Vector2(HudStageSpec.Width, HudStageSpec.Height) * HudStageSpec.Scale;
            try
            {
                bool yes = false;
                GameObject go = UiKit.Ask(host.transform, ButtonsView.ConfirmBody, () => yes = true);
                go.GetComponent<UiAskKeys>().Confirm();
                Assert.IsTrue(yes);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        GameObject _host;
        BattleStage _stage;
        BattleController _ctl;
        OfflineBattleSource _src;

        void Open()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _host = new GameObject("Host", typeof(RectTransform));
            var look = new CharacterRecord { name = "test", level = 15, element = 1 };
            _src = new OfflineBattleSource { Seed = 7 };
            BattleStart start = null;
            _src.Started += s => start = s;
            _src.Challenge(BattlePoses.Target(), look);
            for (int i = 0; i < 1000 && start == null; i++) _src.Tick();
            var rng = new System.Random(7);
            _stage = new BattleStage(UiKit.Node(_host.transform, "Stage"), start, look, null, 1068, 500, BattleLayoutSpec.BoardScaleDefault, rng);
            _ctl = new BattleController(start, _src, _stage, rng);
            _ctl.Begin();
        }

        bool StepUntil(System.Func<bool> done, int max = 3000)
        {
            for (int i = 0; i < max; i++)
            {
                if (done()) return true;
                _ctl.Step();
                _ctl.Present(0);
            }
            return done();
        }

        [Test]
        public void ModeIsMineOnlyInOwnInputState()
        {
            Open();
            try
            {
                _ctl.Present(0);
                Assert.AreEqual(ButtonMode.Theirs, _stage.Buttons.Mode);
                Assert.IsTrue(StepUntil(() => _ctl.Flow.AcceptsInput));
                _ctl.Present(0);
                Assert.AreEqual(BattleState.Input, _ctl.Flow.State);
                Assert.AreEqual(0, _ctl.Flow.Side);
                Assert.AreEqual(ButtonMode.Mine, _stage.Buttons.Mode);
                Assert.IsTrue(_ctl.Flow.TryMove(Games.Core.Match3.Rules.LegalMoves(_ctl.Flow.Board)[0]));
                _ctl.Present(0);
                Assert.AreEqual(ButtonMode.Theirs, _stage.Buttons.Mode);
                Assert.IsTrue(StepUntil(() => _ctl.Flow.Side == 1 && _ctl.Flow.State == BattleState.Input));
                Assert.AreEqual(ButtonMode.Theirs, _stage.Buttons.Mode);
            }
            finally
            {
                Object.DestroyImmediate(_host);
            }
        }

        [Test]
        public void SurrenderTearsDownBeforeTellingTheSource()
        {
            Open();
            try
            {
                Assert.IsTrue(StepUntil(() => _ctl.Flow.AcceptsInput));
                bool sourceAliveAtLeave = false;
                int left = 0;
                _ctl.Left += () =>
                {
                    left++;
                    sourceAliveAtLeave = _src.Battle != null;
                };
                _ctl.Surrender();
                Assert.AreEqual(1, left);
                Assert.IsTrue(sourceAliveAtLeave);
                Assert.IsNull(_src.Battle);
                Assert.IsTrue(_ctl.HasLeft);
                _ctl.Present(0);
                Assert.AreEqual(ButtonMode.Off, _stage.Buttons.Mode);
                _ctl.Surrender();
                Assert.AreEqual(1, left);
            }
            finally
            {
                Object.DestroyImmediate(_host);
            }
        }

        [Test]
        public void SurrenderStaysEnabledDuringTheEndBanner()
        {
            Open();
            try
            {
                Assert.IsTrue(StepUntil(() => _ctl.Flow.AcceptsInput));
                _ctl.TakeEnd(true);
                _ctl.Present(0);
                Assert.IsTrue(ButtonBar.Enabled(ButtonsView.Surrender, _ctl.ButtonMode), "T: sqdk q ≠ 0 tới destroyall");
                _ctl.ShowEnd(true);
                _ctl.Present(0);
                Assert.IsTrue(_ctl.Finished);
                Assert.AreNotEqual(ButtonMode.Off, _ctl.ButtonMode);
                Assert.IsTrue(ButtonBar.Enabled(ButtonsView.Surrender, _ctl.ButtonMode));
            }
            finally
            {
                Object.DestroyImmediate(_host);
            }
        }
    }
}
