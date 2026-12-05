using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>
    /// Màn đen lúc đổi cảnh (docs/app/map-swap.md): <c>sqir.s()</c> ẩn nhóm chơi <c>sqlf.p</c>; khung nhân vật và thẻ mục tiêu vẽ
    /// trong cảnh nên cũng mất; cảnh mới (<c>sqir.r()</c>) hiện lại, theo mục tiêu của cảnh mới.
    /// </summary>
    public class WorldHudSceneTests
    {
        GameObject _canvas;
        WorldHud _hud;
        Transform _root;

        [SetUp]
        public void SetUp()
        {
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _root = root.transform;
            _hud = new WorldHud((RectTransform)root.transform, null);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_canvas);

        GameObject Card()
        {
            foreach (Transform t in _root.GetComponentsInChildren<Transform>(true))
                if (t.name == "TargetCard") return t.gameObject;
            return null;
        }

        [Test]
        public void Blank_hides_play_group_and_target_card_and_shows_them_back()
        {
            _hud.ShowTarget("Gà Điên");
            Assert.IsTrue(Card().activeSelf);
            Assert.IsTrue(_hud.PlayVisible);

            _hud.SetSceneVisible(false);
            Assert.IsTrue(_hud.SceneHidden);
            Assert.IsFalse(_hud.PlayVisible);
            Assert.IsFalse(Card().activeSelf);

            _hud.SetSceneVisible(true);
            Assert.IsFalse(_hud.SceneHidden);
            Assert.IsTrue(_hud.PlayVisible);
            Assert.IsTrue(Card().activeSelf);
        }

        [Test]
        public void Target_cleared_during_the_blank_stays_hidden_in_the_new_scene()
        {
            _hud.ShowTarget("Gà Điên");
            _hud.SetSceneVisible(false);
            _hud.ShowTarget("");
            Assert.IsFalse(Card().activeSelf, "màn đen: không hiện thẻ nào");
            _hud.SetSceneVisible(true);
            Assert.IsFalse(Card().activeSelf, "cảnh mới không có mục tiêu thì không hiện thẻ cũ");
        }

        [Test]
        public void Target_set_during_the_blank_shows_only_after_it()
        {
            _hud.SetSceneVisible(false);
            _hud.ShowTarget("Heo Mọi");
            Assert.IsFalse(Card().activeSelf);
            _hud.SetSceneVisible(true);
            Assert.IsTrue(Card().activeSelf);
        }
    }
}
