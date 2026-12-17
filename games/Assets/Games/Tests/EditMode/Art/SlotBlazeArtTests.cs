using System.Linq;
using Games.Core.Art;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests.Art
{
    public class SlotBlazeArtTests
    {
        RectTransform _cell;

        [SetUp]
        public void SetUp() => _cell = new GameObject("Cell", typeof(RectTransform)).GetComponent<RectTransform>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_cell.gameObject);

        [Test]
        public void Every_level_from_17_to_20_has_one_frame_per_step()
        {
            for (int plus = 17; plus <= 20; plus++)
            {
                Sprite[] frames = SlotBlazeArt.Frames(plus);
                Assert.NotNull(frames, $"thiếu Resources/SlotBlaze/{plus}.png (design/slot-fx/bake.py)");
                Assert.AreEqual(SlotFxSpec.Steps, frames.Length);
                float side = HudItemInfoSpec.Fx.BlazeSize * 2;
                foreach (Sprite f in frames) Assert.AreEqual(new Vector2(side, side), f.rect.size, f.name);
                Assert.AreEqual(new Vector2(0, frames[0].texture.height - side), frames[0].rect.position, "khung đầu ở góc trên-trái tấm");
            }
            Assert.IsNull(SlotBlazeArt.Frames(16));
            Assert.AreSame(SlotBlazeArt.Frames(20), SlotBlazeArt.Frames(21));
        }

        [Test]
        public void A_slot_above_16_draws_only_its_own_border()
        {
            ItemSlotFx.Attach(_cell, 20, 0, 1);
            Image img = _cell.GetComponentsInChildren<Image>().Single();
            Assert.AreEqual(new Vector2(HudItemInfoSpec.Fx.BlazeSize, HudItemInfoSpec.Fx.BlazeSize) * HudStageSpec.Scale, img.rectTransform.sizeDelta);
            Assert.IsFalse(img.raycastTarget, "viền tràn ra ngoài ô, không được ăn cú chạm của ô bên cạnh");
            CollectionAssert.Contains(SlotBlazeArt.Frames(20), img.sprite);
        }

        [Test]
        public void The_level_up_flash_uses_the_new_border()
        {
            SmithFlashFx.Attach(_cell, 19, 20, GameClock.UnscaledTime, HudItemInfoSpec.Slot.Base);
            Image[] layers = _cell.GetComponentsInChildren<Image>();
            Assert.AreEqual(2, layers.Length);
            foreach (Image layer in layers) Assert.AreSame(SlotBlazeArt.Frames(20)[0], layer.sprite);
        }

        [Test]
        public void Graded_text_keeps_its_outline_colour()
        {
            Text t = UiKit.Txt(_cell, "Plus", "+20", TextStyle.Heading(14, Color.white, TextAnchor.LowerRight).Graded(Color.red).Outlined(1, Color.blue), 0, 0, 48, 17);
            Component[] effects = t.GetComponents<BaseMeshEffect>();
            Assert.IsInstanceOf<TextGradient>(effects[0], "chuyển màu chạy trước viền");
            Assert.IsInstanceOf<Outline>(effects[1]);

            using var vh = new VertexHelper();
            vh.AddVert(new Vector3(0, 0), Color.white, Vector2.zero);
            vh.AddVert(new Vector3(0, 10), Color.white, Vector2.zero);
            vh.AddVert(new Vector3(5, 5), Color.white, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            ((TextGradient)effects[0]).ModifyMesh(vh);
            var v = new UIVertex();
            vh.PopulateUIVertex(ref v, 0);
            Assert.AreEqual((Color32)Color.red, v.color);
            vh.PopulateUIVertex(ref v, 1);
            Assert.AreEqual((Color32)Color.white, v.color);
        }
    }
}
