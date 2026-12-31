#nullable enable
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Walks the player ahead of the server, with the same step on the same physics. When the server answers, its body
    /// is taken as it is and the commands that it has not seen yet are run again on top.
    /// </summary>
    public sealed class Prediction
    {
        /// <summary>Two seconds. A longer silence is a lost connection, and catching up from it would only hurt.</summary>
        private const int MostPending = 60;

        private readonly IPhysics _physics;
        private readonly Queue<InputCommand> _pending = new Queue<InputCommand>();
        /// <summary>The foes that each waiting command was run among, and lists that can be used again.</summary>
        private readonly Queue<Crowd> _around = new Queue<Crowd>();
        /// <summary>The same for a hook, which reaches further. Null for each command of somebody who has none.</summary>
        private readonly Queue<Crowd?> _quarry = new Queue<Crowd?>();
        private readonly Stack<Crowd> _spare = new Stack<Crowd>();
        private readonly List<Asked> _asked = new List<Asked>();

        /// <summary>A spell or a change of aura that was shown before the server has answered.</summary>
        private readonly struct Asked
        {
            /// <summary>Which of all that were sent it is, and the command that it follows.</summary>
            public readonly int Number;
            public readonly long After;
            public readonly ActionId Act;
            public readonly double Yaw;

            public Asked(int number, long after, ActionId act, double yaw) { Number = number; After = after; Act = act; Yaw = yaw; }
        }

        public Prediction(IPhysics physics, Body body) { _physics = physics; Body = body; }

        /// <summary>The foes around, one step ahead for each command that waits for an answer.</summary>
        public Throng Throng { get; } = new Throng();

        public Body Body { get; private set; }
        public int Pending => _pending.Count;
        /// <summary>How far the last answer moved the player, in metres.</summary>
        public double Error { get; private set; }
        /// <summary>Answers that differed.</summary>
        public int Corrections { get; private set; }

        public void Apply(in InputCommand command)
        {
            if (_pending.Count >= MostPending) Forget();
            _pending.Enqueue(command);
            Crowd around = _spare.Count > 0 ? _spare.Pop() : new Crowd();
            around.CopyFrom(Throng.Ahead);
            _around.Enqueue(around);
            _quarry.Enqueue(Throng.Quarry == null ? null : Copy(Throng.Quarry));
            PlayerStep.Run(Body, command, _physics, Throng.Ahead, Throng.Quarry);
            Throng.Step(Body, _physics);
        }

        private Crowd Copy(Crowd one)
        {
            Crowd c = _spare.Count > 0 ? _spare.Pop() : new Crowd();
            c.CopyFrom(one);
            return c;
        }

        /// <summary>The oldest command needs no answer any more.</summary>
        private void Forget() { _pending.Dequeue(); _spare.Push(_around.Dequeue()); if (_quarry.Dequeue() is Crowd far) _spare.Push(far); }

        /// <summary>Begins an act that a message asks for, at once.</summary>
        /// <param name="number">Counts every such message of this visit, from one.</param>
        /// <param name="after">The last command that was sent before it.</param>
        public void Begin(int number, long after, ActionId act, double yaw) { if (PlayerStep.Begin(Body, act, yaw)) _asked.Add(new Asked(number, after, act, yaw)); }

        /// <summary>
        /// The <see cref="Throng"/> has to begin with the same snapshot before this is called. Commands that wait are run
        /// again among the foes that were foretold for each of them the first time. Running them among the foes as they are now
        /// known to be was measured too, and moved the player more: every snapshot then changes all of the last quarter of a second.
        /// </summary>
        /// <param name="truth">The body on the server. It is kept and stepped, so give a copy.</param>
        /// <param name="acknowledged">The last command that it has used.</param>
        /// <param name="answered">How many of the acts that messages asked for it has begun or refused.</param>
        public void Reconcile(Body truth, long acknowledged, int answered = 0)
        {
            while (_pending.Count > 0 && _pending.Peek().Sequence <= acknowledged) Forget();
            while (_asked.Count > 0 && _asked[0].Number <= answered) _asked.RemoveAt(0);
            int next = 0;
            for (; next < _asked.Count && _asked[next].After <= acknowledged; next++) PlayerStep.Begin(truth, _asked[next].Act, _asked[next].Yaw);
            Queue<Crowd>.Enumerator around = _around.GetEnumerator();
            Queue<Crowd?>.Enumerator quarry = _quarry.GetEnumerator();
            foreach (InputCommand c in _pending)
            {
                around.MoveNext(); quarry.MoveNext();
                PlayerStep.Run(truth, c, _physics, around.Current, quarry.Current);
                Throng.Step(truth, _physics);
                for (; next < _asked.Count && _asked[next].After <= c.Sequence; next++) PlayerStep.Begin(truth, _asked[next].Act, _asked[next].Yaw);
            }
            double dx = Body.X - truth.X, dy = Body.Y - truth.Y, dz = Body.Z - truth.Z;
            Error = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (Error > 0.001) Corrections++;
            Body = truth;
        }

        /// <summary>Takes the server's word without running anything again, as for somebody who has fallen.</summary>
        public void Accept(Body truth) { while (_pending.Count > 0) Forget(); _asked.Clear(); Body = truth; Error = 0; }
    }
}
