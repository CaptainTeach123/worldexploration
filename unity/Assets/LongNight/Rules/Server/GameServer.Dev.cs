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
                case "give": if (Names.Items.TryParse(subject, out ItemId item)) Gain(p, item, a == 0 ? 5 : (int)a); break;
                case "stage": Stage = (int)GameMath.Clamp(a, 0, Expedition.StageCount - 1); break;
                case "god": p.Health = 1e6; break;
                case "summon": if (Names.Creatures.TryParse(subject, out CreatureKind kind)) Summon(p, _beasts.Find(q => q.Kind == kind)!, a, b == 0 ? 12 : b); break;
            }
        }

        private void Teleport(ServerPlayer p, double x, double z)
        {
            Body b = p.Body;
            b.X = x; b.Z = z; b.Y = Physics.GroundHeight(x, z) + 0.2; b.VelocityX = b.VelocityZ = 0;
            FocusOnPlayers();
        }

        /// <summary>Wakes a creature close to a player, already on their trail.</summary>
        private void Summon(ServerPlayer p, Beast beast, double direction, double distance)
        {
            Body b = p.Body;
            beast.Asleep = false; beast.Hidden = false;
            beast.Home = new Territory(beast.Home.Id, beast.Kind, b.X, b.Z, 400);
            beast.X = b.X + StableMath.Sin(direction) * distance; beast.Z = b.Z + StableMath.Cos(direction) * distance; beast.Y = Physics.GroundHeight(beast.X, beast.Z);
            beast.Target = p.Id; beast.Drive = 0.95;
            beast.Memory.Note(p.Id, b.X, b.Z, Now, 1);
            _calmUntil = 0;
        }
    }
}
