#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// One state of a creature. A state may have a parent, whose tick runs first and may send the creature
    /// elsewhere. A tick returns the next state, or null to stay.
    /// </summary>
    public sealed class State<T>
    {
        internal State(string name, State<T>? parent = null, Action<T>? enter = null, Func<T, double, State<T>?>? tick = null) { Name = name; Parent = parent; Enter = enter; Tick = tick; }

        public string Name { get; }
        internal State<T>? Parent { get; }
        internal Action<T>? Enter { get; }
        internal Func<T, double, State<T>?>? Tick { get; }

        public override string ToString() => Name;
    }

    /// <summary>Runs the states of one creature.</summary>
    public sealed class StateMachine<T>
    {
        private readonly T _owner;

        internal StateMachine(T owner, State<T> initial) { _owner = owner; Current = initial; }

        public State<T> Current { get; private set; }
        /// <summary>Seconds since the state began.</summary>
        public double Time { get; private set; }

        /// <summary>Begins again in a state, even when it is the current one.</summary>
        internal void Restart(State<T> state)
        {
            Current = state;
            Time = 0;
            state.Enter?.Invoke(_owner);
        }

        /// <summary>Changes state. Does nothing when already there.</summary>
        internal void Go(State<T> next) { if (next != Current) Restart(next); }

        internal void Tick(double dt)
        {
            Time += dt;
            State<T> state = Current;
            State<T>? above = state.Parent?.Tick?.Invoke(_owner, dt);
            if (above != null && above != state) { Go(above); return; }
            State<T>? next = state.Tick?.Invoke(_owner, dt);
            if (next != null) Go(next);
        }
    }
}
