#nullable enable
using LongNight.View;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    public sealed class StreetViewTests
    {
        private static float Walk(StreetView view, float x, float z, float turn, float seconds, bool danger = false)
        {
            for (float t = 0; t < seconds; t += 0.05f) turn += view.Step(x, z, turn, danger, 0.05f);
            return turn;
        }

        [TestCase(0, -70, 0)]
        [TestCase(60, -3, -90)]
        [TestCase(-60, -3, -90)]
        public void OneTurnLooksAlongTheStreetAndTheSquareGivesTheOldViewBack(float x, float z, float along)
        {
            var view = new StreetView();
            Assert.That(Walk(view, x, z, -45, 1.5f), Is.EqualTo(-45), "not at once");
            float turn = Walk(view, x, z, -45, 60);
            Assert.That(turn, Is.EqualTo(along).Within(0.01f));
            Assert.That(Walk(view, 12, 10, turn, 30), Is.EqualTo(-45).Within(0.01f));
        }

        [Test]
        public void NothingTurnsNearABeastOrSoonAfterAHand()
        {
            var view = new StreetView();
            Assert.That(Walk(view, 0, -70, -45, 60, danger: true), Is.EqualTo(-45));
            Assert.That(Walk(view, 0, -70, -45, 19), Is.EqualTo(-45), "the beast has only just gone");
            view.TurnedByHand();
            Assert.That(Walk(view, 0, -70, 45, 19), Is.EqualTo(45));
            Assert.That(Walk(view, 0, -70, 45, 10), Is.EqualTo(0).Within(0.01f));
        }

        [Test]
        public void WhoLooksAlongTheStreetAlreadyKeepsHisView()
        {
            var view = new StreetView();
            Assert.That(Walk(view, 0, -70, 180, 60), Is.EqualTo(180));
            Assert.That(Walk(view, 0, -70, 90, 60), Is.EqualTo(90), "a quarter turn is more than anybody expects");
        }
    }
}
