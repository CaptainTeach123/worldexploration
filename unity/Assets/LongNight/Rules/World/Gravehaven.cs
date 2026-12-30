#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>The city: a plan made by hand, in which chance only fills in the variation along each street.</summary>
    public static class Gravehaven
    {
        public const double GateX = 0, GateZ = -118;
        public const double SpawnX = 0, SpawnZ = -22, SpawnYaw = 0;
        public const double WallRadius = 118;

        private const double Quarter = Math.PI / 2;
        private static readonly string[] StreetClutter = { "barrel", "crates", "planter", "planter", "woodpile", "sacks", "bench", "m_clutter" };
        private static readonly string[] SquareClutter = { "barrel", "crates" };
        private static readonly int[] Sides = { -1, 1 };

        internal static SitePlan Build(double y)
        {
            var plan = new SitePlan(7331, 0, 0, (x, z) => y);
            Cathedral(plan, y);
            MainStreetAndSquare(plan, y);
            SideStreets(plan);
            Cemetery(plan);
            SquareFurniture(plan, y);
            StreetLamps(plan);
            Fortifications(plan, y);
            FinishBareWalls(plan.Placements);
            Garlands(plan, y);
            Statues(plan, y);
            Banners(plan);
            return plan;
        }

        /// <summary>Closes the view from the gate.</summary>
        private static void Cathedral(SitePlan plan, double y)
        {
            plan.Put("church", 0, 26, Math.PI, new Sizes { ["naveW"] = 12, ["aisleW"] = 5.5, ["bays"] = 8, ["bay"] = 6, ["aisleH"] = 10, ["naveH"] = 25, ["towerH"] = 40, ["towers"] = 2 }, "Cathedral of the Lamp Unfailing");
            foreach (int s in Sides) for (int i = 0; i < 4; i++) plan.Lights.Add(LightSpot.Candle(s * 5.2, y + 2.2, 40 + i * 12, 15, 14));
            plan.Lights.Add(new LightSpot(0, y + 3, 76, 1, 0.66, 0.32, 30, 18, LightKind.Candle));
        }

        private static void MainStreetAndSquare(SitePlan plan, double y)
        {
            Row(plan, -5.4, -108, -5.4, -66, Quarter, 3, 4); Row(plan, -5.4, -58, -5.4, -28, Quarter, 3, 4, 1);
            Row(plan, 5.4, -108, 5.4, -66, -Quarter, 3, 4); Row(plan, 5.4, -58, 5.4, -28, -Quarter, 3, 4, 1);
            plan.Put("archway", 0, -62, 0, new Sizes { ["w"] = 10.8, ["h"] = 6.5 });
            // The trades that the expedition needs are placed by hand.
            Row(plan, -17, -28, -27, -28, 0, 3, 3, 1); Row(plan, 27, -28, 17, -28, 0, 3, 3, 1);
            plan.Put("house", -33, -17, Quarter, House(15, 12, 3, 1, 1), "The Drowned Lantern");
            plan.Put("forge", 32.5, -17, -Quarter, new Sizes { ["w"] = 13, ["d"] = 11 }, "Harrow Smithy");
            plan.Lights.Add(new LightSpot(35.5, y + 1.9, -18.6, 1, 0.38, 0.1, 46, 15, LightKind.Forge));
            plan.Put("house", -32.5, 11, Quarter, House(14, 11, 3, 2, 1), "Apothecary");
            plan.Put("house", 32.5, 11, -Quarter, House(14, 11, 4, 0, 1), "Guild of Wardens");
        }

        private static void SideStreets(SitePlan plan)
        {
            foreach (int s in Sides)
            {
                Row(plan, s * 40, -7, s * 98, -7, 0, 2, 3); Row(plan, s * 98, 1, s * 40, 1, Math.PI, 2, 3);
                Row(plan, s * 17, -42, s * 60, -42, Math.PI, 2, 3); Row(plan, s * 60, -34, s * 28, -34, 0, 2, 3);
                for (int i = 0; i < 4; i++) plan.Lamp(s * (46 + i * 14), i % 2 != 0 ? -5.9 : -0.1);
                plan.Put("barrel", s * 41, -6); plan.Put("crates", s * 64, 0.1);
            }
            // Behind the cathedral, houses against the wall.
            Row(plan, -46, 100, 46, 100, Math.PI, 2, 3);
            Row(plan, -60, 88, -60, 28, Quarter, 2, 3); Row(plan, 60, 28, 60, 88, -Quarter, 2, 3);
        }

        /// <summary>Graves on the east flank of the cathedral and an old tree on the west.</summary>
        private static void Cemetery(SitePlan plan)
        {
            Rng r = plan.Random;
            for (int i = 0; i < 46; i++)
            {
                double x = 26 + i % 8 * 3.7 + r.Range(-0.5, 0.5), z = 34 + i / 8 * 6.5 + r.Range(-0.7, 0.7);
                string kind = r.Next() < 0.18 ? "cross" : r.Next() < 0.12 ? "tomb" : "grave";
                double yaw = r.Range(-0.14, 0.14);
                plan.Put(kind, x, z, yaw, scale: r.Range(0.85, 1.25));
            }
            for (int i = 0; i < 6; i++) plan.Put("fence", 24 + 2.6 + i * 5.2, 30, 0, new Sizes { ["len"] = 5.2 });
            plan.Put("oak", 41, 72, 1, scale: 0.8); plan.Put("dead", 28, 74, 2, scale: 0.9);
            plan.Put("oak", -40, 48, 0.6, scale: 0.95); plan.Put("dead", -33, 72, 0.6);
            plan.Put("bench", -34, 40, 0.8); plan.Put("well", -44, 34);
            plan.Lamp(-28, 36); plan.Lamp(26, 33); plan.Lamp(-28, 62); plan.Lamp(48, 60);
        }

        private static void SquareFurniture(SitePlan plan, double y)
        {
            plan.Put("m_fountain", 0, -3, Math.PI); plan.Put("plaza", 0, -3);
            plan.Put("well", 15, -20);
            double[,] stalls = { { -14, -19, 2.2 }, { -18, -10, 1.3 }, { -17, 3, 1.7 }, { 15, 6, -1.8 }, { 18, -6, -1.5 }, { -10, 12, 2.7 }, { 11, 13, -2.6 }, { -8, -20.5, 2.75 } };
            for (int i = 0; i < stalls.GetLength(0); i++) plan.Put(i % 3 == 0 ? "m_stallfood" : i % 3 == 1 ? "m_stallcloth" : "stall", stalls[i, 0], stalls[i, 1], stalls[i, 2]);
            double[,] lamps = { { -21, -23 }, { 21, -23 }, { -21, 17 }, { 21, 17 }, { -8, -12 }, { 8, -12 }, { -8, 7 }, { 8, 7 } };
            for (int i = 0; i < lamps.GetLength(0); i++) plan.Lamp(lamps[i, 0], lamps[i, 1]);
            double[,] clutter = { { -25, -10 }, { -24.5, -12 }, { 24, 4 }, { 22, 19 }, { -23, 5 }, { 11, -25 }, { -12, -26 } };
            for (int i = 0; i < clutter.GetLength(0); i++)
            {
                string kind = plan.Random.Pick(SquareClutter);
                plan.Put(kind, clutter[i, 0], clutter[i, 1], plan.Random.Next() * 3);
            }
            plan.Put("m_horsecart", 20.5, -13, 0.5); plan.Put("m_horsecart", -4, -34, 0.1);
            plan.Put("brazier", -5.5, 20); plan.Put("brazier", 5.5, 20);
            foreach (int s in Sides) plan.Lights.Add(LightSpot.Torch(s * 5.5, y + 1.7, 20, 26, 14));
        }

        private static void StreetLamps(SitePlan plan)
        {
            for (int i = 0; i < 6; i++) plan.Lamp(i % 2 != 0 ? 4.1 : -4.1, -104 + i * 14.5);
            foreach (int s in Sides) { plan.Put("barrel", s * 4.4, -90 + s * 4); plan.Put("crates", s * 4.2, -48 + s * 5, 0.3); }
        }

        private static void Fortifications(SitePlan plan, double y)
        {
            plan.Put("gatehouse", GateX, GateZ, Math.PI);
            foreach (int s in Sides) plan.Lights.Add(LightSpot.Torch(s * 3, y + 3.4, GateZ - 5, 30, 16));
            const int sides = 14;
            for (int i = 0; i < sides; i++)
            {
                double a0 = (double)i / sides * Math.PI * 2 + Math.PI / sides, a1 = (double)(i + 1) / sides * Math.PI * 2 + Math.PI / sides;
                double corner = WallRadius / StableMath.Cos(Math.PI / sides);
                double x0 = StableMath.Sin(a0) * corner, z0 = StableMath.Cos(a0) * corner, x1 = StableMath.Sin(a1) * corner, z1 = StableMath.Cos(a1) * corner;
                double mx = (x0 + x1) / 2, mz = (z0 + z1) / 2, yaw = GameMath.Heading(mx, mz), length = StableMath.Hypot(x1 - x0, z1 - z0);
                // The side at -Z holds the gatehouse and is split around it.
                if (mz < -100 && Math.Abs(mx) < 5)
                {
                    double part = length / 2 - 9.4;
                    foreach (int s in Sides) plan.Put("wall", s * (9.4 + part / 2), mz, yaw, new Sizes { ["len"] = part });
                }
                else plan.Put("wall", mx, mz, yaw, new Sizes { ["len"] = length });
                plan.Put("tower", x0, z0, yaw, new Sizes { ["r"] = 4.2, ["h"] = 15 });
            }
        }

        /// <summary>Marks walls that no neighbour covers, so that they are finished like a front instead of left blank.</summary>
        private static void FinishBareWalls(List<Placement> placements)
        {
            List<Placement> buildings = placements.FindAll(p => p.Kind == "house" || p.Kind == "forge");
            foreach (Placement h in buildings)
            {
                if (h.Kind != "house") continue;
                double w = h.Sizes["w"], d = h.Sizes["d"];
                Check("left", -w / 2 - 0.7, d * 0.2);
                Check("right", w / 2 + 0.7, d * 0.2);
                Check("rear", 0, -d / 2 - 0.7);

                void Check(string side, double localX, double localZ)
                {
                    GroundPoint p = GroundPoint.FromLocal(h.X, h.Z, h.Yaw, localX, localZ);
                    if (!Covered(buildings, h, p)) h.Sizes[side] = 1;
                }
            }
        }

        private static bool Covered(List<Placement> buildings, Placement self, GroundPoint p)
        {
            foreach (Placement h in buildings)
            {
                if (h == self) continue;
                double dx = p.X - h.X, dz = p.Z - h.Z, s = StableMath.Sin(h.Yaw), c = StableMath.Cos(h.Yaw);
                if (Math.Abs(dx * c - dz * s) < h.Sizes["w"] / 2 && Math.Abs(dx * s + dz * c) < h.Sizes["d"] / 2) return true;
            }
            return false;
        }

        /// <summary>Lines strung over the streets. Each garland carries one real light, so that they pool on the paving below.</summary>
        private static void Garlands(SitePlan plan, double y)
        {
            double[] along = { -101, -91, -80, -70, -52, -43, -33 };
            for (int i = 0; i < along.Length; i++) Hang("garland", 0, along[i], i % 2 != 0 ? 0.1 : -0.12, 11, 6.2 + i % 3 * 0.5);
            foreach (int s in Sides)
            {
                Hang("garland", s * 12, -10, s * 0.6, 21, 5.6, 5); Hang("garland", s * 12, 5, s * -0.6, 21, 5.6, 5);
                for (int i = 0; i < 3; i++)
                {
                    Hang("garland", s * (47 + i * 17), -3, Quarter, 8.2, 5.8, 2);
                    Hang("laundry", s * (55 + i * 17), -3, Quarter, 7.6);
                }
            }

            void Hang(string kind, double x, double z, double yaw, double length, double height = 6.4, int lamps = 3)
            {
                plan.Put(kind, x, z, yaw, new Sizes { ["len"] = length, ["h"] = height, ["lamps"] = lamps });
                if (kind == "garland") plan.Lights.Add(new LightSpot(x, y + height - length * 0.09 - 0.8, z, 1, 0.58, 0.24, 15, 13, LightKind.Lamp));
            }
        }

        /// <summary>Stone company for the great buildings.</summary>
        private static void Statues(SitePlan plan, double y)
        {
            foreach (int s in Sides)
            {
                plan.Put("m_knight", s * 4.6, 23.2, Math.PI);
                plan.Put("m_knight", s * 4.5, -110.5, s > 0 ? -Quarter : Quarter);
                foreach (double x in new[] { 5.4, 12.1 })
                    foreach (double height in new[] { 11.2, 25.2 })
                        plan.Placements.Add(new Placement("m_gargoyle", s * x, y + height, 25.9, Math.PI, 1, 1));
                plan.Placements.Add(new Placement("m_gargoyle", s * 4.4, y + 12.4, -122.2, Math.PI, 0.9, 1));
                plan.Placements.Add(new Placement("m_gargoyle", s * 4.4, y + 12.4, -113.8, 0, 0.9, 1));
            }
        }

        private static void Banners(SitePlan plan)
        {
            foreach (int s in Sides)
            {
                plan.Put("banner", s * 4.6, GateZ + 4.35, 0, new Sizes { ["h"] = 4.4 });
                plan.Put("banner", s * 26.3, 7.4, s > 0 ? -Quarter : Quarter, new Sizes { ["h"] = 3.4 });
                plan.Put("banner", s * 8.9, 25.6, Math.PI, new Sizes { ["h"] = 6 });
            }
        }

        private static Sizes House(double width, double depth, int floors, int style, int grand) =>
            new Sizes { ["w"] = width, ["d"] = depth, ["floors"] = floors, ["style"] = style, ["grand"] = grand };

        /// <summary>Fills a street front between two points with houses that face <paramref name="yaw"/>.</summary>
        private static void Row(SitePlan plan, double x0, double z0, double x1, double z1, double yaw, int fewestFloors, int mostFloors, int grand = 0)
        {
            Rng r = plan.Random;
            double length = StableMath.Hypot(x1 - x0, z1 - z0), ux = (x1 - x0) / length, uz = (z1 - z0) / length;
            int count = Math.Max(1, (int)GameMath.RoundHalfUp(length / 8.2));
            var shares = new double[count];
            double total = 0;
            for (int i = 0; i < count; i++) { shares[i] = r.Range(0.82, 1.25); total += shares[i]; }

            double frontX = StableMath.Sin(yaw), frontZ = StableMath.Cos(yaw), t = 0;
            foreach (double share in shares)
            {
                double w = share / total * length, d = r.Range(9, 11), middle = t + w / 2;
                double cx = x0 + ux * middle - frontX * d / 2, cz = z0 + uz * middle - frontZ * d / 2;
                int floors = (int)Math.Floor(r.Range(fewestFloors, mostFloors + 0.999)), style = r.Index(4);
                plan.Put("house", cx, cz, yaw, House(w - 0.02, d, floors, style, grand));
                // Things left at the foot of the wall, clear of the doorway.
                foreach (int side in Sides)
                {
                    if (r.Next() >= 0.62) continue;
                    double along = middle + side * (w / 2 - 0.75);
                    string kind = r.Pick(StreetClutter);
                    double turn = yaw + r.Range(-0.12, 0.12);
                    plan.Put(kind, x0 + ux * along + frontX * 0.72, z0 + uz * along + frontZ * 0.72, turn, scale: r.Range(0.88, 1.05));
                }
                t += w;
            }
        }
    }
}
