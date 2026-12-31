#nullable enable
namespace LongNight.Rules
{
    // Shortcuts for development and tests.
    public sealed partial class GameServer
    {
        private void RunDevCommand(ServerPlayer p, string command, double a, double b)
        {
            string[] words = command.Split(' ');
            string subject = words.Length > 1 ? words[1] : "";
            switch (words[0])
            {
                case "time": Clock.Time = GameMath.Clamp(a, 0, 0.9999); break;
                case "weather": if (Names.Weathers.TryParse(subject, out Weather weather)) _weather.Hold(weather); break;
                case "tp": Teleport(p, a, b); break;
                case "road": RoadPoint r = Map.Terrain.Road.At(a); Teleport(p, r.X, r.Z); break;
                case "food": p.Food = GameMath.Clamp(a, 0, 100); p.Sated = b; break;
                case "mana": p.Mana = GameMath.Clamp(a, 0, p.Means.Mana); break;
                case "give": if (Names.Items.TryParse(subject, out ItemId item)) Gain(p, item, a == 0 ? 5 : (int)a); break;
                case "stage": Stage = (int)GameMath.Clamp(a, 0, Expedition.StageCount - 1); break;
                case "whole": if (!p.IsUp) StandUp(p, p.FullHealth, p); p.Health = p.FullHealth; p.Body.Stamina = p.Calling.Breath; p.Oil = Survival.LanternOilMax; p.PacksMet = System.Math.Max(p.PacksMet, 2); break;
                case "god": p.Health = 1e6; break;
                case "summon": if (Names.Creatures.TryParse(subject, out CreatureKind kind)) Summon(p, BeastOf(kind), a, b == 0 ? 12 : b); break;
                case "meet": if (Names.Creatures.TryParse(subject, out CreatureKind first)) { Summon(p, BeastOf(first), a, b == 0 ? 12 : b, true); } break;
                case "hush": Director.FallSilent(); foreach (Beast q in _beasts) if (!q.Asleep) q.Sleep(); break;
                // A wave at once, 1 to 3. The night has to have begun, or first light would burn it: "night" sees to that.
                case "wave": if (Clock.Phase != DayPhase.Night) Clock.Time = DuskOf(1); p.PacksMet = System.Math.Max(p.PacksMet, 2); PackDirector.Call(p, a == 0 ? 1 : (int)a - 1); break;
                case "gentle": if (Clock.Phase != DayPhase.Night) Clock.Time = DuskOf(1); p.PacksMet = 0; PackDirector.Call(p, 0); break;
                case "demons": Summon(p, subject, (int)(a == 0 ? 1 : a), b == 0 ? 10 : b); break;
                // So many at once, all at one player and none that flees, to find out what a computer bears: "swarm" 48.
                case "swarm": Swarm(p, (int)GameMath.Clamp(a == 0 ? 24 : a, 1, MostInSwarm)); break;
                case "peace": foreach (Fiend f in _fiends) f.Vanish(); break;
                // The hour: a little after nightfall, half a minute before first light, noon.
                case "night": Clock.Time = DuskOf(1); PackDirector.BeginPhase(DayPhase.Night); break;
                case "dawn": Clock.Time = 1 - 30 / Clock.Cycle.Length; break;
                case "noon": Clock.Time = Clock.Cycle.Daylight * 0.5 / Clock.Cycle.Length; break;
                case "dusk": Clock.Time = DuskOf(0); break;
                case "trophy": if (Names.Creatures.TryParse(subject, out CreatureKind giver)) GiveTrophy(p, giver); break;
                case "fall": Fall(p); break;
            }
        }

        /// <summary>The hour a moment after dusk has begun, or after night has.</summary>
        private double DuskOf(int part) => (Clock.Cycle.Daylight + Clock.Cycle.Twilight * part + 1) / Clock.Cycle.Length;

        /// <summary>So many demons of one kind in a ring round a player, already upon them.</summary>
        private void Summon(ServerPlayer p, string kind, int count, double distance)
        {
            if (!Names.Fiends.TryParse(kind, out FiendKind k)) return;
            Pack pack = MakePack(p, PackTemper.Hunters);
            for (int i = 0; i < count && FiendCount < PackDirector.MostAlive; i++)
            {
                double a = p.Aim + i * GameMath.Tau / count;
                var f = new Fiend(NextId(), k, i % 3, pack, this);
                f.PutAt(p.Body.X + StableMath.Sin(a) * distance, p.Body.Z + StableMath.Cos(a) * distance, a + System.Math.PI, FiendNature.Of(k).Health * (k == FiendKind.Reeve ? pack.Numbers.LeaderHealth : pack.Numbers.SmallHealth));
                PutFiend(f);
            }
        }

