using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using LongNight.Rules;

namespace LongNight.Server
{
    /// <summary>A world without a screen, for a company that wants to come and go. It runs the same game as a host's own PC does.</summary>
    internal static class Program
    {
        private const string Help =
            "The Long Night, dedicated server.\n\n"
            + "  --port <number>    port to open (default 7777, TCP)\n"
            + "  --saves <folder>   where the world and its characters are kept (default ./saves)\n"
            + "  --dev              allows development commands. Never for a server that strangers can reach\n"
            + "  --help             this text";

        private static int Main(string[] args)
        {
            int port = NetHost.DefaultPort;
            string saves = "saves";
            bool dev = false;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--port" when i + 1 < args.Length && int.TryParse(args[i + 1], out port) && port >= 0 && port < 65536: i++; break;
                    case "--saves" when i + 1 < args.Length: saves = args[++i]; break;
                    case "--dev": dev = true; break;
                    case "--help": Console.WriteLine(Help); return 0;
                    default: Console.Error.WriteLine($"Not understood: {args[i]}\n\n{Help}"); return 2;
                }
            }
            return Run(port, Path.GetFullPath(saves), dev);
        }

        private static int Run(int port, string folder, bool dev)
        {
            using var files = new FilePersistence(folder);
            WorldSave? world = files.LoadWorld();
            Log(world == null ? $"A new world, kept in {folder}." : $"Day {world.Day} of the world in {folder}.");
            var stop = new ManualResetEventSlim();
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Set(); };
            using PosixSignalRegistration term = PosixSignalRegistration.Create(PosixSignal.SIGTERM, c => { c.Cancel = true; stop.Set(); });

            var options = new ServerLoopOptions { Port = port, World = world, Game = new GameServerOptions { Persistence = files, AllowDevCommands = dev, Seed = (uint)Environment.TickCount } };
            using (var loop = new ServerLoop(options))
            {
                loop.WaitUntilReady(TimeSpan.FromMinutes(1));
                if (loop.Problem != null) { Log(loop.Problem); return 1; }
                Log($"Open at port {loop.Port}. Addresses of this machine: {string.Join(", ", NetHost.LocalAddresses().DefaultIfEmpty("none found"))}. Ctrl+C saves and stops.");
                string? troubled = null;
                for (int minute = 0; !stop.Wait(TimeSpan.FromSeconds(60)) && loop.IsRunning; minute++)
                {
                    double slowest = loop.SlowestTick;
                    loop.Ask(s => Log($"day {s.Clock.Day}, {s.Clock.Phase.ToString().ToLowerInvariant()}, {s.PlayerCount} in the company, slowest tick {slowest:F1} ms"));
                    if (files.Problem != troubled) { troubled = files.Problem; if (troubled != null) Log(troubled); }
                }
                if (loop.Fault != null) { Log(loop.Fault.ToString()); return 1; }
            }
            Log("Saved.");
            return 0;
        }

        private static void Log(string text) => Console.WriteLine($"{DateTime.Now:HH:mm:ss} {text}");
    }
}
