#nullable enable
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using LongNight.Sound;
using UnityEngine;

namespace LongNight.Play
{
    // What the player wants.
    internal sealed partial class Visit
    {
        private Intent Controls()
        {
            const Buttons efforts = Buttons.Light | Buttons.Heavy | Buttons.Dodge;
            Buttons accepted = Accepted;
            Intent want = _intent.Step(accepted);
            // The rules refuse whoever has no breath left.
            if (_session.Body is Body b && (want.Buttons & ~b.Held & accepted & efforts) != 0 && b.Stamina < 8 && !((want.Buttons & Buttons.Dodge) != 0 && b.Hemmed >= Bodies.HemmedTime)) _isBreathless = true;
            return want;
        }
        private bool _isBreathless;

        private bool IsUrgent() => _intent.IsUrgent(Accepted);
        private Buttons Accepted => _session.Body is Body b ? PlayerStep.Accepts(b) : Buttons.None;

        private void ReadInput(float dt)
        {
            InputReader input = _t.Input;
            InterfaceRoot ui = _t.Interface;
            if (ui.Moments.IsTrophyOpen && (input.Pressed(PlayAction.Pause))) ui.Moments.Take();
            else if (ui.IsPageOpen)
            {
                if (TurnsLeaf(input, ui)) { }
                else if (input.ClosesPage) ui.Close();
                else if (input.TurnsPage != 0) ui.TurnPage(input.TurnsPage);
                ui.SteerMap(input.MapSteer, input.Gamepad, dt);
            }
            else if (!ui.IsBusy)
            {
                if (input.Pressed(PlayAction.Pause)) ui.OpenPause(PlaceName, _leave, _quit);
                else if (input.Pressed(PlayAction.Journal)) ui.OpenJournal();
                else if (input.Pressed(PlayAction.Map)) ui.OpenMap();
                else if (input.Pressed(PlayAction.Pack)) ui.OpenPack();
                else Act(input, dt);
            }
            if (ui.IsBusy) { _intent.Clear(); _wish = null; return; }

            GroundPoint? pointer = null;
            if (!input.Gamepad && _t.Camera.OnGround(input.Pointer, (float)_session.View.Y + 1, out Vector3 at)) pointer = Space.Ground(at);
            _pointer = pointer;
            AimTarget? help = null;
            if (input.Gamepad && _t.Settings.Assists && _session.Body != null)
            {
                Remote? beast = Targets.NearestBeast(_session.Remotes, _session.View, Weapons.Get(_session.Body.Weapon).Ranged ? 24 : 8, out double d);
                Remote? small = Targets.NearestFiend(_session.Remotes, _session.View, Weapons.Get(_session.Body.Weapon).Ranged ? 20 : 5, out double near);
                if (small != null && near < d) { beast = small; d = near; }
                if (beast != null) help = new AimTarget { X = beast.Pose.X, Z = beast.Pose.Z, Distance = d };
            }
            RawInput raw = input.Read(pointer);
            if (!_aimed && _session.Snapshot != null) { _aimed = true; _intent.Yaw = _session.Snapshot.Self.Body.Yaw; }
            _intent.Frame(raw, Space.ToRulesYaw(_t.Camera.Yaw), _session.View, help, dt);
        }

        /// <summary>The keys of the pack, the journal and the map go from one to the other. On the page of the pack there are a few more.</summary>
        private static bool TurnsLeaf(InputReader input, InterfaceRoot ui)
        {
            if (!ui.IsPackOpen)
            {
                if (!ui.LeadsToPack || !input.Pressed(PlayAction.Pack)) return false;
                ui.OpenPack();
                return true;
            }
            ui.SetPackHelp(input.Gamepad);
            if (input.Pressed(PlayAction.Pack)) ui.Close();
            else if (input.Pressed(PlayAction.Journal)) ui.OpenJournal();
            else if (input.Pressed(PlayAction.Map)) ui.OpenMap();
            else if (input.Pressed(input.Gamepad ? PlayAction.BeltUse : PlayAction.Interact)) ui.ActOnPack();
            else
            {
                for (int i = 0; i < Belt.Keys; i++) if (input.Pressed(PlayAction.Slot1 + i)) { ui.PutOnBelt(i); return true; }
                return false;
            }
            return true;
        }

