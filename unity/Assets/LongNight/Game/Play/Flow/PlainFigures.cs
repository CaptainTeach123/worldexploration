#nullable enable
using LongNight.Contracts;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>Plain figures, for a project whose characters have not been built.</summary>
    internal sealed class PlainFigures : ICharacterFactory
    {
        private readonly Transform _parent;
        public PlainFigures(Transform parent) => _parent = parent;

        public ICharacterView Create(string kind, string look, int seed) => new Figure(_parent, kind);

        private sealed class Figure : ICharacterView
        {
            private readonly GameObject _root;

            public Figure(Transform parent, string kind)
            {
                float height = kind == "warden" ? 5 : kind == "saint" ? 4 : kind == "marrow" ? 3 : kind == "hound" ? 1.3f : 1.8f;
                _root = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.Destroy(_root.GetComponent<Collider>());
                _root.name = kind;
                _root.transform.SetParent(parent, false);
                _root.transform.localScale = new Vector3(height * 0.32f, height / 2, height * 0.32f);
                Head = Point("Head", new Vector3(0, 0.85f, 0));
                Weapon = Point("Weapon", new Vector3(0.6f, 0.1f, 0.5f));
                GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(nose.GetComponent<Collider>());
                nose.transform.SetParent(Head, false);
                nose.transform.localPosition = new Vector3(0, -0.1f, 0.6f); nose.transform.localScale = new Vector3(0.3f, 0.12f, 0.6f);
            }

            private Transform Point(string name, Vector3 at) { Transform t = new GameObject(name).transform; t.SetParent(_root.transform, false); t.localPosition = at; return t; }

            public Transform Head { get; }
            public Transform Weapon { get; }

            public void Show(in CharacterState s, float dt)
            {
                float lean = s.act == "down" || s.act == "dead" ? 88 : s.crouching ? 14 : 0;
                _root.transform.SetPositionAndRotation(s.position + Vector3.up * (lean > 80 ? 0.4f : _root.transform.localScale.y), Quaternion.Euler(lean, s.yaw, 0));
                bool strikes = s.act.StartsWith("light", System.StringComparison.Ordinal) || s.act == "heavy";
                Weapon.localRotation = Quaternion.Euler(strikes ? Mathf.Lerp(-60, 120, s.actTime / 0.6f) : 30, 0, 0);
            }

            public void Dispose() { if (_root != null) Object.Destroy(_root); }
        }
    }
}
