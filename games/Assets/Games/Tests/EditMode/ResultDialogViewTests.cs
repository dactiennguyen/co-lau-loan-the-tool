using System;
using Games.Core.Battle;
using Games.Core.World;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    public class ResultDialogViewTests
    {
        [Test]
        public void Result_dialog_steps_its_model_once_per_shared_clock_step()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var view = new ResultDialogView(host.transform, new BattleReward { Now = new ResultStats { Hp = 1, HpMax = 2, PointsMax = 4 } }, 1068, 500, true);
                float[] dt = { 0.016f, 0.016f, 0.016f, 0.04f, 0.08f, 0.12f, 0.2f, 0.3f, 1.0f, 0f, -0.01f, 0.039f };
                float now = 0;
                int total = 0;
                foreach (float d in dt)
                {
                    now += d;
                    GameTicker.Main.Advance(d, now);
                    total += GameTicker.Main.Steps;
                    Assert.LessOrEqual(GameTicker.Main.Steps, 2, "sqes.a: tối đa 2 bước mỗi khung");
                    Assert.AreEqual(total, view.Model.StepCount, "sqdn.h mỗi bước của sqla.l");
                }
                Assert.Greater(total, 0);
                view.Close();
                GameTicker.Main.Advance(0.08f, now + 0.08f);
                Assert.AreEqual(total, view.Model.StepCount, "đóng hộp thì thôi bước");
            }
            finally
            {
                Object.DestroyImmediate(host);
                GameTicker.Main.MapTicks.Reset();
            }
        }

        static BattleReward Reward() => new BattleReward { Now = new ResultStats { Hp = 1, HpMax = 2, PointsMax = 4 } };

        [Test]
        public void A_new_result_dialog_closes_the_one_still_open()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                int before = GameTicker.Main.Count(TickPhase.Fx);
                ResultDialogView first = ResultDialogView.Open(host.transform, Reward());
                ResultDialogView second = ResultDialogView.Open(host.transform, Reward());
                Assert.AreSame(second, ResultDialogView.Shown);
                Assert.IsTrue(first.Root == null, "hộp cũ đã huỷ");
                Assert.AreEqual(before + 1, GameTicker.Main.Count(TickPhase.Fx), "chỉ một bộ nghe tick");
                ResultDialogView.CloseShown();
                Assert.IsNull(ResultDialogView.Shown);
                Assert.AreEqual(before, GameTicker.Main.Count(TickPhase.Fx));
                Assert.AreEqual(0, host.transform.childCount);
            }
            finally
            {
                ResultDialogView.CloseShown();
                Object.DestroyImmediate(host);
            }
        }

        public class ZeroMaximum
        {
            static BattleReward Reward(long hpMax = 2, long pointsMax = 4) =>
                new BattleReward { Won = true, Exp = 80, Money = 40, Bonus = 20, Now = new ResultStats { Hp = 1, HpMax = hpMax, PointsMax = pointsMax } };

            static string[] Visible(ResultDialogView v)
            {
                var names = new System.Collections.Generic.List<string>();
                foreach (Transform c in v.Root)
                    if (c.gameObject.activeSelf && !c.name.StartsWith("Spark", StringComparison.Ordinal) && !c.name.StartsWith("Stamp", StringComparison.Ordinal)) names.Add(c.name);
                    else if (c.gameObject.activeSelf && c.name.StartsWith("Stamp", StringComparison.Ordinal) && !names.Contains("Stamp")) names.Add("Stamp");
                return names.ToArray();
            }

            [Test]
            public void Zero_max_stops_the_draw_where_the_division_throws()
            {
                var host = new GameObject("Host", typeof(RectTransform));
                try
                {
                    var hp = new ResultDialogView(host.transform, Reward(hpMax: 0), 1068, 500, false);
                    Assert.AreEqual(new[] { "Frame", "Stamp", "Level", "Hp Trough" }, Visible(hp), "0xa830a4: sau rãnh HP");
                    hp.Close();
                    var points = new ResultDialogView(host.transform, Reward(pointsMax: 0), 1068, 500, false);
                    string[] shown = Visible(points);
                    Assert.AreEqual("Points Icon", shown[shown.Length - 1], "0xa8ed40: trước thanh 3");
                    CollectionAssert.DoesNotContain(shown, "Points Fill");
                    CollectionAssert.DoesNotContain(shown, "Exp Gain");
                    points.Close();
                    var negative = new ResultDialogView(host.transform, Reward(pointsMax: -5), 1068, 500, false);
                    CollectionAssert.Contains(Visible(negative), "Bonus Gain");
                    Assert.AreEqual("0/-5", negative.Root.Find("Points Text").GetComponent<Text>().text, "O < 0: chữ ab/O vẫn vẽ (0xa926c8)");
                    negative.Close();
                }
                finally { Object.DestroyImmediate(host); }
            }
        }
    }
}
