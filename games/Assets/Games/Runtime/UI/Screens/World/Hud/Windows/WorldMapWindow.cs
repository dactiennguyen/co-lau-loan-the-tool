using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudWorldMapSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void WorldMap() => WorldMap(true);

        /// <summary>Server bảo mở (biển "Bản đồ"): dữ liệu vừa tới, không xin lại.</summary>
        public void WorldMapShow() => WorldMap(false);

        /// <summary>Cấp, khoá vừa tới (gói WorldMap): vẽ lại Bản đồ thế giới đang mở.</summary>
        public void WorldMapChanged()
        {
            if (Current == "WorldMap") WorldMap(false);
        }

        // docs/app/hud-windows.md#bản-đồ-thế-giới, docs/app/map-travel.md: game gốc mở bảng rồi mới xin "M99" (sqkm), khoá và cấp
        // vẽ khi s2c/11 "M99" về.
        /// <param name="ask">mở bởi người chơi: xin dữ liệu mới (Online).</param>
        void WorldMap(bool ask)
        {
            RectTransform root = Begin("WorldMap", false);
            HudState s = _hud.State;
            int characterLevel = _hud.Character != null ? _hud.Character.level : 0;
            int current = WorldMapRules.CurrentOf(s);
            int selected = WorldMapRules.FirstSelected(current);
            Spec.Region[] regions = Spec.Regions;

            WorldMapBlur(root);
            RectTransform content = WorldMapScroll(root, out ScrollRect scroll);
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                content.sizeDelta = WorldMapRules.ContentSize(sw, sh) * HudStageSpec.Scale;
                Vector2 mapAt = WorldMapRules.MapOffset(sw, sh);
                content = UiKit.Node(content, "MapGroup", mapAt.x, mapAt.y, Spec.MapW, Spec.MapH);
            }
            UiKit.Img(content, "Map", Spec.Map, 0, 0, Spec.MapW, Spec.MapH);

            var names = new Text[regions.Length];
            Image hand = null;
            Button enter = null;

            void Refresh()
            {
                for (int j = 0; j < names.Length; j++) names[j].color = WorldMapRules.NameColor(j, selected);
                Vector2 h = WorldMapRules.HandTopLeft(regions[selected].Hit);
                UiKit.Put(hand.rectTransform, h.x, h.y, Spec.HandW, Spec.HandH);
                enter.interactable = WorldMapRules.EnterEnabled(selected, WorldMapRules.LockedOf(s, selected));
            }

            void EnterSelected()
            {
                if (!WorldMapRules.EnterEnabled(selected, WorldMapRules.LockedOf(s, selected))) return;
                if (_hud.WorldSource == null)
                {
                    HudToast(Offline);
                    return;
                }
                string msg = _hud.WorldSource.EnterRegion(s, selected);
                Close();
                HudToast(msg);
            }

            void Tap(int region)
            {
                switch (WorldMapRules.Tap(region, selected, WorldMapRules.LockedOf(s, selected), scroll.velocity != Vector2.zero))
                {
                    case WorldMapTap.Select:
                        selected = region;
                        Refresh();
                        break;
                    case WorldMapTap.Enter:
                        EnterSelected();
                        break;
                }
            }

            for (int i = 0; i < regions.Length; i++)
            {
                int k = i;
                Spec.Region r = regions[i];
                UiKit.Click(UiKit.Hit(content, r.Name, r.Hit), () => Tap(k)).transition = Selectable.Transition.None;
            }
            for (int i = 0; i < regions.Length; i++)
            {
                int k = i;
                Spec.Region r = regions[i];
                Text name = Azuki(UiKit.Txt(content, r.Name + " Name", r.Name, TextStyle.Heading(Spec.NameSize, Color.white, TextAnchor.MiddleCenter).Outlined(Spec.NameOutline),
                    r.NameTop.x, r.NameTop.y, 0, Spec.NameH));
                float w = TextWidth(name);
                UiKit.Put(name.rectTransform, r.NameTop.x - w / 2, r.NameTop.y, w, Spec.NameH);
                UiKit.Click(name, () => Tap(k)).transition = Selectable.Transition.None;
                names[i] = name;

                int level = WorldMapRules.LevelOf(s, i);
                if (WorldMapRules.LevelVisible(i, current, level))
                {
                    Text lv = UiKit.Txt(content, r.Name + " Lv", WorldMapRules.LevelText(level), TextStyle.Body(Spec.LevelSize, WorldMapRules.LevelColor(level, characterLevel), TextAnchor.MiddleCenter), r.LevelTop.x, r.LevelTop.y, 0, Spec.LevelH);
                    float lw = TextWidth(lv);
                    UiKit.Put(lv.rectTransform, r.LevelTop.x - lw / 2, r.LevelTop.y, lw, Spec.LevelH);
                    lv.raycastTarget = false;
                }
                if (WorldMapRules.LockedOf(s, i))
                    UiKit.Img(content, r.Name + " Lock", Spec.Lock, r.LockTopLeft.x, r.LockTopLeft.y, Spec.LockW, Spec.LockH);
            }
            if (current >= 0)
            {
                Vector2 p = WorldMapRules.HeroTopLeft(regions[current].Hit);
                Image hero = UiKit.Img(content, "Hero", Spec.Hero, p.x, p.y, Spec.HeroW, Spec.HeroH);
                hero.gameObject.AddComponent<WorldMapHeroBob>();
            }
            hand = UiKit.Img(content, "Hand", Spec.Hand, 0, 0, Spec.HandW, Spec.HandH);

            enter = WorldMapEnter(root, EnterSelected);
            Image close = UiKit.Img(root, "Close", Spec.Close, Spec.CloseRect, Edge.TR);
            UiKit.Click(close, Close);
            Refresh();

            scroll.gameObject.AddComponent<WorldMapCentre>().On(regions[selected].Hit);
            if (ask) _hud.WantWorldMap();
        }

        static void WorldMapBlur(RectTransform root)
        {
            RectTransform fill = UiKit.Fill(root, "Blur");
            RawImage img = UiKit.Node("Image", fill).gameObject.AddComponent<RawImage>();
            img.color = UiColor.Of(Spec.BlurTint);
            img.raycastTarget = false;
            AspectRatioFitter fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)Spec.BlurW / Spec.BlurH;
            Sprite map = HudArt.Current != null ? HudArt.Current.Get(Spec.Map) : null;
            if (map == null) return;
            var rt = new RenderTexture(Spec.BlurW, Spec.BlurH, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Graphics.Blit(map.texture, rt);
            img.texture = rt;
            img.gameObject.AddComponent<WorldMapTexture>().Own(rt);
        }

        static RectTransform WorldMapScroll(RectTransform root, out ScrollRect scroll)
        {
            RectTransform view = UiKit.Fill(root, "Scroll");
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.sizeDelta = new Vector2(Spec.MapW, Spec.MapH) * HudStageSpec.Scale;
            content.anchoredPosition = Vector2.zero;
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = true;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
            return content;
        }

        static Button WorldMapEnter(RectTransform root, System.Action click)
        {
            Image bg = UiKit.Nine(root, Spec.EnterLabel, Spec.EnterUp, Spec.EnterSlice, Spec.Enter, Edge.B);
            UiKit.Txt(bg.transform, "Label", Spec.EnterLabel, TextStyle.Heading(Spec.EnterFontSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, Spec.EnterW, Spec.EnterH).raycastTarget = false;
            Button b = UiKit.Click(bg, click);
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState
            {
                pressedSprite = UiKit.Sliced(Spec.EnterDown, Spec.EnterSlice),
                disabledSprite = UiKit.Sliced(Spec.EnterDisabled, Spec.EnterSlice),
            };
            return b;
        }
    }

    sealed class WorldMapHeroBob : MonoBehaviour
    {
        RectTransform _rt;
        Vector2 _base;

        void Awake()
        {
            _rt = (RectTransform)transform;
            _base = _rt.anchoredPosition;
            Move();
        }

        void Update() => Move();

        void Move() => _rt.anchoredPosition = _base + new Vector2(0, WorldMapRules.Bob(GameClock.Time) * HudStageSpec.Scale);
    }

    sealed class WorldMapCentre : MonoBehaviour, IBeginDragHandler, IScrollHandler
    {
        Rect _hit;
        bool _moved;

        public void On(Rect hit)
        {
            _hit = hit;
            Centre();
        }

        void Start() => Centre();

        void OnRectTransformDimensionsChange()
        {
            if (!_moved) Centre();
        }

        public void OnBeginDrag(PointerEventData e) => _moved = true;

        public void OnScroll(PointerEventData e) => _moved = true;

        void Centre()
        {
            ScrollRect scroll = GetComponent<ScrollRect>();
            if (scroll == null || scroll.content == null) return;
            Rect view = ((RectTransform)transform).rect;
            float viewW = view.width > 0 ? view.width / HudStageSpec.Scale : HudStageSpec.Width;
            float viewH = view.height > 0 ? view.height / HudStageSpec.Scale : HudStageSpec.Height;
            Vector2 at = WorldMapRules.ScrollFor(_hit, viewW, viewH);
            scroll.StopMovement();
            scroll.content.anchoredPosition = new Vector2(-at.x, at.y) * HudStageSpec.Scale;
        }
    }

    sealed class WorldMapTexture : MonoBehaviour
    {
        RenderTexture _texture;

        public void Own(RenderTexture texture) => _texture = texture;

        void OnDestroy()
        {
            if (_texture == null) return;
            _texture.Release();
            Destroy(_texture);
        }
    }
}
