using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Profile;
using Games.Core.Shop;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Hai mục Đổi tên, Ngoại hình trong menu và hai cửa sổ của chúng.</summary>
    public class ProfileWindowsTests
    {
        sealed class FakeProfile : IProfileService
        {
            public readonly List<string> Sent = new List<string>();
            public int Asks;
            public ProfileInfo Info { get; set; }
            public bool Waiting { get; set; }
            public bool Asking => Info == null;
            public int Cancels;
            public void Cancel()
            {
                Cancels++;
                Waiting = false;
            }
            public event Action InfoChanged;
            public event Action<ProfileDone> Done;

            public bool Ask()
            {
                Asks++;
                Info = null;
                return true;
            }

            public bool Rename(string name)
            {
                Sent.Add("rename " + name);
                return Waiting = true;
            }

            public bool Look(Appearance look)
            {
                Sent.Add($"look {look.face} {look.hair} {look.skin} {look.hairTint}");
                return Waiting = true;
            }

            public void Answer(ProfileInfo info)
            {
                Info = info;
                InfoChanged?.Invoke();
            }

            public void Finish(ProfileDone done)
            {
                Waiting = false;
                Done?.Invoke(done);
            }
        }

        GameObject _canvas;
        WorldHud _hud;
        FakeProfile _profile;
        CharacterRecord _character;

        static ProfileInfo Prices(ShopCurrency currency = ShopCurrency.Kim, bool on = true) => new ProfileInfo
            { RenameOn = on, RenameCurrency = currency, RenamePrice = 100, LookOn = on, LookCurrency = currency, LookPrice = 50 };

        void Build(bool portrait = false)
        {
            StageSize.ScreenOverride = portrait ? new Vector2Int(1080, 2307) : new Vector2Int(2307, 1080);
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _profile = new FakeProfile();
            _hud = new WorldHud((RectTransform)root.transform, null) { Profile = _profile };
            _character = new CharacterRecord
            {
                name = "TenCu01", element = (int)Element.Fire, level = 40,
                appearance = new Appearance { gender = 1, face = 2, hair = 1, skin = 3, hairTint = 5, element = 0 },
            };
            _hud.Show(_character, null);
            _hud.State.Money.Kim = 1000;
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
            UiTimedWait.Hide();
            StageSize.ScreenOverride = null;
            if (_canvas != null) UnityEngine.Object.DestroyImmediate(_canvas);
            _canvas = null;
        }

        Transform Find(string name) => _canvas.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        Text TextOf(string name) => Find(name).GetComponent<Text>();
        Button ButtonOf(string name) => Find(name).GetComponent<Button>();
        void Press(string name) => ButtonOf(name).onClick.Invoke();
        /// <summary>Chỗ ô (ảnh) tên <paramref name="name"/> trong menu đang mở; nhãn nhóm "Nhân vật" và nút "Bảo điển" của HUD trùng tên nên chỉ
        /// tìm ảnh trong cửa sổ.</summary>
        Vector2 At(string name) =>
            ((RectTransform)_hud.Windows.CurrentRoot.GetComponentsInChildren<Image>(true).First(i => i.name == name).transform).anchoredPosition;

        /// <summary>Đồng ý ở hộp hỏi; hộp gọi Destroy, EditMode báo lỗi đó.</summary>
        void Yes()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Destroy may not be called"));
            Press(DialogSpec.Ask.Yes);
        }

        [Test]
        public void The_menu_shows_rename_and_look_after_quests_and_wraps_the_character_group()
        {
            foreach (bool portrait in new[] { false, true })
            {
                Build(portrait);
                _hud.Open("menu");
                float step = HudFrameSpec.Menu.ColumnStep * HudStageSpec.Scale, row = HudFrameSpec.Menu.RowStep * HudStageSpec.Scale;
                Vector2 quests = At(L.T("menu.item.quests")), rename = At(L.T("menu.item.rename")), look = At(L.T("menu.item.look"));
                Assert.AreEqual(quests.x + step, rename.x, 0.01f, "Đổi tên ngay sau Nhiệm vụ");
                Assert.AreEqual(quests.y, rename.y, 0.01f);
                Assert.AreEqual(At(L.T("menu.item.character")).x, look.x, 0.01f, "mục thứ 5 xuống hàng hai, cột đầu");
                Assert.AreEqual(rename.y - row, look.y, 0.01f);
                Assert.AreEqual(look.x + step, At(L.T("menu.item.bao_dien")).x, 0.01f);
                Assert.AreEqual(look.y, At(L.T("menu.item.bao_dien")).y, 0.01f);
                Assert.AreEqual(rename.y - row - HudFrameSpec.Menu.GroupStep * HudStageSpec.Scale, At(L.T("menu.item.friends")).y, 0.01f,
                    "nhóm sau dời xuống đúng một hàng");
                Press(L.T("menu.item.look"));
                Assert.AreEqual(LookWindow.Name, _hud.Windows.Current);
                Clean();
            }
            Assert.AreEqual((1, 1, 2, 2), (MenuWindow.RowsOf(0), MenuWindow.RowsOf(4), MenuWindow.RowsOf(5), MenuWindow.RowsOf(8)), "lưới 4 cột");
            Assert.AreEqual(HudFrameSpec.Menu.Portrait.Content + HudFrameSpec.Menu.RowStep, HudFrameSpec.Menu.Portrait.ContentOf(4, 5), 0.01f,
                "dọc: khung cao thêm một hàng");
        }

        [Test]
        public void Rename_waits_for_the_price_checks_locally_asks_once_then_sends_and_closes_when_done()
        {
            Build();
            _hud.Open("menu");
            Press(L.T("menu.item.rename"));
            Assert.AreEqual(RenameWindow.Name, _hud.Windows.Current);
            Assert.AreEqual(1, _profile.Asks, "mở là hỏi giá");
            RenameWindow w = _hud.Windows.RenameView;
            Assert.AreEqual(L.T("common.text.loading"), w.StatusText.text);
            Assert.IsFalse(w.SendButton.interactable);
            Assert.AreEqual(L.F("profile.rename.current", ("name", "TenCu01")), TextOf("Current").text);

            _profile.Answer(Prices());
            _hud.ProfileUpdated();
            Assert.IsTrue(w.SendButton.interactable);
            Assert.AreEqual(("100", "1.000"), (TextOf("Price").text, TextOf("Have").text), "số tiền không kèm tên loại tiền: loại tiền là icon");
            Assert.AreEqual(ShopCurrency.Kim, w.PriceLine.Currency);
            Assert.AreEqual(ShopCurrency.Kim, w.HaveLine.Currency);
            Assert.IsTrue(w.PriceLine.Icon.enabled && w.HaveLine.Icon.enabled);
            Assert.AreEqual(ProfileParts.PriceInk, TextOf("Price").color);
            var icon = (RectTransform)w.PriceLine.Icon.transform;
            var value = (RectTransform)TextOf("Price").transform;
            Assert.AreEqual(HudProfileSpec.Money.IconGap * HudStageSpec.Scale, icon.anchoredPosition.x - (value.anchoredPosition.x + value.sizeDelta.x), 0.01f,
                "số kết thúc cách icon 4");

            Assert.AreEqual('\0', w.Field.onValidateInput("", 0, 'ê'), "chỉ chữ không dấu và số");
            Assert.AreEqual('a', w.Field.onValidateInput("", 0, 'a'));
            Assert.AreEqual(AccountSpec.CharacterMax, w.Field.characterLimit);

            w.Field.text = "Ab1";
            Press(L.T("profile.rename.button"));
            Assert.AreEqual(ProfileErrorText.Of(ProfileError.NameLength), w.StatusText.text);
            Assert.IsNull(Find("Ask"), "chưa hỏi xác nhận khi tên sai");
            w.Field.text = "TenCu01";
            Press(L.T("profile.rename.button"));
            Assert.AreEqual(ProfileErrorText.Of(ProfileError.SameName), w.StatusText.text);

            w.Field.text = "TenMoi01";
            Assert.AreEqual("", w.StatusText.text, "gõ lại thì bỏ câu lỗi");
            Press(L.T("profile.rename.button"));
            Assert.AreEqual(L.F("profile.rename.ask", ("name", "TenMoi01"), ("price", "100"), ("currency", L.T("common.currency.kim"))),
                Find("Ask").Find("Body").GetComponent<Text>().text);
            Assert.IsEmpty(_profile.Sent, "chỉ gửi sau khi đồng ý");
            Yes();
            CollectionAssert.AreEqual(new[] { "rename TenMoi01" }, _profile.Sent);
            Assert.AreEqual(RenameWindow.Name, _hud.Windows.Current, "chờ server: cửa sổ còn mở (bị từ chối thì sửa tên tiếp)");

            _profile.Finish(new ProfileDone { Action = ProfileAction.Rename, Name = "TenMoi01", Appearance = new byte[] { 1, 2, 1, 3, 5, 0 } });
            _hud.ProfileChanged(new ProfileDone { Action = ProfileAction.Rename, Name = "TenMoi01", Appearance = new byte[] { 1, 2, 1, 3, 5, 0 } });
            Assert.IsNull(_hud.Windows.Current);
            Assert.AreEqual("TenMoi01", _character.name);
        }

        [Test]
        public void Rename_with_a_xu_lock_price_shows_and_checks_the_xu_lock_balance()
        {
            Build();
            _hud.State.Money.XuLock = 99;
            _hud.Open("rename");
            _profile.Answer(Prices(ShopCurrency.XuLock));
            _hud.ProfileUpdated();
            Assert.AreEqual(("100", "99"), (TextOf("Price").text, TextOf("Have").text));
            Assert.AreEqual(ShopCurrency.XuLock, _hud.Windows.RenameView.PriceLine.Currency);
            Assert.AreEqual(ShopCurrency.XuLock, _hud.Windows.RenameView.HaveLine.Currency);
            Assert.AreEqual(ProfileParts.ErrorInk, TextOf("Have").color, "thiếu tiền: dòng tiền đỏ");
            _hud.Windows.RenameView.Field.text = "TenMoi01";
            Press(L.T("profile.rename.button"));
            Assert.AreEqual(ProfileErrorText.Of(ProfileError.NotEnoughXuLock), _hud.Windows.RenameView.StatusText.text, "đủ Kim nhưng thiếu Xu khóa");
            Assert.IsNull(Find("Ask"));

            _hud.State.Money.XuLock = 100;
            _hud.ProfileUpdated();
            Press(L.T("profile.rename.button"));
            Assert.AreEqual(L.F("profile.rename.ask", ("name", "TenMoi01"), ("price", "100"), ("currency", L.T("common.currency.xu_locked"))),
                Find("Ask").Find("Body").GetComponent<Text>().text);
        }

        [Test]
        public void A_feature_turned_off_disables_the_button()
        {
            Build();
            _hud.Open("rename");
            _profile.Answer(Prices(on: false));
            _hud.ProfileUpdated();
            Assert.AreEqual(L.T("profile.error.off"), _hud.Windows.RenameView.StatusText.text);
            Assert.IsFalse(_hud.Windows.RenameView.SendButton.interactable);
            _hud.Open("look");
            _profile.Answer(Prices(on: false));
            _hud.ProfileUpdated();
            Assert.AreEqual(L.T("profile.error.off"), _hud.Windows.LookView.StatusText.text);
            Assert.IsFalse(_hud.Windows.LookView.SaveButton.interactable);
        }

        [Test]
        public void Offline_both_windows_say_not_connected()
        {
            Build();
            _hud.Profile = null;
            _hud.Open("look");
            Assert.AreEqual(L.T("common.error.not_connected"), _hud.Windows.LookView.StatusText.text);
            Assert.IsFalse(_hud.Windows.LookView.SaveButton.interactable);
        }

        [Test]
        public void Look_save_needs_a_change_default_goes_back_and_gender_element_stay()
        {
            foreach (bool portrait in new[] { false, true })
            {
                Build(portrait);
                _hud.Open("look");
                _profile.Answer(Prices());
                _hud.ProfileUpdated();
                LookWindow w = _hud.Windows.LookView;
                Assert.IsFalse(w.SaveButton.interactable, "chưa đổi gì");
                Assert.IsFalse(w.ResetButton.interactable);
                foreach ((int row, string key) in new[] { (CharacterOptionSet.Hair, "hair"), (CharacterOptionSet.HairColor, "hair_color"),
                             (CharacterOptionSet.Face, "face"), (CharacterOptionSet.Skin, "skin") })
                    Assert.AreEqual(L.T("profile.look.row." + key), Find("Row " + row).Find("Label").GetComponent<Text>().text);

                Transform skin = Find("Row " + CharacterOptionSet.Skin);
                Image[] rings = Enumerable.Range(0, 5).Select(i => skin.Find("Swatch " + i).Find("Picked").GetComponent<Image>()).ToArray();
                Assert.IsNull(skin.Find("Swatch 5"), "năm màu da: năm ô");
                CollectionAssert.AreEqual(new[] { false, false, false, true, false }, rings.Select(r => r.enabled).ToArray(), "vành vàng ở màu đang dùng");
                CharacterChoice first = CharacterOptionSet.Default().Get(CharacterOptionSet.Skin, 0, CharacterChoice.Female);
                Assert.AreEqual(UiColor.Of(LookSwatch.Fill(first.palette, false)), skin.Find("Swatch 0").Find("Fill").GetComponent<Image>().color);
                // Dãy màu tóc xuống dòng theo bề rộng cột: ngang 6 ô một hàng, dọc 7.
                Transform hairColors = Find("Row " + CharacterOptionSet.HairColor);
                int columns = portrait ? 7 : 6;
                Assert.AreEqual(((RectTransform)hairColors.Find("Swatch 0")).anchoredPosition.x, ((RectTransform)hairColors.Find("Swatch " + columns)).anchoredPosition.x, 0.01f);
                Assert.Less(((RectTransform)hairColors.Find("Swatch " + columns)).anchoredPosition.y, ((RectTransform)hairColors.Find("Swatch 0")).anchoredPosition.y);
                Assert.IsNull(hairColors.Find("Next"), "hàng màu không còn mũi tên");
                skin.Find("Swatch 4").GetComponent<Button>().onClick.Invoke();
                Assert.IsTrue(w.Draft.Changed);
                Assert.IsTrue(w.SaveButton.interactable);
                Assert.IsTrue(w.ResetButton.interactable);
                Assert.AreEqual((1, 0), (w.Draft.Current.gender, w.Draft.Current.element));
                Assert.AreEqual(CharacterOptionSet.Default().Get(CharacterOptionSet.Skin, 4, CharacterChoice.Female).name, skin.Find("Value").GetComponent<Text>().text);
                CollectionAssert.AreEqual(new[] { false, false, false, false, true }, rings.Select(r => r.enabled).ToArray());
                skin.Find("Swatch 4").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(4, w.Draft.Index(CharacterOptionSet.Skin), "bấm lại ô đang chọn: không đổi");
                Assert.AreEqual(ShopCurrency.Kim, w.PriceLine.Currency);
                Assert.AreEqual("50", TextOf("Price").text);

                Press(L.T("profile.look.default"));
                Assert.IsFalse(w.Draft.Changed);
                Assert.IsFalse(w.SaveButton.interactable);

                Find("Row " + CharacterOptionSet.Face).Find("Prev").GetComponent<Button>().onClick.Invoke();
                Press(L.T("profile.look.save"));
                Assert.AreEqual(L.F("profile.look.ask", ("price", "50"), ("currency", L.T("common.currency.kim"))),
                    Find("Ask").Find("Body").GetComponent<Text>().text);
                Yes();
                CollectionAssert.AreEqual(new[] { "look 1 1 3 5" }, _profile.Sent);

                _hud.ProfileChanged(new ProfileDone { Action = ProfileAction.Look, Name = "TenCu01", Appearance = new byte[] { 1, 1, 1, 3, 5, 0 } });
                Assert.IsNull(_hud.Windows.Current);
                Assert.AreEqual(1, _character.appearance.face);
                Clean();
            }
        }
    }
}