        private void Act(InputReader input, float dt)
        {
            SelfState self = _session.Snapshot!.Self;
            if (input.Pressed(PlayAction.TurnLeft)) _t.Camera.Turn(1);
            if (input.Pressed(PlayAction.TurnRight)) _t.Camera.Turn(-1);
            if (input.Pressed(PlayAction.ZoomIn)) _t.Camera.Zoom(3);
            if (input.Pressed(PlayAction.ZoomOut)) _t.Camera.Zoom(-3);
            float scroll = input.Scroll;
            if (scroll != 0) _t.Camera.Zoom(Mathf.Clamp(scroll, -1, 1) * 1.6f);
            Vector2 stick = input.ViewStick;
            if (Mathf.Abs(stick.y) > 0.3f) _t.Camera.Zoom(stick.y * dt * 14);
            if (input.Pressed(PlayAction.Debug)) _t.Settings.ToggleMeasure();
            if (self.Health <= 0) return;
            if (input.Pressed(PlayAction.WayOut)) _ways.ToggleWayOut();

            if (input.Pressed(PlayAction.Interact) && _target != null)
            {
                _session.Send(new InteractMessage(_target.Id));
                EntityKind kind = _target.State.Kind;
                if (kind == EntityKind.Player) _stage.Busy("revive", 3.6f);
                else if (kind == EntityKind.Gather || kind == EntityKind.Sign) { _stage.Busy("gather", 1.1f); if (kind == EntityKind.Gather) _t.Sound.Play("gather", Space.Point(_target.Pose) + Vector3.up * 0.3f); }
                else if (kind == EntityKind.Fire || kind == EntityKind.Clue || kind == EntityKind.Grave) _stage.Busy("kneel", 1.4f);
            }
            else if (input.Pressed(PlayAction.Interact) && _asked >= 0) _session.Send(new InteractMessage(_asked));
            if (input.Pressed(PlayAction.Lantern)) { _session.Send(new LanternMessage()); _t.Sound.PlayLayer(new Layer("gear_rattle", 1.4, 1.2), _stage.Ear, 1); }
            if (input.Pressed(PlayAction.Camp)) MakeCamp(self);
            if (input.Pressed(PlayAction.Rite)) _session.Send(new RiteMessage());
            ReadCraft(input, self, dt);
            if (input.Pressed(PlayAction.Cook))
            {
                if (self.Body.Calling == CallingId.Cook) _t.Interface.OpenPot();
                else { _t.Interface.Hud.Note("You would only burn it. That is work for a cook."); _t.Sound.Play("refuse"); }
            }
            if (input.Pressed(PlayAction.Swap) && self.Weapons.Count > 1)
            {
                int at = 0;
                for (int i = 0; i < self.Weapons.Count; i++) if (self.Weapons[i] == self.Body.Weapon) at = i;
                _session.Send(new EquipMessage(self.Weapons[(at + 1) % self.Weapons.Count]));
                _t.Sound.PlayLayer(new Layer("gear_rattle", 1.6), _stage.Ear, 1);
            }
            if (self.Pack[Places[_belt]] <= 0) _belt = Places.Next(self.Pack, _belt, 1);
            if (input.Pressed(PlayAction.BeltNext)) { _belt = Places.Next(self.Pack, _belt, 1); _t.Sound.Play("ui_move"); }
            if (input.Pressed(PlayAction.BeltBack)) { _belt = Places.Next(self.Pack, _belt, -1); _t.Sound.Play("ui_move"); }
            if (input.Pressed(PlayAction.BeltUse)) Use(Places[_belt], self);
            for (int i = 0; i < Belt.Keys; i++) if (input.Pressed(PlayAction.Slot1 + i)) Use(Places[i], self);
        }

        /// <summary>
        /// F2 puts whoever plays alone in the editor on the road outside the city, and from anywhere outside back into it.
        /// For trying the night out, only in the editor, alone, and while the measurements are shown (F3): F6 is nightfall, F7
        /// calls a wave, with Shift the third one, F4 calls 12 at once,
        /// and at each press twice as many, up to 192, with Shift it sends all of them away, F8 is half a minute before first light, F9 makes whole again, and F10 calls a great beast.
        /// </summary>
        private void ReadShortcuts(bool up)
        {
            UnityEngine.InputSystem.Keyboard? keys = UnityEngine.InputSystem.Keyboard.current;
            if (!HasShortcuts || keys == null || _t.Interface.IsBusy) return;
            if (keys.f2Key.wasPressedThisFrame && up)
            {
                bool home = !_session.Map.IsSanctuary(_session.View.X, _session.View.Z);
                _session.Send(home ? new DevMessage("tp", 0, -8) : new DevMessage("road", 600)); _t.Interface.Hud.Note(home ? "Back in the city." : "Out on the road. F2 again brings you back.");
            }
            if (!_t.Settings.ShowsMeasure) return;
            void Say(string command, double a = 0) { _session.Send(new DevMessage(command, a)); _t.Interface.Hud.Note(command + (a == 0 ? "" : " " + a)); }
            if (keys.f6Key.wasPressedThisFrame) Say("night");
            if (keys.f7Key.wasPressedThisFrame) Say("wave", keys.shiftKey.isPressed ? 3 : 1);
            if (keys.f4Key.wasPressedThisFrame) { if (keys.shiftKey.isPressed) { _swarm = 0; Say("peace"); } else { _swarm = _swarm is 0 or 192 ? 12 : _swarm * 2; Say("swarm", _swarm); } }
            if (keys.f8Key.wasPressedThisFrame) Say("dawn");
            if (keys.f9Key.wasPressedThisFrame) Say("whole");
            // The hound twelve metres away, or with Shift the Warden: something that is too heavy for a hook.
            if (keys.f10Key.wasPressedThisFrame) Say(keys.shiftKey.isPressed ? "summon warden" : "summon hound");
        }

        private int _swarm;

        /// <summary>The server listens to them: only in the editor, and in a world of one's own that is not open to others.</summary>
        public bool HasShortcuts { get; set; }

        private BeltPlaces Places => _t.Interface.Pages.Belt;

        private void MakeCamp(SelfState self)
        {
            _session.Send(new CampMessage());
            if (self.Pack[ItemId.Wood] >= Uses.CampWood(self.Worn)) _stage.Busy("kneel", 1.6f);
        }

        /// <summary>From the belt and from the page of the pack.</summary>
        private void Use(ItemId item, SelfState self)
        {
            if (self.Pack[item] <= 0) { _t.Sound.Play("refuse"); return; }
            if (item == ItemId.Wood) { MakeCamp(self); return; }
            if (item == ItemId.Yarrow && IsProfessor) { ShareHerb(self); return; }
            _session.Send(new UseMessage(item));
            string cue = Items.Get(item).Food != null ? "meal" : item == ItemId.Salt ? "salt_pour" : item == ItemId.Bandage ? "cloth_move" : "gather";
            _t.Sound.Play(cue, _stage.Ear + Vector3.down * 0.6f);
        }
    }
}
