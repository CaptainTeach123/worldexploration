#nullable enable
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using LongNight.View;
using UnityEngine;

namespace LongNight.Play
{
    // What is seen and heard of it, every frame.
    internal sealed partial class Visit
    {
        private ActionId _lastAct;

        /// <summary>What the player's own body does is heard and seen at once, from the prediction.</summary>
        private void Strokes(Vector3 player, bool up, float dt)
        {
            Body? b = _session.Body;
            ActionId act = b?.Action ?? ActionId.Move;
            bool begins = act != _lastAct || (act == ActionId.Dodge && b!.ActionTime < _lastDodge);
            _lastAct = act;
            _lastDodge = act == ActionId.Dodge ? (float)b!.ActionTime : 0;
            if (_isBreathless) { _isBreathless = false; _t.Interface.Hud.Breathless(); _t.Sound.Play("refuse"); }
            bool ranged = b != null && Weapons.Get(b.Weapon).Ranged;
            if (begins && up)
            {
                Vector3 at = player + Vector3.up * 1.2f;
                if (act == ActionId.Light1 || act == ActionId.Light2) _t.Sound.Play(ranged ? "gear_rattle" : "swing", at);
                else if (act == ActionId.Riposte) _t.Sound.Play("riposte_thrust", at);
                else if (act == ActionId.Heavy) _t.Sound.Play(ranged ? "gear_rattle" : "swing_heavy", at);
                else if (act == ActionId.Dodge)
                {
                    _t.Sound.Play("dodge", at);
                    _t.Specks.Throw(Speck.Dust, player + Vector3.up * 0.1f, Vector3.up * 0.2f, 0.7f, 6, 0.4f, 0.8f, 0.3f);
                }
                _fired = false;
            }
            if (ranged && up && !_fired && Weapons.Get(b!.Weapon).AttackFor(act) is Attack a && b.ActionTime >= a.Windup)
            {
                _fired = true;
                if (_session.Snapshot!.Self.Pack[ItemId.Bolt] > 0) { _t.Sound.Play("crossbow", player + Vector3.up * 1.3f); _t.Camera.Kick(-Space.Heading(b.Yaw) * 0.18f); _t.Input.Rumble(0.3f, 0.6f, 0.1f); }
                else _t.Sound.Play("refuse");
            }
            _lines.Dodge(player, up && act == ActionId.Dodge);
            Vector3 heading = Space.Heading(_intent.Yaw);
            float reach = !ranged || !up ? 0 : (float)_session.Physics.Raycast(_session.View.X, _session.View.Y + 1.25, _session.View.Z, StableMath.Sin(_intent.Yaw), 0, StableMath.Cos(_intent.Yaw), 26);
            bool aims = ranged && up && !_t.Interface.IsBusy && (act == ActionId.Block || act == ActionId.Light1 || act == ActionId.Light2 || act == ActionId.Heavy || _danger.Level > 0.4);
            _lines.Aim(player, heading, Mathf.Max(1.5f, reach), aims, _groundAt, dt);
        }
        private bool _fired;

        private void Look(Vector3 player, Remote? beast, bool up, float dt)
        {
            float lead = 0;
            if (_t.Settings.LeadsAim && up && !_t.Interface.IsBusy)
            {
                if (_t.Input.Gamepad) lead = 0.6f;
                else { Vector2 p = _t.Input.Pointer; lead = Mathf.Clamp01(new Vector2(p.x / Mathf.Max(1, Screen.width) * 2 - 1, p.y / Mathf.Max(1, Screen.height) * 2 - 1).magnitude); }
            }
            _solemn = Mathf.MoveTowards(_solemn, _t.Interface.Moments.IsTrophyOpen || !up ? 1 : 0, dt * 0.35f);
            bool fight = _danger.Phase > 0 && beast != null;
            Vector3? lean = fight ? Space.Point(beast!.Pose) : _pack.Press == PackPress.Pressed ? MiddleOfPack() : (Vector3?)null;
            _t.Camera.Follow(new Shot { player = player, lead = Space.Heading(_intent.Yaw) * lead, beast = lean, bossPhase = fight ? _danger.Phase : 0, solemn = Mathf.SmoothStep(0, 1, _solemn) }, dt);
            _t.World.SetFocus(player);
            _t.World.SetIndoor(_shelter);
            _t.Sound.Listen(player + Vector3.up * 1.6f, _t.Camera.Yaw);
        }

