using System;
using System.Linq;
using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    public class DayNightTests
    {
        [Test]
        public void Backdrop_tint_follows_the_clock_like_sqst_and_sqks()
        {
            Assert.AreEqual(DayNight.Day, DayNight.Period(6));
            Assert.AreEqual(DayNight.Day, DayNight.Period(18));
            Assert.AreEqual(DayNight.Dusk, DayNight.Period(19));
            Assert.AreEqual(DayNight.Dusk, DayNight.Period(21));
            Assert.AreEqual(DayNight.Night, DayNight.Period(22));
            Assert.AreEqual(DayNight.Night, DayNight.Period(0));
            Assert.AreEqual(DayNight.Night, DayNight.Period(5));
            Assert.AreEqual(-1, DayNight.BackdropTint(12));
            Assert.AreEqual(0xFFD4B4, DayNight.BackdropTint(20));
            Assert.AreEqual(0x4D619E, DayNight.BackdropTint(23));
            Assert.AreEqual(0x7F7F7F, DayNight.Tint(-50));
            Assert.AreEqual(46, 153 * 0x4D / 255);
            Assert.AreEqual(56, 149 * 0x61 / 255);
            Assert.AreEqual(112, 181 * 0x9E / 255);
        }

        [Test]
        public void Hour_is_vietnam_time_and_the_setting_and_asset_tier_gate_the_tint()
        {
            Assert.AreEqual(7, DayNight.Hour(0));
            Assert.AreEqual(0, DayNight.Hour(17 * 3600000L));
            Assert.AreEqual(22, DayNight.Hour(new DateTimeOffset(2026, 11, 30, 15, 58, 0, TimeSpan.Zero).ToUnixTimeMilliseconds()));
            Assert.AreEqual("07:00", DayNight.HourMinute(0));
            Assert.AreEqual("23:59", DayNight.HourMinute(17 * 3600000L - 1));
            Assert.AreEqual("00:00", DayNight.HourMinute(17 * 3600000L), "qua nửa đêm giờ Việt Nam");
            Assert.AreEqual(DayNight.Dusk, DayNight.Period(2, 12));
            Assert.AreEqual(DayNight.Night, DayNight.Period(DayNight.Auto, 23));
            Assert.AreEqual(DayNight.Day, DayNight.Period(4, 12));
            CollectionAssert.AreEqual(new[] { false, true, true, false, true, false }, Enumerable.Range(0, 6).Select(DayNight.Enabled).ToArray());
            Assert.IsFalse(DayNight.Enabled(-1));
            long night = new DateTimeOffset(2026, 11, 30, 16, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
            Assert.AreEqual(0x4D619E, DayNight.BackdropTint(night, DayNight.Auto, true));
            Assert.AreEqual(-1, DayNight.BackdropTint(night, DayNight.Day, true));
            Assert.AreEqual(-1, DayNight.BackdropTint(night, DayNight.Auto, false));
        }
    }
}
