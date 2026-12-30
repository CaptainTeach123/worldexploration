using System.Linq;
using System.Threading.Tasks;
using LongNight.Balance;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// A coarse guard against a change that makes a beast harmless or hopeless. Thirty fights prove little more than
    /// that. The real tables come from unity/Tools/Balance.
    /// </summary>
    public sealed class BalanceTests
    {
        [Test]
        public void AFirstAttemptAloneCanBeWonAndCanBeLost()
        {
            var fights = (from k in Names.Creatures.All from round in Enumerable.Range(1, 6) select (Beast: k, Round: round)).ToList();
            var outcomes = new Outcome[fights.Count];
            Parallel.For(0, fights.Count, i => outcomes[i] = Duel.Fight(fights[i].Beast, new[] { (CallingId)(fights[i].Round % 4) }, Temper.Careful, fights[i].Round * 7919 + (int)fights[i].Beast));
            int won = outcomes.Count(o => o.Won);
            double seconds = outcomes.Where(o => o.Won).Average(o => o.Seconds);
            TestContext.WriteLine($"{won} of {outcomes.Length} won, {seconds:F0} s each");
            Assert.That(won, Is.InRange(6, 24));
            Assert.That(seconds, Is.InRange(100, 320));
        }
    }
}
