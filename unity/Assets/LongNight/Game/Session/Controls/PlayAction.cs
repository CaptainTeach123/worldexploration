#nullable enable
using System.Collections.Generic;

namespace LongNight.Session
{
    /// <summary>Everything a player can do with a button.</summary>
    public enum PlayAction
    {
        Forward, Back, Left, Right, Sprint, Crouch, Walk, Jump, Dodge, Light, Heavy, Guard,
        Interact, Lantern, Camp, Cook, Swap, Rite, Journal, Map, WayOut, TurnLeft, TurnRight, ZoomIn, ZoomOut, Pause,
        BeltNext, BeltBack, BeltUse,
        Mend, MendSelf, Shade, Herb,
        Pack,
        Slot1, Slot2, Slot3, Slot4, Slot5, Slot6, Slot7, Slot8, Slot9, Slot10,
        Debug,
    }

    /// <summary>One action with its ordinary keys, written as control paths of Unity's Input System.</summary>
    public sealed class Binding
    {
        public Binding(PlayAction action, string label, string keyboard, string? second = null, string? gamepad = null, bool withShoulder = false)
        {
            Action = action; Label = label; Keyboard = keyboard; Second = second; Gamepad = gamepad; WithShoulder = withShoulder;
        }

        public PlayAction Action { get; }
        /// <summary>Shown in the settings.</summary>
        public string Label { get; }
        public string Keyboard { get; }
        public string? Second { get; }
        public string? Gamepad { get; }
        /// <summary>On a gamepad only while the left shoulder is held. Without this mark the button only counts when it is not.</summary>
        public bool WithShoulder { get; }
    }

    public static class Bindings
    {
        public const string Shoulder = "<Gamepad>/leftShoulder";

