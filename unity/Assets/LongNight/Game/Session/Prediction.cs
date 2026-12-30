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

        public Prediction(IPhysics physics, Body body) { _physics = physics; Body = body; }

        public Body Body { get; private set; }
        public int Pending => _pending.Count;
        /// <summary>How far the last answer moved the player, in metres.</summary>
        public double Error { get; private set; }
        /// <summary>Answers that differed.</summary>
        public int Corrections { get; private set; }

        public void Apply(in InputCommand command)
        {
            if (_pending.Count >= MostPending) _pending.Dequeue();
            _pending.Enqueue(command);
            PlayerStep.Run(Body, command, _physics);
        }

        /// <param name="truth">The body on the server. It is kept and stepped, so give a copy.</param>
        /// <param name="acknowledged">The last command that it has used.</param>
        public void Reconcile(Body truth, long acknowledged)
        {
            while (_pending.Count > 0 && _pending.Peek().Sequence <= acknowledged) _pending.Dequeue();
            foreach (InputCommand c in _pending) PlayerStep.Run(truth, c, _physics);
            double dx = Body.X - truth.X, dy = Body.Y - truth.Y, dz = Body.Z - truth.Z;
            Error = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (Error > 0.001) Corrections++;
            Body = truth;
        }

        /// <summary>Takes the server's word without running anything again, as for somebody who has fallen.</summary>
        public void Accept(Body truth) { _pending.Clear(); Body = truth; Error = 0; }
    }
}
