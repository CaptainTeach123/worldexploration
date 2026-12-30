using System.Text.Json;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// The explicit checks accept and refuse exactly the texts that the browser version's schemas do: every field of
    /// every message, missing and with some two dozen wrong values, and texts that are not JSON at all.
    /// </summary>
    public sealed class MessageTests
    {
        private static readonly JsonElement Recorded = Fixture.Load("messages");

        [Test]
        public void AcceptsWhatTheBrowserVersionAccepts() =>
            Assert.Multiple(() => { foreach (JsonElement t in Recorded.GetProperty("accepted").EnumerateArray()) Assert.That(ClientMessageJson.Read(t.GetString()!), Is.Not.Null, t.GetString()); });

        [Test]
        public void RefusesWhatTheBrowserVersionRefuses() =>
            Assert.Multiple(() => { foreach (JsonElement t in Recorded.GetProperty("refused").EnumerateArray()) Assert.That(ClientMessageJson.Read(t.GetString()!), Is.Null, t.GetString()); });

        [Test]
        public void WritesWhatItReads()
        {
            foreach (JsonElement t in Recorded.GetProperty("accepted").EnumerateArray())
            {
                var first = new JsonWriter();
                ClientMessage message = ClientMessageJson.Read(t.GetString()!)!;
                if (message is JoinMessage { Version: -1 }) continue; // Another version. Only its difference is kept.
                ClientMessageJson.Write(message, first);
                var second = new JsonWriter();
                ClientMessageJson.Write(ClientMessageJson.Read(first.ToString())!, second);
                Assert.That(second.ToString(), Is.EqualTo(first.ToString()), t.GetString());
            }
        }

        [Test]
        public void ChecksMessagesThatNeverWereText()
        {
            ClientMessage?[] bad =
            {
                null, new InputMessage(), new InputMessage(new InputCommand[13]), new InputMessage(new InputCommand(1, double.NaN, 0, 0)), new InputMessage(new InputCommand(1, 0, 1.01, 0)),
                new InputMessage(new InputCommand(1, 0, 0, double.PositiveInfinity)), new InputMessage(new InputCommand(-1, 0, 0, 0)), new InputMessage(new InputCommand(1, 0, 0, 0, (Buttons)256)), new InputMessage(new InputCommand(1, 0, 0, 0, (Buttons)(-1))),
                new UseMessage((ItemId)99), new UseMessage((ItemId)(-1)), new BuyMessage(1, (WeaponId)6), new HookMessage(double.NaN), new BuyMessage(1, (ItemId)99), new BuyMessage(-1, ItemId.Bread), new SellMessage(1, (ItemId)99), new CookMessage((RecipeId)3), new EquipMessage((WeaponId)9),
                new GiveMessage(1, (ItemId)99), new GiveMessage(-1, ItemId.Coin), new InteractMessage(-1), new HaggleMessage(-5), new PingMessage(double.NaN), new DevMessage("x", double.NaN), new DevMessage(new string('x', 41)), new DevMessage(null!),
                new JoinMessage(2, ""), new JoinMessage(2, null!), new JoinMessage(2, new string('a', 21)), new JoinMessage(2, "a", new string('a', 65)), new JoinMessage(2, "a", null, (CallingId)5), new CastMessage(-1), new AuraMessage((AuraKind)2), new AuraMessage((AuraKind)(-1)),
            };
            foreach (ClientMessage? m in bad) Assert.That(ClientMessageCheck.IsValid(m), Is.False, m?.GetType().Name ?? "null");
        }

        [Test]
        public void RefusesHostileJson()
        {
            Assert.That(JsonValue.Parse(new string('[', 100000)), Is.Null);
            Assert.That(JsonValue.Parse("\"\\u12\""), Is.Null);
            Assert.That(JsonValue.Parse("\"\\ud83d\\ude00 \\n\"")!.AsText, Is.EqualTo("\U0001F600 \n"));
        }
    }
}
