#nullable enable
using LongNight.Contracts;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>Passes on to the world view which lamps burn and how each house stands, whenever the server has told something new.</summary>
    internal sealed class TownWatch
    {
        private readonly ITownView? _view;
        private readonly TownPlan _plan;
        private TownState? _seen;

        public TownWatch(IWorldView world, WorldMap map) { _view = world as ITownView; _plan = TownPlan.Of(map); }

        public void Step(TownState? now, float hush)
        {
            if (_view == null) return;
            _view.Hush(hush);
            if (now == null || ReferenceEquals(now, _seen)) return;
            for (int i = 0; i < _plan.Lamps.Count; i++)
            {
                if (_seen != null && _seen.Lamps[i] == now.Lamps[i]) continue;
                _view.ShowLamp(Point(_plan.Lamps[i].Lamp), now.Lamps[i]);
            }
            for (int i = 0; i < _plan.Houses.Count; i++)
            {
                if (_seen != null && _seen.Windows[i] == now.Windows[i] && _seen.Shutters[i] == now.Shutters[i] && _seen.Doors[i] == now.Doors[i] && _seen.Smoke[i] == now.Smoke[i]) continue;
                _view.ShowHouse(Point(_plan.Houses[i].House), now.Windows[i], now.Shutters[i], now.Doors[i], now.Smoke[i]);
            }
            _seen = now;
        }

        private static Vector3 Point(Placement p) => new Vector3((float)-p.X, (float)p.Y, (float)p.Z);
    }
}
