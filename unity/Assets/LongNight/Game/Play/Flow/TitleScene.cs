#nullable enable
using LongNight.Contracts;
using LongNight.Rules;
using LongNight.View;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>The street behind the title, at night, where the chosen traveller stands in the light of a lamp.</summary>
    internal sealed class TitleScene
    {
        /// <summary>On the northern street, looking back at the city. In the space of the scene.</summary>
        private static readonly Vector3 Spot = new Vector3(1.2f, 0, -92);
        private const float Facing = 158, Away = 6.4f;

        private readonly Tools _t;
        private readonly Transform _root;
        private readonly Glow _lamp, _rim;
        private ICharacterView? _who;
        private CallingId _calling;
        private float _time;

        public TitleScene(Tools tools)
        {
            _t = tools;
            _root = new GameObject("Title").transform;
            _root.SetParent(tools.Root, false);
            _lamp = new Glow(_root, new Color(1, 0.6f, 0.27f), 9, true, 0.35f);
            _rim = new Glow(_root, new Color(0.55f, 0.7f, 1), 8, false, 0.1f);
        }

        public void Dress(CallingId calling)
        {
            _calling = calling;
            _who?.Dispose();
            _who = _t.Characters.Create("player", calling.Name(), 1);
        }

        public void Step(float dt)
        {
            _time += dt;
            Vector3 at = Spot;
            _t.World.SetFocus(at);
            _t.World.SetTime(0.82f, true, "mist", 0.85f, false);
            _t.World.SetIndoor(0);
            at.y = _t.World.Surface(new Vector3(at.x, 24, at.z), out _);

            Quaternion facing = Quaternion.Euler(0, Facing, 0);
            _lamp.Position = at + facing * new Vector3(1.15f, 2.15f, 1.35f);
            _rim.Position = at + facing * new Vector3(-1.2f, 2.5f, -1.5f);
            _lamp.Step(7.5f, 0.12f, dt); _rim.Step(3.2f, 0, dt);
            // A slow breath of the camera, at the height of the eyes. The traveller stands at the right, clear of the words.
            Transform camera = _t.Camera.transform;
            Vector3 eye = at + facing * new Vector3(1.35f + Mathf.Sin(_time * 0.13f) * 0.1f, 1.42f + Mathf.Sin(_time * 0.21f) * 0.03f, Away);
            camera.SetPositionAndRotation(eye, Quaternion.LookRotation(at + facing * new Vector3(1.35f, 1.12f, 0) - eye));
            _who?.Show(new CharacterState
            {
                position = at, yaw = Facing, act = "", weapon = Callings.Get(_calling).Weapons[0].Name(), health = 1, lookAt = eye + Vector3.up * 0.1f + facing * new Vector3(Mathf.Sin(_time * 0.31f) * 0.8f, 0, 0),
            }, dt);
            _t.Sound.Listen(at + Vector3.up * 1.6f, camera.eulerAngles.y);
            _t.Sound.Mood(new SoundMood { listener = at, place = "city", cycle = 0.82f, night = true, weather = "mist", wetness = 0.85f, health = 1, breath = 1, title = true, beast = "" });
        }

        public void Dispose()
        {
            _who?.Dispose(); _who = null;
            _lamp.Dispose(); _rim.Dispose();
            if (_root != null) Object.Destroy(_root.gameObject);
        }
    }
}
