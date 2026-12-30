#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LongNight.Play
{
    /// <summary>
    /// Keyboard, mouse and gamepad, made from <see cref="Bindings"/>. The table there is the only list of keys. What the
    /// player changes is kept beside it.
    /// </summary>
    internal sealed class InputReader : IDisposable
    {
        private const string SaveKey = "keys";
        private static readonly (PlayAction Action, Buttons Button)[] Buttons =
        {
            (PlayAction.Sprint, Rules.Buttons.Sprint), (PlayAction.Crouch, Rules.Buttons.Crouch), (PlayAction.Walk, Rules.Buttons.Walk), (PlayAction.Jump, Rules.Buttons.Jump),
            (PlayAction.Dodge, Rules.Buttons.Dodge), (PlayAction.Light, Rules.Buttons.Light), (PlayAction.Heavy, Rules.Buttons.Heavy), (PlayAction.Guard, Rules.Buttons.Block),
        };

        private readonly InputActionMap _map = new InputActionMap("Play");
        private readonly InputAction[] _keys, _pads;
        private readonly bool[] _contested, _padHeld;
        private readonly InputAction _move, _aim, _shoulder, _pointer, _scroll, _anyPad, _anyKey;
        private readonly Profile _profile;
        private InputActionRebindingExtensions.RebindingOperation? _rebinding;
        private bool _running, _kneeling;
        private Vector2 _lastPointer;
        private float _rumbleLow, _rumbleHigh, _rumbleUntil;

        public InputReader(Profile profile)
        {
            _profile = profile;
            int n = Bindings.All.Count;
            _keys = new InputAction[n]; _pads = new InputAction[n]; _contested = new bool[n]; _padHeld = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Binding b = Bindings.All[i];
                _keys[i] = _map.AddAction(b.Action + " key", InputActionType.Button, b.Keyboard);
                _keys[i].AddBinding(b.Second ?? "");
                _pads[i] = _map.AddAction(b.Action + " pad", InputActionType.Button, b.Gamepad ?? "");
                foreach (Binding other in Bindings.All) _contested[i] |= other != b && b.Gamepad != null && other.Gamepad == b.Gamepad && other.WithShoulder != b.WithShoulder;
            }
            _move = _map.AddAction("Move stick", InputActionType.Value, "<Gamepad>/leftStick", processors: "stickDeadzone(min=0.15,max=0.95)");
            _aim = _map.AddAction("Aim stick", InputActionType.Value, "<Gamepad>/rightStick", processors: "stickDeadzone(min=0.2,max=0.95)");
            _shoulder = _map.AddAction("Shoulder", InputActionType.Button, Bindings.Shoulder);
            _pointer = _map.AddAction("Pointer", InputActionType.PassThrough, "<Mouse>/position");
            _scroll = _map.AddAction("Scroll", InputActionType.PassThrough, "<Mouse>/scroll/y");
            _anyPad = _map.AddAction("Any on the gamepad", InputActionType.PassThrough);
            foreach (string path in new[] { "<Gamepad>/buttonSouth", "<Gamepad>/buttonEast", "<Gamepad>/buttonWest", "<Gamepad>/buttonNorth", "<Gamepad>/start", "<Gamepad>/select", "<Gamepad>/leftStick", "<Gamepad>/rightStick", "<Gamepad>/dpad", "<Gamepad>/leftTrigger", "<Gamepad>/rightTrigger", "<Gamepad>/leftShoulder", "<Gamepad>/rightShoulder" }) _anyPad.AddBinding(path);
            _anyKey = _map.AddAction("Any on the desk", InputActionType.PassThrough);
            foreach (string path in new[] { "<Keyboard>/anyKey", "<Mouse>/leftButton", "<Mouse>/rightButton" }) _anyKey.AddBinding(path);
            _anyPad.performed += c => { if (c.control.IsActuated(0.4f)) Take(true); };
            _anyKey.performed += c => { if (c.control.IsActuated(0.4f)) Take(false); };
            string? saved = profile[SaveKey];
            if (!string.IsNullOrEmpty(saved)) _map.LoadBindingOverridesFromJson(saved);
            _map.Enable();
            // A gamepad is asked sixty times a second unless told otherwise, which is as slow as a whole picture.
            InputSystem.pollingFrequency = 250;
        }

        /// <summary>The player last touched a gamepad.</summary>
        public bool Gamepad { get; private set; }
        public bool Rumbles { get; set; } = true;
        public bool IsRebinding => _rebinding != null;
        /// <summary>Raised when the player changes from one to the other.</summary>
        public event Action? DeviceChanged;

        private void Take(bool pad) { if (Gamepad == pad) return; Gamepad = pad; _running = _kneeling = false; DeviceChanged?.Invoke(); }

        // --- Reading ---

        /// <summary>Whether an action was pressed in this frame.</summary>
        public bool Pressed(PlayAction action)
        {
            int i = (int)action;
            return _rebinding == null && (_keys[i].WasPressedThisFrame() || (_pads[i].WasPressedThisFrame() && Fits(i)));
        }

        /// <summary>Whether an action is held down now.</summary>
        public bool Held(PlayAction action)
        {
            int i = (int)action;
            return _rebinding == null && (_keys[i].IsPressed() || (_pads[i].IsPressed() && Fits(i)));
        }

        /// <summary>What closes a page and what turns it. A gamepad uses the same buttons as every other game.</summary>
        public bool ClosesPage => _rebinding == null && (Pressed(PlayAction.Pause) || Pressed(PlayAction.Journal) || Pressed(PlayAction.Map) || (Gamepad && _pads[(int)PlayAction.Dodge].WasPressedThisFrame()));
        public int TurnsPage => _rebinding != null ? 0 : Gamepad ? (_pads[(int)PlayAction.Light].WasPressedThisFrame() ? 1 : _shoulder.WasPressedThisFrame() ? -1 : 0) : Pressed(PlayAction.TurnRight) ? 1 : Pressed(PlayAction.TurnLeft) ? -1 : 0;

        private bool Fits(int i) => Bindings.All[i].WithShoulder ? _shoulder.IsPressed() : !_contested[i] || !_shoulder.IsPressed();

        public float Scroll => _scroll.ReadValue<float>();
        public Vector2 Pointer => _pointer.ReadValue<Vector2>();
        /// <summary>The right stick while the left shoulder is held: it moves the view and not the aim.</summary>
        public Vector2 ViewStick => _shoulder.IsPressed() ? _aim.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>For moving about on the map. X and Y are the left stick or the keys of walking, and Z the right stick or the keys of the view.</summary>
        public Vector3 MapSteer
        {
            get
            {
                if (_rebinding != null) return Vector3.zero;
                Vector2 stick = _move.ReadValue<Vector2>();
                return new Vector3(stick.x + Axis(PlayAction.Right) - Axis(PlayAction.Left), stick.y + Axis(PlayAction.Forward) - Axis(PlayAction.Back), _aim.ReadValue<Vector2>().y + Axis(PlayAction.ZoomIn) - Axis(PlayAction.ZoomOut));
            }
        }

        /// <summary>Everything that the simulation needs. Call it once a frame.</summary>
        public RawInput Read(GroundPoint? pointer)
        {
            var raw = new RawInput { Gamepad = Gamepad, Pointer = pointer };
            if (_rebinding != null) return raw;
            Vector2 stick = _move.ReadValue<Vector2>(), aim = _shoulder.IsPressed() ? Vector2.zero : _aim.ReadValue<Vector2>();
            raw.MoveX = stick.x + Axis(PlayAction.Right) - Axis(PlayAction.Left);
            raw.MoveY = stick.y + Axis(PlayAction.Forward) - Axis(PlayAction.Back);
            raw.AimX = aim.x; raw.AimY = aim.y;
            foreach ((PlayAction action, Buttons button) in Buttons)
            {
                int i = (int)action;
                bool padPressed = _pads[i].WasPressedThisFrame() && Fits(i);
                // A button keeps the meaning that it had when it went down.
                _padHeld[i] = padPressed || (_padHeld[i] && _pads[i].IsPressed());
                if (action == PlayAction.Sprint) { if (padPressed) _running = !_running; if (stick.sqrMagnitude < 0.1f) _running = false; if (_running) raw.Held |= button; }
                else if (action == PlayAction.Crouch) { if (padPressed) _kneeling = !_kneeling; if (_kneeling) raw.Held |= button; }
                else if (_padHeld[i]) raw.Held |= button;
                if (_keys[i].IsPressed()) raw.Held |= button;
                if (padPressed || _keys[i].WasPressedThisFrame()) raw.Pressed |= button;
            }
            // Whoever runs or strikes is no longer kneeling.
            if ((raw.Pressed & (Rules.Buttons.Sprint | Rules.Buttons.Dodge | Rules.Buttons.Light | Rules.Buttons.Heavy)) != 0) _kneeling = false;
            return raw;
        }

        private float Axis(PlayAction action) => _keys[(int)action].IsPressed() ? 1 : 0;

        // --- Names and changes ---

        /// <summary>What is written on the key or button, for prompts and settings.</summary>
        public string NameOf(PlayAction action, bool gamepad)
        {
            Binding b = Bindings.Get(action);
            if (gamepad && b.Gamepad == null) return "";
            InputAction a = gamepad ? _pads[(int)action] : _keys[(int)action];
            string name = a.GetBindingDisplayString(0);
            return gamepad && b.WithShoulder ? $"LB + {name}" : name;
        }

        public string NameOf(PlayAction action) { string name = NameOf(action, Gamepad); return name.Length > 0 ? name : NameOf(action, false); }

        /// <summary>Waits for the player to press what an action should be on from now on.</summary>
        public void Rebind(PlayAction action, bool gamepad, Action done)
        {
            Cancel();
            InputAction a = gamepad ? _pads[(int)action] : _keys[(int)action];
            string before = a.bindings[0].effectivePath;
            _map.Disable();
            InputActionRebindingExtensions.RebindingOperation r = a.PerformInteractiveRebinding(0)
                .WithControlsExcluding("<Mouse>/position").WithControlsExcluding("<Mouse>/delta").WithControlsExcluding("<Mouse>/scroll").WithControlsExcluding("<Pointer>/press")
                .WithControlsExcluding(Bindings.Shoulder).WithCancelingThrough("<Keyboard>/escape").OnMatchWaitForAnother(0.08f);
            r = gamepad ? r.WithControlsHavingToMatchPath("<Gamepad>") : r.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");
            void Finish(bool changed)
            {
                _rebinding?.Dispose(); _rebinding = null;
                if (changed) { GiveAway(action, gamepad, a.bindings[0].effectivePath, before); _profile[SaveKey] = _map.SaveBindingOverridesAsJson(); _profile.Save(); }
                _map.Enable();
                done();
            }
            _rebinding = r.OnComplete(_ => Finish(true)).OnCancel(_ => Finish(false)).Start();
        }

        /// <summary>Whatever was on the new key before takes the old one, so that nothing is ever on two keys or on none.</summary>
        private void GiveAway(PlayAction action, bool gamepad, string now, string before)
        {
            InputAction[] all = gamepad ? _pads : _keys;
            for (int i = 0; i < all.Length; i++)
            {
                if (i == (int)action || (gamepad && Bindings.All[i].WithShoulder != Bindings.Get(action).WithShoulder)) continue;
                for (int k = 0; k < all[i].bindings.Count; k++)
                    if (all[i].bindings[k].effectivePath == now) all[i].ApplyBindingOverride(k, k == 0 ? before : "");
            }
        }

        public void ForgetChanges() { Cancel(); _map.RemoveAllBindingOverrides(); _profile[SaveKey] = null; _profile.Save(); }
        public void Cancel() => _rebinding?.Cancel();

        // --- Rumble ---

        /// <param name="low">The heavy motor, for weight. 0 to 1.</param>
        /// <param name="high">The light motor, for edges.</param>
        public void Rumble(float low, float high, float seconds)
        {
            if (!Rumbles || !Gamepad || UnityEngine.InputSystem.Gamepad.current == null) return;
            _rumbleLow = Mathf.Max(_rumbleLow, low); _rumbleHigh = Mathf.Max(_rumbleHigh, high);
            _rumbleUntil = Mathf.Max(_rumbleUntil, Time.unscaledTime + seconds);
            UnityEngine.InputSystem.Gamepad.current.SetMotorSpeeds(_rumbleLow, _rumbleHigh);
        }

        public void Step()
        {
            Vector2 pointer = Pointer;
            // Moving the mouse is enough to go back to it, but a table that shakes is not.
            if (Gamepad && (pointer - _lastPointer).sqrMagnitude > 64) Take(false);
            _lastPointer = pointer;
            if (_rumbleUntil <= 0 || Time.unscaledTime < _rumbleUntil) return;
            _rumbleUntil = _rumbleLow = _rumbleHigh = 0;
            UnityEngine.InputSystem.Gamepad.current?.ResetHaptics();
        }

        public void Dispose()
        {
            Cancel();
            UnityEngine.InputSystem.Gamepad.current?.ResetHaptics();
            _map.Disable(); _map.Dispose();
        }
    }
}
