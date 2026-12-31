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
            p.Connection = null; p.LeftAt = Now; p.Held = Buttons.None; p.Commands.Clear(); p.Asked.Clear(); DropHook(p);
            Save(p);
        }

        private void BeginJoin(ClientConnection from, JoinMessage m)
        {
            if (m.Version != Protocol.Version) { Refuse(from, "Your game is a different version from this server."); return; }
            bool isKnown = IsToken(m.Token);
            string name = CleanName(m.Name), token = isKnown ? m.Token! : Guid.NewGuid().ToString();
            if (_ended.TryGetValue(token, out DeathReport? report)) { from.Link.Send(new DeadMessage(report)); return; }
            Task<CharacterSave?>? loading = isKnown && FindByToken(token) == null ? _persistence?.LoadCharacterAsync(token) : null;
            if (loading == null) { from.Joining = null; Admit(from, name, token, m.Calling, null); return; }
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
            if (p == null && save?.Death != null)
            {
                // A token whose character has died opens nothing. Its owner is told once more, and may begin again.
                _ended[token] = save.Death;
                from.Link.Send(new DeadMessage(save.Death));
                return;
            }
            if (p != null)
            {
                p.Connection?.Link.Close();
                p.Acknowledged = 0; p.Commands.Clear(); p.Asked.Clear(); p.Answered = 0; p.Name = name;
            }
            else
            {
                if (save == null && MustWait(from, new PendingJoin(name, token, wanted, NoSave))) return;
                if (_players.Count >= Simulation.MaxPlayers)
                {
                    // A place held for someone who dropped out can be given away.
                    ServerPlayer? away = _players.Find(q => !q.IsHere);
                    if (away == null) { Refuse(from, "This company already has four travellers."); return; }
                    if (away.IsUp) Remove(away); else Die(away);
                }
                RoadPoint? behind = save == null ? FindArrival() : null;
                p = MakePlayer(name, token, wanted, save, behind);
                _players.Add(p);
                FocusOnPlayers();
                ToastAll($"{p.Name} the {p.Calling.Name.ToLowerInvariant()} joins the company{(behind == null ? "" : ", a little way behind you on the road")}.", p);
            }
            p.TownVersion = 0; p.TownSentAt = -99;
            p.Connection = from;
            from.Player = p;
            from.Link.Send(new WelcomeMessage(p.Id, p.Token, Clock.Cycle, new Journal(p.Journal), TickCount, _wildSeed));
            if (from.IsClosed) Leave(from);
        }

        private static readonly Task<CharacterSave?> NoSave = Task.FromResult<CharacterSave?>(null);

        private ServerPlayer MakePlayer(string name, string token, CallingId? wanted, CharacterSave? save, RoadPoint? behind)
        {
            int id = NextId(), place = _players.Count;
            double x = save?.X ?? behind?.X ?? Gravehaven.SpawnX + (place % 2 != 0 ? 1.6 : -1.6) * Math.Ceiling(place / 2.0), z = save?.Z ?? behind?.Z ?? Gravehaven.SpawnZ - place * 0.4;
            if (save != null) Wedged.Free(Physics, ref x, Math.Max(save.Y, Physics.GroundHeight(x, z)), ref z);
            CallingId calling = save?.Calling ?? wanted ?? CallingId.Soldier;
            Calling c = Callings.Get(calling);
            WeaponId[] weapons = StartingWeapons(c, save);
            var body = new Body(x, Math.Max(save?.Y ?? 0, Physics.GroundHeight(x, z)) + 0.05, z, behind == null ? Gravehaven.SpawnYaw : GameMath.Heading(behind.Value.DirectionX, behind.Value.DirectionZ))
            {
                Calling = calling, Stamina = c.Breath,
                Weapon = save != null && Array.IndexOf(weapons, save.Weapon) >= 0 ? save.Weapon : c.Weapons[0],
            };
            var p = new ServerPlayer(id, token, name, calling, body) { Weapons = weapons, Pack = new Inventory(save?.Pack ?? c.Kit), NextWaveAt = Now + 20 };
            if (save == null) return p;
            p.Health = Math.Min(save.Health, p.FullHealth); p.Mana = Math.Min(save.Mana, p.Means.Mana); p.HasRoamed = save.HasRoamed; p.Oil = save.Oil; p.Food = save.Food; p.Sated = Math.Min(save.Sated, _pace.LongestMeal);
            p.Journal = new Journal(save.Journal); p.Deals = CopyDeals(save.Deals);
            p.Charm = _charms.Load(save.Charm, calling); p.Dawns = save.Dawns;
            p.SpellReadyAt = p.Charm.ReadyAt[(int)TrophyId.SaintVeteran]; // A chain that was wrecked is not mended by leaving.
            p.Encounters = save.Encounters; p.WasSheltered = save.WasSheltered;
            p.PacksMet = save.PacksMet; p.PackLessons = (PackLesson)save.PackLessons; p.Waves = save.Waves; p.NextWaveAt = Now + save.WaveWait;
            if (save.DownFor == null) return p;
            // Whoever left while dying is still dying.
            p.Health = 0; p.DownSince = Now - save.DownFor.Value; p.Foe = save.Foe; p.FoeBlow = save.FoeBlow;
            body.Begin(ActionId.Down);
            return p;
        }

        /// <summary>Characters from before callings existed keep what they had, and gain the arms of the one they choose.</summary>
        private static WeaponId[] StartingWeapons(Calling calling, CharacterSave? save)
        {
            var weapons = new List<WeaponId>();
            if (save?.Calling == null) weapons.AddRange(calling.Weapons);
            if (save != null) foreach (WeaponId w in save.Weapons) if (!weapons.Contains(w) && calling.WhyNotBear(w) == null) weapons.Add(w);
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
            SetGate(_lastPhase != DayPhase.Night);
            if (save.Hunt != null) Director.Load(save.Hunt); else if (_lastPhase != DayPhase.Day) Director.BeginPhase(_lastPhase);
            PackDirector.Resume();
            foreach (Grave g in save.Graves) Bury(g);
            // Without these, loading a world again would refill every purse and every patch of herbs.
            foreach (Townsperson n in _people) if (save.Purses.TryGetValue(n.Info.Id, out int left)) { n.Purse = left; n.PurseDay = Clock.Day; }
            foreach (KeyValuePair<int, int> taken in save.Taken)
            {
                if (taken.Key < 0 || taken.Key >= _gatherSpots.Count) continue;
                _gatherSpots[taken.Key].Amount = 0;
                _gatherSpots[taken.Key].GrowsBackAt = Now + Math.Min(taken.Value, _pace.GrowsBackAfter);
            }
        }

        /// <summary>Saves everyone and the world. Also happens every half minute.</summary>
        public void SaveAll()
        {
            if (_persistence == null) return;
            foreach (ServerPlayer p in _players) Save(p);
            SaveWorld();
        }

        private void SaveWorld()
        {
            if (_persistence == null) return;
            var world = new WorldSave { Time = Clock.Time, Day = Clock.Day, Stage = Stage, Weather = Weather, Hunt = Director.Save() };
            world.Graves.AddRange(_graves);
            foreach (Townsperson n in _people)
            {
                if (n.Info.Shop == null) continue;
                // What was sold yesterday still counts today, unless the purse has filled again.
                if (n.PurseDay > 0 && n.Purse + (long)(Clock.Day - n.PurseDay) * _pace.PursePerDay < Prices.DailyPurse) FillPurse(n);
                if (n.PurseDay == Clock.Day) world.Purses[n.Info.Id] = n.Purse;
            }
            for (int i = 0; i < _gatherSpots.Count; i++)
                if (_gatherSpots[i].Amount == 0) world.Taken.Add(new KeyValuePair<int, int>(i, (int)Math.Max(0, GameMath.RoundHalfUp(_gatherSpots[i].GrowsBackAt - Now))));
            _persistence.SaveWorld(world);
        }

        private void Save(ServerPlayer p)
        {
            _persistence?.SaveCharacter(p.Token, new CharacterSave
            {
                Name = p.Name, Health = p.IsUp ? GameMath.Clamp(p.Health, 1, p.FullHealth) : 0, Weapon = p.Body.Weapon, Weapons = new List<WeaponId>(p.Weapons), Pack = new Inventory(p.Pack),
                Journal = new Journal(p.Journal), X = p.Body.X, Y = p.Body.Y, Z = p.Body.Z, Oil = p.Oil, Calling = p.CallingId, Food = p.Food, Sated = p.Sated, Mana = p.Mana, HasRoamed = p.HasRoamed, Deals = CopyDeals(p.Deals),
                Charm = _charms.Save(p.Charm), Dawns = p.Dawns, Encounters = p.Encounters, WasSheltered = p.WasSheltered, PacksMet = p.PacksMet, PackLessons = (int)p.PackLessons, Waves = PackDirector.WavesToKeep(p), WaveWait = PackDirector.WaitToKeep(p), DownFor = p.IsUp ? (double?)null : Now - p.DownSince, Foe = p.IsUp ? null : p.Foe, FoeBlow = p.IsUp ? null : p.FoeBlow,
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
