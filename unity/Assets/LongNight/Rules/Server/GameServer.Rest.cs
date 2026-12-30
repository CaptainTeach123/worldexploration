#nullable enable
using System;

namespace LongNight.Rules
{
    // Waiting for the morning.
    public sealed partial class GameServer
    {
        /// <summary>How much faster the hours go by while the whole company rests, and how long somebody has to kneel before they do.</summary>
        internal const double RestHaste = 6;
        /// <summary>The same without packs.</summary>
        private const double OldRestHaste = 6;
        // Between two waves nothing is about, and the hours go by as they always did. Waves are what makes the night long.
        private const double KneelsFor = 1.2, RestReach = 4.5;
        /// <summary>Somebody who sits still grows hungry half as fast.</summary>
        private const double RestHunger = 0.5;

        /// <summary>Seconds of the day that pass in this tick. Fights, warnings and everything that a hand does keep to the clock on the wall.</summary>
        private double _dayDt = Dt;

        /// <summary>
        /// Whoever kneels still by a burning fire after sunset is at rest until they move. When everybody rests and nothing
        /// is about, the night goes by quickly. Wood, oil and hunger go with it, so it costs what the night costs. The first
        /// sign of a beast ends it, and so does the first light.
        /// </summary>
        private void StepRest()
        {
            bool isDark = Clock.Phase != DayPhase.Day, isCalm = Director.IsCalm && AreAllCalm();
            int here = 0, resting = 0;
            foreach (ServerPlayer p in _players)
            {
                if (!p.IsHere) continue;
                here++;
                Body b = p.Body;
                bool canRest = isDark && p.IsUp && b.Action == ActionId.Move && b.Speed < 0.3 && Now - p.LastHurt > 4 && FireNear(b.X, b.Z, RestReach) != null && !Map.IsSanctuary(b.X, b.Z);
                if (p.IsResting && (!canRest || !isCalm))
                {
                    p.IsResting = false; p.StillFor = 0;
                    if (!isDark) Toast(p, "First light."); else if (!isCalm) Toast(p, "Something has woken you.");
                }
                else if (!p.IsResting)
                {
                    p.StillFor = canRest && isCalm && (p.Held & Buttons.Crouch) != 0 ? p.StillFor + Dt : 0;
                    if (p.StillFor > KneelsFor) { p.IsResting = true; Toast(p, "You sit down by the fire, and the hours go by."); }
                }
                if (p.IsResting) resting++;
            }
            _dayDt = here > 0 && resting == here ? Dt * (HasPacks ? RestHaste : OldRestHaste) : Dt;
            if (_dayDt > Dt) { Director.Hurry(_dayDt - Dt); if (HasPacks) PackDirector.Hurry(_dayDt - Dt); }
        }

        /// <summary>No pack is near anybody.</summary>
        private bool AreAllCalm()
        {
            if (_packs.Count == 0) return true;
            foreach (ServerPlayer p in _players) if (p.IsHere && !PackDirector.IsCalmFor(p)) return false;
            return true;
        }
    }
}
