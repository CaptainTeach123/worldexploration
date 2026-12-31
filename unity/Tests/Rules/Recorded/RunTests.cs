using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// Plays recorded sessions again: whole nights, trade, cooking, a town and an expedition. What clients sent goes
    /// in, and everything must come out the same. Tolerance: none for the state (every bit of every position and
    /// timer, every tenth tick) or for the count of random numbers, and 1e-9 for the messages.
    /// <para>The beasts, folklore and death are new, so the recordings were made without beasts, and what the browser
    /// version did not know is taken out of the messages before they are compared.</para>
    /// </summary>
    public sealed class RunTests
    {
        [TestCaseSource(typeof(Fixture), nameof(Fixture.Runs))]
        public void RepeatsTheBrowserVersion(string name) => new Replay(Fixture.Load(name)).Play();

        private sealed class Replay : IPersistence
        {
            private readonly JsonElement _fixture;
            private readonly GameServer _server;
            private readonly List<Client> _clients = new List<Client>();
            private readonly Dictionary<string, string> _saved = new Dictionary<string, string>();
            private readonly JsonWriter _writer = new JsonWriter();
            private JsonElement.ArrayEnumerator _expected, _snapshots;
            private string? _savedWorld;
            private readonly int _snapEvery;
            private int _tick;

            public Replay(JsonElement fixture)
            {
                _fixture = fixture;
                JsonElement cycle = fixture.GetProperty("cycle");
                Seed = (uint)fixture.I("seed");
                _snapEvery = fixture.Maybe("snapEvery")?.GetInt32() ?? 300;
                _server = new GameServer(World.Map, new GameServerOptions
                {
                    GathersEvents = true,
                    Cycle = new DayCycle(cycle.D("daylight"), cycle.D("twilight"), cycle.D("night")), Pace = Pace.Browser, Town = (world, players, random) => new BrowserTown(world, players, random), Seed = Seed, AllowDevCommands = true, Hunts = false, Persistence = this, Physics = map => new FlatPhysics(map),
                }.OldNight());
                _expected = fixture.GetProperty("out").EnumerateArray();
                _snapshots = fixture.GetProperty("snaps").EnumerateArray();
            }

            private uint Seed { get; }

            public void Play()
            {
                // The recorder starts to count after the server is made.
                uint before = _server.Random.State;
                if (_fixture.Maybe("world") is JsonElement world) _server.Restore(SaveJson.ReadWorld(world.GetRawText())!);
                JsonElement log = _fixture.GetProperty("log"), moves = _fixture.GetProperty("moves"), hashes = _fixture.GetProperty("hashes");
                int nextLog = 0, nextHash = 0, ticks = _fixture.I("ticks");
                var movesAt = new Dictionary<int, List<JsonElement>>();
                foreach (JsonElement m in moves.EnumerateArray())
                    for (int i = 0; i < m.I(6); i++) { if (!movesAt.TryGetValue(m.I(0) + i, out List<JsonElement>? list)) movesAt[m.I(0) + i] = list = new List<JsonElement>(); list.Add(m); }

                for (_tick = 0; _tick <= ticks; _tick++)
                {
                    for (; nextLog < log.GetArrayLength() && log[nextLog].I(0) == _tick; nextLog++) Pass(log[nextLog].I(1), log[nextLog][2], log[nextLog].GetArrayLength() > 3);
                    if (movesAt.TryGetValue(_tick, out List<JsonElement>? now)) foreach (JsonElement m in now) _clients[m.I(1)].Move(m);
                    if (_tick == ticks) break;
                    _server.Tick();
                    if (nextHash >= hashes.GetArrayLength() || hashes[nextHash].I(0) != _tick + 1) continue;
                    JsonElement h = hashes[nextHash++];
                    unchecked
                    {
                        // Each number drawn adds the same amount to the state, so the state gives the count.
                        uint expected = before + (uint)h.I(1) * 0x6d2b79f5u;
                        if (_server.Random.State != expected) Assert.Fail($"tick {_tick + 1}: a different count of random numbers");
                    }
                    Assert.That(StateHash.Of(_server), Is.EqualTo(h[2].GetUInt32()), $"state after tick {_tick + 1}");
                }
                Assert.That(_expected.MoveNext(), Is.False, "messages are missing at the end");
                Assert.That(_snapshots.MoveNext(), Is.False, "snapshots are missing at the end");
                Assert.That(nextHash, Is.EqualTo(hashes.GetArrayLength()));

                _server.SaveAll();
                foreach (JsonProperty p in _fixture.GetProperty("saved").EnumerateObject()) Fixture.AssertSame(Known(p.Value.GetRawText()), Known(_saved[p.Name]), $"save of {p.Name}");
                Fixture.AssertSame(_fixture.GetProperty("savedWorld"), Known(_savedWorld!), "saved world");
            }

            private void Pass(int client, JsonElement message, bool refused)
            {
                if (refused)
                {
                    Assert.That(ClientMessageJson.Read(message.GetRawText()), Is.Null, message.GetRawText());
                    _clients[client].Connection.Receive(null);
                    return;
                }
                switch (message.S("t"))
                {
                    case "connect": _clients.Add(new Client(this, client)); break;
                    case "leave": _clients[client].Connection.Closed(); break;
                    default:
                        ClientMessage? read = ClientMessageJson.Read(message.GetRawText());
                        Assert.That(read, Is.Not.Null, message.GetRawText());
                        if (read is JoinMessage j) read = new JoinMessage(Protocol.Version, j.Name, j.Token, j.Calling);
                        if (read is InputMessage input) _clients[client].Skip(input);
                        _clients[client].Connection.Receive(read);
                        break;
                }
            }

            /// <summary>Compares each message with the next recorded one, in order.</summary>
            private void Check(int client, ServerMessage message)
            {
                if (message is SnapshotMessage s && s.Tick % _snapEvery != 0) return;
                _writer.Clear();
                ServerMessageJson.Write(message, _writer);
                Check(ref message is SnapshotMessage ? ref _snapshots : ref _expected, client, Known(_writer.ToString()));
            }

            private void Check(ref JsonElement.ArrayEnumerator list, int client, JsonElement actual)
            {
                string where = $"tick {_tick}, client {client}";
                Assert.That(list.MoveNext(), Is.True, $"{where}: nothing more was expected, but there was {actual.GetRawText()}");
                JsonElement e = list.Current;
                Assert.That((e.I(0), e.I(1)), Is.EqualTo((_tick, client)), $"expected {e.GetRawText()}, was {actual.GetRawText()}");
                Fixture.AssertSame(Known(e[2].GetRawText()), actual, where);
            }

            private static readonly HashSet<string> New = new HashSet<string>
            {
                "dawn", "wild", "hush", "boon", "owed", "mend", "ebb", "trophies", "worn", "rites", "spared", "lost", "pact", "rest", "tracks", "dawns", "met", "sheltered", "waits", "crowned", "grace", "trader", "graves", "hunt",
                "tempo", "full", "xp", "closed", "chosen", "ails", "gleam", "reach", "hemmed", "dim", "packs",
                // The journal has gained two beasts.
                "lore",
            };

            /// <summary>A message or a save without what is new in it.</summary>
            private static JsonElement Known(string json)
            {
                JsonNode node = JsonNode.Parse(json)!;
                Forget(node);
                return Parse(node.ToJsonString());
            }

            private static void Forget(JsonNode? node)
            {
                if (node is JsonObject o)
                {
                    foreach (string name in New) o.Remove(name);
                    // What clues say has changed as well.
                    if (o["e"]?.GetValue<string>() == "say" && Lore.Clues.Any(c => c.Title == o["name"]!.GetValue<string>())) o.Remove("text");
                    foreach (KeyValuePair<string, JsonNode?> p in o) Forget(p.Value);
                }
                else if (node is JsonArray a)
                {
                    // First greetings are spoken aloud here, and only written there.
                    for (int i = a.Count - 1; i >= 0; i--) if (a[i] is JsonObject e && e["e"] is System.Text.Json.Nodes.JsonValue kind && kind.TryGetValue(out string? name) && (name == "lore" || e.ToJsonString().Contains("_hail_"))) a.RemoveAt(i);
                    // The smith sells a rapier here.
                    for (int i = a.Count - 1; i >= 0; i--) if (a[i] is JsonObject goods && goods["item"]?.ToString() == "rapier") a.RemoveAt(i);
                    foreach (JsonNode? item in a) Forget(item);
                }
            }

            private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement;

            Task<CharacterSave?> IPersistence.LoadCharacterAsync(string token) =>
                Task.FromResult(_fixture.Maybe("characters")?.Maybe(token) is JsonElement c ? SaveJson.ReadCharacter(c.GetRawText()) : null);
            void IPersistence.SaveCharacter(string token, CharacterSave character) => _saved[token] = SaveJson.Write(character);
            void IPersistence.SaveWorld(WorldSave world) => _savedWorld = SaveJson.Write(world);

            private sealed class Client : IClientLink
            {
                private readonly Replay _replay;
                private readonly int _number;
                private long _sequence;

                public Client(Replay replay, int number) { _replay = replay; _number = number; Connection = replay._server.Connect(this); }

                public ClientConnection Connection { get; }

                public void Send(ServerMessage message) => _replay.Check(_number, message);
                /// <summary>Later moves carry on after commands that were sent in full.</summary>
                public void Skip(InputMessage sent) { foreach (InputCommand c in sent.Commands) _sequence = Math.Max(_sequence, c.Sequence); }
                public void Move(JsonElement m) => Connection.Receive(new InputMessage(new InputCommand(++_sequence, m.D(2), m.D(3), m.D(4), (Buttons)m.I(5))));

                public void Close()
                {
                    _replay.Check(ref _replay._expected, _number, Parse("{\"t\":\"closed\"}"));
                    Connection.Closed();
                }
            }
        }
    }
}
