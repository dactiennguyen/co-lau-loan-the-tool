using System;
using System.Collections.Generic;
using Games.UI;
using UnityEngine;

namespace Games
{
    public sealed class ScreenRouter
    {
        readonly GameApp app;
        readonly RectTransform layer;
        readonly Dictionary<Type, UiScreen> screens = new Dictionary<Type, UiScreen>();

        public ScreenRouter(GameApp app, RectTransform layer)
        {
            this.app = app;
            this.layer = layer;
        }

        public UiScreen Current { get; private set; }

        public T Get<T>() where T : UiScreen, new()
        {
            if (screens.TryGetValue(typeof(T), out UiScreen s)) return (T)s;
            var screen = new T();
            screen.Create(app, layer);
            screens[typeof(T)] = screen;
            return screen;
        }

        public T Show<T>() where T : UiScreen, new()
        {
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
            return next;
        }

        public void Tick() => Current?.Tick();
    }
}
