using NUnit.Framework;
using Detail = Games.UI.Specs.HudMarketSpec.Detail;

namespace Games.Tests
{
    public class MarketWindowTests
    {
        static void Near(float want, float got, string what) => Assert.AreEqual(want, got, 0.05f, what);

        [Test]
        public void Market_detail_box_and_labels_follow_sqb()
        {
            CollectionAssert.AreEqual(new[] { "Giá bán", "Thời gian còn", "Người bán" }, Detail.Labels);
            Near(76, 3 * (Detail.Line + Detail.LineGap) + Detail.BoxPad + Detail.BoxBottom, "khung 3 dòng (b7: 76)");
            Near(54, 2 * (Detail.Line + Detail.LineGap) + Detail.BoxPad + Detail.BoxBottom, "khung 2 dòng (b7: 54)");
            Near(57, Detail.Cell + Detail.SepGap + Detail.SepH + Detail.BoxGap, "đỉnh khung (a1: 400 − 343)");
            Near(126, Detail.BoxPad + Detail.LabelW, "cột giá trị (b7: x + 126)");
        }
    }
}
