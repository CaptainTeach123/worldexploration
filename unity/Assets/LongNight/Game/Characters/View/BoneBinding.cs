#nullable enable
using System.Collections.Generic;
using LongNight.Motion;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>
    /// Connects the joints of the motion system with the transforms of an imported model. Import settings may turn the
    /// axes of a bone. The difference is measured once, on the model at rest, and taken along from then on.
    /// </summary>
    internal sealed class BoneBinding
    {
        private readonly Solver _solver;
        private readonly Transform _root;
        private readonly Transform[] _bones;
        private readonly Quaternion[] _axes, _now;
        /// <summary>Whether the parent in the model is the parent in the skeleton, which spares setting a place.</summary>
        private readonly bool[] _chained;

        private BoneBinding(Transform root, Solver solver, Transform[] bones)
        {
            _root = root; _solver = solver; _bones = bones; int n = bones.Length; _axes = new Quaternion[n]; _now = new Quaternion[n]; _chained = new bool[n];
            Quaternion back = Quaternion.Inverse(root.rotation);
            for (int i = 0; i < n; i++)
            {
                _axes[i] = Quaternion.Inverse(solver.Rig.Joints[i].Rotation.ToUnity()) * (back * bones[i].rotation);
                int parent = solver.Parent(i); _chained[i] = parent >= 0 && bones[i].parent == bones[parent];
            }
        }

        /// <summary>Call this on a new instance, before anything has moved it. Returns null, with a reason, when the model does not fit the skeleton.</summary>
        public static BoneBinding? Make(GameObject model, Solver solver, out string problem)
        {
            var byName = new Dictionary<string, Transform>(); foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) if (!byName.ContainsKey(t.name)) byName[t.name] = t;
            Motion.Joint[] joints = solver.Rig.Joints; var bones = new Transform[joints.Length]; float worst = 0; string far = ""; problem = "";
            for (int i = 0; i < joints.Length; i++)
            {
                if (!byName.TryGetValue(joints[i].Name, out bones[i])) { problem = $"the model has no bone \"{joints[i].Name}\""; return null; }
                float off = Vector3.Distance(model.transform.InverseTransformPoint(bones[i].position), joints[i].Position.ToUnity()); if (off > worst) { worst = off; far = joints[i].Name; }
            }
            if (worst > 0.03f * solver.Rig.Height) { problem = $"the bone \"{far}\" is {worst:0.00} m from its place in rigs.json, so the model was imported with another scale or other axes"; return null; }
            return new BoneBinding(model.transform, solver, bones);
        }

        public Transform Bone(int joint) => _bones[joint];

        public void Write()
        {
            Quaternion root = _root.rotation;
            for (int i = 0; i < _bones.Length; i++)
            {
                Quaternion q = _solver.R[i].ToUnity() * _axes[i]; _now[i] = q;
                if (_chained[i]) _bones[i].localRotation = Quaternion.Inverse(_now[_solver.Parent(i)]) * q;
                else _bones[i].SetPositionAndRotation(_root.TransformPoint(_solver.P[i].ToUnity()), root * q);
            }
        }
    }
}
