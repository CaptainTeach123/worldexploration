#nullable enable
using LongNight.Contracts;
using LongNight.Motion;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>What shines on a demon: the eyes that were set into its head, and its skin with and without the light in the picture. The skins are null while another body stands in.</summary>
    internal sealed class FiendLights
    {
        public Renderer[] Eyes = System.Array.Empty<Renderer>();
        public Material? Bright, Dull;
    }

    /// <summary>One character in the scene: hands the state to the motion system and puts the result on the bones.</summary>
    public sealed class CharacterView : ICharacterView, IBodyView, IShadeView, IHookView
    {
        /// <summary>Longest step that is played. After a hitch the body goes on from where it is.</summary>
        private const float LongestStep = 0.1f;
        /// <summary>Beyond this distance from the camera feet, hands and cloth are left out.</summary>
        private const float FarAway = 75;

        private readonly GameObject _body;
        private readonly IFigure _figure; private readonly Humanoid? _person;
        private readonly BoneBinding? _bones;
        private readonly WorldGround _ground;
        private readonly CharacterFactory _factory;
        private readonly SkinnedMeshRenderer[] _skins;
        private readonly HeldItem _weapon, _lantern; private HeldItem? _held, _other, _sheath, _strap, _hat;
        private readonly string _always, _strapName;
        /// <summary>Children are drawn from grown models. Their motion is worked out at full size, in a world that is larger by as much.</summary>
        private readonly float _scale; private readonly IGround _surface;
        /// <summary>
        /// Beyond these distances from the camera townsfolk have simple cloth, are worked out without the checks that keep hands and elbows out
        /// of the body, and in every second frame. The camera is 18 m away as a rule and 28 m at most. A person of 1.8 m at 24 m is 230 pixels
        /// tall at 1440p.
        /// </summary>
        private readonly struct Ease { public readonly float Plain, Loose, Half, Fewer, Fewest; public Ease(float plain, float loose, float half, float fewer, float fewest) { Plain = plain * plain; Loose = loose * loose; Half = half * half; Fewer = fewer; Fewest = fewest; } }
        private static readonly Ease Named = new Ease(32, 32, 45, 21, 32), InCrowd = new Ease(15, 25, 36, 15, 24);
        private readonly Ease _ease; private int _lod = -1; private bool _shades = true;
        private readonly bool _townsfolk; private readonly int _turn; private readonly GroundPatch _patch = new GroundPatch();
        private ActorFrame _frame; private Vector3 _at; private string? _prop; private float _step, _length; private bool _due; private System.Exception? _fault;
        private bool _wasSeen; private int _shown;
        /// <summary>Of a demon only. There are many of them, so they are worked out in every second frame from nearer on, and cast shadows only close by.</summary>
        private readonly FiendLights? _lights; private float _smallFrom; private bool _isVeiled, _isDull, _casts = true;
        /// <summary>
        /// So much is spared with up to 30 of them about, up to 70, and more. From how far away they move in every second frame, how far
        /// shadows go, and how large a body counts for its level of detail. The player stands 18 m from the camera, so at 17 it is those
        /// who come from behind, and with a hundred it is everybody. Nobody can follow the paws of a hundred.
        /// </summary>
        private static readonly float[] CrowdHalf = { 20, 17, 0 }, CrowdShadow = { 25, 21, 18 }, CrowdSize = { 1, 0.7f, 0.5f };
        private readonly LODGroup? _levels; private readonly float _levelSize; private int _crowd;
        /// <summary>Made when somebody turns dark for the first time, which only the Professor does.</summary>
        private ShadowCoat? _coat;
        /// <summary>The shadow climbs a hand higher than her hat, because she raises her arms.</summary>
        private const float Reach = 1.32f;

        internal CharacterView(GameObject body, IFigure figure, BoneBinding? bones, WorldGround ground, CharacterFactory factory, string always, float scale, bool townsfolk, int turn, bool nameless = false, FiendLights? lights = null)
        {
            _ease = nameless ? InCrowd : Named; _lights = lights; if (lights != null) { _smallFrom = CrowdHalf[0]; factory.Demons++; _levels = body.GetComponent<LODGroup>(); if (_levels != null) _levelSize = _levels.size; }
            _townsfolk = townsfolk; _turn = turn;
            _scale = scale; _surface = scale == 1 ? (IGround)ground : new ScaledGround(ground, scale); if (figure is Humanoid h) h.Scale = scale; if (scale != 1) body.transform.localScale = new Vector3(scale, scale, scale);
           
            _body = body; _figure = figure; _person = figure as Humanoid; _bones = bones; _ground = ground; _factory = factory; _always = always; _strapName = "strap_" + figure.Bones.Rig.Name; if (!factory.TryGear(_strapName, out _)) _strapName = ""; // Nobody has measured a strap for a borrowed body.
            _skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            _figure.Cloth.Wind = new System.Numerics.Vector3(0.9f, 0, 0.6f); _weapon = new HeldItem("Weapon", body.transform, factory, true); _lantern = new HeldItem("Lantern", body.transform, factory, true);
            Head = bones != null ? bones.Bone(figure.Bones.Rig.Of("Head")) : body.transform;
        }

        public Transform Head { get; }
        /// <summary>The grip of the weapon, with its point along +Y. It exists even while the hands are empty.</summary>
        public Transform Weapon => _weapon.Transform;
        /// <summary>The lamp hangs from a ring, and its flame is 0.32 m below that.</summary>
        public bool TryLantern(out Vector3 flame) { flame = _lantern.Transform.TransformPoint(0, -0.32f, 0); return _lantern.IsShown && (_person == null || _person.LanternName == "lantern"); }

        public bool TryMuzzle(out Vector3 muzzle)
        {
            if (_person == null || !_person.HookArm.Shown || _body == null) { muzzle = default; return false; }
            muzzle = _body.transform.TransformPoint(_person.Muzzle.ToUnity());
            return true;
        }
        public bool TryIron(out HookIron iron)
        {
            iron = default; if (_person == null || !_person.BringsLauncher || !_factory.TryGear("grapnel", out CharacterLibrary.Gear claws) || !_factory.TryGear("chain_piece", out CharacterLibrary.Gear links) || claws.mesh == null || links.mesh == null || !links.mesh.isReadable) return false;
            iron = new HookIron { grapnel = claws.mesh, grapnelSkin = claws.materials, piece = links.mesh, pieceSkin = links.materials }; return true;
        }
        private HeldItem? _hookArm; private bool _hookOut;

        /// <summary>Without this the body guesses from the health that is lost.</summary>
        public void Struck(Vector3 from, float strength) => _figure.Hurt((from - _body.transform.position).ToMotion(), strength);

        public void Show(in CharacterState s, float dt)
        {
            if (_body == null) return; _hookOut = s.hookOut;
            var f = new ActorFrame
            {
                Place = s.position.ToMotion() / _scale, Yaw = Turn.Wrap(s.yaw * Mathf.Deg2Rad), Velocity = s.velocity.ToMotion() / _scale, Act = s.act ?? "", ActTime = s.actTime, Weapon = string.IsNullOrEmpty(s.weapon) ? _always.Length > 0 && s.prop == null ? _always : null : s.weapon, Prop = s.prop,
                Lantern = s.lantern, Alert = s.alert, Talking = s.talking, Crouching = s.crouching, Health = s.health, Shade = _person != null ? Mathf.Clamp01(s.shadow) : 0, LookAt = s.lookAt.ToMotion() / _scale, HasLookAt = s.lookAt != Vector3.zero, HookOut = s.hookOut, HookTaut = s.hookTaut, Press = s.press,
                Sign = s.sign, SignTime = s.signTime, Carriage = (Carriage)(int)s.bearing,
            };
            // How much is worked out depends on how large somebody is on the screen, and not on where the player stands.
            Transform? eye = _factory.Eye; float far = eye != null ? (eye.position - s.position).sqrMagnitude : 0; f.Far = far > FarAway * FarAway; f.Plain = _townsfolk && far > _ease.Plain; f.Loose = _townsfolk && far > _ease.Loose; Lighten(s.position, Mathf.Sqrt(far));
            // Whoever is out of sight only changes place. The first frames are always played, because nothing has been drawn yet.
            bool seen = _shown < 3 || IsSeen(); if (seen && !_wasSeen) _figure.Forget(); _wasSeen = seen; if (_shown < 3) _shown++;
            int crowd = _factory.Demons > 70 ? 2 : _factory.Demons > 30 ? 1 : 0; if (_lights != null && crowd != _crowd) { _crowd = crowd; _smallFrom = CrowdHalf[crowd]; if (_levels != null) _levels.size = _levelSize * CrowdSize[crowd]; }
            if (_lights != null && _casts != far < CrowdShadow[_crowd] * CrowdShadow[_crowd]) { _casts = !_casts; foreach (SkinnedMeshRenderer r in _skins) r.shadowCastingMode = _casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; }
            _step += dt; if (!seen || _bones == null) { _step = 0; _due = false; _body.transform.SetPositionAndRotation(s.position, Quaternion.Euler(0, f.Yaw * Mathf.Rad2Deg, 0)); return; }
            // Small in the distance, they are worked out in every second frame, one half of the crowd and then the other. Their place is that of every frame.
            _frame = f; _at = s.position; _prop = s.prop; _due = _shown < 3 || far < (_lights != null ? _smallFrom * _smallFrom : _ease.Half) || (Time.frameCount + _turn & 1) == 0;
            if (_due) { _patch.Look(_ground.IsReady ? _surface : null, f.Place); _length = Mathf.Clamp(_step, 0.0005f, LongestStep); _step = 0; }
            MotionCrew.Add(this);
        }

        /// <summary>
        /// Fewer triangles for whoever is small in the picture, and no shadow from those townsfolk who stand so far outside it that none can
        /// be seen. Players and beasts always have all of theirs. A little slack keeps it from going to and fro.
        /// </summary>
        private void Lighten(Vector3 at, float far)
        {
            int lod = 0;
            if (_townsfolk) { float slack = 1.5f; lod = far > _ease.Fewest + (_lod >= 2 ? -slack : 0) ? 2 : far > _ease.Fewer + (_lod >= 1 ? -slack : 0) ? 1 : 0; } else _factory.StandsAt(at.y);
            bool shades = true;
            if (_townsfolk) { Vector3 off = at - _factory.Middle; off.y = 0; shades = off.magnitude < _factory.Reach + (_shades ? 1.5f : 0); }
            if (lod == _lod && shades == _shades) return; _lod = lod; _shades = shades;
            foreach (SkinnedMeshRenderer r in _skins) if (r != null) { r.forceMeshLod = (short)lod; r.shadowCastingMode = shades ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; }
        }

        /// <summary>The part that may run on another core. Nothing in it belongs to Unity.</summary>
        internal void Think()
        {
            if (!_due) return;
            try { _figure.Update(_frame, _length, _patch.IsKnown ? _patch : null); } catch (System.Exception e) { _fault = e; }
        }

        /// <summary>Puts the result on the bones.</summary>
        internal void Put()
        {
            if (_body == null) return; if (_fault != null) { _factory.Tell($"{_body.name} cannot move: {_fault}"); _fault = null; }
            _body.transform.SetPositionAndRotation(_at, Quaternion.Euler(0, _figure.Facing * Mathf.Rad2Deg, 0)); if (!_due) return;
            _bones!.Write(); if (_person == null) return;
            Darken(_person);
            string? held = _person.Weapon.Shown ? _frame.Weapon ?? (_person.PropAsWeapon ? _prop : CrookOrNothing()) : null; float size = _person.Stature / 1.86f, own = 1 / _scale;
            _weapon.Show(held, _person.Weapon, size, _coat); _lantern.Show(_person.Lantern.Shown ? _person.LanternName : null, _person.Lantern, own, _coat);
            Extra(ref _held, "Prop", _person.Prop, _person.PropName, own); Extra(ref _other, "Other", _person.Other, _person.OtherName, own); Extra(ref _sheath, "Sheath", _person.Sheath, _person.SheathName, size); Extra(ref _strap, "Strap", _person.Strap, _strapName, 1); Extra(ref _hat, "Hat", _person.Hat, _person.Wears, 1);
            // His own body brings the launcher, and the grapnel sits in its muzzle until it is shot. A borrowed one gets both at once.
            if (_person.BringsLauncher) Extra(ref _hookArm, "Grapnel", new Held { Shown = _person.HookArm.Shown && !_hookOut, Place = _person.Muzzle, Turn = _person.HookArm.Turn }, "grapnel", 1);
            else if (_person.HasHook) Extra(ref _hookArm, "Hook arm", _person.HookArm, _hookOut ? "hook_arm_out" : "hook_arm", size);
        }

        /// <summary>Most people never carry any of these, so the objects are made when they are first needed.</summary>
        private void Extra(ref HeldItem? item, string what, in Held held, string mesh, float size)
        {
            if (!held.Shown) { item?.Show(null, held, size); return; }
            item ??= new HeldItem(what, _body.transform, _factory); item.Show(mesh, held, size, _coat);
        }

        private void Darken(Humanoid h)
        {
            float share = _frame.Shade; if (share <= 0 && (_coat == null || !_coat.IsWorn)) return; _coat ??= new ShadowCoat(_skins);
            Quaternion face = _body.transform.rotation; Vector3 World(System.Numerics.Vector3 v) => _at + face * (v.ToUnity() * _scale);
            _coat.Put(share, _at, h.Bones.Rig.Height * Reach * _scale, World(h.Eye(false)), World(h.Eye(true)), h.EyeSize * _scale);
        }

        public void Veil(bool body, bool eyes)
        {
            if (_lights == null || _body == null) return;
            if (_isVeiled == body) { _isVeiled = !body; foreach (SkinnedMeshRenderer r in _skins) if (r != null) r.forceRenderingOff = _isVeiled; }
            if (_isDull != eyes) return;
            _isDull = !eyes; foreach (Renderer r in _lights.Eyes) if (r != null) r.enabled = eyes;
            // What glows in its picture goes out with them. The two materials are shared by all of its kind.
            if (_lights.Bright != null) foreach (SkinnedMeshRenderer r in _skins) if (r != null) r.sharedMaterial = eyes ? _lights.Bright : _lights.Dull;
        }

        public Vector3 Inside(float k) { Transform low = _bones != null ? _bones.Bone(0) : _body.transform; return Vector3.Lerp(low.position, Head.position, k); }

        private string? CrookOrNothing() => _person?.Holds;

        private bool IsSeen() { foreach (SkinnedMeshRenderer r in _skins) if (r != null && r.isVisible) return true; return false; }

        private bool _isGone;
        public void Dispose() { if (!_isGone && _lights != null) _factory.Demons--; _isGone = true; _coat?.Dispose(); if (_body != null) Object.Destroy(_body); }
    }
}
