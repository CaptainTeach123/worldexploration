#nullable enable
using System;
using LongNight.Characters;
using LongNight.Contracts;
using LongNight.Rules;
using LongNight.World;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>What the real world offers beyond the common interface. A stand-in for it has none of that, and the game goes on without.</summary>
    internal static class WorldExtras
    {
        /// <summary>Tells the world when dusk and night begin on this server.</summary>
        public static void SetPhases(IWorldView world, DayCycle cycle) => (world as NightWorld)?.SetPhases(cycle.Daylight / cycle.Length, (cycle.Daylight + cycle.Twilight) / cycle.Length);

        /// <summary>Calls back at each flash of lightning, with its distance in metres. Returns what takes the call away again.</summary>
        public static Action OnLightning(IWorldView world, Action<float> flash)
        {
            if (!(world is NightWorld night)) return () => { };
            night.Lightning += flash;
            return () => night.Lightning -= flash;
        }

        /// <summary>Changes the level of detail. The world has more to do for it than Unity knows of, such as allowing rays.</summary>
        public static void SetQuality(int level)
        {
            if (Enum.IsDefined(typeof(NightQuality.Level), level)) NightQuality.Set((NightQuality.Level)level);
        }

        /// <summary>The first component of the open scenes that offers an interface.</summary>
        public static T? Find<T>() where T : class
        {
            foreach (MonoBehaviour b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (b is T found && b.isActiveAndEnabled) return found;
            return null;
        }

        /// <summary>The characters, or null when they have not been built.</summary>
        public static ICharacterFactory? FindCharacters() => Find<ICharacterFactory>() ?? CharacterFactory.Load();
    }
}
