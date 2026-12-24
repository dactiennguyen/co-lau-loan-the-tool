using System.Linq;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Profile;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Spec = Games.UI.Specs.CharacterCreateSpec;
using SwatchSpec = Games.UI.Specs.HudProfileSpec.Look.Swatch;

namespace Games.Tests
{
    /// <summary>Màn Tạo nhân vật: khung kiểu cửa sổ Ngoại hình, đủ sáu hàng lựa chọn có mũi tên, dãy màu một dòng cuộn ngang.</summary>
    public class CharacterCreateScreenTests
    {
        GameObject _canvas;
        CharacterCreateScreen _screen;

        void Build(bool portrait = false)
        {
            Clean();
            StageSize.ScreenOverride = portrait ? new Vector2Int(1080, 2307) : new Vector2Int(2307, 1080);
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            // EditMode không chạy Awake: gắn tay phần của phiên mà màn đọc (bộ lựa chọn).
            GameApp app = _canvas.AddComponent<GameApp>();
            typeof(GameApp).GetProperty(nameof(GameApp.Services)).SetValue(app, new Services(null));
            _screen = new CharacterCreateScreen();
            _screen.Create(app, _canvas.transform);
            _screen.Root.gameObject.SetActive(true);
            _screen.OnShow();
        }

        [SetUp]
        public void SetUp() => LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode

        [TearDown]
        public void TearDown()
        {
            Clean();
            LogAssert.ignoreFailingMessages = false;
        }

        void Clean()
        {
            StageSize.ScreenOverride = null;
            if (_canvas != null) Object.DestroyImmediate(_canvas);
            _canvas = null;
        }

        Transform Row(int row) => _screen.Root.GetComponentsInChildren<Transform>(true).First(t => t.name == "Row " + row);
        static void Press(Transform t) => t.GetComponent<Button>().onClick.Invoke();
        static string TextIn(Transform row, string name) => row.Find(name).GetComponent<Text>().text;

        [Test]
        public void All_six_rows_are_offered_in_both_orientations()
        {
            CharacterOptionSet options = CharacterOptionSet.Default();
            foreach (bool portrait in new[] { false, true })
            {
                Build(portrait);
                for (int row = 0; row < CharacterOptionSet.Rows; row++)
                    Assert.AreEqual(CharacterOptionSpec.Titles[row], TextIn(Row(row), "Label"), "nhãn hàng " + row);

                // Giới tính, Hệ, Kiểu tóc, Khuôn mặt: tên lựa chọn giữa hai mũi tên; đang ở lựa chọn đầu nên chỉ có mũi phải.
                foreach (int row in new[] { CharacterOptionSet.Gender, CharacterOptionSet.Element, CharacterOptionSet.Hair, CharacterOptionSet.Face })
                {
                    Assert.AreEqual(options.Get(row, 0, CharacterChoice.Male).name, TextIn(Row(row), "Value"));
                    Assert.IsFalse(Row(row).Find("Prev").GetComponent<Image>().enabled, "hàng " + row);
                    Assert.IsTrue(Row(row).Find("Next").GetComponent<Image>().enabled, "hàng " + row);
                }
                Assert.IsNotNull(Row(CharacterOptionSet.Element).Find("Element"), "icon hệ trong hàng Hệ");
                // Màu tóc và Màu da: mỗi màu một ô, cũng có hai mũi tên.
                foreach (int row in new[] { CharacterOptionSet.HairColor, CharacterOptionSet.Skin })
                {
                    Assert.IsFalse(Row(row).Find("Prev").GetComponent<Image>().enabled, "hàng " + row);
                    Assert.IsTrue(Row(row).Find("Next").GetComponent<Image>().enabled, "hàng " + row);
                }
                Assert.AreEqual(options.Count(CharacterOptionSet.HairColor, CharacterChoice.Male), _screen.Swatches(CharacterOptionSet.HairColor).Count);
                Assert.AreEqual(options.Count(CharacterOptionSet.Skin, CharacterChoice.Male), _screen.Swatches(CharacterOptionSet.Skin).Count);
                Assert.AreEqual(AccountSpec.CharacterMax, _screen.NameInput.characterLimit);
                Assert.AreEqual(L.F("character.create.name_rule", ("min", AccountSpec.CharacterMin), ("max", AccountSpec.CharacterMax)),
                    _screen.Root.GetComponentsInChildren<Text>(true).First(t => t.name == "Rule").text);
            }
        }