        /// <summary>Where most of them are, for the view to lean to.</summary>
        private Vector3? MiddleOfPack()
        {
            Vector3 sum = Vector3.zero; int n = 0;
            foreach (KeyValuePair<int, Remote> r in _session.Remotes)
            {
                if (!Targets.IsFiend(r.Value.State.Kind) || GameMath.Distance(r.Value.Pose.X, r.Value.Pose.Z, _session.View.X, _session.View.Z) > 12) continue;
                sum += Space.Point(r.Value.Pose); n++;
            }
            return n < 2 ? (Vector3?)null : sum / n;
        }

        private void Mood(SnapshotMessage s, Vector3 player, bool up, float dt)
        {
            if (Time.time > _nextPlace)
            {
                _nextPlace = Time.time + 0.25f;
                _place = _places.Place(_session.View.X, _session.View.Z);
                _shelter = (float)_places.Shelter(_session.View.X, _session.View.Z);
            }
            _t.Sound.Mood(new SoundMood
            {
                listener = player, place = _place, cycle = (float)s.World.Time, night = PhaseOf(s) == DayPhase.Night, weather = s.World.Weather.Name(), wetness = (float)s.World.Wetness,
                danger = Mathf.Max((float)_danger.Level, (float)_pack.Level), beast = _danger.Beast?.Name() ?? "", bossPhase = _danger.Phase, hush = Mathf.Max(_pack.Press == PackPress.Pressed ? 0 : (float)_danger.Hush, (float)_pack.Hush), health = up ? (float)(s.Self.Health / s.Self.MaxHealth) : 1,
                breath = (float)((_session.Body?.Stamina ?? s.Self.MaxStamina) / s.Self.MaxStamina), dead = !up, victory = _danger.Victory, indoors = _shelter > 0.5f,
            });
            _picture.Step(new PictureState
            {
                hurt = _feedback.Hurt, weak = up ? Mathf.Clamp01((0.35f - (float)(s.Self.Health / s.Self.MaxHealth)) / 0.35f) : 0, dead = !up, pact = s.Self.IsUnderPact, spared = s.Self.IsSpared, dread = Mathf.Max((float)_danger.Level, (float)_pack.Level * 0.7f), threat = _heralds.Threat,
            }, dt);
            if (up && _wasDown) _t.Sound.Play("parry", player + Vector3.up);
            _wasDown = !up;
        }

