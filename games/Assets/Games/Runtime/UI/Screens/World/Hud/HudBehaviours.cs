using System;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class HudPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Image image;
        public Sprite normal, pressed;
        public Action down, up;
        bool _held;

        public void OnPointerDown(PointerEventData e)
        {
            if (_held) return;
            _held = true;
            if (pressed != null) image.sprite = pressed;
            down?.Invoke();
        }

        public void OnPointerUp(PointerEventData e) => Release();

        void OnDisable() => Release();

        void Release()
        {
            if (!_held) return;
            _held = false;
            if (normal != null) image.sprite = normal;
            up?.Invoke();
        }

        public static HudPress On(Image image, string normalKey, string pressedKey, Action down, Action up)
        {
            image.raycastTarget = true;
            HudPress p = image.gameObject.AddComponent<HudPress>();
            p.image = image;
            p.normal = HudArt.Current != null ? HudArt.Current.Get(normalKey) : null;
            p.pressed = HudArt.Current != null ? HudArt.Current.Get(pressedKey) : null;
            p.down = down;
            p.up = up;
            return p;
        }
    }

    /// <summary>Hình danh hiệu chạy như trên đầu nhân vật (cùng tấm, cùng nhịp, mã lệch nhịp 0), chân giữa ô <c>box</c>:
    /// docs/app/hud-windows.md#sổ-danh-hiệu-comgrsqa.</summary>
    sealed class TitlePicture : MonoBehaviour
    {
        FxView _view;
        FxAction _action;

        /// <summary>Bước đang vẽ của động tác (test).</summary>
        public int Step { get; private set; } = -1;

        /// <summary>null khi <paramref name="graphic"/> không có tấm danh hiệu.</summary>
        public static TitlePicture Attach(Transform parent, int graphic, Rect box)
        {
            CharacterExtraArt art = graphic > 0 ? CharacterExtraArt.Load() : null;
            Texture2D image = null;
            FxSheet sheet = art != null ? art.Fx(graphic, out image) : null;
            if (sheet == null || image == null || sheet.Action(LabelSpec.TitleAction) is not FxAction action) return null;
            const float scale = HudTitlesSpec.ArtScale;
            var view = new FxView("Art", parent, sheet, image, HudStageSpec.Scale * scale);
            view.Place(box.center.x / scale - action.Width * FxViewSpec.PixelScale / 2,
                (box.yMax - HudTitlesSpec.ArtFoot) / scale - action.Height * FxViewSpec.PixelScale);
            TitlePicture picture = view.Root.gameObject.AddComponent<TitlePicture>();
            picture._view = view;
            picture._action = action;
            picture.Tick();
            return picture;
        }

        void OnEnable() => GameTicker.Main.Add(TickPhase.Fx, Tick);

        void OnDisable() => GameTicker.Main.Remove(TickPhase.Fx, Tick);

        void Tick()
        {
            if (_view == null) return;
            Step = CharacterLabelLayout.TitleStep(_action, GameTicker.LogicTick, 0);
            _view.Show(_action, Step, false);
        }
    }

    sealed class HudSlide : MonoBehaviour
    {
        public float seconds = HudStageSpec.SlideSeconds;
        public Vector2 open, closed;
        float _progress = 1;
        bool _open = true;
        RectTransform _rt;

        public void Go(bool isOpen, bool instant)
        {
            if (_rt == null) _rt = (RectTransform)transform;
            _open = isOpen;
            if (instant) _progress = isOpen ? 1 : 0;
            Apply();
        }

        public void Advance(float dt)
        {
            float step = dt / Mathf.Max(HudStageSpec.MinSlideSeconds, seconds);
            _progress = _open ? Mathf.Min(1, _progress + step) : Mathf.Max(0, _progress - step);
            Apply();
        }

        void Apply()
        {
            if (_rt == null) _rt = (RectTransform)transform;
            _rt.anchoredPosition = Vector2.LerpUnclamped(closed, open, HudLogic.Ease(_progress));
        }

        void Update()
        {
            if (_progress == (_open ? 1 : 0)) return;
            Advance(GameClock.UnscaledDeltaTime);
        }
    }

    sealed class HudFitWidth : MonoBehaviour
    {
        public float width = HudStageSpec.Width;

        void LateUpdate()
        {
            var parent = transform.parent as RectTransform;
            if (parent == null) return;
            float k = Mathf.Min(1, parent.rect.width / (width * HudStageSpec.Scale));
            if (!Mathf.Approximately(transform.localScale.x, k)) transform.localScale = new Vector3(k, k, 1);
        }
    }

    /// <summary>Trên gốc HUD: gốc bị huỷ (màn huỷ, thoát game) thì gọi <see cref="Gone"/> để cửa sổ đang mở gỡ đăng ký dịch vụ
    /// (<see cref="HudWindows.Teardown"/>), vì khi đó không ai gọi <see cref="HudWindows.Close"/>.</summary>
    sealed class HudTeardown : MonoBehaviour
    {
        public Action Gone;

        void OnDestroy() => Gone?.Invoke();
    }
}