        [Test]
        public void Hair_colours_sit_on_one_line_that_scrolls_and_follows_the_picked_colour()
        {
            foreach (bool portrait in new[] { false, true })
            {
                Build(portrait);
                LookRows.SwatchRow hair = _screen.Swatches(CharacterOptionSet.HairColor);
                Assert.IsNotNull(hair.Scroll, "15 màu không nằm vừa một dòng: phải cuộn được");
                Assert.IsTrue(hair.Scroll.horizontal);
                Assert.IsFalse(hair.Scroll.vertical);
                RectTransform content = hair.Scroll.content;
                int last = hair.Count - 1;
                float y = ((RectTransform)content.Find("Swatch 0")).anchoredPosition.y;
                for (int i = 1; i <= last; i++)
                    Assert.AreEqual(y, ((RectTransform)content.Find("Swatch " + i)).anchoredPosition.y, 0.01f, "ô " + i + " cùng dòng");
                Assert.AreEqual(SwatchSpec.StripWidth(hair.Count) * HudStageSpec.Scale, content.rect.width, 0.01f);
                CharacterChoice third = CharacterOptionSet.Default().Get(CharacterOptionSet.HairColor, 2, CharacterChoice.Male);
                Assert.AreEqual(UiColor.Of(LookSwatch.Fill(third.palette, true)), content.Find("Swatch 2/Fill").GetComponent<Image>().color);

                Assert.AreEqual(0, content.anchoredPosition.x, 0.01f, "mở màn: dãy ở đầu");
                Press(content.Find("Swatch 2"));
                Assert.AreEqual(2, _screen.Draft.Look.hairTint);
                Assert.AreEqual(0, content.anchoredPosition.x, 0.01f, "ô đang thấy trọn: không cuộn");
                Assert.IsTrue(content.Find("Swatch 2/Picked").GetComponent<Image>().enabled);
                Assert.IsFalse(content.Find("Swatch 0/Picked").GetComponent<Image>().enabled);
                Assert.AreEqual(third.name, TextIn(Row(CharacterOptionSet.HairColor), "Value"));

                // Màu cuối nằm ngoài khung: dãy cuộn tới hết, ô cuối sát mép phải.
                Assert.IsTrue(_screen.Pick(CharacterOptionSet.HairColor, last));
                float view = ((RectTransform)hair.Scroll.transform).rect.width;
                Assert.AreEqual(view - content.rect.width, content.anchoredPosition.x, 0.01f);
                Assert.IsTrue(_screen.Pick(CharacterOptionSet.HairColor, 0));
                Assert.AreEqual(0, content.anchoredPosition.x, 0.01f, "về màu đầu: dãy cuộn về đầu");

                // Mũi tên của hàng màu sang màu bên cạnh; ở màu cuối chỉ còn mũi trái.
                Transform row = Row(CharacterOptionSet.HairColor);
                Press(row.Find("Next"));
                Press(row.Find("Next"));
                Assert.AreEqual(2, _screen.Draft.Look.hairTint);
                Press(row.Find("Prev"));
                Assert.AreEqual(1, _screen.Draft.Look.hairTint);
                Assert.IsTrue(content.Find("Swatch 1/Picked").GetComponent<Image>().enabled);
                Assert.IsTrue(_screen.Pick(CharacterOptionSet.HairColor, last));
                Assert.IsTrue(row.Find("Prev").GetComponent<Image>().enabled);
                Assert.IsFalse(row.Find("Next").GetComponent<Image>().enabled);

                // Năm màu da nằm vừa một dòng: không cần cuộn.
                Assert.IsNull(_screen.Swatches(CharacterOptionSet.Skin).Scroll);
            }
        }

        [Test]
        public void Picking_changes_the_draft_and_gender_restarts_hair_and_face()
        {
            Build();
            CharacterOptionSet options = CharacterOptionSet.Default();
            Press(Row(CharacterOptionSet.Hair).Find("Next"));
            Press(Row(CharacterOptionSet.Face).Find("Next"));
            Press(Row(CharacterOptionSet.Face).Find("Next"));
            Press(Row(CharacterOptionSet.Element).Find("Next"));
            Press(Row(CharacterOptionSet.Element).Find("Next"));
            Assert.IsFalse(Row(CharacterOptionSet.Element).Find("Next").GetComponent<Image>().enabled, "ba hệ: tới hệ cuối");
            Press(Row(CharacterOptionSet.Skin).GetComponentsInChildren<Button>(true).First(b => b.name == "Swatch 3").transform);
            Appearance look = _screen.Draft.Look;
            Assert.AreEqual((0, 2, 1, 3, 0, 2), (look.gender, look.face, look.hair, look.skin, look.hairTint, look.element));
            Assert.IsTrue(Row(CharacterOptionSet.Face).Find("Prev").GetComponent<Image>().enabled);

            Press(Row(CharacterOptionSet.Gender).Find("Next"));
            Assert.AreEqual((1, 0, 0, 3, 2), (look.gender, look.face, look.hair, look.skin, look.element));
            Assert.AreEqual(options.Get(CharacterOptionSet.Hair, 0, CharacterChoice.Female).name, TextIn(Row(CharacterOptionSet.Hair), "Value"));
            Assert.AreEqual(options.Get(CharacterOptionSet.Face, 0, CharacterChoice.Female).name, TextIn(Row(CharacterOptionSet.Face), "Value"));
            Assert.IsFalse(Row(CharacterOptionSet.Face).Find("Prev").GetComponent<Image>().enabled);

            // Mở lại màn: mọi hàng về lựa chọn đầu, ô tên trống.
            _screen.NameInput.text = "TieuLong99";
            _screen.OnShow();
            Appearance fresh = _screen.Draft.Look;
            Assert.AreEqual((0, 0, 0, 0, 0, 0), (fresh.gender, fresh.face, fresh.hair, fresh.skin, fresh.hairTint, fresh.element));
            Assert.AreEqual("", _screen.NameInput.text);
        }

