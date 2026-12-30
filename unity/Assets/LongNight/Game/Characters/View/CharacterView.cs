#nullable enable
using LongNight.Contracts;
using LongNight.Motion;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>One character in the scene: hands the state to the motion system and puts the result on the bones.</summary>
    public sealed class CharacterView : ICharacterView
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
        private readonly HeldItem _weapon, _lantern, _tool;
        private readonly string _always;
        private bool _wasSeen; private int _shown;

        internal CharacterView(GameObject body, IFigure figure, BoneBinding? bones, WorldGround ground, CharacterFactory factory, string always)
        {
            _body = body; _figure = figure; _person = figure as Humanoid; _bones = bones; _ground = ground; _factory = factory; _always = always; _skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            _figure.Cloth.Wind = new System.Numerics.Vector3(0.9f, 0, 0.6f); _weapon = new HeldItem("Weapon", body.transform, factory); _lantern = new HeldItem("Lantern", body.transform, factory); _tool = new HeldItem("Tool", body.transform, factory);
            Head = bones != null ? bones.Bone(figure.Bones.Rig.Of("Head")) : body.transform;
        }

        public Transform Head { get; }
        /// <summary>The grip of the weapon, with its point along +Y. It exists even while the hands are empty.</summary>
        public Transform Weapon => _weapon.Transform;
        /// <summary>The ring by which the lamp hangs. The flame is 0.32 m below it.</summary>
        public Transform Lantern => _lantern.Transform;
        public bool HasLantern => _lantern.IsShown;

        /// <summary>A blow has landed. The body gives way to the side on which it came from. Without this it guesses from the health that is lost.</summary>
        public void Struck(Vector3 from, float strength) => _figure.Hurt((from - _body.transform.position).ToMotion(), strength);

        public void Show(in CharacterState s, float dt)
        {
            if (_body == null) return;
            var f = new ActorFrame
            {
                Place = s.position.ToMotion(), Yaw = Turn.Wrap(s.yaw * Mathf.Deg2Rad), Velocity = s.velocity.ToMotion(), Act = s.act ?? "", ActTime = s.actTime, Weapon = string.IsNullOrEmpty(s.weapon) ? _always.Length > 0 ? _always : null : s.weapon,
                Lantern = s.lantern, Alert = s.alert, Talking = s.talking, Crouching = s.crouching, Health = s.health, LookAt = s.lookAt.ToMotion(), HasLookAt = s.lookAt != Vector3.zero,
            };
            Camera? eye = Camera.main; f.Far = eye != null && (eye.transform.position - s.position).sqrMagnitude > FarAway * FarAway;
            // Whoever is out of sight only changes place. The first frames are always played, because nothing has been drawn yet.
            bool seen = _shown < 3 || IsSeen(); if (seen && !_wasSeen) _figure.Forget(); _wasSeen = seen; if (_shown < 3) _shown++;
            if (seen && _bones != null) _figure.Update(f, Mathf.Clamp(dt, 0.0005f, LongestStep), _ground.IsReady ? _ground : null);
            _body.transform.SetPositionAndRotation(s.position, Quaternion.Euler(0, (seen ? _figure.Facing : f.Yaw) * Mathf.Rad2Deg, 0));
            if (!seen || _bones == null) return;
            _bones.Write();
            if (_person == null) return;
            string? held = _person.Weapon.Shown ? f.Weapon ?? CrookOrNothing() : null; float size = _person.Stature / 1.86f;
            _weapon.Show(held, _person.Weapon, size); _lantern.Show(_person.Lantern.Shown ? "lantern" : null, _person.Lantern, 1); _tool.Show(_person.Tool.Shown ? "hammer" : null, _person.Tool, 1);
        }

        private string? CrookOrNothing() => _figure.Bones.Rig.Name == "saint" ? "crook" : null;

        private bool IsSeen() { foreach (SkinnedMeshRenderer r in _skins) if (r != null && r.isVisible) return true; return false; }

        public void Dispose() { if (_body != null) Object.Destroy(_body); }
    }
}