        private void ShowHud(SnapshotMessage s, Remote? beast, bool up, float dt)
        {
            HudView hud = _t.Interface.Hud;
            string? prompt = null;
            if (_target != null && !_t.Interface.IsBusy)
            {
                // What is in the pack counts too: she may share a herb while she stands before the next one.
                bool isFull = _target.State.Kind == EntityKind.Gather && Words.IsFull(_target.State.Name, s.Self.Pack);
                if (_target.Id != _promptFor || _target.State.Health != _promptHealth || isFull != _promptFull) { _promptFor = _target.Id; _promptFull = isFull; _promptHealth = _target.State.Health; _prompt = Words.Prompt(_target.State); if (_target.State.Kind == EntityKind.Fire && s.Self.Body.Calling == CallingId.Cook) _prompt += $", or {_t.Input.NameOf(PlayAction.Cook)} to cook"; if (_target.State.Kind == EntityKind.Fire && PhaseOf(s) != DayPhase.Day) _prompt += $", or kneel with {_t.Input.NameOf(PlayAction.Crouch)} and rest"; if (isFull) _prompt = Words.FullPrompt(_target.State.Name!); }
                prompt = _prompt;
            }
            else _promptFor = -1;
            _asked = -1;
            string? sign = prompt == null && up && !_t.Interface.IsBusy ? SignOfShop() : null;
            // Goods on a shelf can be asked for from there, while their trader is within hearing.
            if (sign != null && _asked >= 0) { prompt = sign; sign = null; }
            bool fight = _danger.Phase > 0 && beast != null && _danger.Beast != null;
            Remote? leader = fight ? null : LeaderOfPack();
            FindTracks(s.Self);
            hud.Step(new HudFrame
            {
                snapshot = s, cycle = _session.Cycle, stamina = _session.Body?.Stamina ?? 0, prompt = up ? prompt : null, sign = sign, belt = _belt, tracks = _tracks, gamepad = _t.Input.Gamepad, dt = dt,
                chosen = up && IsChosen(s),
                boss = fight ? Species.Of(_danger.Beast!.Value).Name : leader != null ? FiendNature.Of(FiendKind.Reeve).Name : null, bossHealth = (float)((fight ? beast : leader)?.State.Health ?? 0), patient = _patient?.State.Name, patientId = _patient?.Id ?? 0, canMendPatient = _patient != null && Words.CanMend(_patient.State), riposte = _session.Body?.Riposte ?? 0, hasQuarry = _quarry != null, bossWord = !fight && leader != null ? "" : beast != null && beast.State.Bare ? "Laid bare" : "",
            });
            if (_t.Settings.ShowsMeasure && Time.frameCount % 20 == 0) hud.Measure(Measure()); else if (!_t.Settings.ShowsMeasure) hud.Measure(null);
        }

        /// <summary>The leader of a pack that is here, near enough to be struck at. Its health is shown as that of a beast is.</summary>
        private Remote? LeaderOfPack()
        {
            if (_pack.Press != PackPress.Pressed) return null;
            foreach (KeyValuePair<int, Remote> r in _session.Remotes)
                if (r.Value.State.Kind == EntityKind.Reeve && r.Value.State.Health > 0 && GameMath.Distance(r.Value.Pose.X, r.Value.Pose.Z, _session.View.X, _session.View.Z) < 22) return r.Value;
            return null;
        }

        private static bool IsChosen(SnapshotMessage s) { foreach (PartyMember m in s.Party) if (m.Id == s.Self.Id) return m.Chosen; return false; }

        private int _signFor = -1;
        private string _sign = "";
        private Goods? _seenGoods;
        private float _seenUntil;

        /// <summary>The words over a door that the player stands before, or the thing on a shelf that he stands nearest to.</summary>
        private string? SignOfShop()
        {
            if (_session.Town == null) return null;
            double x = _session.View.X, z = _session.View.Z;
            System.Collections.Generic.IReadOnlyList<ShopRoom> rooms = ShopRoom.In(_session.Map);
            for (int i = 0; i < rooms.Count; i++)
            {
                ShopRoom r = rooms[i];
                if (GameMath.Distance(x, z, r.House.X, r.House.Z) > 12) continue;
                bool isOpen = _session.Town.Shops[(int)r.Shop];
                if (r.Contains(x, z))
                {
                    if (!isOpen || !(WorldExtras.GoodsAt(_t.World, r.Shop, Space.Point(_session.View)) is Goods goods)) return null;
                    _asked = TraderIn(r);
                    SelfState self = _session.Snapshot!.Self;
                    bool isOwned = goods.IsWeapon && System.Linq.Enumerable.Contains(self.Weapons, goods.Weapon);
                    if (isOwned) _asked = -1;
                    int today = _session.Snapshot.World.Day;
                    bool wasTold = _told.TryGetValue(_asked, out (ShopEvent Shop, int Day) told);
                    int? price = Words.PriceToday(goods, self.Body.Calling, wasTold ? told.Shop : null, wasTold && told.Day == today);
                    // Told apart from doors, which count up from 0.
                    int shelf = -2 - (isOwned ? 1 : 0) - (_asked < 0 ? 2 : 0) - 4 * (price ?? 0);
                    if (!(_seenGoods is Goods old && old.Equals(goods)) || _signFor != shelf) { _seenGoods = goods; _signFor = shelf; _sign = Words.OnShelf(goods, _asked >= 0, price, isOwned); }
                    _seenUntil = Time.time + 25;
                    return _sign;
                }
                if (r.IsWorkshop || r.Doorstep.DistanceTo(x, z) > 1.9) continue;
                int key = i * 2 + (isOpen ? 1 : 0);
                if (key != _signFor) { _signFor = key; _sign = Words.ShopDoor(r.Shop, isOpen); }
                return _sign;
            }
            return null;
        }

