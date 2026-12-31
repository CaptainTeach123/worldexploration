#nullable enable
using UnityEngine;

namespace LongNight.Contracts
{
    /// <summary>How somebody carries themselves, whatever they do meanwhile: hunched in the rain, bent by age, or behind a coffin.</summary>
    public enum Bearing { Easy, Wet, Old, Grieving }

    /// <summary>What a character is doing at this moment. All values are in Unity space.</summary>
    public struct CharacterState
    {
        public Vector3 position;
        /// <summary>Degrees about +Y.</summary>
        public float yaw;
        public Vector3 velocity;
        /// <summary>The act the server names, such as "windup", "strike", "dodge" or a beast's move. Empty when idle or walking.</summary>
        public string act;
        /// <summary>Seconds since the act began.</summary>
        public float actTime;
        public string weapon;
        /// <summary>What somebody of the town carries, by the names of the rules' TownProp, or null.</summary>
        public string? prop;
        public bool lantern, alert, talking, crouching;
        /// <summary>0 to 1.</summary>
        public float health;
        /// <summary>How far a Professor is the shadow of herself, 0 to 1. Always 0 for everybody else.</summary>
        public float shadow;
        /// <summary>A point in the world that the character looks at.</summary>
        public Vector3 lookAt;
        /// <summary>The hook of a Veteran is not on his arm, but at the other end of its chain.</summary>
        public bool hookOut;
        /// <summary>And something hangs on it, against which he has to hold.</summary>
        public bool hookTaut;
        /// <summary>How much of a crowd he walks into, 0 to 1.</summary>
        public float press;
        /// <summary>A small sign over whatever they do, such as a nod, and the seconds since it began.</summary>
        public string? sign;
        public float signTime;
        public Bearing bearing;
    }

    public interface ICharacterView
    {
        void Show(in CharacterState s, float dt);
        Transform Head { get; }
        Transform Weapon { get; }
        void Dispose();
    }

    /// <summary>Optional. A character whose body can be struck, and whose lantern hangs from a real hand, implements this as well.</summary>
    public interface IBodyView
    {
        /// <summary>The flame of the lantern in the space of the scene. False while none is carried.</summary>
        bool TryLantern(out Vector3 flame);
        /// <summary>A blow has landed. The body gives way to the side on which it came from.</summary>
        /// <param name="strength">0 to 1.</param>
        void Struck(Vector3 from, float strength);
    }

    /// <summary>Optional. Somebody from whose arm a chain runs out.</summary>
    public interface IHookView
    {
        /// <summary>Where the chain leaves the launcher, in the space of the scene. False for whoever has none.</summary>
        bool TryMuzzle(out Vector3 muzzle);
        /// <summary>The iron that belongs to this body and leaves it. False for a borrowed one, whose hook is drawn plainly.</summary>
        bool TryIron(out HookIron iron);
    }

    /// <summary>The grapnel, with its claws along +Y, and one piece of chain, two links long, along +Y as well. How they are hung together is in LongNight.Session.Hooks.</summary>
    public struct HookIron
    {
        public Mesh grapnel, piece;
        public Material[] grapnelSkin, pieceSkin;
    }

    /// <summary>Optional. A demon, which can go out like a candle and whose eyes shine by themselves.</summary>
    public interface IShadeView
    {
        /// <summary>Whether its body and its eyes are to be seen. Nothing of it moves on while it is gone.</summary>
        void Veil(bool body, bool eyes);
        /// <summary>For what rises from it: some place in its body, in the space of the scene.</summary>
        Vector3 Inside(float k);
    }

    /// <summary>Optional. A factory that can also set up a thing that people carry, without anybody who carries it.</summary>
    public interface IGearSource
    {
        /// <summary>Null when there is no such thing.</summary>
        Transform? Make(string gear, Transform parent);
    }

    public interface ICharacterFactory
    {
        ICharacterView Create(string kind, string look, int seed);
    }
}