        /// <summary>The most that "swarm" calls. A night of its own never has more than <see cref="PackDirector.MostAlive"/>.</summary>
        internal const int MostInSwarm = 200;
        private const int SwarmPack = 12;

        /// <summary>
        /// The shortcut "swarm": it takes the place of whatever is about, begins the night when it is day, and leads out to
        /// the road whoever stands on hallowed ground, where no demon can go. In packs of twelve, two of five are shades, and
        /// every second pack has its Reeve.
        /// </summary>
        private void Swarm(ServerPlayer p, int count)
        {
            if (Clock.Phase != DayPhase.Night || PackDirector.IsUnrest) Clock.Time = DuskOf(1);
            Director.FallSilent(); foreach (Beast q in _beasts) if (!q.Asleep) q.Sleep();
            foreach (Fiend f in _fiends) f.Vanish();
            if (Depth.StepAt(p.Body.X, p.Body.Z) == 0) { RoadPoint r = Map.Terrain.Road.At(600); Teleport(p, r.X, r.Z); }
            p.PacksMet = System.Math.Max(p.PacksMet, 3); p.Waves = PackDirector.Waves;
            Pack? pack = null;
            int put = 0, inPack = 0, packs = 0;
            // From within, ring after ring, as near to one another as they can stand.
            for (double r = 11; put < count && r < 60; r += 1.3)
            {
                int places = (int)(GameMath.Tau * r / 1.3);
                for (int i = 0; i < places && put < count; i++)
                {
                    if (pack == null || inPack == SwarmPack) { pack = MakePack(p, PackTemper.Hunters); pack.IsRelentless = true; packs++; inPack = 0; }
                    FiendKind kind = inPack == 0 && packs % 2 == 0 ? FiendKind.Reeve : inPack % 5 is 1 or 3 ? FiendKind.Murmur : FiendKind.Ribling;
                    double a = i * GameMath.Tau / places + r, x = p.Body.X + StableMath.Sin(a) * r, z = p.Body.Z + StableMath.Cos(a) * r;
                    var f = new Fiend(NextId(), kind, i % 3, pack, this);
                    if (!f.CanStand(x, z) || Physics.IsBlocked(x, z, f.Nature.Radius)) continue;
                    f.PutAt(x, z, a + System.Math.PI, FiendNature.Of(kind).Health * (kind == FiendKind.Reeve ? pack.Numbers.LeaderHealth : pack.Numbers.SmallHealth));
                    PutFiend(f); put++; inPack++;
                }
            }
            foreach (Pack k in _packs) k.Look();
        }

        /// <summary>An empty pack in the middle of a rush, for tools and tests.</summary>
        internal Pack MakePack(ServerPlayer p, PackTemper temper)
        {
            var pack = new Pack(NextId(), System.Math.Max(1, Depth.StepAt(p.Body.X, p.Body.Z)), 1, temper, this) { Chosen = p.Id, ChosenAt = Now, Nerve = 1, X = p.Body.X, Z = p.Body.Z };
            pack.Group.Add(p.Id);
            _packs.Add(pack);
            LookAtPrey();
            pack.Mind.Restart(PackMind.Press);
            return pack;
        }

        private void Teleport(ServerPlayer p, double x, double z)
        {
            Body b = p.Body;
            DropHook(p);
            b.X = x; b.Z = z; b.Y = Physics.GroundHeight(x, z) + 0.2; b.VelocityX = b.VelocityZ = 0;
            FocusOnPlayers();
        }

        /// <summary>Wakes a beast close to a player, already on their trail. Any other goes to sleep.</summary>
        private void Summon(ServerPlayer p, Beast beast, double direction, double distance, bool gently = false)
        {
            foreach (Beast other in _beasts) if (!other.Asleep) other.Sleep();
            Director.Force(beast, gently);
            beast.Home = new Territory(beast.Home.Id, beast.Kind, p.Body.X, p.Body.Z, 400);
            beast.Wake(p.Body.X + StableMath.Sin(direction) * distance, p.Body.Z + StableMath.Cos(direction) * distance);
            beast.Hidden = false; beast.Target = p.Id; beast.Drive = 0.95;
            beast.Memory.Note(p.Id, p.Body.X, p.Body.Z, Now, 1);
        }
    }
}
