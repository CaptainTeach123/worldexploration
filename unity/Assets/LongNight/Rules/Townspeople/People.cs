#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Everyone who lives in Gravehaven and the abbey.</summary>
    public static class People
    {
        private static readonly string[] Trades = { "Townsman", "Townswoman", "Carter", "Weaver", "Lamplighter" };

        private static readonly double[,] Folk =
        {
            { -10, -8 }, { 12, -14 }, { 6, 10 }, { -14, 8 }, { -3, -40 }, { 3, -72 }, { -2, -92 }, { 16, 2 }, { -48, -3 }, { 52, -3 }, { -12, -14 },
            { 9, 9 }, { -15, -5 }, { 14, -9 }, { 3, -30 }, { -3, -55 }, { 2, -84 }, { -9, 16 }, { 60, -3 }, { -66, -3 }, { 12, 17 }, { -19, 14 },
        };

        private static readonly string[] Sayings =
        {
            "My cousin drives for Corvin.",
            "Dusk comes earlier each week. No one says so.",
            "I heard my own name from the wall last night.",
            "Keep right of the monument. Luck.",
            "You are going out there? By choice?",
            "The birds stop first. Remember that.",
            "They say the wood was here before the ground was.",
            "Buy the bell. Trust me.",
            "The tavern bars its door from the inside now.",
            "My grandmother left rowan on the sill. I laughed at her.",
        };

        public static IReadOnlyList<PersonInfo> In(WorldMap map)
        {
            const double east = Math.PI / 2, north = Math.PI;
            GroundPoint abbey = map.Terrain.Abbey;
            var people = new List<PersonInfo>
            {
                new PersonInfo("warden_captain", "Captain Ysolde", 24.5, 9, -east, 1,
                    new[]
                    {
                        "Corvin’s caravan is nine days late to Saint Veyr’s. Four wagons, eleven souls. The guild pays forty now, and more for the truth.",
                        "No one reaches the abbey in one day. Decide where you will stop before the light decides for you.",
                    },
                    new[] { "The gate stays shut until dawn. If you are inside, be glad. If you hear knocking, it is not for you." }),
                new PersonInfo("apothecary", "Mother Tansy", -24.6, 11, east, 2,
                    new[] { "Salt for what walks without feet. Rowan for what never needed them." },
                    new[] { "I sell by candle too. Fear keeps no hours." }, ShopId.Apothecary),
                new PersonInfo("smith", "Harrow the Smith", 26, -14.4, -east, 3,
                    new[] { "Iron for wolves. For the other thing, see Tansy about silver." },
                    new[] { "Forge stays lit. Folk sleep better hearing it." }, ShopId.Smith),
                new PersonInfo("innkeep", "Bram of the Drowned Lantern", -25.4, -14.5, east, 4,
                    new[] { "Bread, wood, oil. You will want three wood for a fire, and more to keep it till morning." },
                    new[] { "Sit, then. Nothing out there improves in the dark." }, ShopId.Innkeep),
                new PersonInfo("guard_w", "Gate Warden", -2.6, -110.5, north, 5,
                    new[] { "The gate shuts at nightfall and opens at dawn. We do not make exceptions. We tried it once." },
                    new[] { "Shut is shut." }),
                new PersonInfo("guard_e", "Gate Warden", 2.6, -110.5, north, 6,
                    new[] { "If you hear the bell from the road, you are already too far." },
                    new[] { "Step back from the bars." }),
                new PersonInfo("priest", "Canon Oswin", 3.8, 20.5, north, 7,
                    new[] { "The lamp in there has not gone out in four hundred years. I check it more often than I pray." },
                    new[] { "Come in out of the dark." }),
                new PersonInfo("prior", "Prior Anselm", abbey.X + 1.5, abbey.Z + 9.5, 0, 8,
                    new[]
                    {
                        "You walked it? Through the night? Then sit. The boy is alive. What he carried is another matter.",
                        "The reliquary was empty when he set it down. He swears it was heavy when he left.",
                    }),
                new PersonInfo("monk", "Sister Hale", abbey.X - 8, abbey.Z + 15, 1, 9,
                    new[] { "We ring the hour all night, so that anyone out there has something true to walk toward." }, shop: ShopId.Abbey, roam: 5),
            };
            for (int i = 0; i < Folk.GetLength(0); i++)
            {
                people.Add(new PersonInfo($"folk{i}", Trades[i % Trades.Length], Folk[i, 0], Folk[i, 1], i, 20 + i,
                    new[] { Sayings[i % Sayings.Length] }, roam: 7, indoors: i % 3 != 0, voice: $"folk{i % Sayings.Length}"));
            }
            return people;
        }
    }
}