        public static readonly IReadOnlyList<Binding> All = new[]
        {
            new Binding(PlayAction.Forward, "Walk up the screen", "<Keyboard>/w", "<Keyboard>/upArrow"),
            new Binding(PlayAction.Back, "Walk down the screen", "<Keyboard>/s", "<Keyboard>/downArrow"),
            new Binding(PlayAction.Left, "Walk left", "<Keyboard>/a", "<Keyboard>/leftArrow"),
            new Binding(PlayAction.Right, "Walk right", "<Keyboard>/d", "<Keyboard>/rightArrow"),
            new Binding(PlayAction.Sprint, "Run", "<Keyboard>/leftShift", null, "<Gamepad>/leftStickPress"),
            new Binding(PlayAction.Crouch, "Kneel and creep", "<Keyboard>/c", "<Keyboard>/leftCtrl", "<Gamepad>/rightStickPress"),
            new Binding(PlayAction.Walk, "Walk slowly", "<Keyboard>/leftAlt"),
            new Binding(PlayAction.Jump, "Jump", "<Keyboard>/v", null, "<Gamepad>/buttonEast", true),
            new Binding(PlayAction.Dodge, "Dodge", "<Keyboard>/space", null, "<Gamepad>/buttonEast"),
            new Binding(PlayAction.Light, "Strike", "<Mouse>/leftButton", null, "<Gamepad>/rightShoulder"),
            new Binding(PlayAction.Heavy, "Heavy strike", "<Keyboard>/r", "<Mouse>/middleButton", "<Gamepad>/rightTrigger"),
            new Binding(PlayAction.Guard, "Guard", "<Mouse>/rightButton", null, "<Gamepad>/leftTrigger"),
            new Binding(PlayAction.Interact, "Speak, gather, read, help", "<Keyboard>/e", null, "<Gamepad>/buttonSouth"),
            new Binding(PlayAction.Lantern, "Lantern", "<Keyboard>/f", null, "<Gamepad>/buttonNorth"),
            new Binding(PlayAction.Camp, "Make a fire", "<Keyboard>/b", null, "<Gamepad>/dpad/down"),
            new Binding(PlayAction.Cook, "Cook", "<Keyboard>/g", null, "<Gamepad>/buttonWest", true),
            new Binding(PlayAction.Swap, "Change weapon", "<Keyboard>/q", null, "<Gamepad>/dpad/up"),
            new Binding(PlayAction.Rite, "Call on a trophy", "<Keyboard>/t", null, "<Gamepad>/buttonNorth", true),
            new Binding(PlayAction.Journal, "Journal", "<Keyboard>/tab", "<Keyboard>/j", "<Gamepad>/select"),
            new Binding(PlayAction.Map, "Map", "<Keyboard>/m", null, "<Gamepad>/select", true),
            new Binding(PlayAction.WayOut, "Show the way out of the city", "<Keyboard>/o", null, "<Gamepad>/buttonSouth", true),
            new Binding(PlayAction.TurnLeft, "Turn the view left", "<Keyboard>/z", null, "<Gamepad>/dpad/left", true),
            new Binding(PlayAction.TurnRight, "Turn the view right", "<Keyboard>/x", null, "<Gamepad>/dpad/right", true),
            new Binding(PlayAction.ZoomIn, "Closer", "<Keyboard>/equals", null, "<Gamepad>/dpad/up", true),
            new Binding(PlayAction.ZoomOut, "Further", "<Keyboard>/minus", null, "<Gamepad>/dpad/down", true),
            new Binding(PlayAction.Pause, "Pause", "<Keyboard>/escape", null, "<Gamepad>/start"),
            new Binding(PlayAction.BeltNext, "Next thing on the belt", "<Keyboard>/rightBracket", null, "<Gamepad>/dpad/right"),
            new Binding(PlayAction.BeltBack, "Last thing on the belt", "<Keyboard>/leftBracket", null, "<Gamepad>/dpad/left"),
            new Binding(PlayAction.BeltUse, "Use what is chosen", "<Keyboard>/h", null, "<Gamepad>/buttonWest"),
            new Binding(PlayAction.Mend, "Professor: close a wound. Veteran: the hook", "<Keyboard>/y", "<Mouse>/backButton", "<Gamepad>/rightShoulder", true),
            new Binding(PlayAction.MendSelf, "Professor: close your own wound", "<Keyboard>/u", null, "<Gamepad>/leftTrigger", true),
            new Binding(PlayAction.Shade, "Professor: shadow, and back", "<Keyboard>/p", "<Mouse>/forwardButton", "<Gamepad>/rightTrigger", true),
            new Binding(PlayAction.Herb, "Professor: share a herb", "<Keyboard>/n", null, "<Gamepad>/rightStickPress", true),
            new Binding(PlayAction.Pack, "Pack", "<Keyboard>/i", null, "<Gamepad>/start", true),
            new Binding(PlayAction.Slot1, "Belt, first", "<Keyboard>/1"),
            new Binding(PlayAction.Slot2, "Belt, second", "<Keyboard>/2"),
            new Binding(PlayAction.Slot3, "Belt, third", "<Keyboard>/3"),
            new Binding(PlayAction.Slot4, "Belt, fourth", "<Keyboard>/4"),
            new Binding(PlayAction.Slot5, "Belt, fifth", "<Keyboard>/5"),
            new Binding(PlayAction.Slot6, "Belt, sixth", "<Keyboard>/6"),
            new Binding(PlayAction.Slot7, "Belt, seventh", "<Keyboard>/7"),
            new Binding(PlayAction.Slot8, "Belt, eighth", "<Keyboard>/8"),
            new Binding(PlayAction.Slot9, "Belt, ninth", "<Keyboard>/9"),
            new Binding(PlayAction.Slot10, "Belt, tenth", "<Keyboard>/0"),
            new Binding(PlayAction.Debug, "Show measurements", "<Keyboard>/f3"),
        };

        public static Binding Get(PlayAction action) => All[(int)action];
    }
}