        /// <summary>Whom to ask about the goods that the player looks at, or -1.</summary>
        private int _asked = -1;

        /// <summary>What each trader last offered, and on which day. A price that was argued about holds until the next.</summary>
        private readonly System.Collections.Generic.Dictionary<int, (ShopEvent Shop, int Day)> _told = new System.Collections.Generic.Dictionary<int, (ShopEvent Shop, int Day)>();

        /// <summary>The keeper of a shop while he is in it. He hears every shelf, as in the rules.</summary>
        private int TraderIn(ShopRoom room)
        {
            foreach (System.Collections.Generic.KeyValuePair<int, Remote> r in _session.Remotes)
            {
                if (r.Value.State.Kind != EntityKind.Npc || r.Value.State.Look != ShopRoom.LookOfKeeper(room.Shop)) continue;
                double x = r.Value.State.X, z = r.Value.State.Z;
                if (room.Contains(x, z)) return r.Key;
            }
            return -1;
        }

        private readonly System.Collections.Generic.List<Vector2> _tracks = new System.Collections.Generic.List<Vector2>();

        /// <summary>From the places of beasts to the edge of the picture on their side.</summary>
        private void FindTracks(SelfState self)
        {
            _tracks.Clear();
            if (self.Tracks == null) return;
            Quaternion toScreen = Quaternion.Euler(0, -_t.Camera.Yaw, 0);
            for (int i = 0; i < self.Tracks.Count; i++)
            {
                Vector3 to = toScreen * (Space.Point(self.Tracks[i].X, 0, self.Tracks[i].Z) - Space.Point(_session.View.X, 0, _session.View.Z));
                // What can be seen needs no mark.
                if (to.sqrMagnitude > 14 * 14) _tracks.Add(new Vector2(to.x, to.z).normalized);
            }
        }

        private int _promptFor = -1;
        private double? _promptHealth;
        private bool _promptFull;
        private string? _prompt;
        private float _frameTime = 0.016f;

        private string Measure()
        {
            _frameTime = Mathf.Lerp(_frameTime, Time.smoothDeltaTime, 0.5f);
            Prediction? p = _session.Prediction;
            return $"{1 / Mathf.Max(0.0001f, _frameTime):0} pictures a second, {_frameTime * 1000:0.0} ms\nanswer in {_session.Ping:0} ms, {p?.Pending ?? 0} steps ahead\n{p?.Corrections ?? 0} corrections, last {(p?.Error ?? 0) * 100:0.0} cm\n{_session.Remotes.Count} things near{(HasShortcuts ? "\nF2 out on the road, and back into the city\nF6 night, F7 a wave (Shift: the third), F8 first light, F9 whole again, F10 a great beast\nF4 a swarm, twice as many each time (Shift: send them away)" : "")}\nat {_session.View.X:0}, {_session.View.Y:0}, {_session.View.Z:0}, {_place}";
        }

        /// <summary>The trophy comes when the dust has settled, and never during a fight.</summary>
        private void ShowTrophy(bool up)
        {
            if (_trophies.Count == 0 || !up || _t.Interface.IsBusy || _danger.Phase > 0 || (_trophyAt > 0 && Time.time < _trophyAt)) { if (_trophies.Count > 0 && _trophyAt <= 0) _trophyAt = Time.time + 5; return; }
            if (_trophyAt <= 0) { _trophyAt = Time.time + 5; return; }
            (TrophyId id, int degree) = _trophies.Dequeue();
            _trophyAt = 0;
            _t.Interface.Moments.ShowTrophy(id, degree, () => _t.Interface.Hud.Note("It is in your journal. Up to three are worn at once."));
        }
        private float _trophyAt;
    }
}
