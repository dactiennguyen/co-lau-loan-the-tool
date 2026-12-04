using Games.Core.Common;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    public class HudInfoTests
    {
        [Test]
        public void Hp_lag_trail_restarts_when_the_shown_character_changes()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var info = new HudInfo((RectTransform)host.transform, () => { });
                Image lag = host.transform.Find("Info/HpLag").GetComponent<Image>();
                var a = new CharacterRecord { name = "A", level = 10 };
                var b = new CharacterRecord { name = "B", level = 10 };
                info.Show(a, null, 1000, 1000, 0, false);
                info.Show(b, null, 300, 1000, 0, false);
                Assert.IsFalse(lag.enabled, "người khác: không có vệt rơi từ thanh của A");
                info.Show(b, null, 100, 1000, 0, false);
                Assert.IsTrue(lag.enabled, "cùng người mất máu: có vệt");
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
