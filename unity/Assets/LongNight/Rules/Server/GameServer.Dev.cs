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
                case "mana": p.Mana = GameMath.Clamp(a, 0, p.Calling.Mana); break;
                case "give": if (Names.Items.TryParse(subject, out ItemId item)) Gain(p, item, a == 0 ? 5 : (int)a); break;
                case "stage": Stage = (int)GameMath.Clamp(a, 0, Expedition.StageCount - 1); break;
                case "god": p.Health = 1e6; break;
                case "summon": if (Names.Creatures.TryParse(subject, out CreatureKind kind)) Summon(p, BeastOf(kind), a, b == 0 ? 12 : b); break;
                case "meet": if (Names.Creatures.TryParse(subject, out CreatureKind first)) { Summon(p, BeastOf(first), a, b == 0 ? 12 : b, true); } break;
                case "hush": Director.FallSilent(); foreach (Beast q in _beasts) if (!q.Asleep) q.Sleep(); break;
                case "trophy": if (Names.Creatures.TryParse(subject, out CreatureKind giver)) GiveTrophy(p, giver); break;
                case "fall": Fall(p); break;
            }
        }

        private void Teleport(ServerPlayer p, double x, double z)
        {
            Body b = p.Body;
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
