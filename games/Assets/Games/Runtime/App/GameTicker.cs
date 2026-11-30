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

        readonly Dictionary<TickPhase, List<Action>> listeners = new Dictionary<TickPhase, List<Action>>();
        readonly List<Action> running = new List<Action>();

        public float Delta { get; private set; }
        public float Now { get; private set; }
        public long Tick { get; private set; } = -1;

        public GameTicker()
        {
            foreach (TickPhase p in Order) listeners[p] = new List<Action>();
        }

        public static long TickAt(float seconds) => (long)Mathf.Floor(seconds / PhysicsSpec.Tick);

        public void Add(TickPhase phase, Action listener)
        {
            if (listener != null && !listeners[phase].Contains(listener)) listeners[phase].Add(listener);
        }

        public void Remove(TickPhase phase, Action listener) => listeners[phase].Remove(listener);

        public int Count(TickPhase phase) => listeners[phase].Count;

        public void Advance() => Advance(GameClock.DeltaTime, GameClock.Time);

        public void Advance(float delta, float now)
        {
            Delta = delta;
            Now = now;
            Tick = TickAt(now);
            foreach (TickPhase phase in Order)
            {
                List<Action> list = listeners[phase];
                running.Clear();
                running.AddRange(list);
                foreach (Action a in running)
                    if (list.Contains(a)) a();
            }
            running.Clear();
        }
    }
}
