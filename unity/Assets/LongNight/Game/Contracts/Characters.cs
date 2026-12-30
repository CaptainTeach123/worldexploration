#nullable enable
using UnityEngine;

namespace LongNight.Contracts
{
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
        public bool lantern, alert, talking, crouching;
        /// <summary>0 to 1.</summary>
        public float health;
        /// <summary>A point in the world that the character looks at.</summary>
        public Vector3 lookAt;
    }

    public interface ICharacterView
    {
        void Show(in CharacterState s, float dt);
        Transform Head { get; }
        Transform Weapon { get; }
        void Dispose();
    }

    public interface ICharacterFactory
    {
        ICharacterView Create(string kind, string look, int seed);
    }
}
