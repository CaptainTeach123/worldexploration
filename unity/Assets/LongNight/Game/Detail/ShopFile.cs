#nullable enable
using System;

namespace LongNight.Detail
{
    // World/shops.json, made by tools/unity/shops/rules.ts. Names of fields are those in the file. Places are in Unity's space.

    [Serializable] public sealed class ShopFile { public ShopEntry[] shops = Array.Empty<ShopEntry>(); }

    [Serializable]
    public sealed class ShopEntry
    {
        /// <summary>As the rules name the shop, and as files do.</summary>
        public string shop = "", key = "", house = "";
        public float[] position = Array.Empty<float>(), middle = Array.Empty<float>();
        public float yaw;
        /// <summary>A workshop without a door or a front of its own.</summary>
        public bool isOpen;
        public ShopDoorEntry door = new ShopDoorEntry();
        public ShopFlapEntry flaps = new ShopFlapEntry();
        public ShopSlot[] slots = Array.Empty<ShopSlot>();
        public ShopLight[] lights = Array.Empty<ShopLight>();
        public ShopSwing[] swings = Array.Empty<ShopSwing>();
    }

    [Serializable] public sealed class ShopDoorEntry { public float[] left = Array.Empty<float>(), right = Array.Empty<float>(), step = Array.Empty<float>(); }
    [Serializable] public sealed class ShopFlapEntry { public float[] low = Array.Empty<float>(), high = Array.Empty<float>(); public bool hasWindow; }

    /// <summary>A place for goods. <c>n</c> counts through what the shop sells, and -1 waits for single pieces of a later version.</summary>
    [Serializable] public sealed class ShopSlot { public int n; public float[] position = Array.Empty<float>(); public float yaw, scale = 1; public bool outside, hangs; }
    /// <summary>Something that hangs from the ceiling: its mesh, its hook, and by how many degrees it leans.</summary>
    [Serializable] public sealed class ShopSwing { public string part = ""; public float[] position = Array.Empty<float>(); public float lean; }
    [Serializable] public sealed class ShopLight { public float[] position = Array.Empty<float>(), color = Array.Empty<float>(); public float intensity, radius; }
}
