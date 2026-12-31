#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>Shows the people without names, and the coffin on the day of a funeral.</summary>
    internal sealed class CrowdStage : IDisposable
    {
        /// <summary>Most are given a body long before anybody can see them.</summary>
        private const int MadeInOneFrame = 1;
        /// <summary>
        /// Whoever is further than this from the player has no body: even with the camera as far away as it goes, the corner of the picture is
        /// 21 m from the player, or 23 when the view leads. The rules move them all the same.
        /// </summary>
        private const float Near = 25.5f, Leaves = 27;
        /// <summary>Numbers of the crowd, apart from those that the server gives.</summary>
        private const int First = 1 << 20;

        private readonly Dictionary<int, Shown> _people = new Dictionary<int, Shown>();
        private readonly List<int> _gone = new List<int>();
        private readonly ICharacterFactory _factory;
        private readonly Stage _stage;
        private readonly StreetSounds _sounds;
        private Transform? _coffin;
        private int _frame;
        private bool _looked;

        private sealed class Shown { public Actor Actor = null!; public int Frame; }

        public CrowdStage(Stage stage, ICharacterFactory factory) { _stage = stage; _factory = factory; _sounds = new StreetSounds(stage.Sound); }

        public void Step(StreetCrowd? crowd, Vector3 eye, float dt)
        {
            _frame++;
            int made = 0;
            for (int i = 0; crowd != null && i < crowd.Count; i++)
            {
                Passer p = crowd.Shown(i);
                Vector3 at = Space.Point(p.X, p.Y, p.Z), off = at - _stage.Ear; off.y = 0;
                if (off.sqrMagnitude > (_people.ContainsKey(p.Id) ? Leaves * Leaves : Near * Near)) continue;
                if (!_people.TryGetValue(p.Id, out Shown? s))
                {
                    // At the very beginning all of them at once, behind the curtain. Later one in a frame, or a street that fills would hitch.
                    if (_people.Count > 0 && _started && made >= MadeInOneFrame) continue;
                    made++;
                    _people[p.Id] = s = new Shown { Actor = new Actor(_factory.Create("npc", p.Look.ToString(), First + p.Id), EntityKind.Npc, _stage.Root, null, false) };
                }
                s.Frame = _frame;
                Vector3 ahead = at + Vector3.up * 1.5f + Space.Heading(p.Yaw) * 5;
                string act = p.Act == "move" ? "" : p.Act;
                s.Actor.Show(new ActorFrame
                {
                    position = at, yaw = Space.Yaw(p.Yaw), velocity = Space.Point(p.VelocityX, 0, p.VelocityZ), act = act, actTime = p.ActTime, prop = p.Prop, health = 1, lookAt = p.LooksAtPlayer ? eye : ahead,
                    sign = p.Sign, signTime = (float)p.SignTime, bearing = p.IsOld ? Bearing.Old : p.IsWet ? Bearing.Wet : p.IsSolemn ? Bearing.Grieving : Bearing.Easy,
                }, _stage, dt);
                _sounds.Work(First + p.Id, act, p.ActTime, at, _stage.Ear);
            }
            _started = _people.Count > 0;
            _gone.Clear();
            foreach (KeyValuePair<int, Shown> p in _people) if (p.Value.Frame != _frame) _gone.Add(p.Key);
            foreach (int id in _gone) { _people[id].Actor.Dispose(); _people.Remove(id); }
            ShowCoffin(crowd);
        }
        private bool _started;

        private void ShowCoffin(StreetCrowd? crowd)
        {
            double x = 0, y = 0, z = 0, yaw = 0;
            bool isThere = crowd != null && crowd.TryCoffin(out x, out y, out z, out yaw);
            if (!isThere) { if (_coffin != null && _coffin.gameObject.activeSelf) _coffin.gameObject.SetActive(false); return; }
            if (_coffin == null)
            {
                if (_looked) return;
                _looked = true;
                if (!(_factory is IGearSource gear) || gear.Make("coffin", _stage.Root) is not Transform made) return;
                _coffin = made;
            }
            if (!_coffin.gameObject.activeSelf) _coffin.gameObject.SetActive(true);
            _coffin.SetPositionAndRotation(Space.Point(x, y, z), Quaternion.Euler(0, Space.Yaw(yaw), 0));
        }

        public void Dispose()
        {
            foreach (KeyValuePair<int, Shown> p in _people) p.Value.Actor.Dispose();
            _people.Clear();
            if (_coffin != null) UnityEngine.Object.Destroy(_coffin.gameObject);
        }
    }
}
