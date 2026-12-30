using System;
using System.Collections.Generic;
using System.Linq;

namespace LongNight.Rules.Tests
{
    /// <summary>Packs whose bodies do only what a test tells them.</summary>
    internal static class Demons
    {
        /// <summary>A state in which a pack thinks nothing, so that orders stay as they were given.</summary>
        public static readonly State<Pack> Puppet = new State<Pack>("puppet");

        public static (GameServer Server, Bot Bot, ServerPlayer Player) Road(CallingId calling = CallingId.Soldier, double along = 1240, uint seed = 1337, bool hunts = false)
        {
            GameServer s = World.Server(Hunt.EndlessNight, seed, isNew: true, hunts: true);
            if (!hunts) s.Quiet();
            Bot a = Bot.Join(s, "A", null, calling);
            a.Dev("road", along); s.Run(0.5);
            return (s, a, s.Player(a));
        }

        /// <summary>Nothing comes by itself.</summary>
        public static void Quiet(this GameServer s) => s.Clock.Time = 0.5;

        public static Pack Puppets(this GameServer s, ServerPlayer p, FiendKind kind, params (double X, double Z)[] at)
        {
            Pack k = s.PackOf(p, kind, 0, at);
            k.Mind.Go(Puppet);
            return k;
        }

        /// <summary>A pack with a mind of its own, already upon somebody.</summary>
        /// <param name="health">0 for the usual.</param>
        public static Pack PackOf(this GameServer s, ServerPlayer p, FiendKind kind, double health, params (double X, double Z)[] at)
        {
            Pack k = s.MakePack(p, PackTemper.Hunters);
            int id = 50000 + s.FiendCount;
            foreach ((double x, double z) in at)
            {
                var f = new Fiend(id++, kind, 0, k, s);
                f.PutAt(p.Body.X + x, p.Body.Z + z, GameMath.Heading(-x, -z), health > 0 ? health : FiendNature.Of(kind).Health * k.Numbers.SmallHealth);
                s.PutFiend(f);
            }
            k.Look();
            return k;
        }

        public static (double, double)[] Ring(int count, double radius, double from = 0) => Enumerable.Range(0, count).Select(i => (Math.Sin(from + i * GameMath.Tau / count) * radius, Math.Cos(from + i * GameMath.Tau / count) * radius)).ToArray();

        /// <summary>Each leans on somebody from the side on which it stands.</summary>
        public static void AllLean(this Pack k, ServerPlayer p, double? side = null) { foreach (Fiend f in k.Members) f.Order = new Order { Gait = Gait.Press, Prey = p.Id, Side = side ?? GameMath.Heading(f.X - p.Body.X, f.Z - p.Body.Z) }; }

        /// <summary>One tick with a command.</summary>
        public static void Tick(this GameServer s, Bot a, double yaw = 0, Buttons buttons = Buttons.None, double x = 0, double z = 0) { a.Aim(yaw, buttons, x, z); s.Tick(); }

        public static double Touching(this GameServer s, ServerPlayer p) => s.Fiends.Count(f => GameMath.Distance(f.X, f.Z, p.Body.X, p.Body.Z) < f.Nature.Radius + Moving.Radius + 0.1);
    }
}
