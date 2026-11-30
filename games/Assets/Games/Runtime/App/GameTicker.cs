using System;
using System.Collections.Generic;
using Games.Core.Specs;
using UnityEngine;

namespace Games
{
    public enum TickPhase { Input, Hero, Mobs, Fx }

    public sealed class GameTicker
    {
        static readonly TickPhase[] Order = { TickPhase.Input, TickPhase.Hero, TickPhase.Mobs, TickPhase.Fx };

        public static GameTicker Main { get; } = new GameTicker();

        readonly Dictionary<TickPhase, List<Action>> _listeners = new Dictionary<TickPhase, List<Action>>();
        readonly List<Action> _running = new List<Action>();

        public float Delta { get; private set; }
        public float Now { get; private set; }
        public long Tick { get; private set; } = -1;

        public GameTicker()
        {
            foreach (TickPhase p in Order) _listeners[p] = new List<Action>();
        }

        public static long TickAt(float seconds) => (long)Mathf.Floor(seconds / PhysicsSpec.Tick);

        public void Add(TickPhase phase, Action listener)
        {
            if (listener != null && !_listeners[phase].Contains(listener)) _listeners[phase].Add(listener);
        }

        public void Remove(TickPhase phase, Action listener) => _listeners[phase].Remove(listener);

        public int Count(TickPhase phase) => _listeners[phase].Count;

        public void Advance() => Advance(GameClock.DeltaTime, GameClock.Time);

        public void Advance(float delta, float now)
        {
            Delta = delta;
            Now = now;
            Tick = TickAt(now);
            foreach (TickPhase phase in Order)
            {
                List<Action> list = _listeners[phase];
                _running.Clear();
                _running.AddRange(list);
                foreach (Action a in _running)
                    if (list.Contains(a)) a();
            }
            _running.Clear();
        }
    }
}
