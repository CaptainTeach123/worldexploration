#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;

namespace LongNight.Rules
{
    // Joining, leaving and saving.
    public sealed partial class GameServer
    {
        private const int MostStrikes = 20;
        /// <summary>How long a place is held for someone who has dropped out.</summary>
        private const double HoldPlaceFor = 120;

        private readonly List<ClientConnection> _joining = new List<ClientConnection>();

        /// <summary>Takes on a client. Nothing happens until it sends a join message.</summary>
        public ClientConnection Connect(IClientLink link) => new ClientConnection(this, link);

        internal void Receive(ClientConnection from, ClientMessage? message)
        {
            if (from.IsClosed) return;
            if (!ClientMessageCheck.IsValid(message)) { if (++from.Strikes > MostStrikes) from.Link.Close(); return; }
            if (message is JoinMessage join) { if (from.Player == null && from.Joining == null) BeginJoin(from, join); }
            else if (from.Player != null && from.Player.Connection == from) Handle(from.Player, message!);
        }

        internal void Leave(ClientConnection connection)
        {
            connection.IsClosed = true;
            ServerPlayer? p = connection.Player;
            if (p == null || p.Connection != connection) return;
            p.Connection = null; p.LeftAt = Now; p.Held = Buttons.None; p.Commands.Clear();
            Save(p);
        }

        private void BeginJoin(ClientConnection from, JoinMessage m)
        {
            if (m.Version != Protocol.Version) { Refuse(from, "Your game is a different version from this server."); return; }
            string name = CleanName(m.Name), token = IsToken(m.Token) ? m.Token! : Guid.NewGuid().ToString();
            Task<CharacterSave?>? loading = FindByToken(token) == null ? _persistence?.LoadCharacterAsync(token) : null;
            if (loading == null) { Admit(from, name, token, m.Calling, null); return; }
            from.Joining = new PendingJoin(name, token, m.Calling, loading);
            _joining.Add(from);
            if (loading.IsCompleted) FinishJoins();
        }

        /// <summary>Lets in everyone whose character has been loaded.</summary>
        private void FinishJoins()
        {
            for (int i = 0; i < _joining.Count;)
            {
                ClientConnection from = _joining[i];
                PendingJoin join = from.Joining!;
                if (!join.Loading.IsCompleted) { i++; continue; }
                _joining.RemoveAt(i);
                from.Joining = null;
                // Starting afresh here would save a new character over the one that could not be read.
                if (join.Loading.Status != TaskStatus.RanToCompletion) { Refuse(from, "Your character could not be loaded. Please try again."); continue; }
                Admit(from, join.Name, join.Token, join.Calling, join.Loading.Result);
            }
        }

        private void Admit(ClientConnection from, string name, string token, CallingId? wanted, CharacterSave? save)
        {
            // Loading takes time, and the same traveller may have arrived twice in it. Look again, or there would be
            // two of them, each with the whole pack.
            ServerPlayer? p = FindByToken(token);
            if (p != null)
            {
                p.Connection?.Link.Close();
                p.Acknowledged = 0; p.Commands.Clear(); p.Name = name;
            }
            else
            {
                if (_players.Count >= Simulation.MaxPlayers)
                {
                    // A place held for someone who dropped out can be given away.
                    ServerPlayer? away = _players.Find(q => !q.IsHere);
                    if (away == null) { Refuse(from, "This company already has four travellers."); return; }
                    Remove(away);
                }
                p = MakePlayer(name, token, wanted, save);
                _players.Add(p);
                FocusOnPlayers();
                ToastAll($"{p.Name} the {p.Calling.Name.ToLowerInvariant()} joins the company.", p);
            }
            p.Connection = from;
            from.Player = p;
            from.Link.Send(new WelcomeMessage(p.Id, p.Token, Clock.Cycle, new Journal(p.Journal), TickCount));
            if (from.IsClosed) Leave(from);
        }

        private ServerPlayer MakePlayer(string name, string token, CallingId? wanted, CharacterSave? save)
        {
            int id = NextId(), place = _players.Count;
            double x = save?.X ?? Gravehaven.SpawnX + (place % 2 != 0 ? 1.6 : -1.6) * Math.Ceiling(place / 2.0), z = save?.Z ?? Gravehaven.SpawnZ - place * 0.4;
            CallingId calling = save?.Calling ?? wanted ?? CallingId.Soldier;
            Calling c = Callings.Get(calling);
            WeaponId[] weapons = StartingWeapons(c, save);
            var body = new Body(x, Math.Max(save?.Y ?? 0, Physics.GroundHeight(x, z)) + 0.05, z, Gravehaven.SpawnYaw)
            {
                Calling = calling,
                Weapon = save != null && Array.IndexOf(weapons, save.Weapon) >= 0 ? save.Weapon : c.Weapons[0],
            };
            var p = new ServerPlayer(id, token, name, calling, body) { Weapons = weapons, Pack = new Inventory(save?.Pack ?? c.Kit) };
            if (save == null) return p;
            p.Health = save.Health; p.Oil = save.Oil; p.Food = save.Food; p.Sated = save.Sated;
            p.Journal = new Journal(save.Journal); p.Deals = CopyDeals(save.Deals);
            return p;
        }

