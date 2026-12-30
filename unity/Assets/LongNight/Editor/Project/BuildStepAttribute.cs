#nullable enable
using System;

namespace LongNight.Editor.Build
{
    /// <summary>
    /// Marks a static method without parameters as a part of "Long Night > Build Everything". The method returns
    /// nothing, or an IEnumerator that yields its progress from 0 to 1 as a float. A step must do no harm when it
    /// runs again, and throws to report a failure: the message is shown to the person who opened the project.
    /// <para>
    /// Orders: 0 to 99 project settings, 100 to 299 meshes, materials and world, 300 to 499 characters,
    /// 500 to 699 play, interface and sound, 700 to 899 scenes.
    /// </para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class BuildStepAttribute : Attribute
    {
        public BuildStepAttribute(int order, string title) { Order = order; Title = title; }

        public int Order { get; }
        public string Title { get; }
        /// <summary>Raise this when the step makes something new, so that it runs again in projects built before.</summary>
        public int Version { get; set; } = 1;
        /// <summary>The game can be played without what this step makes. When it fails, the build says so and goes on.</summary>
        public bool Optional { get; set; }
    }
}
