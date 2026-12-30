using System;
using System.Linq;
using System.Threading;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    /// <summary>The whole way: a server on its thread, a host in the same process and a guest over the network.</summary>
    public class CompanyTests
    {
        [Test]
        public void ACompanyMeetsOverTheNetwork()
        {
            using var server = new ServerLoop(new ServerLoopOptions { Port = 0, Game = new GameServerOptions { Persistence = new FileSaves(Worlds.Folder()) } });
            Assert.That(server.WaitUntilReady(TimeSpan.FromSeconds(30)));
            Assert.That(server.Port, Is.GreaterThan(0), server.Problem);

            WorldMap map = new WorldMap(), map2 = new WorldMap();
            using var host = new ClientSession(server.Join(), map, new PlainPhysics(map));
            using var guest = new ClientSession(NetClient.ConnectAsync("127.0.0.1:" + server.Port).GetAwaiter().GetResult(), map2, new PlainPhysics(map2));
            string token = "";
            guest.Joined += t => token = t;
            host.Join("Mara", null, CallingId.Soldier);
            guest.Join("Osric", null, CallingId.Cook);
            guest.Controls = () => new Intent { MoveZ = -1 };
            var clock = System.Diagnostics.Stopwatch.StartNew();
            double last = 0, start = double.NaN;
            while (clock.Elapsed.TotalSeconds < 4)
            {
                double now = clock.Elapsed.TotalSeconds;
                host.Update(now + 1, now - last); guest.Update(now + 1, now - last);
                last = now;
                if (double.IsNaN(start) && guest.Body != null) start = guest.Body.Z;
                Thread.Sleep(8);
            }
            Assert.That(token, Has.Length.EqualTo(36));
            Assert.That(guest.Snapshot!.Party, Has.Count.EqualTo(2));
            Assert.That(host.Remotes.Values.Any(r => r.State.Name == "Osric"));
            Assert.That(start - guest.Body!.Z, Is.GreaterThan(5), "The guest should have walked north.");
            Assert.That(guest.Prediction!.Error, Is.LessThan(0.5));
            Assert.That(guest.Ping, Is.LessThan(150));

            string? ended = null;
            guest.Closed += why => ended = why;
            server.Dispose();
            Assert.That(SpinWait.SpinUntil(() => { guest.Update(clock.Elapsed.TotalSeconds + 1, 0.01); return ended != null; }, 5000));
        }
    }
}
