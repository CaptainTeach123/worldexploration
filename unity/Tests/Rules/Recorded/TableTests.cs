using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// The numbers and words of the game's tables against the browser version. No tolerance. Beasts are new here, and
    /// folklore has grown, so of that only what was there before is compared.
    /// </summary>
    public sealed class TableTests
    {
        private static readonly JsonElement Recorded = Fixture.Load("tables");

        /// <summary>The day of the browser version: 25 minutes of light, 5 of dusk and 15 of night. The Unity version has a day of its own.</summary>
        internal static readonly DayCycle BrowserCycle = new DayCycle(25 * 60, 5 * 60, 15 * 60);

        [Test]
        public void ConfigurationIsTheSame()
        {
            JsonElement c = Recorded.GetProperty("config"), sim = c.GetProperty("sim"), move = c.GetProperty("move"), stamina = c.GetProperty("stamina"), hunger = c.GetProperty("hunger"), survival = c.GetProperty("survival"), cycle = c.GetProperty("cycle");
            Assert.That(new[] { BrowserCycle.Daylight, BrowserCycle.Twilight, BrowserCycle.Night }, Is.EqualTo(new[] { cycle.D("daylight"), cycle.D("twilight"), cycle.D("night") }));
            AssertNumbers(sim, ("tickRate", Simulation.TickRate), ("dt", Simulation.Step), ("snapshotEvery", Simulation.SnapshotEvery), ("interpolationDelayMs", Simulation.InterpolationDelayMs), ("maxInputsPerTick", Simulation.MaxInputsPerTick), ("inputBudgetMax", Simulation.InputBudgetMax), ("interestRadius", Simulation.InterestRadius), ("maxPlayers", Simulation.MaxPlayers));
            AssertNumbers(move, ("walk", Moving.Walk), ("travel", Moving.Travel), ("sprint", Moving.Sprint), ("crouch", Moving.Crouch), ("block", Moving.Block), ("dodge", Moving.Dodge), ("dodgeTime", Moving.DodgeTime), ("accel", Moving.Acceleration), ("gravity", Moving.Gravity), ("jump", Moving.Jump), ("radius", Moving.Radius), ("height", Moving.Height));
            Assert.That(new[] { Moving.DodgeSafeFrom, Moving.DodgeSafeUntil }, Is.EqualTo(Numbers(move.GetProperty("dodgeInvuln"))));
            AssertNumbers(stamina, ("max", Stamina.Max), ("regen", Stamina.Regen), ("regenDelay", Stamina.RegenDelay), ("sprint", Stamina.Sprint), ("dodge", Stamina.Dodge), ("jump", Stamina.Jump), ("blockHit", Stamina.BlockHit));
            // Lengths of time that belong to the day now follow from it. The old ones are kept only for the recorded runs.
            Pace old = Pace.Browser;
            AssertNumbers(hunger, ("max", Hunger.Max), ("drain", old.HungerDrain), ("sprint", Hunger.Sprint), ("farmer", Hunger.Farmer), ("weak", Hunger.Weak), ("weakRegen", Hunger.WeakRegen), ("starve", old.StarveRate), ("starveFloor", Hunger.StarveFloor), ("cookTime", Hunger.CookTime));
            AssertNumbers(survival, ("lanternOilMax", Survival.LanternOilMax), ("lanternBurn", old.LanternBurn), ("fireFuelPerWood", old.FirePerWood), ("fireFuelMax", old.FireFuelMax), ("fireStartWood", Survival.FireStartWood), ("wardRadius", Survival.WardRadius), ("wardDuration", old.WardLasts), ("bleedOut", Survival.BleedOut), ("reviveTime", Survival.ReviveTime));
        }

        [Test]
        public void ItemsAreTheSame()
        {
            JsonElement items = Recorded.GetProperty("items");
            Assert.That(items.GetArrayLength(), Is.EqualTo(StateHash.KnownItems).And.LessThanOrEqualTo(Items.Count));
            for (int i = 0; i < StateHash.KnownItems; i++)
            {
                JsonElement e = items[i];
                var id = (ItemId)i;
                ItemInfo item = Items.Get(id);
                Assert.That((id.Name(), item.Name, item.Price, item.Max, id == ItemId.Oil ? e.S("blurb") : item.Blurb, Prices.Lot(id), Prices.Handful(id)), Is.EqualTo((e.S("id"), e.S("name"), e.I("price"), e.I("max"), e.S("blurb"), e.I("lot"), e.I("handful"))));
                JsonElement? eat = e.Maybe("eat");
                Assert.That(item.Food != null, Is.EqualTo(eat.HasValue), item.Name);
                if (eat is JsonElement f) Assert.That((item.Food!.Filling, item.Food.Heal, Pace.Browser.SatedFor(item.Food), item.Food.Breath), Is.EqualTo((f.D("food"), f.D("heal"), f.Maybe("sated")?.GetDouble() ?? 0, f.Maybe("breath")?.GetBoolean() ?? false)), item.Name);
            }
        }

        [Test]
        public void WeaponsAreTheSame()
        {
            JsonElement weapons = Recorded.GetProperty("weapons");
            // The browser version ends with the knife. The rapier came with the Veteran.
            List<WeaponId> known = Names.Weapons.All.Take(weapons.GetArrayLength()).ToList();
            Assert.That((known.Last(), Names.Weapons.All.Count), Is.EqualTo((WeaponId.Knife, known.Count + 1)));
            foreach (WeaponId id in known)
            {
                JsonElement e = weapons[(int)id];
                Weapon w = Weapons.Get(id);
                Assert.That((id.Name(), w.Name, w.Price, w.BlockThrough, w.Blurb, w.Ranged), Is.EqualTo((e.S("id"), e.S("name"), e.I("price"), e.D("blockMul"), e.S("blurb"), e.Maybe("ranged")?.GetBoolean() ?? false)));
                AssertAttack(e.GetProperty("light")[0], w.Light); AssertAttack(e.GetProperty("light")[1], w.FollowUp); AssertAttack(e.GetProperty("heavy"), w.Heavy);
            }
        }

        [Test]
        public void CallingsAndGreetingsAreTheSame()
        {
            JsonElement callings = Recorded.GetProperty("callings");
            // The browser version ends with the cook. Those who came later have no recording.
            List<CallingId> known = Names.Callings.All.Take(callings.GetArrayLength()).ToList();
            Assert.That(known, Is.EqualTo(new[] { CallingId.Soldier, CallingId.Merchant, CallingId.Farmer, CallingId.Cook }));
            foreach (CallingId id in known)
            {
                JsonElement e = callings[(int)id];
                Calling c = Callings.Get(id);
                Assert.That((id.Name(), c.Id, c.Name, c.Epithet), Is.EqualTo((e.S("id"), id, e.S("name"), e.S("epithet"))));
                Assert.That(c.Story, Is.EqualTo(Texts(e.GetProperty("story")))); Assert.That(c.Perks, Is.EqualTo(Texts(e.GetProperty("perks"))));
                Assert.That(c.Weapons.Select(w => w.Name()), Is.EqualTo(Texts(e.GetProperty("weapons"))));
                AssertPack(e.GetProperty("kit"), c.Kit);
                AssertNumbers(e, ("might", c.Might), ("hide", c.Hide), ("guard", c.Guard), ("parry", c.ParryTime), ("pack", c.Pack), ("sell", c.SellShare));
            }
            var greetings = Recorded.GetProperty("greetings").EnumerateArray().ToDictionary(g => (g.S("who"), g.S("cls")), g => g.S("text"));
            foreach (PersonInfo p in People.In(World.Map)) foreach (CallingId id in known) Assert.That(Greetings.For(p.Id, id), Is.EqualTo(greetings.GetValueOrDefault((p.Id, id.Name()))));
        }

        [Test]
        public void LoreRecipesAndExpeditionAreTheSame()
        {
            JsonElement lore = Recorded.GetProperty("lore"), clues = Recorded.GetProperty("clues"), recipes = Recorded.GetProperty("recipes"), stages = Recorded.GetProperty("expedition");
            Assert.That((clues.GetArrayLength(), recipes.GetArrayLength(), stages.GetArrayLength()), Is.EqualTo((Lore.Clues.Count, Names.Recipes.All.Count, Expedition.StageCount)));
            foreach (JsonElement e in lore.EnumerateArray())
            {
                LoreEntry entry = Lore.Entries.Single(q => q.Id.Name() == e.S("id"));
                Assert.That((entry.Title, entry.Epithet), Is.EqualTo((e.S("title"), e.S("epithet"))));
                Assert.That(entry.Lines.Select(l => (l.Text, l.Source, l.Reliable)), Is.EqualTo(e.GetProperty("lines").EnumerateArray().Select(l => (l.S("text"), l.S("source"), l.GetProperty("reliable").GetBoolean()))));
            }
            for (int i = 0; i < Lore.Clues.Count; i++)
            {
                Clue clue = Lore.Clues[i];
                Assert.That((clue.Id, clue.Title), Is.EqualTo((clues[i].S("id"), clues[i].S("title"))));
                Assert.That(clue.Lessons.Select(l => (l.Entry.Name(), l.Line)), Is.SupersetOf(clues[i].GetProperty("teaches").EnumerateArray().Select(t => (t[0].GetString()!, t.I(1)))));
            }
            foreach (JsonElement e in recipes.EnumerateArray())
            {
                Assert.That(Names.Recipes.TryParse(e.S("id"), out RecipeId id));
                Assert.That((Recipes.Get(id).Makes.Name(), Recipes.Get(id).Bowls), Is.EqualTo((e.S("id"), e.I("makes"))));
                AssertPack(e.GetProperty("needs"), Recipes.Get(id).Needs);
            }
            for (int i = 0; i < Expedition.StageCount; i++)
            {
                ExpeditionStage s = Expedition.Get(i);
                string on = s.Until.Kind.ToString().ToLowerInvariant() + (s.Until.Subject.Length > 0 ? ":" + s.Until.Subject : "");
                Assert.That((on, s.Title, s.Text, s.Landmark, s.Reward), Is.EqualTo((stages[i].S("on"), stages[i].S("title"), stages[i].S("text"), stages[i].Maybe("poi")?.GetString(), stages[i].Maybe("reward")?.GetInt32() ?? 0)));
            }
        }

        [Test]
        public void PeopleAreTheSame()
        {
            JsonElement people = Recorded.GetProperty("people");
            IReadOnlyList<PersonInfo> all = People.In(World.Map);
            Assert.That(all.Count, Is.EqualTo(people.GetArrayLength()));
            for (int i = 0; i < all.Count; i++)
            {
                PersonInfo p = all[i];
                JsonElement e = people[i], lines = e.GetProperty("lines");
                Assert.That((p.Id, p.Name, p.X, p.Z, p.Yaw, p.Look), Is.EqualTo((e.S("id"), e.S("name"), e.D("x"), e.D("z"), e.D("yaw"), e.I("look"))));
                Assert.That((p.Shop?.Name(), p.Roam, p.GoesIndoors, p.Voice), Is.EqualTo((e.Maybe("shop")?.GetString(), e.Maybe("roam")?.GetDouble() ?? 0, e.Maybe("indoors")?.GetBoolean() ?? false, e.Maybe("voice")?.GetString() ?? p.Id)));
                Assert.That(p.ByDay, Is.EqualTo(Texts(lines.GetProperty("day"))));
                Assert.That(p.ByNight, Is.EqualTo(lines.Maybe("night") is JsonElement night ? Texts(night) : null));
            }
        }

        private static void AssertAttack(JsonElement e, Attack a) => AssertNumbers(e, ("windup", a.Windup), ("active", a.Active), ("recover", a.Recover), ("dmg", a.Damage), ("reach", a.Reach), ("arc", a.Arc), ("lunge", a.Lunge), ("stagger", a.Stagger), ("stamina", a.Stamina));
        private static void AssertPack(JsonElement e, Inventory pack) => Assert.That(pack.Select(h => (h.Key.Name(), h.Value)), Is.EqualTo(e.EnumerateObject().Select(p => (p.Name, p.Value.GetInt32()))));
        private static void AssertNumbers(JsonElement e, params (string Name, double Value)[] values) { foreach ((string name, double value) in values) Assert.That(value, Is.EqualTo(e.D(name)), name); }
        private static double[] Numbers(JsonElement e) => e.EnumerateArray().Select(v => v.GetDouble()).ToArray();
        private static string[] Texts(JsonElement e) => e.EnumerateArray().Select(v => v.GetString()!).ToArray();
    }
}
