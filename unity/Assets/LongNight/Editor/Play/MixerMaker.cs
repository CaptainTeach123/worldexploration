#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LongNight.Sound;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace LongNight.Editor.Play
{
    /// <summary>
    /// Makes the mixing desk. Unity has no public way to do this by script, so it goes through the classes that the mixer
    /// window itself uses. When a version of Unity has changed them, the game goes without a mixer and mixes in code, which
    /// sounds nearly the same, and says so here.
    /// </summary>
    internal static class MixerMaker
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Assembly Editor = typeof(AssetDatabase).Assembly;

        /// <summary>Outer groups, one for each slider of the settings, with the buses inside.</summary>
        private static readonly (string Outer, string Slider, Bus[] Inside)[] Groups =
        {
            ("The world", "WorldVolume", new[] { Bus.Steps, Bus.Combat, Bus.Beasts, Bus.Place, Bus.Beds, Bus.Body }),
            ("All music", "MusicVolume", new[] { Bus.Music }),
            ("All voices", "VoiceVolume", new[] { Bus.Voice }),
            ("All interface", "InterfaceVolume", new[] { Bus.Interface }),
        };

        /// <summary>
        /// Levels in decibels, by snapshot. What is not listed stays at 0, because each recording is played at its measured
        /// level already. Making room for speech and warnings is the work of Desk, and the limit that of MasterLimiter.
        /// </summary>
        private static readonly (string Name, (Bus Bus, float Level)[] Levels)[] Snapshots =
        {
            ("Walk", new (Bus, float)[0]),
            // Before a beast, everything that is not the player goes down, and their own steps come forward.
            ("Hush", new[] { (Bus.Beds, -13f), (Bus.Place, -5f), (Bus.Steps, 3.5f), (Bus.Music, -10f), (Bus.Body, 4f) }),
            ("Fight", new[] { (Bus.Beds, -7f), (Bus.Steps, -5f), (Bus.Place, -5f), (Bus.Beasts, 1.5f), (Bus.Combat, 1f) }),
            ("Fallen", new[] { (Bus.Beds, -9f), (Bus.Steps, -16f), (Bus.Place, -12f), (Bus.Beasts, -9f), (Bus.Combat, -14f), (Bus.Body, 3f) }),
            ("Menu", new[] { (Bus.Beds, -6f), (Bus.Steps, -9f), (Bus.Place, -8f), (Bus.Music, -4f) }),
        };

        public static AudioMixer? Make(string path)
        {
            var known = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            if (known != null && IsWhole(known)) return known;
            if (known != null) AssetDatabase.DeleteAsset(path);
            PlayPaths.Make(PlayPaths.Built);
            try
            {
                AudioMixer made = Build(path);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                made = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
                if (made != null && IsWhole(made)) return made;
                throw new InvalidOperationException("the mixer is not complete after saving");
            }
            catch (Exception e)
            {
                Exception cause = e is TargetInvocationException { InnerException: not null } t ? t.InnerException! : e;
                Debug.LogWarning($"[Long Night] The mixing desk could not be made in this version of Unity ({cause.Message}). The game mixes in code instead.\n{cause}");
                AssetDatabase.DeleteAsset(path);
                return null;
            }
        }

        private static bool IsWhole(AudioMixer mixer)
        {
            foreach (Bus bus in Enum.GetValues(typeof(Bus))) if (!mixer.FindMatchingGroups(bus.ToString()).Any(g => g.name == bus.ToString())) return false;
            foreach ((string name, _) in Snapshots) if (mixer.FindSnapshot(name) == null) return false;
            return true;
        }

        private static AudioMixer Build(string path)
        {
            object desk = Call(TypeOf("AudioMixerController"), null, "CreateMixerControllerAtPath", path);
            object master = Get(desk, "masterGroup");
            FirstView(desk);
            Call(desk.GetType(), desk, "AddGroupToCurrentView", master);
            var buses = new Dictionary<Bus, object>();
            var outer = new List<(object Group, string Slider)>();
            foreach (var g in Groups)
            {
                object parent = Group(desk, master, g.Outer);
                outer.Add((parent, g.Slider));
                foreach (Bus bus in g.Inside) buses[bus] = Group(desk, parent, bus.ToString());
            }
            foreach ((object group, string slider) in outer) Expose(desk, group, slider);
            // The first snapshot is copied once everything is in place, and each copy is then given levels of its own.
            object first = ((Array)Get(desk, "snapshots")).GetValue(0);
            ((UnityEngine.Object)first).name = Snapshots[0].Name;
            Levels(desk, first, buses, Snapshots[0].Levels);
            for (int i = 1; i < Snapshots.Length; i++)
            {
                Set(desk, "TargetSnapshot", first);
                Call(desk.GetType(), desk, "CloneNewSnapshotFromTarget", false);
                var all = (Array)Get(desk, "snapshots");
                object copy = all.GetValue(all.Length - 1);
                ((UnityEngine.Object)copy).name = Snapshots[i].Name;
                Levels(desk, copy, buses, Snapshots[i].Levels);
            }
            Set(desk, "TargetSnapshot", first);
            Set(desk, "startSnapshot", first);
            EditorUtility.SetDirty((UnityEngine.Object)desk);
            return (AudioMixer)desk;
        }

        /// <summary>A desk made by script has no view, because only the mixer window makes one, and groups can only be added to a view.</summary>
        private static void FirstView(object desk)
        {
            if (((Array)Get(desk, "views")).Length > 0) return;
            Type kind = TypeOf("MixerGroupView");
            FieldInfo guids = kind.GetField("guids", Any) ?? throw new MissingFieldException(kind.Name, "guids"), title = kind.GetField("name", Any) ?? throw new MissingFieldException(kind.Name, "name");
            object view = Activator.CreateInstance(kind)!;
            guids.SetValue(view, Array.CreateInstance(guids.FieldType.GetElementType()!, 0));
            title.SetValue(view, "View");
            Array views = Array.CreateInstance(kind, 1);
            views.SetValue(view, 0);
            Set(desk, "views", views);
            Set(desk, "currentViewIndex", 0);
        }

        private static object Group(object desk, object parent, string name)
        {
            object group = Call(desk.GetType(), desk, "CreateNewGroup", name, false);
            Call(desk.GetType(), desk, "AddChildToParent", group, parent);
            Call(desk.GetType(), desk, "AddGroupToCurrentView", group);
            return group;
        }

        private static void Expose(object desk, object group, string name)
        {
            object guid = Call(group.GetType(), group, "GetGUIDForVolume"), way = Activator.CreateInstance(TypeOf("AudioGroupParameterPath"), Any, null, new[] { group, guid }, null);
            Call(desk.GetType(), desk, "AddExposedParameter", way);
            var exposed = (Array)Get(desk, "exposedParameters");
            FieldInfo id = exposed.GetType().GetElementType()!.GetField("guid", Any)!, title = exposed.GetType().GetElementType()!.GetField("name", Any)!;
            for (int i = 0; i < exposed.Length; i++)
            {
                object p = exposed.GetValue(i);
                if (!id.GetValue(p).Equals(guid)) continue;
                title.SetValue(p, name);
                exposed.SetValue(p, i);
            }
            Set(desk, "exposedParameters", exposed);
        }

        private static void Levels(object desk, object snapshot, Dictionary<Bus, object> buses, (Bus Bus, float Level)[] changes)
        {
            foreach (KeyValuePair<Bus, object> b in buses)
                Call(b.Value.GetType(), b.Value, "SetValueForVolume", desk, snapshot, 0f + changes.Where(c => c.Bus == b.Key).Sum(c => c.Level));
        }

        // --- The way in ---

        private static Type TypeOf(string name) => Editor.GetType("UnityEditor.Audio." + name) ?? throw new MissingMemberException($"UnityEditor.Audio.{name} is not there");

        private static object Call(Type type, object? on, string method, params object[] with)
        {
            foreach (MethodInfo m in type.GetMethods(Any))
            {
                ParameterInfo[] p = m.GetParameters();
                if (m.Name != method || p.Length != with.Length) continue;
                bool fits = true;
                for (int i = 0; i < p.Length; i++) fits &= p[i].ParameterType.IsInstanceOfType(with[i]);
                if (fits) return m.Invoke(on, with)!;
            }
            throw new MissingMethodException(type.Name, method);
        }

        private static PropertyInfo Property(object on, string name) => on.GetType().GetProperty(name, Any) ?? throw new MissingMemberException(on.GetType().Name, name);
        private static object Get(object on, string name) => Property(on, name).GetValue(on)!;
        private static void Set(object on, string name, object value) => Property(on, name).SetValue(on, value);
    }
}
