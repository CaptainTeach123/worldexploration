#nullable enable
namespace LongNight.Rules
{
    /// <summary>Keeps the option with the highest score. Of equal ones, the first offered wins.</summary>
    internal struct BestChoice<T>
    {
        private double _best;

        /// <param name="threshold">Options must score more than this.</param>
        /// <param name="none">The answer when nothing scores enough.</param>
        public BestChoice(double threshold, T none) { _best = threshold; Value = none; }

        public T Value { get; private set; }

        public void Offer(T option, double score)
        {
            if (!(score > _best)) return;
            _best = score;
            Value = option;
        }
    }
}
