using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class GameAppTests
    {
        [Test]
        public void Session_end_resets_map_auto_and_closes_the_result_dialog()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                ResultDialogView.Open(host.transform, new BattleReward { Now = new ResultStats { Hp = 1, HpMax = 2, PointsMax = 4 } });
                var farm = new AutoFarmController(new FakeAutoTransport());
                farm.TargetMob = 7;
                farm.Play.PotionsTaken = 1;
                GameApp.EndSession(farm, 4321);
                Assert.AreEqual((BattleFlowSpec.AutoStop.NoTarget, 4321L), (farm.TargetMob, farm.StoppedAtMs), "com.f.sqa.v() 0x24c25c4 → sqb.reset()");
                Assert.AreEqual(0, farm.Play.PotionsTaken);
                Assert.IsNull(ResultDialogView.Shown, "hộp của nhân vật trước không còn");
                Assert.IsNull(host.transform.Find("Result Dialog"));
            }
            finally
            {
                ResultDialogView.CloseShown();
                Object.DestroyImmediate(host);
            }
        }
    }
}
