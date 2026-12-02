using System;
using System.Collections.Generic;
using Games.Core.Specs;
using Games.Core.World;
using UnityEngine;

namespace Games
{
    public enum TickPhase { Input, Step, Hero, Mobs, Fx }

    // docs/app/checklist/01-map.md#sửa-sau-xác-minh-lần-4
    public sealed class GameTicker
    {
        static readonly TickPhase[] Order = { TickPhase.Input, TickPhase.Hero, TickPhase.Mobs, TickPhase.Fx };

        public static GameTicker Main { get; } = new GameTicker(MapAttack.AdvanceFrame);

        readonly Dictionary<TickPhase, List<Action>> _listeners = new Dictionary<TickPhase, List<Action>>();
        readonly List<Action> _running = new List<Action>();
        readonly FrameTicks _clock = new FrameTicks();

        public float Delta { get; private set; }
        public float Now { get; private set; }
        public long Tick { get; private set; }
        public int Steps { get; private set; }
        public float Alpha => _clock.Alpha;

        readonly Action _step;

        public GameTicker(Action step = null)
        {
            _step = step;
            foreach (TickPhase p in Order) _listeners[p] = new List<Action>();
            _listeners[TickPhase.Step] = new List<Action>();
        }

        public static long TickAt(float seconds) => (long)Mathf.Floor(seconds / PhysicsSpec.Tick);

        public static long LogicTick => GameClock.Frozen ? TickAt(GameClock.Time) : Main.Tick;

        public static float LogicAlpha => GameClock.Frozen ? GameClock.Time / PhysicsSpec.Tick - TickAt(GameClock.Time) : Main.Alpha;

        public void Add(TickPhase phase, Action listener)
        {
            if (listener != null && !_listeners[phase].Contains(listener)) _listeners[phase].Add(listener);
        }

        public void Remove(TickPhase phase, Action listener) => _listeners[phase].Remove(listener);

        public int Count(TickPhase phase) => _listeners[phase].Count;

        public void Advance() => Advance(FrameSeconds(GameClock.DeltaTime), GameClock.Time);

        public static float FrameSeconds(float delta) => GameClock.Frozen ? 0 : delta;

        public void Advance(float delta, float now)
        {
            Delta = delta;
            Now = now;
            Steps = _clock.Advance(delta);
            Run(TickPhase.Input);
            for (int i = 0; i < Steps; i++)
            {
                Tick++;
                _step?.Invoke();
                Run(TickPhase.Step);
            }
            for (int i = 1; i < Order.Length; i++) Run(Order[i]);
            _running.Clear();
        }

        void Run(TickPhase phase)
        {
            List<Action> list = _listeners[phase];
            _running.Clear();
            _running.AddRange(list);
            foreach (Action a in _running)
                if (list.Contains(a)) a();
        }
    }
}
