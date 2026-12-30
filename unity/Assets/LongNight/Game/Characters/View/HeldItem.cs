#nullable enable
using LongNight.Motion;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>Something in a hand, on a belt or on a back. Changing it changes the mesh, and never the object.</summary>
    internal sealed class HeldItem
    {
        private readonly GameObject _object; private readonly MeshFilter _mesh; private readonly MeshRenderer _renderer; private readonly CharacterFactory _factory;
        private string _name = "";

        public HeldItem(string name, Transform body, CharacterFactory factory)
        {
            _factory = factory; _object = new GameObject(name) { layer = factory.Layer }; Transform = _object.transform; Transform.SetParent(body, false);
            _mesh = _object.AddComponent<MeshFilter>(); _renderer = _object.AddComponent<MeshRenderer>(); _renderer.enabled = false; _renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
        }

        public Transform Transform { get; }
        public bool IsShown => _renderer.enabled;

        public void Show(string? name, in Held held, float size)
        {
            // The place is kept up to date even when nothing is drawn, for whoever follows it.
            Transform.localPosition = held.Place.ToUnity(); Transform.localRotation = held.Shown ? held.Turn.ToUnity() : Quaternion.identity; Transform.localScale = new Vector3(size, size, size);
            if (string.IsNullOrEmpty(name)) { _renderer.enabled = false; _name = ""; return; }
            if (name == _name) return;
            _name = name!;
            if (!_factory.TryGear(_name, out CharacterLibrary.Gear gear)) { _factory.Tell($"There is no model for \"{_name}\". Choose Long Night > Build Everything."); _renderer.enabled = false; return; }
            _mesh.sharedMesh = gear.mesh; _renderer.sharedMaterials = gear.materials; _renderer.enabled = true;
        }
    }
}
