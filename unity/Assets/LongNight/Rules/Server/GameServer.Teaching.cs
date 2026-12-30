#nullable enable
namespace LongNight.Rules
{
    // What somebody is told who has not met a beast before, and what the first one spares them.
    public sealed partial class GameServer
    {
        private void Advise(ServerPlayer p, string title, string text) => Tell(new CounselEvent(title, text, p.Id), p);

        /// <summary>Whether nobody here has met a beast before.</summary>
        internal bool IsUntried(double x, double z)
        {
            foreach (ServerPlayer p in _players) if (p.IsHere && p.Encounters > 0 && p.DistanceTo(x, z) < CompanyRadius) return false;
            return true;
        }

        /// <summary>The first sign of a hunt, for those who do not know what it means.</summary>
        internal void ExplainHunt(CreatureKind beast)
        {
            foreach (ServerPlayer p in _players) if (p.IsHere && p.IsUp && p.Encounters == 0 && !Map.IsSanctuary(p.Body.X, p.Body.Z)) Advise(p, "Something has found you", Counsel.Of(beast).Shelter);
        }

        /// <summary>A later sign names what is coming and what it cannot bear, and the journal keeps it.</summary>
        internal void NameWeakness(CreatureKind beast)
        {
            Counsel c = Counsel.Of(beast);
            foreach (ServerPlayer p in _players)
            {
                if (!p.IsHere || !p.IsUp || p.Encounters >= Gentle.Meetings || Map.IsSanctuary(p.Body.X, p.Body.Z)) continue;
                bool isNew = p.Journal.Learn(c.Lesson);
                if (isNew) Tell(new LoreEvent(c.Lesson, p.Id), p);
                if (isNew || p.Encounters == 0) Advise(p, Species.Of(beast).Name, c.Weakness);
            }
        }

        private void ExplainFight(Beast b)
        {
            foreach (ServerPlayer p in _players)
            {
                p.WasToldToRun = false;
                if (p.IsHere && p.IsUp && p.Encounters < Gentle.Meetings && p.DistanceTo(b.X, b.Z) < CompanyRadius)
                    Advise(p, p.Encounters == 0 ? "Nobody has to win this" : Species.Of(b.Kind).Name, (p.Encounters == 0 ? Counsel.Marks + " " : "") + Counsel.Of(b.Kind).Escape);
            }
        }

        /// <summary>Halfway down, the way out is told once more. A newcomer has other things to look at than the journal.</summary>
        private void RemindToRun(Beast b, ServerPlayer p)
        {
            if (p.WasToldToRun || p.Encounters >= Gentle.Meetings || !p.IsUp || p.Health > 50) return;
            p.WasToldToRun = true;
            Advise(p, "You can still get away", Counsel.Of(b.Kind).Escape);
        }

        private void CountMeeting(Beast b, BeastDeed deed)
        {
            foreach (ServerPlayer p in _players)
            {
                if (!MusterOf(b).Includes(p.Id) && p.DistanceTo(b.X, b.Z) > CompanyRadius) continue;
                if (b.IsGentle && p.Encounters == 0 && deed == BeastDeed.BreakOff) Advise(p, Species.Of(b.Kind).Name, p.Health < Gentle.LetsGoAt * 100 ? Counsel.LetGo : Counsel.DrivenOff);
                p.Encounters++;
            }
        }

        /// <summary>A fire holds the first hunt off for a whole night. Whoever used that has been seen, and knows it.</summary>
        internal void CountShelter()
        {
            foreach (ServerPlayer p in _players)
                if (p.IsHere && p.IsUp && !p.WasSheltered && !Map.IsSanctuary(p.Body.X, p.Body.Z)) { p.WasSheltered = true; Advise(p, "The night has passed", Counsel.Waited); }
        }

        internal bool HoldsAllNight()
        {
            foreach (ServerPlayer p in _players) if (p.IsHere && (p.WasSheltered || p.Encounters > 0)) return false;
            return true;
        }
    }
}
