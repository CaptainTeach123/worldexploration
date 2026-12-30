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

        /// <summary>What lies on the shelf that somebody stands before, or null.</summary>
        public static Goods? GoodsAt(IWorldView world, ShopId shop, UnityEngine.Vector3 at) => world is NightWorld night ? night.GoodsAt?.Invoke(shop, at) : null;

        /// <summary>Calls back whenever something in the world makes a sound of its own. Returns what takes the call away again.</summary>
        public static Action OnSound(IWorldView world, Action<string, float, float, UnityEngine.Vector3> heard)
        {
            if (!(world is NightWorld night)) return () => { };
            night.Heard += heard;
            return () => night.Heard -= heard;
        }

        /// <summary>Tells the shops who looks at their shelves.</summary>
        public static void Shops(IWorldView world, CallingId calling) { if (world is NightWorld night) night.SetBuyer(calling); }

        /// <summary>
        /// Tells the world which lamps burn, which doors and shutters are open, which windows are lit and which stalls are
        /// laid out. Without the real world lamps follow the hour.
        /// </summary>
        public static Action<TownState, TownPlan>? TownOf(IWorldView world) => world is NightWorld night ? night.SetTown : (Action<TownState, TownPlan>?)null;

        /// <summary>Gives the world the small animals to draw.</summary>
        public static Action<WildLife?>? WildOf(IWorldView world) => world is NightWorld night ? night.SetWild : (Action<WildLife?>?)null;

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