        [Test]
        public void The_frame_fits_the_stage_and_stays_clear_of_the_age_banner()
        {
            float bannerW = Spec.AgeBannerSize.x / HudStageSpec.Scale, bannerH = Spec.AgeBannerSize.y / HudStageSpec.Scale;
            // Ngang, màn dài (sân khấu cao 500): khung đặt giữa thì đè dải 18+, nên lùi xuống ngay dưới dải và vẫn nằm trong màn.
            var wide = new Spec.Plan(false);
            float centered = (HudStageSpec.MinHeight - wide.H) / 2;
            Assert.Less(centered, bannerH);
            foreach (int stageW in new[] { HudStageSpec.MinWidth, (int)HudStageSpec.Width })
            {
                Rect box = Spec.Box(wide, (stageW, HudStageSpec.MinHeight), false);
                Assert.LessOrEqual(wide.W, stageW);
                Assert.AreEqual(bannerH + Spec.BannerGap, box.y, 0.01f, "rộng " + stageW);
                Assert.LessOrEqual(box.yMax, HudStageSpec.MinHeight, "rộng " + stageW);
            }
            // Màn vuông hơn (4:3): sân khấu cao hơn 500, khung đặt giữa đã ở dưới dải nên không lùi.
            Assert.AreEqual(centered, Spec.Box(wide, (HudStageSpec.MinWidth, 720), false).y, 0.01f);
            // Màn đủ rộng cho dải nằm cạnh khung: khung ở giữa.
            int roomy = Mathf.CeilToInt(wide.W + 2 * bannerW);
            Assert.AreEqual(centered, Spec.Box(wide, (roomy, HudStageSpec.MinHeight), false).y, 0.01f);

            // Dọc: sân khấu rộng 500, cao từ 889; khung nằm dưới dải và trong màn.
            var tall = new Spec.Plan(true);
            foreach (int stageH in new[] { HudStageSpec.PortraitMinHeight, (int)HudStageSpec.Width })
            {
                Rect box = Spec.Box(tall, (HudStageSpec.PortraitMinWidth, stageH), true);
                Assert.LessOrEqual(tall.W, HudStageSpec.PortraitMinWidth);
                Assert.GreaterOrEqual(box.y, bannerH, "cao " + stageH);
                Assert.LessOrEqual(box.yMax, stageH, "cao " + stageH);
            }

            // Icon hệ: sát bên trái tên hệ, tên nằm giữa phần bên phải nhãn, icon giữa chiều cao hàng.
            Rect icon = Spec.ElementIconIn(380, 30);
            float middle = HudProfileSpec.Look.LabelW + (380 - HudProfileSpec.Look.LabelW) / 2;
            Assert.AreEqual(middle - 15 - Spec.ElementIconGap, icon.xMax, 0.01f);
            Assert.AreEqual(HudProfileSpec.Look.RowH / 2, icon.center.y, 0.01f);

            // Các phần xếp từ trên xuống không chồng nhau, nút nằm dưới hàng cuối.
            foreach (bool portrait in new[] { false, true })
            {
                var plan = new Spec.Plan(portrait);
                Rect[] column = { plan.Name, plan.Rule, plan.Gender, plan.Element, plan.Hair, plan.HairColor, plan.Face, plan.Skin };
                for (int i = 1; i < column.Length; i++) Assert.GreaterOrEqual(column[i].y, column[i - 1].yMax, "phần " + i);
                Assert.GreaterOrEqual(plan.ButtonY, plan.Skin.yMax);
                Assert.LessOrEqual(plan.Skin.xMax, plan.W);
                if (portrait) Assert.GreaterOrEqual(plan.Gender.y, plan.Preview.yMax);
                else Assert.LessOrEqual(plan.Preview.xMax, plan.Name.x);
            }
        }
    }
}