        /// <summary>Characters from before callings existed keep what they had, and gain the arms of the one they choose.</summary>
        private static WeaponId[] StartingWeapons(Calling calling, CharacterSave? save)
        {
            var weapons = new List<WeaponId>();
            if (save?.Calling == null) weapons.AddRange(calling.Weapons);
            if (save != null) foreach (WeaponId w in save.Weapons) if (!weapons.Contains(w)) weapons.Add(w);
            return weapons.ToArray();
        }

        private static void Refuse(ClientConnection from, string reason) => from.Link.Send(new RefusedMessage(reason));

        private ServerPlayer? FindByToken(string token)
        {
            foreach (ServerPlayer p in _players) if (p.Token == token) return p;
            return null;
        }

        private ServerPlayer? FindPlayer(int id)
        {
            foreach (ServerPlayer p in _players) if (p.Id == id) return p;
            return null;
        }

        /// <summary>Keeps letters, digits, spaces, hyphens and apostrophes.</summary>
        private static string CleanName(string name)
        {
            var clean = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                bool pair = char.IsSurrogatePair(name, i);
                if (IsNameCharacter(name, i)) { clean.Append(name[i]); if (pair) clean.Append(name[i + 1]); }
                if (pair) i++;
            }
            string trimmed = clean.ToString().Trim();
            return trimmed.Length == 0 ? "Traveller" : trimmed;
        }

        private static bool IsNameCharacter(string text, int i)
        {
            switch (CharUnicodeInfo.GetUnicodeCategory(text, i))
            {
                case UnicodeCategory.UppercaseLetter:
                case UnicodeCategory.LowercaseLetter:
                case UnicodeCategory.TitlecaseLetter:
                case UnicodeCategory.ModifierLetter:
                case UnicodeCategory.OtherLetter:
                case UnicodeCategory.DecimalDigitNumber:
                case UnicodeCategory.LetterNumber:
                case UnicodeCategory.OtherNumber: return true;
                default: return text[i] == ' ' || text[i] == '\'' || text[i] == '’' || text[i] == '-';
            }
        }

        private static bool IsToken(string? token)
        {
            if (token == null || token.Length != 36) return false;
            foreach (char c in token) if (!((c >= 'a' && c <= 'f') || (c >= '0' && c <= '9') || c == '-')) return false;
            return true;
        }

        private void Remove(ServerPlayer p) { Save(p); _players.Remove(p); }

        // --- Saving ---

        /// <summary>Brings back a saved world. Call it before anyone joins.</summary>
        public void Restore(WorldSave save)
        {
            Clock.Time = save.Time; Clock.Day = save.Day; Stage = save.Stage; _weather.Current = save.Weather;
            _lastPhase = Clock.Phase;
            if (_lastPhase == DayPhase.Night) WakeCreatures();
            SetGate(_lastPhase != DayPhase.Night);
            // Without these, loading a world again would refill every purse and every patch of herbs.
            foreach (Townsperson n in _people) if (save.Purses.TryGetValue(n.Info.Id, out int left)) { n.Purse = left; n.PurseDay = Clock.Day; }
            foreach (KeyValuePair<int, int> taken in save.Taken)
            {
                if (taken.Key < 0 || taken.Key >= _gatherSpots.Count) continue;
                _gatherSpots[taken.Key].Amount = 0;
                _gatherSpots[taken.Key].GrowsBackAt = Now + taken.Value;
            }
        }

        /// <summary>Saves everyone and the world. Also happens every half minute.</summary>
        public void SaveAll()
        {
            if (_persistence == null) return;
            foreach (ServerPlayer p in _players) Save(p);
            var world = new WorldSave { Time = Clock.Time, Day = Clock.Day, Stage = Stage, Weather = Weather };
            foreach (Townsperson n in _people) if (n.Info.Shop != null && n.PurseDay == Clock.Day) world.Purses[n.Info.Id] = n.Purse;
            for (int i = 0; i < _gatherSpots.Count; i++)
                if (_gatherSpots[i].Amount == 0) world.Taken.Add(new KeyValuePair<int, int>(i, (int)Math.Max(0, GameMath.RoundHalfUp(_gatherSpots[i].GrowsBackAt - Now))));
            _persistence.SaveWorld(world);
        }

        private void Save(ServerPlayer p)
        {
            _persistence?.SaveCharacter(p.Token, new CharacterSave
            {
                Name = p.Name, Health = Math.Max(25, p.Health), Weapon = p.Body.Weapon, Weapons = new List<WeaponId>(p.Weapons), Pack = new Inventory(p.Pack),
                Journal = new Journal(p.Journal), X = p.Body.X, Y = p.Body.Y, Z = p.Body.Z, Oil = p.Oil, Calling = p.CallingId, Food = p.Food, Sated = p.Sated, Deals = CopyDeals(p.Deals),
            });
        }

        private static Dictionary<string, Deal> CopyDeals(Dictionary<string, Deal> deals)
        {
            var copy = new Dictionary<string, Deal>();
            foreach (KeyValuePair<string, Deal> d in deals) copy[d.Key] = d.Value.Copy();
            return copy;
        }
    }
}
