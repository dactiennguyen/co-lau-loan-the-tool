using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using FxSpec = Games.UI.Specs.HudItemInfoSpec.Fx;

namespace Games.UI.Screens
{
    sealed class ItemSlotFx : MonoBehaviour
    {
        static readonly Color[] CometColors = Colors(SlotFxSpec.CometTint), GlintColors = Colors(SlotFxSpec.GlintTint);
        static Sprite[] _cometFrames;
        static Sprite _cometSource;

        Sprite[] _blazeFrames;
        Image _blaze, _glow;
        Image[] _comets, _glints;
        int _tier, _phase, _count;
        float _unit;
        long _last = long.MinValue;

        public static ItemSlotFx Attach(RectTransform cell, int plus, int phase, float scale)
        {
            if (SlotBlazeArt.Frames(plus) is Sprite[] blaze) return AttachBlaze(cell, blaze, phase, scale);
            int tier = SlotFx.Tier(plus), count = SlotFx.Comets(plus);
            if (tier == 0 || count == 0) return null;
            float size = FxSpec.Size * scale, inset = FxSpec.Inset * scale;
            RectTransform root = UiKit.Node(cell, "SlotFx", inset, inset, size, size);
            ItemSlotFx fx = root.gameObject.AddComponent<ItemSlotFx>();
            fx._tier = tier;
            fx._phase = phase;
            fx._count = count;
            fx._unit = size;
            fx._glow = UiKit.Img(root, "Glow", FxSpec.Glow + tier, 0, 0, size, size);
            UiKit.Img(root, "Frame", FxSpec.Frame + tier, 0, 0, size, size);
            Sprite[] frames = CometFrames();
            fx._comets = new Image[count];
            fx._glints = new Image[count];
            for (int i = 0; i < count; i++)
            {
                Image comet = UiKit.Image("Comet " + i, root, CometColors[tier], frames != null ? frames[0] : null);
                comet.raycastTarget = false;
                RectTransform rt = comet.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(size, size) * HudStageSpec.Scale;
                fx._comets[i] = comet;
            }
            for (int i = 0; i < count; i++)
                fx._glints[i] = UiKit.Img(root, "Glint " + i, FxSpec.Glint, 0, 0, FxSpec.GlintSize * scale, FxSpec.GlintSize * scale);
            fx.Apply(Now());
            return fx;
        }

        static ItemSlotFx AttachBlaze(RectTransform cell, Sprite[] frames, int phase, float scale)
        {
            float size = FxSpec.BlazeSize * scale, inset = FxSpec.BlazeInset * scale;
            RectTransform root = UiKit.Node(cell, "SlotFx", inset, inset, size, size);
            ItemSlotFx fx = root.gameObject.AddComponent<ItemSlotFx>();
            fx._phase = phase;
            fx._blazeFrames = frames;
            fx._blaze = UiKit.Image("Blaze", root, Color.white, frames[0]);
            fx._blaze.raycastTarget = false;
            UiKit.Put(fx._blaze.rectTransform, 0, 0, size, size);
            fx.Apply(Now());
            return fx;
        }

        static long Now() => GameTicker.LogicTick;

        void OnEnable() => GameTicker.Main.Add(TickPhase.Fx, Tick);

        void OnDisable() => GameTicker.Main.Remove(TickPhase.Fx, Tick);

        void Tick() => Apply(Now());

        void Apply(long tick)
        {
            if (tick == _last || (_comets == null && _blaze == null)) return;
            _last = tick;
            int t = SlotFx.Step(tick, _phase);
            if (_blaze != null)
            {
                _blaze.sprite = _blazeFrames[t];
                return;
            }
            Color g = _glow.color;
            g.a = SlotFx.GlowAlpha(_tier, t);
            _glow.color = g;
            Sprite[] frames = CometFrames();
            float half = FxSpec.GlintSize * _unit / FxSpec.Size / 2;
            for (int i = 0; i < _count; i++)
            {
                int s = SlotFx.CometStep(t, i, _count);
                Image comet = _comets[i];
                if (frames != null) comet.sprite = frames[SlotFx.CometFrame(s)];
                comet.rectTransform.localRotation = Quaternion.Euler(0, 0, SlotFx.CometAngle(s));
                Image glint = _glints[i];
                Color c = GlintColors[_tier];
                c.a *= SlotFx.GlintAlpha(s);
                glint.color = c;
                glint.rectTransform.anchoredPosition = new Vector2(SlotFx.GlintX(s) * _unit - half, -(SlotFx.GlintY(s) * _unit - half)) * HudStageSpec.Scale;
            }
        }

        static Sprite[] CometFrames()
        {
            Sprite src = HudArt.Current != null ? HudArt.Current.Get(FxSpec.Comet) : null;
            if (src == null) return null;
            if (_cometFrames != null && _cometSource == src) return _cometFrames;
            Rect r = src.rect;
            float h = r.height / SlotFxSpec.CometFrames;
            var frames = new Sprite[SlotFxSpec.CometFrames];
            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = Sprite.Create(src.texture, new Rect(r.x, r.y + SlotFx.CometFrameBottom(i, r.height), r.width, h), new Vector2(0.5f, 0.5f),
                    src.pixelsPerUnit);
                frames[i].name = src.name + "#" + i;
            }
            _cometSource = src;
            return _cometFrames = frames;
        }

        static Color[] Colors(IReadOnlyList<IReadOnlyList<float>> rgba)
        {
            var c = new Color[rgba.Count];
            for (int i = 0; i < rgba.Count; i++) c[i] = new Color(rgba[i][0], rgba[i][1], rgba[i][2], rgba[i][3]);
            return c;
        }
    }
}
