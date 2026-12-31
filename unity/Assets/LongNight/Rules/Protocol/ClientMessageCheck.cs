#nullable enable
namespace LongNight.Rules
{
    /// <summary>
    /// Refuses any message with a value that an honest client could not send. The server applies it to every message,
    /// however it arrived. Range, ownership and state are checked afterwards, where each request is handled.
    /// </summary>
    public static class ClientMessageCheck
    {
        public const int LongestName = 20, LongestToken = 64;
        /// <summary>The largest whole number that a JavaScript client can count to.</summary>
        internal const long MostSequence = 9007199254740991;

        public static bool IsValid(ClientMessage? message)
        {
            switch (message)
            {
                case JoinMessage m: return m.Name != null && m.Name.Length >= 1 && m.Name.Length <= LongestName
                    && (m.Token == null || m.Token.Length <= LongestToken) && (m.Calling == null || IsKnown((int)m.Calling, Names.Callings.All.Count));
                case InputMessage m: return AreValid(m);
                case InteractMessage m: return m.Entity >= 0;
                case UseMessage m: return IsKnown(m.Item);
                case BuyMessage m: return m.Trader >= 0 && m.Goods.IsKnown;
                case SellMessage m: return m.Trader >= 0 && IsKnown(m.Item);
                case HaggleMessage m: return m.Trader >= 0;
                case CookMessage m: return IsKnown((int)m.Recipe, Names.Recipes.All.Count);
                case GiveMessage m: return m.To >= 0 && IsKnown(m.Item);
                case CastMessage m: return m.Target >= 0;
                case AuraMessage m: return m.To == AuraKind.Mending || m.To == AuraKind.Shadow;
                case HookMessage m: return IsFinite(m.Yaw);
                case EquipMessage m: return IsKnown((int)m.Weapon, Names.Weapons.All.Count);
                case WearMessage m: return AreValid(m);
                case RiteMessage m: return m.Trophy == null || IsKnown((int)m.Trophy, Names.Trophies.All.Count);
                case LanternMessage _:
                case CampMessage _: return true;
                case PingMessage m: return IsFinite(m.Clock);
                case DevMessage m: return m.Command != null && m.Command.Length <= DevMessage.LongestCommand && IsFinite(m.A) && IsFinite(m.B);
                default: return false;
            }
        }

        private static bool AreValid(InputMessage m)
        {
            if (m.Commands == null || m.Commands.Count < 1 || m.Commands.Count > InputMessage.MostCommands) return false;
            for (int i = 0; i < m.Commands.Count; i++)
            {
                InputCommand c = m.Commands[i];
                bool valid = c.Sequence >= 0 && c.Sequence <= MostSequence && IsUnit(c.MoveX) && IsUnit(c.MoveZ) && IsFinite(c.Yaw)
                    && c.Buttons >= Buttons.None && c.Buttons <= Buttons.All;
                if (!valid) return false;
            }
            return true;
        }

        private static bool AreValid(WearMessage m)
        {
            if (m.Worn == null || m.Worn.Count > Trophies.MostWorn) return false;
            for (int i = 0; i < m.Worn.Count; i++) if (!IsKnown((int)m.Worn[i], Names.Trophies.All.Count)) return false;
            return true;
        }

        private static bool IsKnown(ItemId item) => IsKnown((int)item, Items.Count);
        private static bool IsKnown(int value, int count) => value >= 0 && value < count;
        /// <summary>Not true for NaN.</summary>
        private static bool IsUnit(double v) => v >= -1 && v <= 1;
        private static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }
}
