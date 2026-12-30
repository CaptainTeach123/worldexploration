#nullable enable
using LongNight.Motion;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>Something in a hand, on a belt or on a back. Changing it changes the mesh, and never the object.</summary>
    internal sealed class HeldItem
    {
        private readonly GameObject _object; private readonly MeshFilter _mesh; private readonly MeshRenderer _renderer; private readonly CharacterFactory _factory; private readonly bool _followed;
        private string _name = ""; private float _size = 1; private bool _dark; private Material[] _plain = System.Array.Empty<Material>();

        /// <param name="followed">Somebody asks for its place even while nothing is held.</param>
        public HeldItem(string name, Transform body, CharacterFactory factory, bool followed = false)
        {
            _factory = factory; _followed = followed; _object = new GameObject(name) { layer = factory.Layer }; Transform = _object.transform; Transform.SetParent(body, false);
            _mesh = _object.AddComponent<MeshFilter>(); _renderer = _object.AddComponent<MeshRenderer>(); _renderer.enabled = false; _renderer.renderingLayerMask = DrawLayers.People; _renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
        }

        public Transform Transform { get; }
        public bool IsShown => _renderer.enabled;

        /// <param name="coat">The shadow of whoever holds it, or nothing.</param>
        public void Show(string? name, in Held held, float size, ShadowCoat? coat = null)
        {
            if (string.IsNullOrEmpty(name) && !_followed) { if (_renderer.enabled) { _renderer.enabled = false; _name = ""; } return; }
            // The place is kept up to date even when nothing is drawn, for whoever follows it.
            Transform.localPosition = held.Place.ToUnity(); Transform.localRotation = held.Shown ? held.Turn.ToUnity() : Quaternion.identity; if (size != _size) { _size = size; Transform.localScale = new Vector3(size, size, size); }
            if (string.IsNullOrEmpty(name)) { _renderer.enabled = false; _name = ""; return; }
            bool dark = coat != null && coat.IsWorn; if (name == _name) { if (dark != _dark) { _dark = dark; _renderer.sharedMaterials = dark ? coat!.Of(_plain) : _plain; } return; }
            _name = name!;
            if (!_factory.TryGear(_name, out CharacterLibrary.Gear gear)) { _factory.Tell($"There is no model for \"{_name}\". Choose Long Night > Build Everything."); _renderer.enabled = false; return; }
            _mesh.sharedMesh = gear.mesh; _plain = gear.materials; _dark = dark; _renderer.sharedMaterials = dark ? coat!.Of(_plain) : _plain; _renderer.enabled = true;
        }
    }
}
