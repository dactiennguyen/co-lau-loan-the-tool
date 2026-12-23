using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ChainFx = Games.Core.Battle.Presentation.SkillFxSpec.Chain;

namespace Games.UI.Screens
{
    sealed class LegacyImages
    {
        readonly RectTransform _root;
        readonly List<Image> _pool = new List<Image>();
        int _used;

        public LegacyImages(Transform parent, string name)
        {
            _root = UiKit.Node(parent, name);
        }

        public RectTransform Root => _root;

        public void Begin() => _used = 0;

        public void End()
        {
            for (int i = _used; i < _pool.Count; i++) _pool[i].gameObject.SetActive(false);
        }

        public static (float x, float y) TopLeft(float x, float y, int w, int h, int anchor)
        {
            if ((anchor & FxAction.HCenter) != 0) x -= w >> 1;
            else if ((anchor & FxAction.Right) != 0) x -= w;
            if ((anchor & FxAction.VCenter) != 0) y -= h >> 1;
            else if ((anchor & FxAction.Bottom) != 0) y -= h;
            return (x, y);
        }

        public static (float x, float y) VisibleTopLeft(float x, float y, int w, int h, int anchor, bool turned)
        {
            (float left, float top) = TopLeft(x, y, w, h, anchor);
            return turned ? (left + w - h, top) : (left, top);
        }

        public void Draw(string key, Rect region, int transform, float x, float y, int anchor)
        {
            bool turned = transform == ChainFx.TransRot90;
            float tw = turned ? region.height : region.width, th = turned ? region.width : region.height;
            (float left, float top) = VisibleTopLeft(x, y, (int)region.width, (int)region.height, anchor, turned);
            Image img = Next();
            Sprite s = BattleArt.Load() != null ? BattleArt.Load().Region(key, region) : null;
            img.sprite = s;
            img.color = s != null ? Color.white : Color.clear;
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = new Vector2(region.width, region.height) * HudStageSpec.Scale;
            rt.anchoredPosition = new Vector2(left + tw / 2, -(top + th / 2)) * HudStageSpec.Scale;
            rt.localEulerAngles = new Vector3(0, 0, turned ? -90 : 0);
            rt.localScale = new Vector3(transform == ChainFx.TransMirror ? -1 : 1, 1, 1);
        }

        Image Next()
        {
            if (_used == _pool.Count)
            {
                Image img = UiKit.Image("Piece", _root, Color.white, null);
                img.raycastTarget = false;
                RectTransform rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0.5f, 0.5f);
                _pool.Add(img);
            }
            Image i = _pool[_used++];
            i.gameObject.SetActive(true);
            return i;
        }
    }
}
