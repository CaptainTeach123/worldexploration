using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using LongNight.Rules;

namespace LongNight.Balance
{
    /// <summary>
    /// What a swarm costs the server, with one soldier who walks about in it. The same call as the shortcut "swarm" of the game.
    ///   dotnet run -c Release -- swarm [counts, by default 6 12 24 48 96 120]
    ///   dotnet run -c Release -- swarm trace 48 [file]      ten seconds of it as text, for "Strips --hunt" of the tests of motion
    /// </summary>
    internal static class SwarmCost
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public static void Run(string[] args)
        {
            if (args.Length > 3 && args[1] == "trace") { Trace(int.Parse(args[2]), args[3]); return; }
            int[] counts = args.Skip(1).Select(int.Parse).ToArray();
            if (counts.Length == 0) counts = new[] { 6, 12, 24, 48, 96, 120 };
            Measure(24, 10); // To warm up.
            Console.WriteLine("so many   tick mean   99 of 100   worst   of it packs   bodies apart   KB a tick   strike   lean   within 4 m   away, m");
            foreach (int n in counts) Console.WriteLine(Measure(n, 40));
        }

        private static void Trace(int count, string file)
        {
            var s = new GameServer(new WorldMap(), new GameServerOptions { Seed = 11, AllowDevCommands = true });
            var bot = new NightBot(s, "A", CallingId.Soldier, Temper.Careful, new Random(3));
            for (int i = 0; i < 4; i++) s.Tick();
            bot.Dev("road", 1240); s.Tick(); bot.Dev("swarm", count); s.Tick(); bot.Prepare();
            using var w = new System.IO.StreamWriter(file);
            for (int i = 0; i < 300; i++) { bot.Events.Clear(); bot.Step(); s.Tick(); if (i % 3 == 0) Night.Write(w, s); s.Players[0].Health = s.Players[0].FullHealth; }
        }

        private static string Measure(int count, double seconds)
        {
            var s = new GameServer(new WorldMap(), new GameServerOptions { Seed = 11, AllowDevCommands = true });
            var bot = new NightBot(s, "A", CallingId.Soldier, Temper.Careful, new Random(3));
            for (int i = 0; i < 4; i++) s.Tick();
            bot.Dev("road", 1240); s.Tick(); bot.Dev("swarm", count); s.Tick();
            ServerPlayer p = s.Players[0];
            // Everybody has come, and nothing is compiled any more.
            for (int i = 0; i < 180; i++) { p.Health = p.FullHealth; s.Tick(); }
            Action Part(string name) => (Action)Delegate.CreateDelegate(typeof(Action), s, typeof(GameServer).GetMethod(name, Any)!);
            Action packs = Part("StepPacks"), apart = Part("KeepBodiesApart");
            var ms = new List<double>(); double inPacks = 0, inBodies = 0, strike = 0, lean = 0, near = 0, far = 0; long made = 0; var clock = new Stopwatch(); int ticks = (int)(seconds / Simulation.Step);
            for (int i = 0; i < ticks; i++)
            {
                p.Health = p.FullHealth;
                bot.Turn(i * 0.02);
                long before = GC.GetAllocatedBytesForCurrentThread();
                clock.Restart(); s.Tick(); ms.Add(clock.Elapsed.TotalMilliseconds);
                made += GC.GetAllocatedBytesForCurrentThread() - before;
                // The same work once more, only to time it. Every fifth tick, so that the hunt hardly runs ahead.
                if (i % 5 == 0) { clock.Restart(); apart(); inBodies += clock.Elapsed.TotalMilliseconds; clock.Restart(); packs(); inPacks += clock.Elapsed.TotalMilliseconds; }
                strike += s.Fiends.Count(f => f.Now == Fiend.State.Act); lean += s.Fiends.Count(f => f.Presses); near += s.Fiends.Count(f => GameMath.Distance(f.X, f.Z, p.Body.X, p.Body.Z) < 4);
                far = Math.Max(far, s.Fiends.Select(f => GameMath.Distance(f.X, f.Z, p.Body.X, p.Body.Z)).DefaultIfEmpty(0).Average());
            }
            ms.Sort(); double part = ticks / 5.0;
            return $"{s.FiendCount,3}/{count,-3}   {ms.Average(),9:F3}   {ms[ms.Count * 99 / 100],9:F2}   {ms[^1],5:F2}   {inPacks / part,11:F3}   {inBodies / part,12:F3}   {made / 1024.0 / ticks,9:F1}   {strike / ticks,6:F1}   {lean / ticks,4:F1}   {near / ticks,10:F1}   {far,8:F1}";
        }
    }
}
