using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    /// <summary>Doors, shutters and stalls that are hung before the meshes of the town.</summary>
    public class TownPartsTests
    {
        private static JsonElement Town()
        {
            string? d = TestContext.CurrentContext.TestDirectory;
            while (d != null && !Directory.Exists(Path.Combine(d, "tools", "unity"))) d = Path.GetDirectoryName(d);
            return JsonDocument.Parse(File.ReadAllText(Path.Combine(d!, "unity/Assets/LongNight/World/town.json"))).RootElement;
        }

        [Test]
        public void EveryHouseAndStallThatTheServerSpeaksOfIsInTheFile()
        {
            var map = new WorldMap();
            TownPlan plan = TownPlan.Of(map);
            JsonElement town = Town();
            // The file has the houses of the abbey as well, of which the server says nothing.
            Assert.That(plan.Houses.Select(h => h.House.Id), Is.SubsetOf(town.GetProperty("houses").EnumerateArray().Select(h => h.GetProperty("id").GetString())));
            Assert.That(town.GetProperty("stalls").EnumerateArray().Select(h => h.GetProperty("id").GetString()), Is.EquivalentTo(plan.Stalls.Select(h => h.Stall.Id)));
            var houses = town.GetProperty("houses").EnumerateArray().ToDictionary(h => h.GetProperty("id").GetString()!);
            foreach (HouseDoor d in plan.Houses)
            {
                JsonElement h = houses[d.House.Id];
                float[] panes = h.GetProperty("panes").EnumerateArray().Select(v => v.GetSingle()).ToArray();
                float width = h.GetProperty("doorWidth").GetSingle();
                // The front of a shop is an open window with flaps of its own: Game/Detail/ShopWorld.cs.
                bool isShop = ShopRoom.In(map).Any(r => r.House.Id == d.House.Id);
                Assert.That(h.GetProperty("isOpen").GetBoolean() || !isShop, "no leaf is hung before the door of a shop");
                if (isShop) continue;
                Assert.That(panes, Is.Not.Empty);
                // An open leaf stands beside the door on the left as seen from the street, and must not cut through the boards of a window.
                for (int i = 0; i < panes.Length; i += 5) Assert.That(System.Math.Abs(panes[i] + d.Along), Is.GreaterThan(panes[i + 2] / 2 + width / 2), d.House.Id);
            }
        }

        private static void IsSound(Shape s, string what)
        {
            Assert.That(s.Triangles, Is.Not.Empty, what);
            for (int i = 0; i < s.Triangles.Count; i += 3)
            {
                Vector3 a = s.Points[s.Triangles[i]], b = s.Points[s.Triangles[i + 1]], c = s.Points[s.Triangles[i + 2]], n = Vector3.Cross(b - a, c - a);
                if (n.Length() < 1e-8f) continue;
                Assert.That(Vector3.Dot(n, s.Normals[s.Triangles[i]]), Is.GreaterThan(0), what);
            }
            Assert.That(s.Points.All(p => !float.IsNaN(p.X + p.Y + p.Z)));
        }

        [Test]
        public void ShuttersStayWithinTheirWindowsAndEverythingFacesOutwards()
        {
            var shape = new Shape();
            int number = 0;
            foreach (JsonElement h in Town().GetProperty("houses").EnumerateArray())
            {
                float[] panes = h.GetProperty("panes").EnumerateArray().Select(v => v.GetSingle()).ToArray();
                // Shops have flaps in place of panes.
                if (panes.Length > 0) foreach (float shut in new[] { 0.03f, 0.5f, 1 })
                {
                    TownShapes.Shutters(shape, panes, shut, number);
                    IsSound(shape, "shutters");
                    foreach (Vector3 p in shape.Points)
                        Assert.That(Enumerable.Range(0, panes.Length / 5).Any(i => System.Math.Abs(p.X - panes[i * 5]) <= panes[i * 5 + 2] / 2 && p.Y > panes[i * 5 + 1] - 0.05 && p.Y < panes[i * 5 + 1] + panes[i * 5 + 3]));
                }
                TownShapes.Leaf(shape, h.GetProperty("doorWidth").GetSingle(), h.GetProperty("doorHeight").GetSingle(), number++);
                IsSound(shape, "leaf");
            }
            TownShapes.Shutters(shape, new float[] { 0, 1, 1, 1, 0 }, 0, 1);
            Assert.That(shape.Points, Is.Empty);
            number = 0;
            foreach (JsonElement s in Town().GetProperty("stalls").EnumerateArray())
            {
                float F(string n) => s.GetProperty(n).GetSingle();
                TownShapes.Cover(shape, F("x0"), F("x1"), F("z0"), F("z1"), s.GetProperty("across").GetInt32(), s.GetProperty("deep").GetInt32(), s.GetProperty("heights").EnumerateArray().Select(v => v.GetSingle()).ToArray(), number++);
                Assert.That(shape.Points.All(p => p.Y > 0.35f && p.Y < 1.75f), "it lies on the counter");
                Assert.That(shape.Normals.All(n => n.Length() > 0.99f && n.Y > -0.5f));
            }
        }
    }
}
