#nullable enable
using System;
using System.Reflection;
using LongNight.Contracts;
using LongNight.Rules;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>
    /// What the real world offers beyond the common interface. They are found by name, so that the game also runs
    /// with a world that does not have them.
    /// </summary>
    internal static class WorldExtras
    {
        /// <summary>Tells the world when dusk and night begin on this server.</summary>
        public static void SetPhases(IWorldView world, DayCycle cycle)
        {
            MethodInfo? m = world.GetType().GetMethod("SetPhases", new[] { typeof(double), typeof(double) });
            m?.Invoke(world, new object[] { cycle.Daylight / cycle.Length, (cycle.Daylight + cycle.Twilight) / cycle.Length });
        }

        /// <summary>
        /// Tells the world which lamps burn, which doors and shutters are open, which windows are lit and which stalls are
        /// laid out. The method is <c>SetTown(TownState state, TownPlan plan)</c>. Without it lamps follow the hour.
        /// </summary>
        public static Action<TownState, TownPlan>? TownOf(IWorldView world)
        {
            MethodInfo? m = world.GetType().GetMethod("SetTown", new[] { typeof(TownState), typeof(TownPlan) });
            return m == null ? null : (Action<TownState, TownPlan>)Delegate.CreateDelegate(typeof(Action<TownState, TownPlan>), world, m);
        }

        /// <summary>Gives the world the small animals to draw. The method is <c>SetWild(WildLife life)</c>.</summary>
        public static Action<WildLife?>? WildOf(IWorldView world)
        {
            MethodInfo? m = world.GetType().GetMethod("SetWild", new[] { typeof(WildLife) });
            return m == null ? null : (Action<WildLife?>)Delegate.CreateDelegate(typeof(Action<WildLife?>), world, m);
        }

        /// <summary>Calls back at each flash of lightning, with its distance in metres. Returns what takes the call away again.</summary>
        public static Action OnLightning(IWorldView world, Action<float> flash)
        {
            EventInfo? e = world.GetType().GetEvent("Lightning");
            if (e == null || e.EventHandlerType != typeof(Action<float>)) return () => { };
            e.AddEventHandler(world, flash);
            return () => e.RemoveEventHandler(world, flash);
        }

        /// <summary>Changes the level of detail. The world has more to do for it than Unity knows of, such as allowing rays.</summary>
        public static void SetQuality(IWorldView world, int level)
        {
            if (level == QualitySettings.GetQualityLevel()) return;
            Type? quality = world.GetType().Assembly.GetType("LongNight.World.NightQuality"), levels = quality?.GetNestedType("Level");
            MethodInfo? set = levels == null ? null : quality!.GetMethod("Set", new[] { levels });
            if (set != null && Enum.IsDefined(levels!, level)) set.Invoke(null, new[] { Enum.ToObject(levels!, level) });
            else QualitySettings.SetQualityLevel(level, true);
        }

        /// <summary>The first component of the open scenes that offers an interface.</summary>
        public static T? Find<T>() where T : class
        {
            foreach (MonoBehaviour b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (b is T found && b.isActiveAndEnabled) return found;
            return null;
        }

        /// <summary>
        /// The factory of characters: a component of the scene, or a class with a constructor without parameters or a static
        /// method "Load" that returns one.
        /// </summary>
        public static ICharacterFactory? FindCharacters()
        {
            ICharacterFactory? inScene = Find<ICharacterFactory>();
            if (inScene != null) return inScene;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!a.GetName().Name.StartsWith("LongNight", StringComparison.Ordinal) || a == typeof(WorldExtras).Assembly) continue;
                foreach (Type t in a.GetTypes())
                {
                    if (t.IsAbstract || !typeof(ICharacterFactory).IsAssignableFrom(t)) continue;
                    try
                    {
                        MethodInfo? load = t.GetMethod("Load", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                        if (load != null && load.Invoke(null, null) is ICharacterFactory made) return made;
                        if (typeof(MonoBehaviour).IsAssignableFrom(t)) return (ICharacterFactory)new GameObject("Characters").AddComponent(t);
                        if (t.GetConstructor(Type.EmptyTypes) != null) return (ICharacterFactory)Activator.CreateInstance(t);
                    }
                    catch (Exception e) { Debug.LogException(e); }
                }
            }
            return null;
        }
    }
}
