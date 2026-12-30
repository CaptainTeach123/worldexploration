#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Buttons held during a command. The bits are part of the protocol.</summary>
    [Flags]
    public enum Buttons
    {
        None = 0, Sprint = 1, Crouch = 2, Jump = 4, Dodge = 8, Light = 16, Heavy = 32, Block = 64, Walk = 128,
        All = 255,
    }

    /// <summary>One tick of a player's intent.</summary>
    public readonly struct InputCommand
    {
        /// <summary>Counts up by one for each command, for reconciliation.</summary>
        public readonly long Sequence;
        /// <summary>Wanted direction in the world. Shortened to unit length by the simulation.</summary>
        public readonly double MoveX, MoveZ;
        /// <summary>Where the player aims.</summary>
        public readonly double Yaw;
        public readonly Buttons Buttons;

        public InputCommand(long sequence, double moveX, double moveZ, double yaw, Buttons buttons = Buttons.None)
        {
            Sequence = sequence; MoveX = moveX; MoveZ = moveZ; Yaw = yaw; Buttons = buttons;
        }
    }
}
