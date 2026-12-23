using System;
using System.Collections.Generic;
using Games.UI;
using UnityEngine;

namespace Games
{
    public sealed class ScreenRouter
    {
        readonly GameApp _app;
        readonly RectTransform _layer;
        readonly Dictionary<Type, UiScreen> _screens = new Dictionary<Type, UiScreen>();

        public ScreenRouter(GameApp app, RectTransform layer)
        {
            _app = app;
            _layer = layer;
        }

        public UiScreen Current { get; private set; }

        public T Get<T>() where T : UiScreen, new()
        {
            if (_screens.TryGetValue(typeof(T), out UiScreen s)) return (T)s;
            var screen = new T();
            screen.Create(_app, _layer);
            _screens[typeof(T)] = screen;
            return screen;
        }

        /// <summary>Màn <typeparamref name="T"/> nếu đã dựng; không dựng mới.</summary>
        public T Find<T>() where T : UiScreen => _screens.TryGetValue(typeof(T), out UiScreen s) ? (T)s : null;

        public T Show<T>() where T : UiScreen, new()
        {
            CrashReports.Step("screen " + typeof(T).Name);
            T next = Get<T>();
            Controls.GameInput.Release();
            if (Current != null)
            {
                Current.OnHide();
                Current.Root.gameObject.SetActive(false);
            }
            Current = next;
            next.Root.gameObject.SetActive(true);
            next.OnShow();
            CrashReports.Step("screen " + typeof(T).Name + " shown");
            _app?.Music?.Play(GameMusic.TrackFor(next));
            return next;
        }

        public void Tick() => Current?.Tick();
    }
}
