#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Something in the world that is neither a person nor a creature.</summary>
    internal sealed class Thing
    {
        public Thing(EntityKind kind, double x, double y, double z) { Kind = kind; X = x; Y = y; Z = z; }

        public int Id;
        public readonly EntityKind Kind;
        public double X, Y, Z, Yaw;
        /// <summary>When it appeared, or when it was last set off.</summary>
        public double Since;
        /// <summary>When it goes away. Zero means never.</summary>
        public double Until;
        /// <summary>The player who made it.</summary>
        public int Owner;
        /// <summary>Whom a hook has hold of, or 0.</summary>
        public int Holds;

        // Gatherables.
        public ItemId Item;
        public int Amount;
        public double GrowsBackAt;
        /// <summary>How many stand here again at every dawn. Zero for what grows back a day after it was taken.</summary>
        public int AtDawn;
        /// <summary>Only this calling can see or take it.</summary>
        public CallingId? OnlyFor;
        /// <summary>Has been moved out of any trunk or wall.</summary>
        public bool Settled;

        /// <summary>What is written on a grave.</summary>
        public Grave? Grave;
        /// <summary>The beast that a sign belongs to.</summary>
        public CreatureKind Beast;
        /// <summary>How quickly a grove mends, in health per second.</summary>
        public double Strength;

        /// <summary>What can be read here.</summary>
        public string? Clue;
        /// <summary>Seconds of fuel left in a fire.</summary>
        public double Fuel;
        /// <summary>True for a tripwire that something has walked into.</summary>
        public bool Sprung;

        // Quarrels in flight.
        public double VelocityX, VelocityY, VelocityZ, Damage;
        public bool Silvered;

        public bool IsBurning => Kind == EntityKind.Fire && Fuel > 0;
        public string? Name => Kind == EntityKind.Gather ? Item.Name() : Kind == EntityKind.Grave ? Grave!.Of.Name : Kind == EntityKind.Sign ? Beast.Name() : Clue;
    }

    /// <summary>
    /// The things in the world, packed together so that going through them is quick. Removal waits until the end of
    /// the tick and moves the last thing into the gap.
    /// </summary>
    internal sealed class ThingList
    {
        private readonly List<Thing> _things = new List<Thing>();
        private readonly Dictionary<int, int> _places = new Dictionary<int, int>();
        private readonly List<int> _leaving = new List<int>();

        public int Count => _things.Count;
        public Thing this[int place] => _things[place];

        public Thing? Find(int id) => _places.TryGetValue(id, out int place) ? _things[place] : null;

        public void Add(Thing thing)
        {
            _places.Add(thing.Id, _things.Count);
            _things.Add(thing);
        }

        /// <summary>Marks a thing. It stays until <see cref="RemoveMarked"/>.</summary>
        public void Remove(int id) => _leaving.Add(id);

        public void RemoveMarked()
        {
            foreach (int id in _leaving)
            {
                if (!_places.TryGetValue(id, out int place)) continue;
                int last = _things.Count - 1;
                if (place != last) { _things[place] = _things[last]; _places[_things[place].Id] = place; }
                _things.RemoveAt(last);
                _places.Remove(id);
            }
            _leaving.Clear();
        }
    }
}
